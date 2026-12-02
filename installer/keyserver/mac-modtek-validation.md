# ModTek-compatible Mac retail validation

Support a known retail installation whose executable signature was removed for ModTek without bypassing the existing retail-file validation. This is a maintainer procedure, not an instruction for users to alter their install.

## Acceptance boundary

`codesign --remove-signature` changes the executable bytes. The Mac installer fingerprints the entire executable plus the existing sampled retail content; it does not ignore signatures. Recognize the exact resulting fingerprint as an additional known retail variant. Do not skip executable checks, accept arbitrary unsigned executables, normalize away other modifications, or provide an unlock fallback.

This preserves the Mac route's existing proof of possession of recognized retail files. It does not establish an independent Steam or GOG account entitlement. Steam account validation and other platform routes remain unchanged.

## Maintainer rollout

1. Start with a verified retail depot/build already accepted by the Mac route. Keep its original executable and record the depot/build provenance privately.
2. Make a scratch copy of that installation (a copy-on-write clone is sufficient). Run `codesign --remove-signature` only on the scratch copy's `BattleTech.app/Contents/MacOS/BattleTech`. Do not run it on a symlink to the original executable.
3. Generate both fingerprints with the same macOS-capable `ReleasePack --fingerprint <install>` used for the original registration. Keep fingerprints private: they are proof-key material, not values to paste into an issue, PR, or test fixture. Confirm the executable is the only fingerprint part that changed and the original installation is untouched.
4. Add the derived fingerprint to the complete existing `MAC_FINGERPRINTS` secret, retaining all accepted builds. Secret updates replace the entire value and the old value cannot be read back; recover the maintained full list before updating. Never substitute `GOG_FINGERPRINTS` for the Mac secret.
5. Verify the deployed Mac route with an original install and its stripped copy. Both must unlock the same release. An unregistered executable mutation, a mutation in sampled content, and a proof for another release must remain rejected. Verify normal Steam/GOG routes are unaffected.
6. Test an in-place UCU update with BTAU installed: preserve the Mods folder and saves, confirm the supported bootstrap loads after the update, and confirm no temporary retail-executable replacement is needed.

Register variants per verified retail build; do not assume one executable covers both stores or every macOS distribution. Signature-only compatibility does not promise acceptance of other injector modifications.

## Source and deployment prerequisite

The public Mac client sends a `mac` proof (`src/Unlock.cs`). At the time of this change, the public `keyserver/src/worker.js` has no corresponding Mac route, although the internal server source has a separate `MAC_FINGERPRINTS` route. Reconcile the public server source with the reviewed deployed implementation before using it to deploy or run Mac acceptance tests. Do not deploy this public server snapshot as part of this configuration change.

This document contains no fingerprint or server-secret change. Merging it alone does not enable a variant in production. The maintainer must complete the registration and deployed acceptance checks above.
