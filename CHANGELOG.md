# Changelog

The most recent public release is [2.4.8-5B](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases/tag/v2.4.8-5B).

## (Unreleased) 3.0.0 (BT-UCU Beta 6 / Unity 7)

Work in progress on the Unity 7 build of BT-UCU. Unity 7 builds are not yet released to players. A developer preview, [3.0.0-16A](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases/tag/v3.0.0-16A) (built on Unity `7000.0.0a23`), is available to UCU developers only; it installs beside UCU 2.x with its own folder and settings.

The move to Unity 7 has two main pieces:

- Replacing the Mono runtime with CoreCLR -- the single lever with the largest anticipated performance increase of any change we could make
- Replacing Unity's deprecated Built-in Rendering Pipeline (BiRP) with the Scriptable Render Pipeline, which leverages a greater selection of graphics settings and may improve the quality and performance of the game's visuals (but is a required step regardless)

Every 3.x build includes all fixes from UCU 2.x, so they are not repeated here.

New in 3.0.0-16A (since 3.0.0-15A):

- **Steam overlay (Windows).** Shift+Tab now opens the Steam overlay in the game, as in 2.4.8-5B.
- **Brought up to date with UCU 2.4.x:** employer reputation scales contract pay and the Store checks the price it charges, the launcher's weighted hit numbers setting, Blocked Players on the multiplayer screens, and the 2.x mod fixes for BTA co-op.

New in 3.0.0-15A:

