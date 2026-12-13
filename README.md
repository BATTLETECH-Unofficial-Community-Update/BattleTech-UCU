![BATTLETECH Unofficial Community Update](docs/banner.jpg)

# BattleTech: Unofficial Community Update (UCU)

A (lowercase h) harebrained scheme to port (uppercase) Harebrained Schemes' [*BATTLETECH*](https://www.paradoxinteractive.com/games/battletech) (Unity 2018.4) and all DLC to Unity 6 (and, soon, Unity 7!). It adds campaign/career co-op, multicore DirectX 12 rendering, faster loading, numerous bugfixes, and an attempt to re-enable combat saves in the big modpacks using on-the-fly adaptations to numerous mods that complicate combat saves. Retail release (Steam or GOG) is required to run it.

**[btucu.org](https://btucu.org)**

## Contents

- [What Our Users Say](#what-our-users-say)
- [Disclaimers](#disclaimers)
- [Support and Contact](#support-and-contact)
- [Current Release](#current-release)
- [Known Issues](#known-issues)
- [Mission and Scope](#mission-and-scope)
- [Linux and MacOS](#linux-and-macos)
- [Headline Features and Bugfixes](#headline-features-and-bugfixes)
- [Installing and Running BattleTech: Unofficial Community Update](#installing-and-running-battletech-unofficial-community-update)
- [Mod packs on UCU](#mod-packs-on-ucu)
- [For mod authors](#for-mod-authors)
- [Who I am, and why this project](#who-i-am-and-why-this-project)
- [AI Policy and Disclosures](#ai-policy-and-disclosures)
- [Roadmap](#roadmap)
- [Rights and Licensing](#rights-and-licensing)
- [Supporting the Project](#supporting-the-project)
- [The BTUCU Team](#the-btucu-team)
- [Credits](#credits)

## What Our Users Say

"UCU that is so incredibly awesome ... seems to work flawlessly with BEX... The game is most crisp, *vastly* more fluid than the OG, and everything is snappier, quicker, more responsive."  -- iomega86

"Just wanted to say thanks for making this! Been using it the past two days on stream and have noticed the improvements!" -- [No Guts No Galaxy](https://www.twitch.tv/ngngtv)

"Just wanted to say this UCU project is absolutely amazing! … It's incredible to see the community bringing BATTLETECH to Unity 6 and adding co-op after all these years. … Really appreciate the work you're putting into this project. Keep it up!" -- Gil

"You've already delivered an incredible holy grail with the performance uplift." -- sherpa

"I played for an hour last night -- flawless BTAU session." -- also sherpa

"I just found BTUCU and I have to say the performance is amazing." -- mikelimtw

"wow its buttery smooth, thanks for work on this!" -- BamboozleBallet

"I'm still blown away that there's a native arm64 version on macOS. … it's still super impressive." -- JLTMS

## Disclaimers

This project is a personal, non-commercial effort and is not affiliated with Paradox Interactive or Harebrained Schemes. It operates with permission from Paradox Interactive under their User Generated Content policy, but is not endorsed or supported by Paradox and they are not responsible for modified installs of their product.

**This is a beta, work-in-progress release.** It is maintained by volunteers. Please be patient.

## Support and Contact

**DOWNLOAD**: [releases.btucu.org](https://releases.btucu.org)

**DISCORD**: [https://discord.gg/EwjeK3WWdG](https://discord.gg/EwjeK3WWdG)

**BUGS**: [issues.btucu.org](https://issues.btucu.org) (the Issues tab on our GitHub repository). Create an issue and select the 'Bug report' template, which will tell you where to find your logs. The launcher's *Tools* tab also has a *Collect bug report* button that zips the game's and your mods' logs into one file, ready to attach. For very large logs, use a Google Drive link.

**DONATE**: [donate.btucu.org](https://donate.btucu.org): See [Supporting the Project](#supporting-the-project)

**CONTACT**: info@btucu.org

## Current Release

<!-- release-version -->
**Version 2.4.7-5B** (more simply: UCU Beta 5.0.7). ([Release Notes](CHANGELOG.md)). Version definitions have to stick to the retail numbering system, but we assign our own meaning to it:

- **2**: Major release: 2.0 is defined as Unity 6-built feature parity with retail and its DLC along with bugfixes, optimizations, and the multiplayer changes below. When a Unity 7 build is released, it will be 3.0.
- **4**: Minor release with new features or requirements, non-breaking changes backwards compatible within the major release line. A new minor release should indicate a significant fix or new feature.
- **7**: Patchlevel: Bugfixes or minor corrections to the previous minor release.
- **5B**: Simplified release indicator: (A)lpha/(B)eta/(R)elease and the number ('Beta 5' in this example)
<!-- /release-version -->

UCU is committed to **zero breaking changes**, meaning that a save from the retail release or 2.x should continue to load in 3.x.

The initial 2.0.0A line represented the development cycle from April 2026 to November 2026. Beta 1 was released publicly on November 13, 2026.

## Known Issues

- **Flickering graphics on NVIDIA RTX 40-series GPUs with DirectX 12 multi-core rendering and DLAA ([#67](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/67), [#78](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/78)):** Enabling both **DirectX 12** (multi-core rendering) and **DLAA** in the UCU Launcher can cause intermittent single-frame shadow flickers or brief lighting blackouts on the Argo and in combat on RTX 4070 / 4080 / 4090 GPUs in the Unity 6 (2.x) release. This is an engine-level interaction between Unity 6's Built-in Render Pipeline D3D12 graphics jobs and NVIDIA's DLSS module; because UCU is moving to Unity 7's Scriptable Render Pipeline (URP) for 3.0, no further Unity 6 rendering fixes are planned.
  - **Recommended workaround:** Keep **DLAA** off on the launcher's *Settings* tab to retain DirectX 12 multi-core rendering with TAA.
  - **Alternatives:** Switch **Graphics API** to **DirectX 11** in the launcher to use DLAA, or launch `BattleTech.exe -force-d3d12 -dlss=dlaa` directly from your UCU install folder to run DirectX 12 + DLAA without multi-core graphics jobs.

## Mission and Scope

Since 'custodian' already has a specific meaning to Paradox Interactive, we can't use that word, but it's the correct word; so instead we'll use 'stewards.' It is our feeling that HBS did a fine job with BATTLETECH and that, for business reasons, things just didn't work out in such a way that this title could get something like Stellaris' [Custodian Team](https://forum.paradoxplaza.com/forum/developer-diary/stellaris-dev-diary-214-announcing-the-custodians-initiative-and-the-free-lem-update.1477655/) -- but that a bit of polish and some multiplayer love could reinvigorate the project and bring people (and sales) to a title that deserves both. 

We are not game designers and we are not here to impose our vision upon BATTLETECH. That's what mods are for, and we don't make mods. We support the people who do.

## Linux and MacOS

Linux (Proton) is supported via Proton. A native Linux release is in development and targeting our Unity 7 release.

The MacOS build supports ARM64/Apple Silicon. Rosetta is supported for now but will be retired in advance of our Unity 7 release.

### Mods on Apple silicon (arm64)

Mod support on the Apple silicon (arm64) version needs [ModTek](https://github.com/BattletechModders/ModTek) 4.5.2 or newer. 

## Headline Features and Bugfixes

- **Campaign/Career multiplayer.** Career and campaign mode support the host inviting up to three other players and assigning permissions for each guest (mech bay, store, hiring, barracks, etc). Everyone sees the Argo, and each player controls the 'Mechs assigned to them. On a mission with fewer 'Mechs than players, anyone not assigned to a 'mech is an observer. 
- **Faster loading and turn processing.** Saves load between 25 and 50 percent faster. AI thinking time is improved.
- **Mech Painter.** MW5-style individual mech painting right from your mech bay.
- **Retail bugs fixed.** Mechs spawning on non-routable tiles, loud Battlearmor sounds on modpacks, multiplayer deadlocks, mortar strikes that lost their targets or fired twice on other players' screens, and more.
- **Modpack Compatibility Adapters.** UCU supports ModTek and adapts existing mods to Unity 6 and co-op MP support on-the-fly, and in some instances, fixes longstanding issues like Battle armor sounds. ModTek and Harmony mods run as they are. BTA, BEX:T, Hyades Rim, and xAI are supported (RogueTech is incompatible)
- **Direct3D 12 with multicore rendering.** The launcher starts the game on Direct3D 12 with multi-core rendering by default, spreading the rendering work across several CPU cores.
- **Weighted hit numbers, your choice.** The retail game shifts the real to-hit chance away from 50% without changing the number you see. UCU's launcher turns that shift off by default; the *Use Weighted Hit Numbers* setting on its Settings tab brings retail's behavior back. Multiplayer and co-op always use retail's weighting.

See the [CHANGELOG](CHANGELOG.md) for the full list.

UCU is backward-compatible with retail saves (unless the save shim is enabled for modded games). 

## Installing and Running BattleTech: Unofficial Community Update

Releases are packaged into a launcher which has several layers of validation (so you must be online for the install):

- The installer validates that you own Battletech (retail) through either Steam or GOG and issues a BT-UCU key based on that validation. That is used to download and decrypt the update. This happens automatically when you run the launcher.
- Running the installed game validates that you own it on Steam (and multiplayer requires separate copies -- you can run the game from a shared family library, but only one player in any session can use that copy). The GOG version runs through GOG Galaxy.
- GOG installs support GOG Galaxy and GOG achievements. If you add DLC after installing, run the installer again.

The downside to all this validation is that you end up with larger install sizes, although not as large as it may seem: we use hard links to pull in the retail files that UCU needs whenever possible, but there is no way around some copy bloat unless Paradox wants to adopt us!

Updates to BT-UCU will update the installed folder in place. To uninstall, simply delete the folder. 

### Installing on a Mac

From 2.3.14-4B, the Mac download is an app; you don't need Terminal. You need macOS 14 or later, and BATTLETECH for macOS from Steam or GOG, installed and run at least once.

1. From the [release page](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases), download `ucu-setup-macos-arm64.zip` (Apple silicon) or `ucu-setup-macos-intel.zip` (Intel).
2. Open the zip, then double-click **BattleTech UCU Setup**. If macOS asks whether to open an app downloaded from the internet, choose **Open**.
3. On the **Install / Update** tab, check the BATTLETECH folder and the folder to install to, then press **Install**. If your game wasn't found, use **Browse**.
4. From then on, play and update with **BattleTech UCU Launcher** in the folder you installed to.

The command-line tool (`ucu-macos-arm64` or `ucu-macos-intel`) still works in Terminal.

## Mod packs on UCU

UCU supports ModTek. The big mod packs have their own installers, which often need retail BATTLETECH 1.9.1 and won't install onto UCU, so you install a pack on retail as usual and then link it across from UCU's launcher.

![Mod packs: BTAU, BEX:T, Hyades Rim and XAI are supported with a check mark; RogueTech is incompatible.](docs/mod-packs.svg)

UCU supports BattleTech Advanced (BTAU), BattleTech Extended: Tactics (BEX:T), Hyades Rim, and XAI. RogueTech is incompatible: it loads part of the way on UCU, but its own launcher is required to run it, and that launcher needs retail BATTLETECH (see the table). If you encounter an issue with any of the modpacks, report it here rather than to the modpack maintainers, unless you can reproduce the same issue without UCU.

Here is where each pack stands today (to the best of our knowledge -- please report an issue if you find otherwise!)

| Pack | Known compatibility level | What we have seen |
|---|---|---|
| [<img src="docs/mod-logos/bta.png" alt="BTA Universe" height="56">](https://www.bta3062.com/)<br>[BattleTech Advanced (BTA, also called BTAU)](https://www.bta3062.com/) 20.3 | **Good** | On Windows and Proton under Linux, it loads, and users have played a career through a contract, salvage and a save and reload.  |
| [<img src="docs/mod-logos/bext.jpg" alt="BattleTech: Extended Tactics" height="48">](https://battletech-extended-3025.fandom.com/wiki/Getting_Started)<br>[BattleTech: Extended Tactics (BEX:T)](https://battletech-extended-3025.fandom.com/wiki/Getting_Started) | **Good** | It loads and starts a battle, as of 2.2.0-3B.
| [Hyades Rim](https://www.nexusmods.com/battletech/mods/473) 9.8.4 | **Good** | It loads, starts a new career in the Hyades Rim with the pack's own backgrounds, and starts a battle. |
| [<img src="docs/mod-logos/xai.png" alt="XAI BattleTech 3025" height="32">](https://www.nexusmods.com/battletech/mods/391)<br>[XAI BattleTech 3025 (XAI)](https://www.nexusmods.com/battletech/mods/391) | **Good** | UCU supports it. Its Barracks skill upgrades work, as of 2.3.1-4B. |
| [<img src="docs/mod-logos/roguetech.jpg" alt="RogueTech" height="56">](https://roguetech.fandom.com/wiki/Roguetech_Wiki)<br>[RogueTech](https://roguetech.fandom.com/wiki/Roguetech_Wiki) | **Incompatible** | One of its mods, CustomUnitSpawn, failed to start and, as of 2.2.0-3B, now does. However, RogueTech's core then refuses to run, because RogueTech must be started through its own launcher, and that launcher needs the retail `BattleTech.exe`. |

Any ModTek pack should work the same way. If you try one, please tell us how it went through the Issues link, whether it worked or not.

### Linking a pack (the BTA steps; we expect other packs to be the same)

1. **Install BTA on your retail game** the way its authors describe, and start it once.
2. **Install UCU with mod support on.** The installer has a *Mod support* box under "Install to", ticked by default. It puts the mod loader beside `BattleTech.exe`; without a `Mods` folder, UCU starts exactly as it does unmodded. Start UCU once.
3. **Link the pack.** Open UCU's launcher (`BattleTech UCU Launcher.exe` in your UCU install) and use its *Mods* tab, or open the `ModSupport` folder inside your UCU install and double-click `Link mods.cmd`. It finds both installs in your Steam libraries and asks about any it can't find (or drag your BTA folder onto it). It links each of BTA's mod folders (plus `Mods_sfx` and `Music`) into UCU, which takes seconds and no disk space, and copies your BTA saves. Both installs must be on NTFS drives in this PC.
4. **Start UCU as usual.** The first start is slow while ModTek builds its cache.

Good to know:

- **Both games share the linked mods.** Mods write into their own folders while the game runs, so UCU writes mod logs and settings into your BTA install, and turning a mod off in one game turns it off in the other.
- **After a BTA update**, UCU picks it up by itself. If the pack added or removed a mod, run Link mods again. Add mods to BTA, not to UCU.
- **To keep the games apart**, double-click `Link mods (copy).cmd` instead. It copies the mods, so your BTA install is only read, but UCU's drive needs about 20 GB free, and you run it again after each BTA update.
- **Saves:** a BTA career carries over. On a re-run, a save you made in UCU is kept, not replaced by an older BTA one. To skip saves, run `Link mods.cmd -NoSaves`.
- **Leave a mod out:** `Link mods.cmd -Skip ModName`.
- **Back to unmodded UCU:** `Link mods.cmd -Unlink` removes the linked or copied mods. Your saves and your BTA install stay.
- **Mods didn't load?** Open `BattleTechPortBootstrap.log` beside `BattleTech.exe` and attach it to your bug report with `Player.log`. A good run ends with `done|retargeted=5`.
- Link mods won't run while UCU is open, if it finds a `Mods` folder it didn't make, if either install isn't on an NTFS drive in this PC (use the copy launcher then), or, when copying, if the drive is too full. It writes nothing until those checks pass.
- **On Linux or a Steam Deck**, open a terminal in the `ModSupport` folder and run `bash link-mods.sh` instead (add `--copy` to copy). Then add `WINEDLLOVERRIDES="winhttp=n,b" %command%` to UCU's Steam launch options, or Proton won't start the mod loader. BTA ships ModTek 4.4.x, whose MonoMod could break the game's code under Proton; UCU's mod loader now applies MonoMod's own fix. On our Linux test PC, BTA 20.3 on UCU loads and plays a skirmish under Proton. A BTA career and saves haven't been tested under Proton yet.

### BTAU on Apple silicon (experimental native ARM64 setup)

**Mods run natively on Apple silicon, and need ModTek 4.5.2 or newer.** With mod support on, the launcher's Play button and the bundled `BattleTech with mods.command` start the ARM64 game, not the Intel one under Rosetta. BTA 20.3 comes with an older ModTek (4.4.x): until you update it, as below, the modded game won't start and tells you why. The BTA setup is still experimental.

- [ ] **Back up saves, then install retail BATTLETECH for macOS** through Steam or GOG and launch it once. Use macOS 14 or later.
- [ ] **Install current UCU separately**, using `ucu-macos-arm64` from the [release page](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases). Enable mod support and confirm unmodded UCU reaches the menu.
- [ ] **Obtain the complete BTAU pack.** One option is to run BTA's installer on a Windows machine and copy its `Mods` folder, as described in the [BTA Mac guide](https://bta3062.com/index.php?title=Mac_Installation_Guide). The Windows linking instructions above do not apply to this copy-based setup.
- [ ] **Place `Mods` inside `BattleTech.app/Contents/Resources`.** Finder's *Show Package Contents* opens the app. The resulting tree must include `Mods/ModTek`, not `Mods/Mods/ModTek`.
- [ ] **Update the pack's ModTek** to [ModTek 4.5.2](https://github.com/BattletechModders/ModTek/releases/tag/v4.5.2) or newer: copy the files from the download's `Mods/ModTek` folder over the ones in yours. Keep BTA's additional injector DLLs and XML files; replacing the entire ModTek folder can lose them. You don't need ModTek's `run.sh`, `doorstop_config.ini` or `libdoorstop.dylib`: UCU brings its own loader.
- [ ] **Start with mods** by pressing Play in **BattleTech UCU Launcher**, or by double-clicking `BattleTech with mods.command` beside `BattleTech.app`. Double-clicking `BattleTech.app` starts without mods. If you made your own native launcher for an earlier release, you no longer need it. If the game doesn't start, ask through [Support and Contact](#support-and-contact).
- [ ] **If loading stalls at IRBTModUtils**, try setting `Settings.AsyncLogging` to `false` in `Mods/IRBTModUtils/mod.json`. This resolved a startup hang in local testing; it is not a general fix for every loading stall.
- [ ] **Launch, allow first-run prewarming to finish, and check the process.** Activity Monitor should show *Apple*, not *Intel*. Confirm ModTek loads, then test a career and mission. If you started it with `BattleTech with mods.command`, keep its Terminal window open.

This setup has reached BTA gameplay, but audio underruns and combat mouse-input problems have been observed. Report UCU-specific problems here with `Player.log`, `Contents/Resources/BattleTechPortBootstrap.log`, and the logs under `Contents/Resources/Mods/.modtek/`. Do not assume a completed prewarm or working main menu establishes full compatibility.

## For mod authors

UCU runs stock ModTek mods, and a few of them need help from UCU's mod loader. [What UCU changes for each mod](docs/mods/README.md) is the place to start. It lists every such change, mod by mod, in a short note for each mod (ModTek, CustomUnits, CustomAmmoCategories, MissionControl, IRTweaks, MechEngineer and others): what broke, what UCU does about it, and what the mod could change so it needs no help. It also covers:

- **The adapters themselves.** They are UCU's own Harmony patches, applied in memory only when their mod loads, with the source in [`tools/mod-bootstrap/`](tools/mod-bootstrap/). Nothing on disk, in your mods or in the game, is changed.
- **Fixes in UCU's game code that help mods.** For example, the multiplayer content check now lets two players with the same mod pack join each other, and a retail bug that could leave a modded combat load running forever is fixed. These are described in words, because that code isn't published.
- **Co-op with mods**, for the mods that need help staying in step between players.
- **Combat saves.** Several adapters exist for the experimental in-mission saves option (launcher → *Mods*, off by default). A separate guide, [Combat saves: notes for mod authors](docs/mod-authors-combat-saves.md), explains why mod saves fail and what a mod can do so it saves and loads correctly without any help.
- **Mech Painter paint jobs.** [Mech Painter: creating paint jobs](docs/mod-authors-mech-painter.md) covers creating standalone `UcuMechPaintScheme` mods and importing or transferring schemes with `MechPainterPrep`.
- **Keeping your mod's data in the career save (Unity 7 build).** UCU's Unity 7 build gives each mod its own store in the career save, carried to co-op guests and kept in combat saves. [Mod save data: notes for mod authors](docs/mod-authors-save-data.md) covers the API, co-op and the fallback for older builds.

## Who I am, and why this project

I'm InternetDadCo, the founder and principal architect at a software company that does not, on a typical day, involve giant robots. In the Spring of 2026, we were in the midst of the transformation of the software sector from 'sometimes AI assisted' to 'AI-driven, human supervised' -- but we're all aware that this transition is not without its obstacles, and I wanted to experiment on my own time with different models and harnesses to learn their strengths, weaknesses, and limitations. We were on the professional version of a journey many of us are making or have made with AI, and we wanted to spend our time producing things of value and quality. 

At the same time, my son was getting into the 2018 Battletech game, and he wanted to know why we couldn't play the campaign together, since multiplayer was only supported in skirmish mode.  I spent a few months producing nothing of value and had started to determine that this was not a worthwhile endeavor before reaching the critical mass of development environment, harness bootstrapping, and model usage that made UCU possible.

Today, the UCU development team consists of four technology industry veterans (who all happen to be dads, but that's not a requirement!). They are listed in [The BTUCU Team](#the-btucu-team) section below.

## AI Policy and Disclosures

See our [BTUCU AI Disclosures and Official Policies](NOTE-ON-AI.md).

## Roadmap

Our priorities:

- **Your feedback.** This has been our pet project for the last seven months; now it's up to you to put the 'UC' in this update.
- **Career and campaign co-op.** Since this is the flagship feature, we'd like to reduce any further barriers to people playing Battletech together!
- **Scriptable Render Pipeline.** Now that we have D3D12 and multi-core rendering, the next step is replacing the rendering pipeline with the newer Scriptable Rendering Pipeline. This is underway as we bring the project into Unity 7.
- **CoreCLR** Replacing the Mono runtime with CoreCLR in Unity 7 is already underway: developer preview builds (the latest is [3.0.0-14A](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases/tag/v3.0.0-14A)) are available to UCU developers, with a public release once the Unity 7 beta is stable enough to support it.

## Rights and Licensing

The source code for the installer and unlock server is licensed under the MIT License; see [installer/LICENSE](installer/LICENSE). This license does not cover BATTLETECH artwork, trademarks, game content, or the UCU game update.

BATTLETECH and its associated content belong to their respective rights holders. UCU is a non-commercial community project operated under Paradox Interactive’s User Generated Content policy and requires a retail copy of BATTLETECH. See Paradox’s [User Agreement](https://legal.paradoxplaza.com/eula?locale=en) for applicable terms.

## Supporting the Project

BattleTech: Unofficial Community Update is and will always remain completely free. If you enjoy UCU and want to help cover hosting, build, and maintenance costs, voluntary donations are appreciated. Supporters do not receive goods or services; there are no perks, gated features, or early access attached. You are really just helping us make BTUCU better, faster. 

Some of the expenses your donations will help offset:

- **Compute** BTUCU requires a significant amount of computing resources, both for infrastructure (database, build-capable machines) and AI inference.
- **Security Validation** We would like to be able to sign all of our application builds so that we are not occasionally flagged by Antivirus programs. This is about $120/yr for Windows and $100/yr for Apple.
- **Assets and Tooling** We do not currently require any paid licenses or subscriptions for our workflow, but the Unity ecosystem offers a number of options that we'd like to explore down the road.

<a href="https://buymeacoffee.com/btucu"><img src="https://cdn.buymeacoffee.com/buttons/v2/default-yellow.png" alt="Buy Me A Coffee" height="45"></a>

## The BTUCU Team

BTUCU is entirely volunteer-driven.

* [InternetDadCo](https://github.com/InternetDadCo), project lead and founder
* [Wyaeld](https://github.com/wyaeld), project developer
* [gkirkpatrick](https://github.com/gkirkpatrick), project developer
* [drewpi](https://github.com/drewpi), project advisor, content creator

## Credits

All of the original assets upon which this project is based come from, and belong to Harebrained Schemes and Paradox Interactive.

Battletech is a registered trademark of Microsoft Gaming and the Topps Company (licensed to Catalyst Game Labs). 

[CptMoore](https://github.com/CptMoore), for C# expertise, his work on ModTek over many years, and keeping the robots in line.

LiAlH4, for gifting a GOG key to the project so we could add GOG support.

[Jaroslav Stehlik](https://github.com/jaroslavstehlik) and other contributors to that project for the SVG Importer.

[NotNull92](https://github.com/NotNull92) for the Hera Unity Agent.

UCU was founded and is presently directed by InternetDadCo.

Finally, to Jack, for the idea and a reason to go to the trouble.