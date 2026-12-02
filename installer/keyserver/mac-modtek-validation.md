# ModTek-compatible Mac retail validation

Support a known retail installation whose executable signature was removed for ModTek without bypassing the existing
retail-file validation. This is a maintainer procedure, not an instruction for users to alter their install.

## Acceptance boundary

`codesign --remove-signature` changes the executable bytes. The Mac installer fingerprints the entire executable plus the
existing sampled retail content; it does not ignore signatures. Recognize the exact resulting fingerprint as an additional
known retail variant. Do not skip executable checks, accept arbitrary unsigned executables, normalize away other
modifications, or provide an unlock fallback.

This preserves the Mac route's existing proof of possession of recognized retail files. It does not establish an
independent Steam or GOG account entitlement. Steam account validation and other platform routes remain unchanged.

## The package and the unlock server both need the variant

A package opens only through a slot sealed under the install's fingerprint (`src/GateCore.cs`, `ReadVault`). With no slot
for a fingerprint, the installer refuses the install as unmodified-retail-only before it asks the unlock server, so
registering the fingerprint on the server alone unlocks nothing. A slot without the server registration fails at the unlock
request instead. A variant needs both, and only packages packed after it is registered accept it.

## Maintainer rollout

1. Start with a verified retail depot/build already accepted by the Mac route. Keep its original executable and record the
   depot/build provenance privately.
2. Make a scratch copy of that installation (a copy-on-write clone is sufficient). On a Mac, run `codesign
   --remove-signature` only on the scratch copy's `BattleTech.app/Contents/MacOS/BattleTech`. Do not run it on a symlink to
   the original executable. Use the exact command the supported mod guide gives: ad-hoc re-signing (`codesign --force
   --sign -`) or thinning (`lipo -thin`) writes other bytes, and each is a separate variant, registered only if a supported
   guide produces it.
3. Strip a second, independent copy the same way (on another macOS version where one is available) and confirm both copies
   give the same fingerprint, so the variant is reproducible on players' machines.
4. Generate the fingerprints with the same macOS-capable `ReleasePack --fingerprint <install>` used for the original
   registration. Confirm the executable is the only part that changed: `ReleasePack --check-report <stripped copy>
   <full report of the original>` (the report from `hash-install.sh --full-report`) must report every part equal except the
   executable's. Confirm the original installation is untouched. Keep fingerprints private: they are proof-key material.
   Hold them in a shell variable and pass it on; never print, paste or commit them, or put them in an issue, PR or test
   fixture.
5. Register the fingerprint with the unlock server's Mac route, keeping every build already accepted there. The server's
   setup guide is private; follow it there.
6. Pack every Mac package with the variant as an extra slot: the macOS-capable `ReleasePack` with its usual arguments plus
   `--extra-fingerprint <stripped fingerprint>` (for GOG's Mac build, its own stripped fingerprint as another
   `--extra-fingerprint`). The Release Manager's macOS tab has no field for extra fingerprints, so this pack runs from the
   command line. Extra slots are not carried over from `--previous`: every pack passes them again, so keep the registered
   variants, with their provenance, in the private list of accepted fingerprints.
7. Packages already published can't gain a slot. Until the first package with one ships, a player who stripped the
   signature restores it (Steam: Verify integrity of game files; GOG: Repair), updates UCU, then strips it again.
8. Verify on the deployed server with a package packed this way. The original install and its stripped copy must both
   install, and an existing UCU install whose retail executable was stripped afterwards must update. An unregistered
   executable mutation, a mutation in sampled content, and a proof for another release must remain rejected. A stripped
   install offered an earlier package must be refused. Verify the Steam, GOG and Linux routes are unaffected.
9. Test an in-place UCU update with BTAU installed: preserve the Mods folder and saves, confirm the supported bootstrap loads
   after the update, and confirm no temporary retail-executable replacement is needed.

Register variants per verified retail build; do not assume one executable covers both stores or every macOS distribution.
Signature-only compatibility does not promise acceptance of other injector modifications.

## Deployment source

The unlock server is deployed from the maintainer's own source. The copy under `installer/keyserver` in the public
repository is not kept current and is never a deployment source.

This document contains no fingerprint or server-secret change. Merging it alone does not enable a variant in production.
The maintainer must complete the registration, packing and deployed acceptance checks above.