- **Performance improvements** Faster combat encounter-object lookups, `DataLoader.GetEntry` dictionary indexing, single-batch `AddRange` store population, capped salvage priority sorting, automatic save repair for contracts/flashpoints whose mod defs were removed, and removal of external IP lookups (each individually toggleable via `-ucu-perf-<name>=off` or `Mods/.port/ucu-perf-<name>.off`). Automatically disabled if another mod patches the target method (e.g. BattletechPerfFixes) so as not to compete with modpacks.
- **Mech Painter:** fixed an off-by-one bounds check and pattern index clamping in `MechPaintPatternSelectorWidget` so missing or custom pattern indices no longer throw an `IndexOutOfRangeException` and overlap Mech Bay and MechLab ([issue #79](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/79)).
- **ModTek `v5.0.5-UCU` and `link-mods` fixes.** Bundled ModTek `5.0.5-UCU`; `link-mods` and the launcher check now preserve UCU's universal ModTek across link/unlink on Unity 7 while excluding only the root `ModTek` path during copy mirrors.
- **Installer `1.0.22.0` (`BattleTechUCUSetup-u7.exe`).** Prompts per conflict when modified whole retail files are present.
- **Co-op alternate dropship validation.** Added host/guest validation for custom dropship definitions in co-op, for mods that supply custom dropships.
- **(Mod Support) Hooks for Mech Bay Expansion** Expanded Mech Bay capacity, scrolling, bay-type tabs, battle armor slots, and company vehicles** Added `UcuMechBay` bay capacity/slot APIs (`GetBayCapacity`, `GetBaySlots`, hull-swap stat resets), scrollable Mech Bay rows past 3 bays, bay-type tabs (Mechs, Vehicles, Battle Armor, Infantry — hidden unless non-'Mech bays or infantry exist), battle armor slots starting at slot `1000`, company vehicle roster/storage/repair/readying orders (`WorkOrderType` `106`/`107`) with `VehicleCostPerQuarter` and `BattleArmorCostPerQuarter` upkeep, vehicle silhouettes/info panels, and co-op vehicle order sync. UCU does not enable or ship expanded mech bays on its own; this code is inactive unless used by mods.
- **(Mod Support) Stat registry** Added `StatDeclarationDef` and `QuirkDef` resource types, default stat application on spawn and `Hydrate`, load-time `QuirkDef` validation against declared stats, fresh-spawn-only quirk passive effects, `Quirks[]` on chassis/unit defs, and co-op stat-registry compatibility hashing. UCU does not ship mech quirks or expanded mech definitions; this code is inactive unless used by mods.

New in 3.0.0-14A (since 3.0.0-13A):

- **New installer and launcher.** A simplified step-by-step installer and launcher, with Mod Options defaults and reset and the Official mods chooser on the Mods tab.
- **BTA: burning forests no longer draw magenta.** Mod effects that bring their own copies of Unity's old built-in shaders (such as CustomAmmoCategories' forest fires) now draw with UCU's replacement shaders.
- **BTA: CustomAmmoCategories, CustomActivatableEquipment and AIM show their text** instead of raw `__/CAC...__` and `__/AIM...__` keys.
- **NVIDIA DLAA in the game's Video settings.** DLAA is now a choice under Upscaling (NVIDIA RTX graphics cards; off by default), using Unity 7's own NVIDIA DLSS support. It replaces the launcher's DLSS setting, which did nothing on Unity 7.

New in 3.0.0-13A (since 3.0.0-12A):

- **Mods on the first launch after an install or update:** mods no longer fail that one session with input errors, missing textures and missing portraits.
- **BEX:T:** its ship-change events now work with UCU's alternate base ship support.
- **ModTek:** UCU now ships ModTek-BTUCU 5.0.4, which fixes a rare hang at startup with mods.

New in 3.0.0-12A (since 3.0.0-11A):

- **For mod authors:** mods can keep their own data in the career save.
- **Combat Speed setting.** Gameplay settings now offer 1×, 2×, 3× or 5× combat speed. Co-op games use the host's setting.
- **No more yellow flash at the start of a mission.**
- **Mech Painter:** the crest picker no longer draws over the decal preview. ([issue #77](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/77))
- **Mech Bay:** fixed the alignment of the Refit and Repair panel.
- **Fixed a heraldry error** when first loading a save with a contract from the Magistracy of Canopus.
- **BTA sounds:** weapon, engine and jump jet sound banks that failed to load now load.
- **BTA Light:** fixed a crash when a reward popup showed a 'Mech, and error spam from missile fire.
- **MissionControl:** fixed skirmishes that could hang on the loading screen.
- **ModTek:** UCU now ships the newest release of its ModTek fork and prefers it to a modpack's version (required for CoreCLR)
- **Support for alternate base ships.** UCU now has hooks to support ships besides the Argo and the Leopard (but it does not supply them).

New in 3.0.0-11A (since 3.0.0-10A):

- **Mech Painter UI upgrades (`HBS_Dropdown` previews, upward crest flyout, first-frame alignment, and `SaveAll` livery matching).** Replaced the horizontal paint-job selector with a scrollable dropdown showing inline colour/pattern preview icons (`4/frame` async loading), wider job labels, and boosted mouse-wheel scrolling; moved the crest caret and decal picker into an upward flyout above the emblem frame; fixed first-frame Paint button alignment when entering Mech Bay; and updated **Save and Apply to All Mechs** to resolve per-chassis paint schemes by livery name across different 'Mechs.
- **ModTek `v5.0.0-UCU`.** Bundled the tagged `v5.0.0-UCU` universal ModTek build (`AssemblyVersion 5.0.0.0`, including `Newtonsoft.Json` 13.0.2 / `AdvJsonMerge` support).
- **Code quality and housekeeping review inspired by @CptMoore.** Branch-wide code quality, simplification, and housekeeping pass across rendering, mod support, build tooling, and Mech Painter — fixing URP render-pass edge cases and texture/memory leaks, hardening the CoreCLR mod loader, and fixing Mech Painter weapon-housing persistence and Save and Apply to All Mechs slot handling.

New in 3.0.0-10A (since 3.0.0-9A):

- **Mech Painter bundled pattern pack, `(colors only)` labels, and Save and Apply to All Mechs.** Ships the `MechPaint-ucu-patterns` transfer pack with per-skin job mappings (fixing jobs falling back to stock textures), restricts bare-metal toggling to mapped patterns, clearly labels unmapped entries `(colors only)`, and adds a **Save and Apply to All Mechs** button for compatible active/readying 'Mechs.
- **CoreCLR ModTek targeted-noinline fix for skipped Harmony callee patches.** Updated bundled CoreCLR ModTek so patched callees (such as `IRTweaks` StreamlinedMainMenu's `SGNavigationWidgetLeft.Init` when `CustomUnits` patches `SGLeftNavDrawer.Init` first) are no longer inlined away before their Harmony patches run, fixing the Argo left navigation menu overflowing off-screen in BTA Light.

New in 3.0.0-9A (since 3.0.0-8A):

- **Mech Painter.** Paint individual 'Mechs directly from Mech Bay with MW5-style paint jobs, custom `#RRGGBB` hex color input alongside metallic swatches, a per-'Mech option to leave bare metal surfaces unpainted, per-'Mech decals, and runtime MW5 pattern transfer maps (supporting up to four paint slots).
- **Mech Bay UI layout & BTA compatibility.** Adjusted Mech Bay unit info and hardpoint widget layout to clear the hardpoint panel cleanly, and added `CustomUnits` support in Mech Painter so custom 'Mechs paint reliably in BTA.
- **Heraldry colour tiles render properly on Unity 7.** Fixed `UI/BT-ColorSwatch` so colour picker swatches no longer draw empty or black under URP.

New in 3.0.0-8A (since 3.0.0-7A):

- **Quitting the game with mods no longer triggers the crash handler.** Ships the missing `.NET 10` forwarding assemblies so Mono-era mod libraries no longer load stale system assemblies from mod folders and crash on exit.
- **Damage reduction combat floaties format cleanly as in retail.** Fixed floating-point formatting noise in damage-reduction popups during combat.

New in 3.0.0-7A (since 3.0.0-6A):

- **Fixed mod UI crashes on Unity 7.** Several mods compiled for Unity 6 failed to load or broke the Star Map screen because a deprecated text-wrapping setting was removed in Unity 7; it has been restored for compatibility.
- **Reduced rendering overhead and post-mission memory use.** Stopped unnecessary per-frame rendering setup and fixed a fog cache that kept finished battles in memory after returning to the Argo.

New in 3.0.0-6A (since 3.0.0-5A):

- **Sharp UI text under STP upscaling.** UI, portrait, and loading cameras now render at native 1:1 resolution with upscaling disabled so the HUD and modal popups such as Save & Quit stay crisp when STP upscaling is active.
- **Removed HDR Output options.** Removed the experimental **HDR Output** and **HDR Paper White** video settings and HDR composite output path, which shifted the frame deep red while providing no visual benefit; existing saved settings files remain compatible.

New in 3.0.0-5A (since 3.0.0-4A):

- **CoreCLR mod compatibility in universal ModTek.** Updated bundled ModTek (`feat/universal-net10-coreclr`) with PR #2 (built against Newtonsoft.Json 13 so advanced JSON merges succeed), CoreCLR shim rewrites (`CoreClrCompatRewriter`: clears `32BITREQUIRED` on pure-IL mod DLLs such as `PilotHealthPopup` and promotes `<Module>`-nested obfuscator helper types to top-level types so ConfuserEx assemblies like `BTSCore.dll` load), and PR #3 (`ModTekSimpleInjector` resolves facade-forwarded core types such as `System.Object` on `.NET 10`).
- **Unity 7 CoreCLR bootstrap adapters (`UcuCoreClrBootstrap`).** Ported `CoreModuleCompat` (`UnityEngine.Input` type forwarder and non-multiple-of-4 `Texture2D` block-format fallback for `IRBTModUtils` portrait loading), `UnityInOverloadLookupCompat` (disambiguating Unity `in` overloads plus `.NET 10` `SafeFileHandle` and `Span`/`ReadOnlySpan` BCL twins), `CustomPrewarmCompat` (with a null-safe `LoadingCurtain.activeInstance` guard for `PrewarmEndMessager.Update`), and an empty-by-default configurable mod policy (`Mods\ModTek\ucu-mod-policy.json`).
- **`Link BTA` and installer Unity 7 pack support.** Updated `Link-BTA.ps1` and the installer to preserve UCU's CoreCLR loader and universal ModTek on Unity 7 while carrying the linked mod pack's `ModTek\Injectors` across.
- **Deferred footstep decal pass (`BTDecalFeature`).** Waits for an existing `FootstepManager._instance` and active terrain before calling `ProcessFootsteps`, avoiding early `_BT_FootstepAlpha` global shader array size locking at 125 when mods such as CustomAmmoCategories raise `maxDecals` to 1023.

New in 3.0.0-4A (since 3.0.0-3A):

- **HDR Output (opt-in, Advanced Video settings).** Added **HDR Output** (`OFF / ON`, off by default) and **HDR Paper White** (`AUTO OS / 150–400 NITS`) with tooltips explaining what each setting does and who benefits, hardware-gated to systems with an active HDR display.
- **DirectX Raytracing options (opt-in, Advanced Video settings).** Added optional DirectX 12 DXR settings with tooltips (hardware-gated to DXR-capable GPUs, off by default): **RT Sun Shadows** (crisp ray-traced sun shadows), **RT Reflections** (ray-traced water and metallic reflections), and **Combat RT Global Illumination** (terrain surface-cache indirect lighting).
- **Retail combat light-probe lighting.** Carried over retail's live irradiance probe sets across 568 map and mood combinations so combat walls, building undersides, and `'Mech` paint brightness match retail.
- **Argo orbit sun flare and planet occlusion.** The Argo exterior sun flare now draws cleanly around and behind planets with planet-disc depth occlusion.
- **Combat, briefing, and Arctic parity fixes.** Restored lens/engine flares, retail terrain-detail rock shading, Arctic snow/rain environment overlays, ambient-only SSAO pass ordering, `'Mech` decal-bake normals and paint variants, and retail gamma-linear lighting for pre-mission Leopard briefing and SimGame authored lights.
- **Faster loading and a 45% smaller shader bundle.** Removed the 1.5 s Surface Cache GI scene-load sweep hitch and empty-scene warnings, trimmed `Urban Cloth` shader variants (shrinking the Unity 7 shader bundle from 36.16 MB to 18.95 MB), and cached camera sky lookups.
- **Updated universal ModTek (`coreclr10`).** Bundled universal ModTek PR #1 (`IgnoresAccessChecksTo` and read-only field compatibility fixes on CoreCLR / `.NET 10`) alongside updated CoreCLR loader and bootstrap resolution (`lib\coreclr10`).

New in 3.0.0-3A (since 3.0.0-2A):

- **Correct Unity 7 Shader Bundle.** 3A now has the complete Unity 7 shader bundle, correcting numerous visual issues.
- **Lasers draw.** Laser beams render again under URP.
- **Less main-thread work in combat.** Per-camera scene searches are gone, and light ranking and static decal data are reused each frame.
- **The Argo looks like retail.** SimGame cameras take retail's sun, and retail's deferred reflections and ambient occlusion run on the SimGame and space cameras. Authored spot lights use retail's spot falloff and albedo; the retail SimGame, space and soft-particle keywords are set per camera, so the Engineering engine plume draws. The SHIP view keeps retail's vignette.
- **Character creation portraits.** Portrait lights use retail's SimGame portrait light model, with retail's per-light shadow maps: alpha-cut hair now casts properly, with no dark band. The portrait rig's reflection now draws from the first frame, so faces are as bright as in Unity 6. Hair keeps retail's hair, portrait and skin variants. Face tattoos and scars draw again (for example presets 317, 235 and 279).
- **'Mechs wear their paint.** Lance paint schemes and emblems draw again, with retail's paint formula (see the known issue on combat lighting).
- **City traffic is coloured again.** Cars, buses and container stacks take their colour tints, as in Unity 6.
- **Ice9 and ice.** The Ice9 fog-of-war grid takes retail's exposure, and ice planes draw again.
- **URP post-processing is on.** Motion blur draws for the first time under URP, with retail's per-camera settings: light in combat, strong in the space view, off in the Argo rooms and portraits. The Antialiasing setting now takes effect: FXAA and TAA smooth edges. New installs start with TAA; players upgrading from UCU 2.x keep their previous choice (off unless it was enabled).
- **Fog of war dims unexplored ground as in UCU 2.x, in the right place.** Distant unrevealed areas used to show almost no fog, and the fog was placed mirrored on screen.
- **Retail reflections in combat.** Retail's deferred reflections now run on the combat camera, so metal and wet surfaces reflect their surroundings as in retail, and the 'Mech heat glow takes retail's heat mask.
- **The Reflections option works in combat.** It now drives retail's screen-space reflections, so water reflects trees and banks. As in retail, they run in combat only, and they're off by default.
- **Sensor blips and the firing arc respect 'Mechs.** Blip lines and rings no longer draw through a 'Mech standing in front of them, and the firing arc fades up a 'Mech's body as in retail. Damaged and destroyed 'Mechs take retail's damage look.
- **Video settings apply from the first frame.** Your Advanced Video settings now take effect as each scene starts, not only after you open Options and apply: Reflections stays off when it's off, and terrain, mesh, effects and vsync settings apply at once. The main menu applies its own settings too.
- **City buildings and props use retail's metalness**, so their surfaces reflect as in retail.
- **Surface Cache GI stays on after a terrain combat.** Its change tracking is rebuilt after every scene load, and decals stay out of it, so returning to the Argo or a skirmish no longer floods the log with errors.
- **Mods load the Unity 7 shaders.** The CoreCLR bootstrap redirects mods to the Unity 7 shader bundle before ModTek starts.
- **Faster boot.** The JIT warm-up is removed: it reduced compile counts but not hitches.

Earlier changes in the Unity 7 build:

- **Unity URP Deferred+ / Render Graph migration.** Upgraded to Unity `7000.0.0a23`, replaced the retired Built-in Render Pipeline with URP Deferred+ and Render Graph, converted Tier 0-2 HBS shaders, added Render Graph features for deferred lights, 3D volumetric fog, decals, bloom, vignette, and final UI compositing, and enabled Surface Cache GI on indoor scenes.
- **Unity 7 shader bundle & full transparents parity.** Ships the Unity 7 shader bundle so 'Mechs, decals, and movement/sprint markers draw properly. Ported retail's forward transparents (Standard & Character Standard), retail water with same-frame pre-water blur, screen blur and clustered lights, starmap atmosphere/planet clouds/SimLogo, planet ground/rings/space backdrop, and retail G-buffer views for Blip, Ice9, decals, footsteps, and firing arcs.
- **Retail volumetric fog, transparent fogging, and sun shadows on VFX and fog.** Volumetric fog runs the original game's recovered shaders driven by each mood's settings, fogs transparent VFX through the `_BT_FORWARD_FOG` window, and reads live sun shadows. Lit VFX receive retail ESM sun shadows with URP cascade spheres matched to Unity 2018 BiRP (`conservativeEnclosingSphere = false`).
- **Chargen portraits on Unity 7.** Character creation portraits run on Deferred+ with retail `BTLight` culling-mask filtering, depth-reconstructed cutout alpha, `bt-portrait` G-buffer support, and retail hair-dye blending, fixing dark/white-eye portraits on a23.
- **In-game Advanced Video settings updated for URP.** Rewired existing video controls to URP, expanded Antialiasing (`OFF / FXAA / SMAA / TAA`) and Ambient Occlusion (`OFF / LOW / HIGH`), and added Global Illumination (`OFF / LOW / HIGH`) and STP Upscaling (`OFF / STP QUALITY / STP BALANCED / STP PERFORMANCE`) while keeping backwards-compatible defaults for existing settings files.
- **CoreCLR / .NET 10 runtime preparation.** Retired `BinaryFormatter` and `Ionic.Zip` in shared game code and verified `MetadataDatabase.db` compatibility on .NET 10.
- **Combat screens draw correctly under URP.** The in-world combat layer (health bars, movement markers, walk/sprint circles, movement dots, sprint path lines, 'Mech selection outlines, Fog of War, and targeting) and the HUD now render into the final image, with no leftover ghost copies of the YOUR TURN banner, shield or unit plates. The pre-mission Briefing / combat loading screen stays steadily lit across map load with no bright-white flash, and the Argo exterior hull and Leopard dropship render with full PBR shaders instead of the magenta error shader.
- **Terrain lighting uses retail's own baked ambient light.** The original game's baked terrain radiance is carried over for 533 maps, so ambient light on the ground follows retail instead of being estimated. The 7 urban high-tech maps have no baked terrain and are unchanged.
- **Unity 7 developer preview installer.** `BattleTechUCUSetup-u7.exe` keeps Unity 7 builds apart from UCU 2.x, always starts the game on DirectX 12, and hides the Graphics API and NVIDIA DLSS options, which do not apply as Unity 7 handles upscaling natively and this functionality is now in the in-game graphics settings.
- **ModTek runs on CoreCLR.** A UCU-written loader starts ModTek inside the Unity 7 CoreCLR player, using a universal ModTek build. A fresh install and a warm start both reach the main menu with two Harmony 1.2 mods loaded, and turning mods off starts normally.
- **macOS: Apple Silicon only.** Unity 7 builds target Apple Silicon (`arm64`) only; Unity 6 keeps Universal 2 (`x86_64` + `arm64`) and is retired for 3.0.

Known issues in the Unity 7 preview:

- The Argo rooms have no depth of field yet (retail blurs the background in close-ups).
- Mods: universal ModTek (CoreCLR) and compatibility adapters for Mono-era mod packs (including BTA Light injectors and shims) are bundled; full modpack gameplay verification on Unity 7 is in progress.
- Faint short white dashes can appear inside the combat map border.
- Minor lighting and rendering parity polish is still in progress.

## 2.4.9-5B (BT-UCU Beta 5.0.9)

2.4.9-5B incorporates a community contribution from [mindattic](https://github.com/mindattic/Mods.BattletechUCU.SeamlessCoop) to improve the co-op user experience by making host/client joins seamless and not tied to a save, so 'the party' can form at the boot menu and follow the host through whatever they load. A melee soft-lock fix thanks to a report from @Wizard37 and rendering issues with portraits and the holotable thanks to reports from @CatoHeresy. Added camera views to the mech painter and addressed an issue in which company logos would not appear on certain Community Asset Bundle mechs. 

- **Melee soft lock.** A melee order with no hex to attack from no longer locks up combat. Engage now ignores the press in that case, and if such an order still starts, that unit's activation ends without an attack. The original game has the same bug. ([issue #83](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/83))
- **Small portraits.** PNG and JPG portraits, such as modded crew portraits, no longer break up into bright jagged pixels when drawn small, as on the mission loading screen and in mission chatter. ([issue #80](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/80))
- **Ship map highlights.** The room highlights on the Argo's and Leopard's ship map now draw over the right rooms instead of being stretched across the whole map. ([issue #82](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/82))
- **XO room holotable with Direct3D 12.** The holotable map and Leopard in the XO's room now draw when the game runs on Direct3D 12. ([issue #68](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/68))
- **Mech Painter: company logo and camera views.** A "Show company logo" checkbox turns a 'Mech's company emblem on or off, and the painter has the Mech Lab's four camera buttons for viewing the 'Mech from each side.
- **Mech Painter: emblems on modded 'Mechs.** Emblems now land in the right place on 'Mechs from Community Asset Bundle mods.
- **Co-op: the host loading a save keeps the party.** Loading a save from the host's options menu no longer asks to end the session and drops every guest; only Quit and Main Menu end a session.
- **Co-op: guests come back to the ship.** When the host loads a ship save during a battle, guests return to the ship with the host instead of being dropped to the main menu.
- **Co-op: guests follow the host into another campaign.** When the host loads a different campaign, guests load that campaign fresh instead of getting nothing or mixing it with their own.
- **Co-op: loading a co-op battle save no longer hangs.** Loading the host's own co-op battle save now resumes the battle instead of stopping on the load.

## 2.4.8-5B (BT-UCU Beta 5.0.8)

Beta 5.0.8 makes the Steam overlay work in UCU on Windows.

- **Steam overlay (Windows).** Shift+Tab now opens the Steam overlay in the game, with Steam's chat, notifications, web browser and screenshots. UCU is started by its launcher rather than by Steam, so the overlay used to load after the game had set up its graphics and never appeared; the game now connects to Steam first. GOG installs are unchanged. The macOS build isn't affected and stays on 2.4.7-5B.

## 2.4.7-5B (BT-UCU Beta 5.0.7)

Beta 5.0.7 fixes the Mech Bay and Mech Lab overlapping when refitting a 'Mech with a custom paint pattern.

- **Mech Bay / Mech Lab overlap with Mech Painter.** Fixed an out-of-bounds paint-pattern lookup that could abort opening the Mech Lab on a 'Mech wearing a custom paint pattern (such as after viewing a single-pattern 'Mech), leaving the Mech Bay, left navigation, and an empty Mech Lab drawn on top of each other. ([issue #79](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/79))

## 2.4.6-5B (BT-UCU Beta 5.0.6)

Beta 5.0.6 brings the step-by-step launcher to macOS and makes a second fix for DLAA on DirectX 12.

- **Mac launcher in steps (macOS).** The Mac launcher now installs one step at a time, like the Windows one: validate your BATTLETECH copy, choose the folder and options, then install. Once UCU is installed, it opens on Home, with Mods, Mod Options, Settings and Tools tabs; Update, Repair and Verify files return to Home, and Install again is on Tools.
- **Official mods from the Mods tab.** On Windows and macOS, choose which official mods to use after UCU is installed, from the Mods tab.
- **Updating a damaged install.** The installer no longer stops with an error when its record of your install is damaged; it checks the files and updates as usual.
- **DLAA on DirectX 12.** Additional support for some hardware configurations with Unity 6 and DLAA on DirectX 12. ([issue #67](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/67))

## 2.4.5-5B (BT-UCU Beta 5.0.5)

Beta 5.0.5 brings a new step-by-step installer and launcher, and hardens DLAA (NVIDIA DLSS anti-aliasing) on DirectX 12.

- **New installer and launcher layout (Windows).** Installing now goes one step at a time: check your BATTLETECH copy, choose the folder and options, install, then pick a mod pack. Once UCU is installed, the launcher opens on Home, with Mods, Mod Options, Settings and Tools tabs; Update now works in place from Home, and Verify files, Repair and Install again are on Tools. The buttons stay inside the window on small and high-DPI screens, and the file check shows its progress.
- **Mod Options: defaults and reset.** On Windows and macOS, set a mod back to its defaults, or reset every mod at once.
- **DLAA on DirectX 12.** Hardened DLAA against screen flashing on DirectX 12. ([issue #67](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/67))

## 2.4.4-5B (BT-UCU Beta 5.0.4)

Beta 5.0.4 adds a Mod Options tab to the launcher, lets co-op players move together before contact, and fixes mod pack linking.

- **Mod Options tab.** Change your mods' settings from the launcher, outside the game, on Windows, macOS and Linux. (UCU version of the publicly available mod options mod at modoptions.btucu.org)
- **Co-op: move several 'Mechs at once before contact.** Players no longer wait for each other's moves until combat begins -- movement is only locked once engaged.
- **Blocked Players has its own window.** The Multiplayer settings tab was removed for spacing; open **Blocked Players** from the game browser or the campaign multiplayer panel.
- **Mod linking works on a fresh install.** Linking a mod pack no longer refuses because of the Mods folders UCU's own installer created. Link BTA is now **Link mods**, and names the pack you're linking. ([issue #76](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/76))
- **No more error spam from PPC fire with CustomAmmoCategories.** ([issue #69](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/69))

## 2.4.3-5B (BT-UCU Beta 5.0.3)

Beta 5.0.3 improves the Mech Painter UI in Mech Bay, fixes the macOS launcher's "Check for updates" and self-update restart flow, and fixes a macOS ARM64 native Wwise audio bank release bug.

- **Mech Painter UI upgrades.** Replaced the horizontal paint-job scroll selector with a scrollable dropdown showing inline colour/pattern preview icons, wider job labels, and boosted mouse-wheel scrolling; moved the crest caret and decal picker into an upward flyout above the emblem frame; fixed first-frame Paint button alignment when entering Mech Bay; and updated **Save and Apply to All Mechs** to resolve per-chassis paint schemes by livery name across different 'Mechs.
- **macOS launcher update fidelity.** Fixed the Home screen's "Check for updates" button re-checking GitHub instead of re-running an update against stale release metadata, logged launcher self-update check errors, and targeted the replaced `.app` executable path on launcher restart.
- **macOS ARM64 native audio fix (issue #75).** Stopped unloading a native Wwise bank that a retired audio snapshot still holds, preventing macOS audio from dropping out across bank transitions.

## 2.4.2-5B (BT-UCU Beta 5.0.2)

Beta 5.0.2 bundles the `MechPaint-ucu-patterns` transfer pack so MW5 patterns apply distinctly instead of falling back to stock textures, adds **Save and Apply to All Mechs**, and ships macOS Mech Painter staging and transfer support.

- **Bundled Mech Painter pattern pack and clear job labels.** Includes `MechPaint-ucu-patterns` with per-skin job mappings, marks unmapped entries `(colors only)`, and limits the bare-metal option to jobs with mapped bare coverage.
- **Save and Apply to All Mechs.** Bulk-applies the selected paint job and colors to compatible active/readying 'Mechs (preserving each recipient's decal) and reports any unsupported slots.
- **macOS Mech Painter support.** Stages `MechPaintProof`, bundled paint packs, and the `mech-painter-prep.sh` transfer wrapper on macOS installs, plus a mod-author guide in `docs/mod-authors-mech-painter.md`.

## 2.4.1-5B (BT-UCU Beta 5.0.1)

Beta 5.0.1 fixes Mech Bay UI layout overlapping the hardpoint summary and adds CustomUnits compatibility for BTA in Mech Painter.

- **Mech Bay hardpoint layout clearance.** Adjusted the Mech Bay nav and unit-info widgets so the info panel and hardpoints no longer crowd or overlap.
- **BTA / CustomUnits Mech Painter compatibility.** Updated `MechPaintProof` (`PaintCustomization`, `CustomUnits.CustomMechRepresentationSimGame`, and `CustomPropertyBlockManager` hooks) so Mech Painter works cleanly on CustomUnits 'Mechs in BTA.

## 2.4.0-5B (BT-UCU Beta 5.0)

Beta 5.0 adds an in-game Mech Painter for per-'Mech custom paint jobs in Mech Bay, eliminates CustomAmmoCategories `_ColorBB` missing-property log spam during missile volleys, and fixes a crash on exit when ModTek 4.5.2+ unloads in-memory mod sound banks.

- **Mech Painter.** Paint individual 'Mechs directly from Mech Bay using MW5-style paint jobs, custom `#RRGGBB` hex color codes alongside metallic swatches, a per-'Mech option to leave bare metal surfaces unpainted, and per-'Mech decals (saved per career). Ships with the bundled paint reader, paint-job library, and Atlas Marik scheme.
- **BTA / CustomAmmoCategories: eliminated `_ColorBB` error spam during missile volleys.** Guarded CustomAmmoCategories' `_ColorBB` material property reads so firing missile volleys no longer floods the log with missing-property errors. ([issue #69](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/69))
- **ModTek 4.5.2+: fixed crash when unloading mod sound banks on exit.** ModTek's in-memory Wwise sound banks are now unloaded with their memory address so quitting with modded audio no longer crashes. ([issue #73](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/73))

## 2.3.18-4B (BT-UCU Beta 4.18)

Beta 4.18 fixes the Star Map getting stuck over other Argo rooms, Pacify Area objective soft-locks after loading an in-mission combat save, and MissionControl losing map triggers after loading a combat save.

- **The Star Map no longer gets stuck over other rooms.** Leaving the Navigation room through the left menu while the camera was still moving to the Star Map could open the Star Map on top of another room, such as Ship Upgrades, with the left menu gone and a back button that did nothing. ([issue #54](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/54))
- **Pacify Area and other combat-save objectives no longer soft-lock on dialogue triggers.** After loading an in-mission combat save, a dialogue trigger could fail to resolve and abort the rest of the objective response (such as the dropship landing or completing Pacify Area on Capture Base missions). ([issue #72](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/72))
- **BTA: a battle loaded from an in-mission save no longer loses its mission events.** With in-mission saves on, a battle loaded as the first one after starting the game ignored every mission event for the rest of the fight: in a three-way battle the third lance never dropped in, and the mission could not be completed. ([issue #71](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/71))

## 2.3.17-4B (BT-UCU Beta 4.17)

Beta 4.17 fixes local-network game discovery, co-op vehicle miss desyncs, move-preview weapon hit chances, duplicate screenshots, and post-mission memory leaks.

- **LAN multiplayer games now appear in the server list.** Local-network discovery broadcasts were being blocked on Windows; LAN games now show up reliably without needing Direct Address.
- **Fixed co-op desyncs when shots miss vehicles.** Missed non-LRM attacks against vehicles could disagree between host and guest; they now stay in sync.
- **Move-preview weapon hit chances now match firing lines.** Hovering over an enemy that your 'Mech would lose sight of at the chosen move tile (or cannot fire at) no longer shows a bogus hit percentage when no firing line is drawn to it.
- **No more duplicate screenshots on the Argo.** Taking a screenshot with `Ctrl+K` or `Ctrl+Shift+K` saved a second broken image from an inactive camera; it now saves only the active view. ([issue #66](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/66))
- **Reduced memory growth across missions.** Fixed leaks where contract data and pilot stats kept finished battles in memory after returning to the Argo.

## 2.3.16-4B (BT-UCU Beta 4.16)

Beta 4.16 fixes local-network Campaign Multiplayer discovery, co-op guest transitions past post-mission cutscenes and story dialogue, GOG DLC shader overlays, and Reserve hover previews, alongside Windows installer 1.0.15.0 and macOS launcher 1.0.7.0 updates.

- **LAN discovery works for Campaign and Career Multiplayer across multiple network adapters.** Hosts and clients with extra virtual adapters (VPN, Hyper-V, WSL) now broadcast and receive directed subnet discovery packets across every active IPv4 interface, and unsorted campaign server lists filter cleanly so LAN games show up without needing Direct Address.
- **Co-op guests move on to the Argo after salvage instead of waiting on host cutscenes or story dialogue.** Guests are no longer held on the After Action screen until the host finishes post-mission story beats, and contracts that skip mission results release guests cleanly.
- **Co-op Reserve hover shows only your own 'Mechs.** Hovering Reserve in co-op now previews only the local player's deferrable 'Mechs instead of highlighting remote/enemy units.
- **GOG DLC shader overlay patches.** Added GOG-variant `.ucubp` overlay patches for Flashpoint, Urban Warfare, and Heavy Metal so GOG installs load UCU shaders cleanly instead of falling back to the unpatched retail bundles.
- **Installer and launcher updates.** Windows Setup (`1.0.15.0`) and the macOS launcher (`1.0.7.0`) remember the validated BATTLETECH folder, select official UCU mods by default while remembering user changes, give the Install / Update tab more room (and a taller macOS window), and carry linked mod packs' `ModTek\Injectors` on Unity 7 previews.

## 2.3.15-4B (BT-UCU Beta 4.15)

Beta 4.15 fixes the combat map border, stops the Store list from going on forever, and brings the macOS fixes published since Beta 4.14 into a full release.

- **The combat map border is retail's thin line again.** The edge of the battle area was drawn as a thick band, because UCU had changed how that line is computed. It now looks as it does in the base game. ([issue #64](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/64))
- **Store: the item list stops at its top and bottom again.** Scrolling with the mouse wheel could run past either end of the list and leave only a few rows showing, because the newer version of Unity's interface code no longer kept the scroll position within the list. ([issue #63](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/63))
- **Reputation now pays the contract bonus its tooltip promises.** The reputation tooltip shows a mission bonus, from +15% when an employer rates you Honored to −90% when you're Loathed, but the base game never applied it. Generated contracts now pay it, up or down; contracts with a fixed reward written for them are unchanged. Contributed by @wyaeld.
- **The Store shows the price it actually charges.** An item in limited stock with its own discount or markup was charged at a different price from the one shown. The list, the cost panel, the funds check and the confirmation now use the charged price. This was a bug in the base game. Contributed by @wyaeld.
- **Reputation changes with a faction's enemies follow each enemy's own limits.** When limiting that change, the base game checked whether the faction you gained reputation with, rather than the enemy, was the Mercenary Review Board. Contributed by @wyaeld.
- **macOS: includes the two fixes published as updates to Beta 4.14.** Mods run natively on Apple silicon (this needs ModTek 4.5.2 or newer), and the installed launcher is the Apple-notarized app, so macOS no longer calls it damaged. ([issue #62](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/62))

## 2.3.14-4B (BT-UCU Beta 4.14)

Beta 4.14 adds support for the UCU Official Mods repository, a launcher setting for retail's weighted hit numbers, off by default, and fixes backer 'Mech skins showing as solid pink in combat, a Store screen that showed one 'Mech's equipment on others, loading saves edited outside Steam, and co-op desynchronizations with mods, mostly in BTA.

- **UCU Official Mod Support** The launcher now includes an option for official UCU mods. These are mods that are in line with UCU's mission of optimization and bugfixes that do not conflict with modpacks or alter gameplay. A UCU fix becomes an Official Mod if it doesn't require changes to the game engine.
- **MacOS: GUI Launcher** MacOS now gets a graphical launcher automatically installed, similar to the Windows launcher.
- **Launcher: new *Use Weighted Hit Numbers* setting, off by default.** The retail game shifts the real to-hit chance away from 50% without changing the number you see. With the setting off, that hidden shift is gone; choose *On* on the launcher's Settings tab for retail's behavior. Retail's streak breaker, which improves a side's odds after it misses shots that were better than even, still applies, and multiplayer and co-op always use retail's weighting. The same choice is the program argument `-use-weighted-hit-numbers=true|false` (a game started without it plays as retail), and `Player.log` now has a line listing the UCU options in effect. Contributed by @wyaeld.
- **Store: one 'Mech's equipment no longer shows up on the other complete 'Mechs.** After a visit to a store with no complete 'Mech for sale, a later store that listed one first could leave its equipment rows (for example an Archer's Missilery Suite) on every 'Mech you looked at after it. The Store now keeps each 'Mech's rows on that 'Mech. This was a bug in the base game. ([issue #60](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/60))
- **Backer 'Mech skins now draw in combat (e.g. the Umbra Shadow Hawk).** In combat they could show as solid pink while looking right in the 'Mech Bay. ([issue #61](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/61))
- **Saves edited outside Steam load again.** A save rewritten by an editor such as the BattleTech Save Editor is smaller than the size Steam recorded, and the game refused to load it from Steam Cloud. UCU now loads what the file holds and still rejects a truncated one.
- **Co-op with mods: rolls a mod makes when a unit finishes moving or a melee (for example a MASC failure check) are no longer the same every round for that unit.**
- **BTA co-op: ECM fields (interference and C3 jamming) now affect the same units for every player, so they no longer cause resyncs.**
- **BTA co-op: area-damage weapons (for example mortars) and stray shots now hit the same spots and units for every player, so armor and structure no longer drift apart and cause resyncs.**
- **BTA co-op: after a resync, critical hits on turrets no longer destroy a turret's weapons for only one player, which had caused further resyncs.**
- **Launcher: linking a pack as *Another ModTek v4 pack* no longer adds a note that the folder looks like a different pack.**
- **macOS: mods run natively on Apple silicon.** They used to start under Rosetta. This needs ModTek 4.5.2 or newer: BTA 20.3 comes with an older one, and the modded game won't start until you update it. Already on 2.3.14-4B? Let the launcher update itself, then press **Update / repair** on the **Install / Update** tab. ([issue #62](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/62))
- **macOS: the launcher is no longer refused as "damaged".** macOS could say that the *BattleTech UCU Launcher* in your install was damaged and offer to move it to the Trash. The launcher is now the same Apple-notarized app as the setup download. Already on 2.3.14-4B? Let the launcher update itself (it asks twice). If macOS already calls yours damaged, don't move it to the Trash: download the setup app again, open it, and press **Update / repair** on the **Install / Update** tab.

## 2.3.13-4B (BT-UCU Beta 4.13)

Beta 4.13 fixes a co-op desynchronizations and crashes with BEX:T and BTA, and brings native audio output and an ambient-sound fix to Apple silicon Macs.

- **macOS (Apple silicon): native audio output is on by default.** Sound is rendered and resampled on a dedicated native worker instead of the game's own thread, to avoid playback underruns during stalls. No launcher setting or opt-in is needed; Intel Macs keep the existing output. Contributed by @gkirkpatrick.
- **macOS: ambient sounds keep their volume and distance when their sound bank loads later.** A muted or far-away ambient sound set before its bank loaded was forgotten and played at full volume. Contributed by @gkirkpatrick.
- **Co-op with mods: a unit destroyed before a resync no longer gains its mod effects again on the guest (Extended_CE roles, MechAffinity quirks), which had forced another resync.**
- **BEX:T co-op: a 'Mech whose parts BEX:T swapped keeps the same part order on every player after a reload, so critical hits land on the same part.**
- **BEX:T co-op: objective buildings are no longer made sturdier again each time the guest reloads after a resynchronization, which had led to repeated resyncs and the battle ending.**
- **BEX:T co-op: an enemy unit's move no longer ends its activation twice on the guest.** The second end made the players' records of the move differ (a walk on one player, a run on the other) and spent the resynchronizations a session is allowed.
- **BEX:T co-op: a guest no longer fails to apply the host's campaign when BEX:T gives Achernar's or Ashkum's faction shops an item collection it doesn't ship.** The apply used to stop at that shop and leave star systems unloaded, so launching a contract failed on the guest. The guest now skips that one shop, as single player does.
- **Co-op: turrets and vehicles keep their tags through a save or resync reload, so BTA no longer treats a guest's light turret as heavy and resyncs over and over (a bug in the base game's save).** The players' list of 'Mechs is also compared in the same order after a reload.
- **BTA co-op: MissionControl places extra units (APCs) at the same spots on every player.**
- **Co-op with three or more players: a weapon-mode click made while another player's game is loading is no longer dropped, so it no longer causes a resync.**


## 2.3.12-4B (BT-UCU Beta 4.12)

Beta 4.12 makes DirectX 12 with multi-core rendering and 30ms AI thinking the launcher defaults, fixes mod functionality on Apple silicon Macs, and fixes the ('totally unplayable') layout of the privacy notice's bullet points.

- **The launcher starts the game on DirectX 12 with multi-core rendering, and the AI gets 30ms per frame to think, unless you pick otherwise.** Both used to need a choice on the launcher's Settings tab, with DirectX 11 and 20ms as the defaults. Choose *DirectX 11* or *20ms* there to go back; a setting you saved earlier as the game's default now reads as DirectX 12. The macOS launcher uses the same 30ms default.
- **macOS (Apple silicon): Mod loading is fixed.** The mod loader was missing the Apple silicon fixes it needs, so a modded start stopped inside ModTek before the game loaded. They are now in the mod loader UCU installs. ([issue #57](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/57))
- **macOS: sound is now produced ahead of time on its own thread.** Before, the game's sound was produced inside Unity's audio callback, so a stall in the game could starve it and make sounds tick or repeat. The callback now only copies audio that is already finished, and a failure of the producing thread is logged. Contributed by @gkirkpatrick.
- **BEX:T co-op: the host's AUTO/MANUAL deploy choice reaches the guest, and a MANUAL deploy places the lance for every player.** Before, the guest was given an extra deploy director the host didn't have, so AUTO desynchronized in the first round and MANUAL never got past it.
- **BEX:T co-op: the guest no longer crashes when it reloads the battle after a resynchronization.** A BEX:T patch that rewrites a mod's code left a jump pointing at the wrong place, so a mech the game had already loaded once made the guest's game crash on the reload. The loader now puts the jump back, and the reload completes and the session carries on in step.
- **BEX:T co-op: enemy AI units that use Careful Maneuvers or Motive Repair, and AI walk and run moves, no longer desynchronize the guest.** The abilities were applied only on the host and the move was recorded as a walk on one player and a run on the other, so the session resynchronized from the first round.
- **The privacy notice's bullet points line up.** Each bullet's first line began far into the panel instead of at the margin, because a tab in the text was drawn ten times too wide. It is now as wide as in the original game.

## 2.3.11-4B (BT-UCU Beta 4.11)

Beta 4.11 adds NVIDIA DLAA anti-aliasing on Windows, fixes a melee click bug from the original game and a Mac hang at Deploy, and makes Mac unlock errors clearer.

- **NVIDIA DLAA anti-aliasing on Windows.** A new launcher setting, NVIDIA DLSS (Off / DLAA), smooths edges with NVIDIA DLAA in place of the game's own TAA. It needs an NVIDIA RTX graphics card; without one, the game keeps its own anti-aliasing.
- **In a melee preview against a target with no evasion, the ATTACK button and approach markers take mouse clicks.** They ignored the mouse; Enter still worked. It was reported on macOS, but the cause is in the original game's code, so the fix applies on every platform. Contributed by @gkirkpatrick.
- **A `-skip-intro` launch option skips the intro cinematics.** Add it to Extra launch options on the launcher's Settings tab.
- **macOS: the game finds the original game's audio on a GOG install, so there is sound and Deploy works.** On a GOG install the game did not find the original game's audio, so it played without sound, and the Deploy button on the lance screen never became available, so you could not start a mission. UCU now finds the audio correctly. ([issue #55](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/55))
- **macOS: when the install tool can't reach the unlock server, it says why.** It used to print only "The SSL connection could not be established" and drop the underlying cause. ([issue #53](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/53))

## 2.3.10-4B (BT-UCU Beta 4.10)

Beta 4.10 is a launcher update: the game itself is the same as in 2.3.9-4B. Update both computers before playing co-op: 2.3.9-4B and 2.3.10-4B don't join each other.

- **The launcher checks a linked mod pack before it starts the game.** If the pack was moved or uninstalled, added or removed mods, or changed its ModTek version since it was linked, or a UCU update left old mod-loader files in place, Play says what changed and offers to link the pack again.
- **Browse opens the Windows folder picker.** Replaced the 'clicky on each individual folder to find the path to the directory' UI window with a proper click/type/paste navigation UI.

## 2.3.9-4B (BT-UCU Beta 4.9)

Beta 4.9 launches our first proper MacOS release and launcher, fixes a retail routing bug, an issue with GOG DLC mech skins, enhances SVG support, and fixes several issues in our MacOS prerelease in anticipation of a full release.

- **A mech wearing a backer skin no longer stops the lance spawn or loops in the mech bay.** A mech in one of the original game's backer skins, such as the SHD-2H in the UMBRA skin, spawned without its model, which stopped the lance spawn and made the mech bay retry it over and over. The original game's backer skins and emblems are now in the game. ([issue #50](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/50))
- **AI units following a route walk the planned path to the edge of their reach.** A convoy on a base platform drove into the corner and stuck there; it now drives down the ramp. It is a fix to the original game. Contributed by @wyaeld.
- **An SVG file with a repeated attribute loads as it did in the original game.** Mod icons that carry one, such as BTA's clan star, were rejected and did not appear; they appear now.
- **The launcher explains the AI Thinking Time setting.** Hover over the setting to see what it does.
- **macOS: cinematics play once.** Every cinematic played twice. ([issue #29](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/29))
- **macOS: cinematics render and keep the original game's brightness.** A cinematic could show a black picture, and what it showed was about a third as bright as the original game's; it now shows the movie as the original game does. ([issue #28](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/28))
- **macOS: the game finds the original game's audio codebook in any Steam library, and starts without sound instead of stopping when it finds none.** Only the default Steam library was searched, so an install on another drive found none, and with none the game stopped on a black screen after the Unity logo. ([issue #26](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/26))
- **macOS: mod SVG icons load.** Without the SVG importer's native library, a Mac player showed none of the icons that mods load as SVG.
- **macOS (rebuild): a launcher window.** The Mac install has *BattleTech UCU Launcher.app*, with the Windows launcher's tabs: Home (version, update check, Play, release notes), Install / Update, Mods, Settings (AI thinking time, extra options) and Tools (verify, repair, folders, shortcuts, bug report). The graphics API, access codes and mod-pack linking are not on a Mac.
- **macOS (rebuild): the GOG version of the game runs without GOG Galaxy.** DLC ownership is read from the game's own files, saves stay on the computer, and achievements and Galaxy co-op are off.
- **macOS (rebuild): ModTek mods run in the Mac app.** Turn on mod support from the launcher's Mods tab or with `ucu mods on`, put mods in `BattleTech.app/Contents/Resources/Mods`, and start the game with *BattleTech with mods.command*. A modded game runs as the Intel build, under Rosetta 2 on Apple silicon.

## 2.3.8-4B (BT-UCU Beta 4.8)

Almost entirely co-op updates, including one that blocks other players from starting a turn while another player is mid-turn (e.g. if you move a unit but have not fired yet, no other player can move until you have ended that unit's turn).

- **In co-op, only one unit at a time is in the middle of its turn.** One player's unit could move and fire while a teammate's unit had moved but not yet fired, which the single-player game never allows. While any unit on the shared team is mid-activation, the other players now wait and see "<player> is acting with <unit>".
- **In co-op, guests return to the Argo with the host for a story scene that starts after a mission.** When the mission's own story milestone starts a conversation or cinematic on the Argo, as Story 2's RENT-TO-OWN does, the guests used to wait on the after-action screen while the host watched it; they now return to the Argo with the host and watch the scene with him.
- **In co-op, a guest sees the course the host sets right away.** The guest used to get the new course, its Timeline entry and route, only when the Argo reached its first stop; now it shows as soon as the host sets it.
- **In co-op, a guest's Timeline, finance panel, ship panel and time widget follow the host's clock.** While the host's clock ran, the guest kept the values from the last stop (the Financial Report and travel days, "In orbit" during a course, "Timeline PAUSED") until the host reached the next one; they now count down and change with the host.
- **The Join Campaign screen tells a Steam or GOG player how friends join.** Friends join through the store's own invite or Join, which this list never shows; the screen now says so, and the Direct Address box says a SteamID works there.
- **Every unit's turn-order icon shows in a modded encounter with more teams than the combat HUD has columns.** Empty placeholder teams no longer take columns, so every unit's turn-order icon shows. It is a fix to the original game, mostly reached with mods.


## 2.3.7-4B (BT-UCU Beta 4.7)

Some retail bugfixes and an improvement to save write performance.

- **A system owner's reputation is set to the value the game asks for.** The original game treated setting the owner's reputation as adding to it, so changing it from 80 to 50 stored 20. A save that holds a wrong value corrects itself the next time it loads or you arrive in a system. Contributed by @wyaeld.
- **The AI no longer reads vehicles without a turret as having no hit points left.** The LRM and SRM Carriers and both Swiftwinds counted a turret they don't have, at 0, when the AI weighed an attack on them; the AI now skips the turret on a vehicle that has none, as the game's own destruction check does. Contributed by @wyaeld.
- **Three checks no longer fail on data the original game doesn't ship:** the AI's check for a unit left exposed, the combat HUD's turn-order icons for an extra team, and the negotiation screen's priority salvage count, which now uses the same salvage setting as the contract's reward. The original game's data plays as before. Contributed by @wyaeld.
- **Saving copies less data.** Each part of a save is written straight into one buffer of the right size instead of a growing one that is then copied. Contributed by @gkirkpatrick.
- **macOS: the install tool no longer fails partway through a full install.** It saved its progress record while files were still being added, which could stop the install with an error.

## 2.3.6-4B (BT-UCU Beta 4.6)

- **AI thinking time per frame is configurable.** The launcher's Settings tab has a new choice, AI Thinking Time: 20ms (the default, retail setting) or 30ms. At 30ms, the AI plans its moves in fewer frames for more responsive play. In co-op the host's setting is the one that counts. Contributed by @wyaeld.

## 2.3.5-4B (BT-UCU Beta 4.5)

- **In co-op, every player can Reserve again.** Reserve was hidden for everyone in co-op; it now moves only your own units in the current phase to the next one, as in the original game, and leaves your partner's units where they are.

## 2.3.4-4B (BT-UCU Beta 4.4)

- **Maps load faster and the UI does less needless work.** Three speed-ups from a contributor: a new light now goes straight into its place in the game's sorted light list instead of re-sorting the whole list, a UI animation looks up only its own tweens instead of every running tween, and the UI's draw list is built once per refresh instead of twice.
- **A macOS build is available for testing** as a separate pre-release at the same version. It is in testing and not yet approved.

## 2.3.3-4B (BT-UCU Beta 4.3)

- **In co-op, the movement reticle goes away when your 'Mech finishes moving.** The HUD stayed in move mode, so hovering an enemy showed the wrong chance to hit and a second click on the ground moved the 'Mech again.
- **In co-op, the guest sees every pilot's portrait.** Some arrived without their colours and showed as a flat box.
- **In co-op, the guest sees enemy initiative icons and enemy turn banners as the host does.** The guest's game did not register some enemies when the host detected them.
- **In co-op, the guest's Destroy Base objective to destroy the ambushers switches on when they are detected.** Only the host's game switched it on.
- **The installer no longer writes over another copy of BATTLETECH.** A folder holding the original game, or a copy of it from another store or library, is now refused before anything is written.

## 2.3.2-4B (BT-UCU Beta 4.2)

This is a bugfix release that includes a fix to loud and/or repetitive Battle Armor sounds in modpacks like BTA that use battle armor, a D3D12 texture issue, a combat log fix, and an update to the installer for widescreen resolutions. 

- **With mods, the Combat Log mod's window shows its resize grip again** ([issue #31](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/31)). The original game draws a mod's text in whole pixels and UCU drew it slightly narrower, so the window's bottom bar came out short and the *PREFS* button covered the grip; UCU now draws it the original game's way.
- **With CustomUnits mods (BTA and others), engine sounds no longer pile up during a battle, most noticeably with battle armor.** Each battle armor move left a tank engine running for the rest of the battle, and with StrategicOperations every unit's idle engine restarted each round on top of the old ones; each unit now plays one idle engine. Idle units sound quieter than before in these packs.
- **With in-mission saves on and Abilifier (BTA and others), pilots keep their resolve when a battle is loaded** ([issue #45](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/45)). Abilifier counts resolve only for units it saw enter the battle, so after a load the resolve bar stayed at 0 and abilities that cost resolve could be used anyway; a loaded battle now has the resolve it was saved with. A save made before this update starts at 0 and gains resolve as usual.
- **D3D12 no longer draws red lines when a texture filter is forced from outside the game** ([issue #44](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/44)). The screen's colour-grading table was read in a way a forced filter blended into red lines; UCU now reads it so the filter cannot touch it.
- **The launcher window resizes and opens tall enough for Install / Update** ([issue #46](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/46)). It was a fixed size, so the Install / Update page scrolled even on a widescreen display.
- **This update changes the package format.** Players who update by hand download the full package once, and need the new installer.

## 2.3.1-4B (BT-UCU Beta 4.1)

This is a bugfix release that fixes a long-standing retail bug in which a mech could spawn on a tile and then not be able to move (see below for details!). Additional fixes clean up video playback, add better support for BEX:T (we left out submod compatibility last time! sorry about that), make the launcher a little more forgiving, it now recognizes Hyades Rim and BEX:T. 

- **Story and intro cinematics are no longer washed out and grainy** ([issue #37](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/37)). They were drawn with the wrong material, so their colours were converted twice; they now show the picture the video file contains.
- **An edited `settings.json` in your BATTLETECH folder no longer stops the install, and GOG DLC is no longer lost** ([issue #40](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/40), [issue #43](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/43)). Mod installers such as BEX:T's and BTA Universe's edit `settings.json`, and the installer failed its check on an edited file and, on GOG, skipped copying your DLC files; it now installs its own settings files and always copies the GOG DLC files.
- **A failed update no longer leaves a mixed install, and *Verify* can repair it** ([issue #40](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/40)). The installer now removes the old version's dropped files and says so, *Verify* names damaged files and asks "Repair now?", and Play offers a repair.
- **The launcher offers a newer launcher and restarts into it.** An installed launcher updated the game but not itself; it now checks the release, asks, and restarts into the new one.
- **The launcher recognizes BattleTech Extended: Tactics (BEX:T)** ([issue #39](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/39)). The *Mods* tab has a *BEX:T* choice; before, a BEX:T install was mistaken for BattleTech Advanced.
- **With BEX:T, the launcher's in-mission saves box now enables the save button in a mission.** BEX:T has its own block on mid-mission saving, which the box did not lift; a BEX:T save now also keeps its tabletop damage and no longer doubles the parts BEX:T adds.
- **In BEX:T co-op, host and guest fight the same enemies.** Each player's game picked the enemy units separately, so the guest often faced different enemies and was reloaded at the first round; both now draw the same lances and roll the same combat dice.
- **In BEX:T co-op, a resync now reloads the other player into the host's state.** After a resync or rejoin the reloaded game differed from the host's, with doubled parts and effects, missing definitions and different random numbers and run heat; UCU now corrects each, including enemy loadouts BEX:T changes for the era and an AI 'Mech's melee heat.
- **In co-op, a unit lying tilted keeps its tilt after a reload.** A unit the host held tilted, such as a battle-armour squad just landed from its pod, came back level on the other player's game; the saved rotation is now kept.
- **Co-op with StrategicOperations: an AI's battle-armour or vehicle drop now spawns the same units for both players.** The AI's ability ran only on the host's game, so the other player lacked the units and was forced to resync; it now runs there too and takes the host's landing.
- **Co-op with CustomUnits: a vehicle's firing arc now matches for both players.** It depended on load order and could differ between the two games; it is now set from the vehicle's own file. The distance a unit last moved, which CustomUnits tracks, now also matches on both players.
- **In co-op with CustomActivatableEquipment (BTA), selecting a 'Mech with a Coolant Pod no longer forces a resync.** The mod stored the pod's charge count only in the game of the player who selected the 'Mech, so the two games no longer matched; looking at the charges now stores nothing, and the count is stored on both when a charge is spent.
- **With mods that give turrets pilot traits (BTA), a turret no longer gains those traits again when a fight is reloaded.** Each co-op resync added one more set of the traits on top of those the save had already restored, so the turret's hit chances drifted and host and guest disagreed; a reload now leaves them as saved.
- **With IRTweaks (BTA), a mission's objective buildings no longer gain structure again after a co-op resync.** Each resync scaled the guest's buildings a second time (800 became 4,050), so host and guest disagreed; a reload now leaves them as saved.
- **A co-op guest no longer stays on the mission load screen.** A bug in the 2018 game's loading code made a second request for the same item wait forever, most often against heavier enemy lances; each request now loads its own parts. Found with BEX:T.
- **Hyades Rim is a supported mod pack, and the launcher knows it.** The *Mods* tab has a *Hyades Rim* choice.
- **With XAI or BTA Light, Barracks skill upgrades work again** ([issue #36](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/36)). Clicking a skill pip spent no experience and Confirm stayed grey, because the Abilifier mod found a hidden copy of the panel; UCU now hands it the panel you clicked.

- **Magenta effects on the Argo and the dropship no longer last the whole session** ([issue #38](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/38)). UCU gave up loading an effect shader after 20 failures; it now tries again on every new screen, and `Player.log` says why if it still fails.

- **Difficulty checkboxes show when they are ticked** ([issue #41](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/41)). The boxes and tiles on the difficulty, name and appearance screens and in the Skirmish MechBay had lost the list of parts that light up; they light up as in the original game again.
- **Bounced light now covers thin and overlapping surfaces on 20 maps.** The realtime GI bake left out thin strips and overlapping parts of props, so those parts took their bounced light from a nearby surface instead of their own; on Story mission 9 that cost the cement walls their light. 
- **BEX:T's Expansion Pack loads again** ([issue #42](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/42)). The game showed an error popup at start and the mod's features did not load, because UCU's newer engine has a second, ambiguous version of a math function the mod looks up by name.
- **Co-op: the guest returns to the Argo cleanly after a mission, including when the host leaves first.**
- **'Mechs and vehicles no longer arrive on a hex they can't walk off.** An old bug in the original game: now and then a unit started a mission, or landed in one, on a spot it could leave only with jump jets. Such a unit now arrives on the nearest hex it can walk off; every other unit arrives where it always did. With BTA's wider hexes this could happen to your own lance.
- **Shortened Release Notes**: It's a changelog, not a pulitzer entry. Pruned unnecessary explanation from all items.

## 2.3.0-4B (BT-UCU Beta 4)

### New BT-UCU Team Members

We'd like to welcome @wyaeld and @gkirkpatrick to the development team. Both have been very resourceful in helping triage issues even before they had access to do very much, and we're excited to grow the BTUCU tent and leverage their experience! Beta 4 incorporates several updates from @gkirkpatrick's BTATuneUp project. 

### Multi-core rendering with DirectX 12, new netcode, modpack + MP pass, camera fixes, MP speed-up enabled

The headline updates for Beta 4 are DirectX 12 with multi-core rendering (opt-in in the launcher), a from-scratch rewrite of the career/campaign netcode, a fix for 'why is this camera showing me nothing', and the many multiplayer and modpack fixes below from investigating issue #24, with expanded documentation on [what UCU changes so that mods will work in MP and with combat saves](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/blob/main/docs/mods/README.md).

- **Direct3D 12 with multi-core rendering is now an option in the launcher.** In the *Settings* tab it starts the game on Direct3D 12 and spreads the rendering across several CPU cores; DirectX 11 remains the default. In one run on one PC it averaged about 104 frames per second against 87 on DirectX 11, so mileage may vary; let us know your results.
- **DLC, effects and 'Mech graphics now draw with UCU's updated shaders, including with ModTek and BattleTech Advanced.** Those asset bundles used shaders built for the 2018 game; they now use the same updated shaders as the rest of UCU. Nothing should look different; if something does, please tell us.
- **The percent and money text on contract results and in events no longer logs an error.** On installs with no mods (GOG included), the game logged an error while it built these lines.
- **Mod map loading failures throw correctly.** A mod map in an asset bundle that was missing or failed to open used to count as loaded and never started; it now stops with an error, and mod maps in asset bundles now load.
- **With mods, a mod's hover text no longer stays on the cursor** ([issue #31](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/31), [issue #21](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/21)). A mod's tooltip, such as the Combat Log mod's, stayed on the cursor after the pointer left; UCU now clears it as the original game did.
- **With mods, a mod's coloured text now draws in its intended colour** ([issue #21](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/21)). Text a mod drew in a colour, such as the Combat Log mod's resize grip, came out too dark; it now draws as in the original game.
- **Saves made inside a MissionControl custom contract now load** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). With in-mission saves ticked, loading such a save stopped with an error, and a co-op rejoin to such a mission failed. Saves you already have load.
- **With in-mission saves on and MissionControl loaded, enemy lances spawn again** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A lance's orders loaded empty, so a lance could fail to start and co-op players saw different numbers of enemies.
- **With in-mission saves on, MissionControl's extra enemy lance is no longer built twice after a load** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The second build logged duplicate errors after every such load.
- **Co-op with CustomUnits: both players now get the same enemy units** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The guest's game never knew which contract was running, so the players spawned different units and were disconnected.
- **Co-op: orders given while a player's game reloads after a resync are no longer lost to that player** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The orders are now held until the reloading player has loaded, then played in order.
- **Co-op with IRTweaks: both players now roll the same combat dice** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). Each player's game rolled them separately, so the games differed and the guest was resynced.
- **Co-op: a resync requested just after the host announces the next unit's turn is no longer left waiting** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). It could stall the round; the host now takes it.
- **Co-op: both players now decide what follows a unit's turn at the same moment** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A slower animation on one PC could make the two games choose differently, failing the check between them; this also covers BattleTech Advanced.
- **Co-op with CustomAmmoCategories: the host's AI no longer leaves weapon modes changed after a brace check** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). Only the host's game had the changed mode, so the games differed and the guest was resynced.
- **Co-op with StrategicOperations and FieldRepairs: both players now roll the same dice** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). Both mods rolled separately on each PC.
- **Co-op with mods: a resync or rejoin now carries the mods' state with in-mission saves off** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The host's save left the mods' state out; UCU now includes it for the length of a co-op combat.
- **With in-mission saves on, saves made in a MissionControl contract keep the contract's extra encounter objects** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A loaded mission used to find none.
- **With BTA and in-mission saves on, a loaded battle no longer loses or doubles effects** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). After a load a unit could show 1 of its 71 effects, and a terrain effect applied twice; UCU now rebuilds the effect lists.
- **With CustomAmmoCategories and in-mission saves on, weapons keep their firing modes through a load** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A loaded weapon came back in its base mode, such as an Artemis IV losing its Artemis mode; in co-op every resync did this.
- **Co-op with PracticeMakesPerfect: the other player no longer gets a StratCom the host doesn't have** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). It made the first unit check disagree on every 'Mech.
- **With CustomActivatableEquipment and in-mission saves on, a loaded battle no longer applies an aura twice** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A Guardian ECM's effect was on its carrier twice after a load.
- **Co-op: a mismatch between the two players' units now resyncs the other player instead of disconnecting both** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). When the host picked the other player's copy as right, it refused to repair itself and both players disconnected; the host's game is now the reference.
- **Co-op with CustomActivatableEquipment: a C3 slave's aura is no longer doubled after a resync** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The effect on a slave doubled for the reloading player after every resync.
- **Co-op with PanicSystem: both players now roll the same panic saving throws** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). One player's pilot could be Unsettled and the other's not.
- **Co-op with CustomAmmoCategories: a weapon's firing mode and ammo choice now reach the other player** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A choice made from the HUD was never sent and was lost at a resync; a reloading player now gets the host's full state.
- **Co-op with CustomAmmoCategories: a weapon-mode click now lands at the same point for both players** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A click that arrived a moment late could be compared in two states, costing a resync.
- **Co-op with TisButAScratch: both players now roll the same pilot injuries** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The same hit could injure different places on each PC.
- **Co-op with CustomAmmoCategories: both players now place a missile volley with the same random draws** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A volley could land differently on each screen.
- **Co-op launch no longer hangs on a missing pilot portrait** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The mission now starts without the icon and logs a warning.
- **Co-op with CustomUnits: one player seeing an enemy first no longer starts a resync** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The note of which enemies each player had seen made the check call the games different, using up one of the contract's three resyncs.
- **With CustomUnits and in-mission saves on, loading a save no longer throws an error** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The adapter meant to prevent it never installed; it now does.
- **Co-op over Steam: invite friends from the game** ([issue #29](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/29)). On Steam, co-op now uses Steam's connection by default: the host's Multiplayer panel shows **INVITE FRIENDS**, and a friend who accepts or uses *Join Game* joins without an address or port forwarding. Direct and LAN connections still work.
- **Co-op on GOG: invite friends from GOG Galaxy.** A GOG host gets a friends-only Galaxy lobby with **INVITE FRIENDS**, and friends join with **JOIN** from their Galaxy friends list. This is untested between two GOG accounts, so please report issues.
- **Co-op: *Speed up combat* and the fast-forward key now work** ([issue #30](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/30)). The original game ignored both in network games. The host's setting now applies to everyone in the contract, and fast-forward speeds up moves and attacks for all players.
- **Co-op with large modpacks: shorter stalls when the campaign is sent.** UCU now builds and unpacks the campaign snapshot off the main thread, cutting the host's freeze on a room change from about 6 seconds to about 2 in one BTA session.
- **Co-op: the other player's jump jets, melee and death-from-above work again** ([issue #33](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/33)). The host dropped most orders from the non-hosting player, so a jump, melee attack, stand-up or similar order did nothing; it now recognises them, including orders mods add.
- **The melee camera shows the hit.** Courtesy of @wyaeld, the melee close-up camera now starts where it was meant to and rises above terrain that would hide the 'Mechs.
- **The Mech Bay no longer piles up hidden copies of 'Mech models.** (@gkirkpatrick's BTATuneUp project) Every visit added copies to the object pool, so a long session kept growing. The original game has this bug too.
- **Urban Warfare's building list is cleared when a battle ends.** (@gkirkpatrick's BTATuneUp project) It kept the first city map's buildings until you quit, so later maps' *urban cars* option changed the wrong ones. The original game has this bug too.
- **The loader's cap on light loads in flight is 512 instead of 10.** (@gkirkpatrick's BTATuneUp project) The old cap left most of each frame's requests for the next frame during loads.
- **The first-launch welcome popup no longer appears.** It named online services UCU does not offer. The privacy notice still shows.
- **Co-op: after a resync, a critical hit lands on the same component for both players** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). A reloaded battle listed a 'Mech's components in a different order, so one roll hit different parts; they are now put back in loadout order.
- **Co-op with BTA: a resync no longer adds a second terrain effect to the other player's units** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). Each reload gave that player one more copy than the host.
- **Co-op with CBTBehaviorsEnhanced: falls and melee hits now land their extra damage on the same locations for both players** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The mod rolled the locations separately on each PC.
- **Co-op with AttackImprovementMod: a called shot on a CustomUnits unit now uses the same hit table for both players** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)).
- **Co-op: a resync now waits for a fall or knockdown to finish** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The other player then reloads the unit already down, with its fall damage applied.
- **Co-op with PanicSystem: a resync no longer makes the other player miss a panic check the host makes** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). The host now sends PanicSystem's pending state to the reloading player.
- **Co-op: a pilot bonus that ends after a resync now wears off** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). After a load a pilot's effect could not take its change back, so in BTA a Life Support gear bonus stayed when it should have ended; the host now sends each pilot's stat history.
- **Co-op: the other player's game now runs the orders the host relays in the host's order** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). Orders given during a resync reach the other player once it has reloaded, and none runs twice.
- **Co-op: both players now spawn the same enemy units in lances whose difficulty is set dynamically** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). Before, the host and a guest could see different mechs in the same lance, with or without mods.
- **Co-op with BTA mods: more of the mods' state is now kept in step between the two players** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). This covers anti-missile, heat, knockdown and death state, artillery, mines, fires, jamming and other mod rolls, equipment toggles, and StrategicOperations abilities and dismounts.
- **Co-op: a resync freezes the game for less time, and a resync where only the battle disagrees reloads only the battle** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)).
- **Leaving a battle no longer logs an error or leaves pilot voice-line objects behind.** After a battle ended, the original game kept its pilot voice-line queues running, which logged an error and kept them in memory.

## 2.2.3-3B (BT-UCU Beta 3.3)

- **With BTA, the drop ship on the mission briefing and loading screen no longer turns into a magenta rectangle** ([issue #28](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/28)). The 2.2.2-3B change that frees UCU's material copies ran too early; it now waits for the load to finish.

## 2.2.2-3B (BT-UCU Beta 3.2)

- **Co-op with mods: both players' games now agree on the battle** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24)). With BattleTech Advanced several mods (MissionControl, StrategicOperations, FieldRepairs, SoldiersPiratesAssassinsMercs, CustomAmmoCategories, CustomComponents) rolled their own random numbers and IDs on each PC, so a joining player was dropped with "REJOIN FAILED"; UCU's mod loader now makes those values the same on both PCs.
- **Co-op with mods: a stat that exists on one player's game only no longer breaks the check.** CustomUnits' record of how far a unit moved now reaches the other player, and MechEngineer's unused stats created while the host's AI thinks are removed.
- **Co-op with CustomComponents: a 'Mech's components keep their order.** CustomComponents' second pass reordered them on one PC; UCU now skips a definition it has already processed.
- **Objects and rocks no longer vanish for a frame as they change detail level** ([issue #18](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/18)). Unity 6 passes the fade for the incoming model as a negative number the original dither code didn't expect; the vegetation, standard and urban shaders now handle it. Thanks to wyaeld, who found the cause and wrote the fix.
- **Less memory kept between contracts** ([issue #22](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/22)). UCU kept each played map's terrain textures and material copies until you quit; both are now released when the map unloads, as in the original game.

## 2.2.1-3B (BT-UCU Beta 3.1)

- **Linking BattleTech Advanced works with a missing Steam library drive** ([issue #25](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/25)). The Link-BTA script stopped with an error if a Steam library was on a drive that no longer exists; it now skips it.
- **Linking BattleTech Advanced no longer refuses UCU's own Mods folder** ([issue #25](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/25)). A Mods folder holding only UCU's own folders, which the in-mission saves checkbox creates, now counts as empty.
- **The launcher no longer calls every BattleTech Advanced install RogueTech.** It checked for RogueTech first, and BattleTech Advanced ships a mod with a similar name; it now checks for BattleTech Advanced first.
- **The launcher can update the install it sits in** ([issue #27](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/27)). It now refuses a folder only when that folder holds the installer package itself.
- **The launcher no longer freezes when you pick an existing install in "Install to".** It made the window stop responding for about 30 seconds; it now reads the folder in the background with a progress bar.

## 2.2.0-3B (BT-UCU Beta 3)

- **Experimental: in-mission saves with mod packs.** The *Mods* tab has an "EXPERIMENTAL: Enable in-mission saves" checkbox, off by default, that makes UCU adapt several mods (IRTweaks, CustomUnits, MissionControl, ExpandedInitiative, CustomAmmoCategories, StartDialogue, MechEngineer) so mid-mission saves can load. Keep saving before and after missions: these saves load only in UCU with the option on.
- **Big drops no longer stall the battle** ([issue #14](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/14)). With many units dropping at once (a modpack allowing 14 player units) the battle stalled for over a minute; on the reporter's save the first player turn came after 26 seconds instead of 85.
- **Co-op with mods: the joining player's mission starts** ([issue #20](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/20)). With MissionControl the joining player's game never loaded the mission; UCU now starts the contract the way the original game does.
- **Mods that change buying a 'Mech load again.** Some BattleTech Extended and Advanced mods (Quirks, Quirks Plus, Roles, IRTweaks, EngineSize) failed to load because UCU's co-op purchase check sat inside the game's add-a-'Mech code; it now runs from the caller.
- **Co-op chat can be minimized.** A "-" tab on the chat panel folds it to a "CHAT +" bar; messages that arrive meanwhile are there when you reopen it.
- **Textures use the original game's image data.** Textures now use the 2018 game's own image data from your install instead of Unity 6's re-encoded copies, which cuts the build size by about a third and should fix some texture issues.
- **BattleTech Extended: Tactics combat loads.** A battle stuck on "Preparing for Combat" because one of its mods (BTDebug) looks up two drawing shaders by name; UCU's mod loader now supplies them.
- **RogueTech: CustomUnitSpawn loads.** It failed to start because Unity 6 renamed the `min` and `max` arguments it asks for; UCU's mod loader answers to the old names. RogueTech is incompatible: it requires the RT launcher, which requires the retail .exe.
- **Changing gamma or quality no longer minimizes the game.** The display mode is now re-applied only when the resolution (or, in fullscreen, the monitor) changes.
- **Cosmetic retail bug in contract results page fixed.** The expanded objectives could show an ERROR line instead of "Contract payment increased by ...". It was harmless.
- **DLC 'Mechs select faster and use less memory** ([issue #12](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/12)). The first selection of a Heavy Metal, Flashpoint or Urban Warfare 'Mech froze the game for about four seconds and now takes under a tenth of a second, and memory use with the DLCs is about 480 MB lower.


## 2.1.5-2B (BT-UCU Beta 2.5)

- **GOG support.** UCU now runs on both the GOG and Steam editions of BATTLETECH. On a GOG install,
  the installer finds your GOG install, then copies the GOG files UCU needs from your
  GOG folder, including the markers for the DLC you own there. In the game, Flashpoint, Urban Warfare and Heavy Metal
  follow your GOG ownership, saves go to GOG Galaxy (synced to the cloud when Galaxy is signed in) and achievements go
  to your GOG account; Steam isn't needed. GOG's own BATTLETECH lists the saves UCU makes there. If you buy a DLC on
  GOG after installing UCU, run the installer again to repair your UCU folder and it picks the DLC up.
- **Co-op join stuck on "Receiving the campaign..." with big careers** ([issue #9](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/9)). A joining player asked the host for the
  campaign again every five seconds and threw away what had already arrived, so a career too big to arrive in five
  seconds (a BattleTech Advanced career is about 12 MB) never finished loading, and the host stalled each time it
  rebuilt it. The joining player now keeps the download while it is still arriving. If the campaign arrives but
  can't be loaded, the joining player now sees a message and returns to the main menu instead of waiting forever.
- **The installer is now a launcher.** The same window has five tabs: *Home* shows your installed version against the
  newest release and starts the game; *Install / Update* is the installer; *Mods* turns mod support on or off and links
  or copies a mod pack you installed for retail BATTLETECH (BattleTech Advanced, RogueTech, or another ModTek pack), so
  `Link BTA.cmd` is no longer needed; *Settings* picks DirectX 11 or 12 (12 has no benefit yet) and extra launch
  options; *Tools* verifies the install, opens the log and save-backup folders, collects a bug report (one zip of
  the game's and your mods' logs, ready to attach to a GitHub issue), and makes a desktop or Start menu shortcut.
  After installing, the launcher keeps a copy of itself in the install folder as `BattleTech UCU Launcher.exe`, so
  you no longer need the download to update. RogueTech has not been tested on UCU yet.
- **Mod packs on Linux and Steam Deck** ([issue #13](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/13)). Under Proton, BattleTech Advanced 20.3 and other packs on ModTek 4.4.x no
  longer get stuck repeating an error while they load ("ModTek died"). The MonoMod library that ships with ModTek 4.4.x could write
  broken jumps in the game's code when the memory next to that code was full, which happens with UCU's newer Unity
  under Proton. UCU's mod loader now applies MonoMod's own fix for this (MonoMod pull request 308, credit to the
  MonoMod team). With ModTek 4.5.1 or later, which already includes the fix, or without ModTek, it does nothing.
  Tested under Proton: BattleTech Advanced 20.3 loads and plays a skirmish. On Windows it plays as before. Not yet
  tested under Proton: a BattleTech Advanced career or loading saves.
- **Mods that look for the game's popup layer** ([issue #16](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/16)). UCU gave the layer that holds pop-ups a
  different name from the original game, so a mod that finds it by name got nothing. In LootMagnet's shift-click sale
  on the salvage screen, that left the item in place after paying its value. The layer now has the original game's
  name, PopupRoot. The LootMagnet sale itself hasn't been re-tested with the fix yet. In BattleTech Advanced, shift-click
  selling is off by default and you sell by clicking the item's icon, which already worked on UCU.
- **Mech Bay tile outlines** ([issue #15](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/15)). In the Mech Bay, the outline around each unit's
  tile and the frame around the selected tile didn't draw, because the two frame shapes pointed at the wrong data and
  came out empty. Both are drawn again.

## 2.1.4-2B (BT-UCU Beta 2.4)

- **Skirmish launch.** Pressing Play on the skirmish setup screen right after the lances fill in could freeze the load:
  the game kept repeating the same error and the mission never started. The lance crests no longer try to draw on a
  screen that has already closed. This is a retail bug.
- **Co-op game data check.** The check that both players have the same game data no longer depends on the order in
  which the files are listed on disk (with mods, that order came from the mod loader) or on line endings: a mod
  file with Windows line endings now counts the same as one with Unix line endings. Two BattleTech Advanced installs
  were refused because one PC's copies of the CAB mech packs had Windows line endings and the other's Unix ones,
  with the same content. This is a retail bug. The game also writes
  `mp-defhash.tsv` next to `Player.log` (in `AppData\LocalLow\BTUCU\BattleTechUCU`) when it starts, hosts or
  joins: one line per file in the check. If a join is refused with "Game data mismatch (def hash)", the two players
  can compare their copies to see which files differ. With BattleTech Advanced, first make sure both players have the
  same BTA version: the join compares mod names, not versions.
- **Blank rows on the salvage screen** ([issue #8](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/8),
  also seen in [issue #7](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/7)). After a few contracts in one session, some salvage rows took up space but
  showed nothing: the item could still be picked or was handed out at random, but you could not see it. The same
  blank rows could turn up in other item lists that reuse them, such as the Mech Lab inventory, until a restart.
  When the salvage screen closed, the game threw the old screen away in the same moment it moved the rows out to be
  reused, and the rows came back switched off. The game now throws those screens away at the end of the frame, after
  the rows are out.
- **Loading a mid-battle save with mods.** The game's file loader could get stuck for good on one file while it
  loaded a saved battle: the mission's load screen came up, but BEGIN did nothing. It happened when a faction's logo
  was still loading for one part of the game while the faction itself loaded for another. This showed on every
  mid-battle save loaded with BattleTech Advanced. This is a retail bug. BattleTech Advanced keeps mid-battle saves
  off by default, and other faults remain before those saves play on.
- **Smaller installs on the same drive as BATTLETECH.** About 11 GiB of UCU's files are identical to files in your
  own BATTLETECH install. When UCU is installed on the same NTFS drive, the installer now links the large ones (asset
  bundles, map data, videos and sound banks, 10.8 GiB) to BATTLETECH's instead of copying them, so they take no extra
  space; it checks each one first, as before. Code and every text or data file you might edit, such as the JSON files,
  are still copied, so editing them in UCU's folder never changes BATTLETECH. On another drive the installer copies
  everything and says so. An existing install on the same drive switches the next time you run the installer.
  Uninstalling or moving BATTLETECH doesn't break UCU: a link is the file itself.
- **Link BTA with more than one UCU install.** Run from an install's `ModSupport` folder, `Link BTA.cmd` and
  `link-bta.sh` now link that install, instead of listing every UCU install in your Steam libraries and asking.
- **Ghosting and smeared ground with anti-aliasing and motion blur.** On High settings, trees and foliage left
  ghost trails and the ground flickered and smeared, even with the camera still. Unity 6 drew the game's trees into
  the motion pass that the anti-aliasing and motion blur read, with false movement of hundreds of pixels; retail
  draws none there. Trees and foliage now give only the camera's own movement, as on retail.
- **Data folder renamed.** The game's saves, profiles, settings and `Player.log` now live in
  `AppData\LocalLow\BTUCU\BattleTechUCU`, not `AppData\LocalLow\DefaultCompany\BattleTechU6`. On the first start the
  game moves your saves, profiles and settings from the old folder, and on Windows (and under Proton) also copies
  the game's settings from the registry, such as whether mods are on; then it deletes the old folder and registry
  key. During that first start the window opens at the default size, then changes once to your old window size and
  mode; later starts open that way. If your old size is missing or no longer fits the screen, the game keeps the
  default window. Which monitor the window was on is not restored. If something stops the move, the old folder is
  kept and the next start tries again, so nothing is lost.
- **Unit picks with large mod packs.** With big mod packs such as BattleTech Advanced, a lance or contract that picks
  its units by tags could match more than 999 groups of tags. The game's SQLite 3.16.2 refuses a query that size
  ("too many SQL variables"), so that unit pick failed with an error instead of choosing a unit. UCU now ships SQLite
  3.54.1, whose limit is 32,766: in our tests with BattleTech Advanced loaded it answers all 132 such queries that
  3.16.2 refused, as the SQLite 3.38.2 that BattleTech Advanced installs for the original game does.
  Without mods the game never comes near the limit.
- **Known issue: memory in long sessions.** Memory use grows during a long session, about 1.5 GB above the original
  game after three missions and then about 200 MB per mission (around 9 GB after twelve). The original game also grows
  as you play. Restarting the game returns the memory. We are still working on it.

## 2.1.3-2B

- **Memory after loading a save.** Every career you loaded in one session (Continue, Load, or a new career after
  going back to the main menu) left the previous career in memory, star map and all, because two of the game's own
  listeners never let go of it. Loading a save now releases the career you left. This is a retail bug.
- **Link BTA without the copy.** `Link BTA.cmd` now links BTA's mod folders into UCU instead of copying about 20 GB,
  and BTA updates reach UCU without a re-run. Both games then share those folders: UCU writes mod logs and settings
  into the BTA install, and a mod turned off in one is off in the other. `Link BTA (copy).cmd` copies as before, and
  re-running either switches an install. Contributed by gkirkpatrick.
- **Link BTA on Linux and Steam Deck.** `link-bta.sh` in `ModSupport` does the same under Proton: it links BTA's mod
  folders with symbolic links (or copies them with `--copy`) and tells you the Steam launch option the mod loader
  needs. On our Linux test PC the mods load through the links, but BTA on UCU under Proton does not yet reach the
  main menu; we are looking into it.
- **BattleTech Advanced: fast preloading** ([issue #4](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/4)). With
  CustomPrewarm's caching turned on, the first start failed to write the cache and turned caching off again. The mod
  needs a small piece of .NET that the new engine does not ship. The mod loader now supplies it, so the cache is
  written once and later starts read it. In our test with BTA (Core 20.3), a save loaded in about
  25 seconds with the cache, against 62.5 seconds without. Reported, with the fix, by gkirkpatrick.
- **BattleTech Advanced: fast preloading with BTA's backgrounds** ([issue #5](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/5)).
  CustomPrewarm's cache build also stopped on BTA's career backgrounds, on retail as well, and turned caching off. The
  mod loader now works around that mod bug, so BTA can use the cache. Caching stays off unless you or BTA turn it on;
  if it already turned itself off, set `UseFastPreloading` back to `true`. Reported, with the fix, by gkirkpatrick.

## 2.1.1-2B

- **Menu and billboard videos on Linux and Steam Deck.** The main menu's background video and the nine Urban Warfare
  billboard screens now use the VP8/WebM video format instead of H.264, which Proton plays as colour bars. Under
  Proton the main-menu video now plays. The opening cinematic uses a different format and already played under
  Proton. Windows players get the same clips; they are encoded at the originals' size and quality, so the install
  does not grow.
- **Russian text.** With the game set to Russian, menus showed a box for every Cyrillic letter, because the Russian
  fonts the game switches to were missing. Retail's five Russian fonts are back, so Russian menus and popups read
  properly again.
- **BattleTech Advanced: ship menus after loading a save** ([issue #3](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/3)). With BTA linked, some saves arrived on the ship with the
  menu buttons doing nothing. A mod BTA uses loads pilot portraits in a way the 2018 engine allowed and the new one
  refuses, so those portraits never loaded and the ship screens stopped setting up. The mod loader now lets those
  portraits load, and the menus work. Installing this version updates the loader; BTA does not need linking again.

## 2.1.0-2B (BT-UCU Beta 2)

Changes in version **2.1.0-2B** of the BattleTech: Unofficial Community Update (UCU)

- **Mod support is built in more explicitly.** The installer has a *Mod support* box, ticked by default, that puts the ModTek loader
  beside `BattleTech.exe`. Put ModTek and your mods in a `Mods` folder there and they load; with no `Mods` folder the
  game starts as before. The loader's files also come in the install's `ModSupport` folder, with Doorstop's license.
- **BattleTech Advanced.** BTA's own installer needs retail BattleTech, so `Link BTA.cmd`, in the install's `ModSupport` folder, copies the mods and saves from
  a BTA install you already have. This is a helper -- it's not required and you can manually move everything over.
- **Memory in long sessions.** We've taken a first pass at the famous 'memory leak'. One cause was that, when a battle ended, the game kept that whole battle in memory,
  including its map's terrain and encounter grids, because a few shared objects (lance and spawn-point references,
  and the battle's dialogue and conversations) still pointed back at it. Each different contract you played added
  about 80 MB that was never released, so a long session kept growing. The battle is now released when it ends. In
  our tests, memory kept per contract fell from about 100 MB to about 27 MB, and seeded test battles play out exactly
  as before. A separate, gradual increase in memory usage shows up on both the 2018 game and UCU; we are
  still looking into it.
- **Faster star map filters.** On the Navigation screen, picking a biome, store or difficulty filter highlights the
  matching star systems. To find each system's star on the map, the retail game searched the whole map from the start,
  once for every system, and repeated that 5 to 13 times per click. The work grew with the square of the map's size:
  barely noticeable on the stock map's 219 systems, but on a modded map the size of BattleTech Advanced's (about 3,300
  systems) each pass took about 175 ms, so every filter click froze the screen for one to two seconds. The game now
  keeps an index from each system to its star, so a lookup is immediate. On the stock map a filter change went from
  8-41 ms to 3-27 ms; the rest is drawing the highlights, which is unchanged.
- **Saving could stop for a whole session.** Now and then, a save never finished: the save icon stayed up and every
  later save, autosaves included, was quietly skipped until you quit the game. Earlier saves were safe. The game
  writes saves to Steam Cloud in the background, and Steam's reply could arrive before the game was ready for it and be
  lost; the game then waited for it forever. The game is now ready for each reply before it asks Steam. UCU 2.0.0-1B
  has the same problem.
- **A new career keeps its company name.** In the 2018 game, a new Career's first save could be written before the
  company got its name and crest, so continuing from that save brought back the default "Mason's Marauders" and the
  default crest. The first save now holds your "{callsign}'s Marauders" with your career's crest and colours. A career
  that has already reloaded as "Mason's Marauders" keeps that name, because the fix only changes new career starts; you
  can rename the company and change its crest in the Captain's Quarters, as in the 2018 game (in co-op, only the host
  can).
- **Save backup.** BATTLETECH and UCU share one Steam cloud folder for saves and settings. After it installs or
  updates, the installer copies that folder once for each Steam account to `Documents\BattleTech UCU save backup`, with
  a README on putting it back. Steam's folder is only read.
- **Co-op join refused over a version difference.** The message now names both releases: "Game version mismatch:
  host <version>, client <version>. Both players need the same version." Two builds of the same version no
  longer join each other. The host sees a PLAYER COULDN'T JOIN notice in the Multiplayer panel, or a line in the
  Argo's activity feed while the panel is closed.
- **Crew in co-op story scenes.** When a guest replays one of the host's crew conversations, the Argo's rooms show
  the crew the host had at that moment, not crew from a later point in the story.
- **Direct Address takes IP addresses.** In Join Career, the Direct Address box dropped "." and ":", so a typed IP
  address or port never reached the host; only a host name worked. It now takes an address, with or without :port.
  (Also in 2.0.0-1B.)
- **Leaving an Ironman host.** A guest in an Ironman host's career can leave or quit from Game Options; before, both
  buttons stayed greyed outside combat.
- **Co-op desyncs are logged.** When the players' battles drift apart, the host's `Player.log` names the first unit
  whose state differs and the round it happened in. Include it when you report a co-op battle going wrong. The check
  never changes play.

## 2.0.0-1B

Changes in version **2.0.0-1B** of the BattleTech: Unofficial Community Update (UCU), its first Beta build, from the final Alpha, 2.0.0-10A (see below for the complete list of changes between retail and the Alpha line).

- **Multiplayer text.** goes through the game's localization, so it can be translated. English reads the same as before.
- **Fallback shaders are logged.** A short while after each scene loads, `Player.log` names any object drawing with a missing
  or unsupported shader. Include it when you report something drawn wrong.
- **Chat and Settings.** The co-op chat sits below an open Settings menu or the host's Multiplayer panel, so its title no
  longer covers the KEYBINDINGS tab on wide screens or a guest's permission boxes.
- **Game version for mods.** The game reports retail's version, 1.9.1, again, so a mod that names 1.9 or 1.9.1 as its
  game version loads as it does on retail, and retail no longer reads new saves as from a newer build. UCU's own
  version, 2.0.0, is in `VersionInfo.PortVersion`; the main menu and multiplayer use it. Saves from earlier port builds
  still load in UCU.
- **Crew conversations in co-op.** Guests now see the host's crew conversations and story cinematics, replayed on their
  own screen at their own pace. A guest with the Decisions permission can pick replies (as can the host). A guest busy elsewhere sees the
  scene from the start once free, then returns to where it was. Each player skips a cinematic alone; crew chats show
  the line only.
- **New crew in co-op.** When the host's story brings in a new crew member, guests now see them in the Argo's rooms
  too, and crew conversations no longer point the camera at someone who isn't there.
- **Depth-of-field log warning.** Conversations no longer fill the log with an `R8_SRGB` warning every frame. The
  blur looks the same.
- **Paradox analytics.** reports name the game as UCU and its version,
  for example `UCU-2.0.0-1B`, so they can't be mistaken for retail's.
  The game sends only the reports Paradox's server accepts, the session start and the hardware summary; Paradox was rejecting everything else in the retail build, so we just don't send it.
- **Title screen.** Added (Unofficial Community Update) to the version display.

## 2.0.0-10A

What versions **2.0.0-1A** through **2.0.0-10A** of BattleTech UCU added and changed from retail *BATTLETECH* 1.9.1 (build 686R).

## New

### Campaign multiplayer

All of Campaign or Career mode can be shared with up to 3 other players. The host owns the game (Argo) state and clients receive save
snapshots, while combat keeps HBS's deterministic command model.

- **Sessions.** Player cap, password challenge, compatibility check, host approval, kick and ban. Permissions, bans and Always allow are kept per campaign, outside the save. Direct connect via IP can be probed and joined. A kicked or banned client stops reconnecting.
- **Joining.** A client  joins a running campaign and receives a snapshot, then stays in step through new snapshots at
  each time stop, with a day and funds tick between them.
- **DLC.** The host's DLC covers every guest. A guest who owns fewer DLCs, or none, can join and play the host's DLC
  content for the session, and is back to their own DLCs on leaving.
- **Argo.** Every client sees the host's Argo. A client can act only on the screens the host permits.
- **Screens.** MULTIPLAYER in the main menu's Career and Campaign flyouts opens Join Career or Join Campaign, a mode of the Skirmish browser
with skirmish-only settings pruned. MULTIPLAYER in the Argo's options opens a panel where the host opens the campaign,
  answers requests, sets seven permissions per player, and kicks or bans; a client sees it read-only. A player with no profile picks a
  callsign first. The Argo shows a Host Multiplayer or Guest Multiplayer tag under the career score (under the company
  name outside a career); the host's tooltip lists connected guests and a guest's lists their grants.
- **Co-op combat.** Per-unit control, host-ordered commands, AI on the host only, and a client that owns no unit can watch.
  Another player's portraits are dimmed and carry their name.
- **Contracts.** A host takes joined clients into a real contract. A client with no slot observes, a client that drops leaves
  its units with the host, and the host alone applies rewards before one snapshot returns everyone to the Argo. Joins are refused
  while a contract runs.
- **Mission setup and chat.** The host assigns each lance slot to a player on the retail lance screen. Each player readies,
  and Deploy stays off, with the reason shown, until all have. A changed 'Mech, pilot or owner takes back that player's ready. A
  client sees the contract, lance and owners before launch, then the host's results in an after-action view. Every player can chat
  on the Argo, in mission setup and in combat. Team-wide Reserve and Done-with-all are hidden in co-op. The chat can be moved and
  resized, and no longer blocks clicks on the screen behind it.
- **Rejoin.** A client that drops mid-mission can come back and finish the contract. Only players on the roster from contract
  accept are let back in, and their slots and units are restored.
- **Resync.** A peer whose combat state drifts from the host's is resynced from the host, up to three times per contract,
  before falling back to retail's desync. A host waiting on a rejoiner always gives up in the end and takes back the slots.
- **Save Snapshots.** Argo snapshots wait until a contract ends, and are compressed (about 42% smaller).
- **Stray shots.** Stray shots stay on in co-op, and the host now resolves every missed shot, so peers can't disagree about a
  secondary hit. Single player and Skirmish keep retail's path.
- **Mid-battle saves.** The host can save during a co-op mission and reload it later. The session reopens, and players from the
  roster rejoin into their slots; an absent player's slots go to the host after 180 seconds. With no co-op record the save loads as
  single player. The save format is unchanged.
- **Store for guests.** A client with the Store grant buys and sells. The host re-checks stock, price, funds and travel state,
  and refuses with a plain reason; of two buyers racing for the last item, one gets it and the other sees "Sold out".
- **Mech Bay for guests.** A client with the Mech Bay grant repairs, scraps, readies and stores 'Mechs, swaps bays and cancels
  work orders. The host builds every work order itself and refuses plainly. Clients can buy whole 'Mechs and pick where they go.
- **Mech Lab in co-op.** Opening a 'Mech in the Mech Lab locks it to that player. Anyone else, and anyone without the Mech Bay
  grant, sees the lab read-only with the holder's name. Parts taken from storage are claimed at once, so other labs see the lower
  count and claimed parts can't be sold. A client with the Mech Bay grant refits in their own lab; the host validates each
  refit and applies it the same way as in single player. Time and contract launch wait until every lab is closed.
- **MechWarriors for guests.** A client with the MechWarriors grant hires, dismisses, levels up and customizes pilots. The
  host checks each request against what the client saw (the applicant still listed at that price, the pilot's experience and
  skills) and refuses with a plain reason, such as "Someone else hired that MechWarrior." The commander can't be dismissed.
- **Engineering for guests.** A client with the Engineering grant buys an Argo upgrade and cancels the one in progress. The
  host checks the upgrade, its required modules, the cost shown and the funds, and the upgrade completes on the host as days pass.
- **Travel and time for guests.** A client with the Starmap grant sets a course, stops navigation, starts and pauses the
  host's clock, and accepts or aborts a flashpoint. The host plans the route itself and checks the cost and days shown.
- **Contracts and events for guests.** A client with the Contracts grant accepts a contract and launches an arrived travel
  contract; the host checks the terms and opens mission setup. Event popups show on every screen, and a client with Full Control
  answers them.
- **Permissions change live.** When the host changes a guest's permissions, the guest's screens follow at once. Anything
  the guest was confirming without the permission any more is cancelled, with one notice. A button the guest isn't permitted is
  grey from the first frame. Alliances stay the host's, and guests see what the host took as salvage.
- **Translatable text.** The multiplayer screens' text goes through the game's translation tables, as retail's own
  text does, and a guest shows the host's messages in the guest's language. Only the English text exists so far.

### Mod support

DLL mods run on stock ModTek through a small port bootstrap, on D3D11 and D3D12. We keep every existing member's name and signature so Harmony patches still land.

- Doorstop is v4.6.0. The copy ModTek ships crashes when Unity loads `d3d12.dll` by ordinal.
- The bootstrap applies three Mono 6.13 compatibility fixes and runs ModTek's assembly shim on `Assembly.LoadFile`.
- For mods built against Unity 2018, it writes a forwarded `CoreModule` copy under `Mods/.port` so `UnityEngine.Input` resolves.
- For Newtonsoft 13, it writes a copy with the three internals ModTek's merges call. Shipped DLLs stay stock.
- The game boots through retail's Main chain, which ModTek injects into. The embedded uGUI keeps retail's
  `ForceMeshUpdate(bool)`, `DeactivateInputField()` and 4-parameter `SetLayoutInputForAxis` as overloads.

### Diagnostics

- **Shader check.** Thirty seconds and two minutes after each scene loads, Player.log gets a `[ShaderFallbackCensus]`
  summary line, and one line for each object that draws with a missing or unsupported shader.

## Optimization

Each of the below optimizations passed a seeded equality check against the unpatched game. 
| Change | Measured |
|---|---|
| AI debug logs built only on request (new `aiLogCacheEnabled` setting, off by default) | Lower AI turn cost |
| `DataLoader.GetEntry` uses a dictionary | `LoadResource` 1,019/1,137 to 860/779 ms |
| `FromJSON` skips per-member reflection waste | 3,842 defs: 2,392/2,264 to 905/864 ms |
| Shader bundles stay pinned across `AutoUnloadAll` | Career load 29.1 to 17.8 s from the menu, 36 to 17.2 s in game |
| `RefreshTypedEntries` indexes addenda once | About 0.5 s per refresh |
| No scene-wide searches while no map is loaded; terrain tiles share one clip root | About 2.1 s per combat load |
| Each saved type name is looked up once | Save decode 16.4 to 8.1 s |
| Index for the tag lookup in the in-memory database | Tag SQL in Deploy 7.6 to 0.27 s |
| No camera scan while no camera exists | Camera scan in Deploy 7.8 to 0.02 s |
| Loads drop vsync, the frame rate target and low background priority, then restore them | Modded BTA career: load to the Argo 50.1 to 36.0 s, in-game reload 38.4 to 25.8 s, measured with the display unattended |
| Shader requests open at the first scene and load async; `VFX/Alpha` read once | Boot 9 s faster, combat load 3.6 s faster |
| Star map renderer lookup uses an index (2.1.0-2B; the same renderer for every system, checked on the live map) | One filter pass at 3,300 systems 175 to 0.1 ms; a biome or store change makes 5 to 13 passes |

Together, the save decode, tag lookup and camera scan changes take a modded save from 79.8 to 62.6 s and an in-game reload
from 55.4 to 45.8 s.

## Retail bugs fixed

Multiplayer:

- Direct and Online Direct share a socket, and strategies that weren't selected swallowed messages.
- A networked mortar strike lost its target positions on the wire.
- Support weapons had a null uid, so a receiver could never match the weapon.
- A forwarded artillery activation ran again, firing a second strike on receiving peers.
- A deferred `ReadString` read a recycled message and corrupted the host's settings update.
- The host's one-shot Ping could arrive before the server port was bound, and a retry reported failure too early.
- One lost datagram ended a join. The handshake now retries.
- The next team could activate while a peer's order was still running, which deadlocked whole Skirmish matches.
- A client sending an empty password hash skipped the host's password check.
- The handshake timeout fired off the main thread, leaving a client on the Argo with no message.

Elsewhere:

- Concurrent Vexe reflection builders crashed natively. They now lock the shared emitter.
- A Steam read refused during a concurrent write reported success, handing the deserializer an empty buffer. Retail tears
  246 of 256 overlapped loads; UCU delivers all 256.
- Every quit logged a CRITICAL ERROR from analytics.
- Each tree teardown leaked a culling group.
- `Shop.Purchase` lowered stock before checking funds, so a buy the company couldn't pay for still used up the item.
- The reputation with the local system owner was stored as if it were added to the last system's: 80 there and 50 here
  stored 20, so events gated on friendly standing with the owner could be refused. It is now stored as it is.
- The AI read 0 hit points for the LRM Carrier, SRM Carrier, Swiftwind and Armored Swiftwind, which have no turret, so it
  rated them as nearly dead whatever their armour. It now reads their weakest real location.
- A settings save made while another was still writing was refused, so the newer settings were lost. The newest one now waits
  its turn.
- Quitting logged "has no receiver" for every object without a quit handler.
- Closing a scene could create a new UI element manager while tearing down, leaving objects behind.
- Retail ships components and assets whose scripts were stripped, each logging a missing script. They're removed.
- Retail map data has two tree types with no prefab on a story map and antennas with no mesh on Boulder Field and The Mound,
  each logging an error on load. The trees are dropped and the antennas skipped quietly; nothing that drew changes.
- On a story map, the encounter's self-check counted buildings inside its own area twice and logged an error.
- Rebuilding a map's water edge left the old obstruction logic alive for a frame, so it was registered twice.
- Urban Warfare's opening conversation on New Jakobstad handed its music cue to the holo screen instead of the audio player, so
  the music never started and an error was logged. The music now plays, and the holo screen shows the same image as before.
- On Itrom's Restoration map, one artillery area was a copy of the other with the same six target point IDs, so each load
  logged twelve duplicate-ID errors. The copy's points have their own IDs now; both areas keep their six points.
- Quitting, or leaving combat, while a sound effect was still playing, such as a building collapse, logged a null-reference
  error from the audio shutdown. The sound's end callback no longer reaches for the game or the sound after they're gone.
- Quitting from combat could log a null-reference error from the fog of war, when its view was torn down before the
  objects that reveal it. Those objects now skip the view once it's gone.
- A joystick, throttle or pedal resting off-centre walked the menu selection, so an open dropdown showed a second highlight
  climbing from the hovered row to the top. Joystick axes no longer drive UI navigation.
- The main menu kept its intro-end handler after it closed, so an intro that ended later could run it on the closed
  menu's video player.
- **Encounter boundary.** Retail's boundary mask is all-opaque, so its distance field never spread. The fog now draws a gold
  dashed band.

## Changed from retail

- **Services.** Sift, AWS and ServiceStack callers are off, and so were analytics until 2.0.0-1B turned them back on. Paradox account sign-in is retail's. `S3Manager` is an offline shim with the same
  API, and the four AWSSDK DLLs are gone. Changing the callsign saves it locally instead of waiting on ComStar.
- **Version.** Up to 2.0.0-10A (2.0.0-1B reports retail's 1.9.1 again; see above), retail 1.9.1 saves read as older, so an Ironman save is backed up on load. New saves carry 2.0.0-10A. Multiplayer no
  longer matches retail clients. The mod-loader cache re-keys once. The unused `VersionInfo.CURRENT_VERSION_NUMBER` still says 1.9.1.
- **Graphics API.** D3D11 is the default, as in retail, and D3D12 is supported, modded and unmodded. Graphics jobs are off.
- **Third-party code.** Newtonsoft 13, current DOTween, the Steamworks.NET package, SVG Importer 2.0 and SQLite 3.54.1 (retail
  ships 3.16.2; game-data queries return the same results in the same order). InControl, Lidgren,
  Harmony 1.2, NGettext, Ionic.Zip, Dapper and protobuf-net stay as retail binaries.
- **Audio and video.** Retail's Wwise 2016.2.2 and Bink 1.300n runtimes with retail banks and movies, with no transcoding.
- **Developer mode.** The main menu's SIM GAME and DEBUG buttons depend on `DebugBridge.testToolsEnabled`: on in the Editor and
  development builds, off in release.
- **Editor only.** Saves go to `EditorCloud` and achievements to a log, so the Editor can't touch a developer's Steam data.

## Required technical changes

These keep retail's behaviour where retail's code or data doesn't work as shipped on Unity 6.

### Code and compiler

- Replaces 2018 Unity API calls, with an exact `GetInstanceID` helper. `BTLight.CompareTo` keeps the real call because a
  ModTek injector patches it.
- Updates HBS's TextMeshPro and uGUI wrappers for current packages.
- Drops a duplicate `AssemblyVersion`.
- Removes a `GetControlID` call that threw outside `OnGUI` and stopped the debug console loading its history.
- **Assemblies.** HBS code compiles into `Assembly-CSharp` and `Assembly-CSharp-firstpass`, the names retail's bundles reference.
  The firstpass tree is under `Plugins/HBS/`, `allowUnsafeCode` is on for Bink, and the language version is C# 12.

### Saves and serialization

- Maps type names so retail saves load.
- Skips a serializer candidate that throws `TypeLoadException`, because `TouchPhase` moved with no forwarder.
- Restores retail's unlimited JSON `MaxDepth`, which Newtonsoft 13 caps at 64.

### Textures and data

- Rounds DXT textures up to a multiple of 4, which Unity 6 requires, and a failed request no longer blocks the queue behind
  it (this had hung Campaign START).
- Applies the same limit to sprites loaded from disk: decoded as RGBA32, recompressed to DXT5 only when aligned.
- **Texture flags.** 4,827 textures use retail's sampling flags. 1,783 ripped textures had the alpha-is-transparency
  flag on, which painted window colour over the facade strips of urban office blocks; it is off, as built textures have none.
  2,664 textures were built uncompressed, which more than doubled the texture data; they now use the compressed format retail ships.
  619 more were built as BC7 where retail ships DXT1, DXT5 or Alpha8; they now use retail's format too.
  Six textures (the Leopard's hub and three rocks) were capped at half retail's resolution; they're full size again.
- **HDR textures.** 108 textures that retail stores as half-float or BC6H were extracted as 8-bit. They're restored at retail's
  format: the sky LUTs no longer draw contour bands on the loading-screen planet, lens flares no longer clip, and urban
  buildings collapse in smooth steps instead of jumps.
- **Encounter logic.** Stored inside the map scenes, as retail does. All 85 maps read back equal to the source.
- **Meshes.** Re-saved at version 12, which ends a warning on every load, and 491 wrong bone hashes restored. Geometry is unchanged.
- **Dangling assets.** The six attack direction arc meshes are staged, and all eight lunar terrain layers name real textures.
  Twelve biome assets named drop-pod effects and road materials the rip didn't have; they now name retail's, so the falling drop
  pod shows again. Five moods (Martian dust storm, jungle monsoon and allergy season, and two Restoration missions) named
  camera weather effects that weren't staged, so those moods played without their dust, rain or pollen; the effects are staged now.

### UI and scenes

- Guards `HBS_InputField.UpdateLabel` against re-entry, which overflowed the stack in character creation.
- Replaces a `foreach` that invalidated the in-world manager on the first `CombatHUD.Init`.
- `ElementManager` no longer throws when `UnityGameInstance` is already gone.
- `SVGImage` with a null mesh draws nothing instead of throwing.
- Keeps HBS's additions (`fillAmount`, `SVGCamera`) on SVG Importer 2.0, which is used through a pinned public fork. The fork
  also fixes `SVGImage` with no canvas, which drew blue boxes and green bands on the career HUD.
- **Animators.** `ArgoController` and the crew controllers have their `StateMachineBehaviour` lists restored, so travel ends and the
  crew vary their idles.
- **Star map.** The 21 VFX prefabs behind `StarPrototype` are staged, which ends an exception when a flashpoint is available.
- **Selectables.** Unity 6's default Selected colour replaced retail's highlight. Fixed in 14 prefabs.
- **Prefab references.** Retail references restored where they named nothing in UCU.
- **uGUI package.** The game camera, the movement reticle and the quality settings list still named Unity 2018's UI DLL, which
  a player build can't find. They now name the uGUI package.
- **Script references.** 747 SVG documents and eight Raw Cliffsides dialog images named script GUIDs from the rip. They're
  rebound to UCU's SVG Importer.
- **Ellipsis.** Unity 6's TextMeshPro looked the ellipsis up only in the bold or italic font slot, which BattleTech's fonts leave
  empty, so bold text cut off without one. It falls back to the regular weight, as retail did.
- **Credits.** Each slide was loaded three times, so the slideshow showed every slide three times at a third of retail's pace.
  It shows retail's 152 slides at retail's pace.
  The BATTLETECH, Urban Warfare and Heavy Metal title logos named missing Sprites, which threw four errors; they show retail's art.
- **Wide screens.** The main menu and popup canvases scale with Expand, as retail's do, so 21:9 and 32:9 screens keep the full UI.
- **Startup logos.** Retail's three splash logos play at startup again.
- **Shutdown.** `OnGameShutdown` is added after `UnityGameInstance`, as retail's `Main.unity` does.

### Networking and platform

- The external IP lookup uses HTTPS, because Unity 6 refuses plain HTTP.
- Two achievement call sites rewritten for the Steamworks.NET package.
- Wwise shuts down cleanly when the Editor quits.
- In the Editor, closing a map scene no longer calls `Destroy` outside Play: the mood's sky sphere and the post-processing stack are only destroyed in Play.
- On D3D12, Bink is handed the video's own texture, because the back buffer has no resource behind it.

### Rendering

- **Pipeline.** Built-in Render Pipeline with Linear colour space, retail's configuration, so HBS's renderer runs unchanged.
- **Shaders.** Unity 6 can't load 2018 shader bytecode, so HBS shaders are rebuilt as source and checked against retail's bytecode
  (`tools/shader-recovery/`). Those not yet recovered, including the mech shaders, are served from retail's `shaders`
  bundle through a binder.
- **Compute shaders.** Retail's bundle has no usable kernels on Unity 6, so an overlay bundle replaces it.
- **Variants.** Player builds keep only the keyword sets retail shipped, instead of 17x to 121x as many.
- **Shaders found by name.** SVG Importer and TextMeshPro shaders are Always Included. `Hidden/BT-VFX-Background`,
  `Hidden/BT-ExplosionFlare` and `UI/BT-ColorSwatch` are recovered, ending exceptions on artillery, strikes and Company Customization.
  `SaveShadowParams` asks `Shader.Find` for the right name.
- **Bundle-only materials.** A player build drops the data of materials whose shader exists only in a bundle, leaving metallic paint
  black and the Argo dark. Generated `RetailMaterialData` assets restore it.
- **Decals.** Terrain and road decal materials named a copy of HBS's decal shader with no instanced variant, and Unity 6
  dropped their draws without a log line. They now use the recovered shader, so retail's dust, snow and road markings draw.
- **Realtime GI.** Unity 6's Enlighten couldn't bake the maps at retail's settings, so each battle map's bake is rebuilt from
  retail's own layout: the terrain and the props retail baked, merged into retail's systems. Each prop's ripped pieces are welded
  back into one mesh and kept as a hidden GI proxy with its own material, so the lighting data stays near retail's size and the
  props give Enlighten their colour. The terrain does the same through retail's recovered FarPass shader. At load, each visible
  prop takes its proxy's place in the GI atlas, and its static-batched mesh carries the matching coordinates, so props draw from
  realtime GI as retail's do instead of from light probes. Only maps without live probes get the mood's ambient probe as a fill.
  The proxies sit on their own layer, which no camera draws, so they stay off the loading screen and out of shadows.

