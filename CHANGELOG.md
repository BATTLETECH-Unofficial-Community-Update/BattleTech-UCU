# Changelog

The latest release is [3.3.8-4B](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases/tag/v3.3.8-4B).

## 3.3.8-4B (BTUCU 3.3.8 Beta 4)

- [UCU Bugfix] **Autocannon tracers now start at the gun that fired them.** Some were drawn from the spot where an earlier shot had landed, so the fire seemed to come from behind or from the side. This also covers Custom Ammo Categories' anti-missile autocannons. ([issue #229](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/229))
- [UCU Bugfix] **Movement dots and the outlines around 'Mechs no longer shake slightly.** This happened with upscaling or TAA turned on. The Low and Medium presets turn upscaling on. ([issue #238](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/238))
- [Mod Support] **In BTA, reinforcements on a countdown now still arrive after you load a battle that you saved during it.** The same goes for a co-op guest whose game reloads. Saves made before this update can't get their reinforcements back.
- [Multiplayer] In co-op, shots that miss their target and hit something else now do their damage in the same order on both PCs. Both PCs also keep each unit's weapons in the same order. Either difference could make a battle resync.

## 3.3.7-4B (BTUCU 3.3.7 Beta 4)

- [UCU Bugfix] **Destroyed city buildings break apart and fall again.** Since 3.0, a destroyed building stood there whole for about 12 seconds and then vanished. ([issue #233](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/233))
- [UCU Bugfix] **Trees, hedges and shrubs should no longer have dark patches that come and go as you move the camera.** Linux with Proton fix - report if you still see it. ([issue #223](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/223))
- [Multiplayer] In co-op, the chat window now minimizes while a movie plays and opens again afterwards.
- [Mod Support] **The Star Map opens again after you set a course or visit another room with BattletechPerformanceFix's DisableSimAnimations turned on.** ([issue #237](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/237))
- [Multiplayer] **In co-op, both players now get the same hits and damage when something stands between the shooter and its target.** The two games could disagree about the cover, most often after a guest's game had reloaded, and the battle then had to resync. ([issue #234](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/234))
- [Multiplayer] **In BTA co-op, mines no longer damage an enemy on the guest's PC only.** This happened when an enemy made a short move through a minefield, and the battle then had to resync. ([issue #235](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/235), [issue #236](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/236))
- [Multiplayer] **BTA co-op battles should need to resync less often.** Both PCs now take ammo from the same bin, also after a guest's game has reloaded, and wait for the last order to finish before the next unit's turn. They also agree on which parts of a 'Mech are protected behind cover.
- [Multiplayer] **With mods that use Mission Control, your lance no longer starts in a different place on the guest's PC.** This could happen when one of you had already played a co-op battle since starting the game and the other hadn't. ([issue #232](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/232))
- [Multiplayer] **Guests on slower PCs now get 5 minutes to load when they rejoin a battle or it resyncs, instead of 2.** With large mod packs such as BTA, a guest could be dropped while still loading, every time they tried. ([issue #236](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/236))

## 3.3.6-4B (BTUCU 3.3.6 Beta 4)

- [New Feature] **The Barracks list now stays where you were after you upgrade a MechWarrior.** It used to jump back to the top each time. ([issue #220](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/220))
- [Multiplayer] **In BTA co-op, the Mech Lab no longer shows more equipment than you have in storage.** The numbers went up each time someone opened the Mech Lab or moved a part, but your storage itself was always right. ([issue #224](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/224), [issue #225](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/225))
- [Multiplayer] **In BTA co-op, the host's game no longer refuses a guest's Mech Lab changes with "The refit moves a component from where it is not".** Closing and reopening the Mech Lab didn't help. ([issue #225](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/225))
- [Multiplayer] **In BTA co-op, reinforcements no longer get a different initiative for each player.** This could happen when one PC was slower to bring them into the battle, and the battle then had to resync. ([issue #226](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/226))
- [Multiplayer] **When you load another save while a guest is waiting to join, your game should no longer log a string of errors.** The guest now gets the campaign once, after your save has loaded. ([issue #228](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/228))
- [Mod Support] **Fires, minefields, smoke and burned-down woods are still there after you load a save made during a mission.** This applies to mod packs with Custom Ammo Categories, such as BTA. Saves made before this update can't bring them back. ([issue #221](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/221))
- [Launcher] **If UCU replaced the original game, Mod Options no longer shows an error when you open it before your first Play.** It now lists the mods it can read and tells you to press Play first to link the rest. ([issue #222](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/222))
- [Launcher] **If you replace the original game a second time, the launcher now finds the mods that came with it.** When Original mods already held a mod pack, the new one went into a folder called Mods 2, and the launcher kept using the old pack. It now gets a folder with its own name, and the older pack stays where it is. If you already have a Mods 2 folder, press Find modpacks on the Mods tab on Windows, or choose the folder yourself on Mac and Linux.
- [Launcher] **New installs now go into a folder called BATTLETECH-UCU instead of BATTLETECH-UCU-U7.** If you already have UCU 3.x, it stays where it is. If UCU 2.x is in that folder, the launcher asks before it replaces it.

## 3.3.5-4B (BTUCU 3.3.5 Beta 4)

- [New Feature] **UCU can now take the place of the original BATTLETECH, so you only need one copy of the game on your disk.** When you install UCU, choose Replace in the launcher. If you already have UCU 3.x in its own folder, you can switch on the Tools tab. Your saves stay. Your original game's mods move to a folder called Original mods, which you can link on the Mods tab. Don't run Steam's or GOG's file check afterwards, because it puts the original files back over UCU. To go back, use the Tools tab. Steam then downloads the original files again; on GOG, use Verify / Repair in GOG Galaxy. Preserve, which leaves the original game alone, is still the default.
- [Mod Support] **If you replaced the original game, the launcher can prepare it for a mod pack's own installer, such as BTA's.** On Windows and Linux, choose Prepare for a mod pack update on the Mods tab. This puts the original game's program and mods back in place. Run the pack's installer on that folder, then choose Finish the mod pack update in the launcher. We haven't tried this with BTA's installer yet.
- [Multiplayer] **Co-op battles no longer stop when a 'Mech ends its turn in the fire of a Concrete Jungle explosion.** This happened with Custom Ammo Categories if the guest's game had reloaded while the fire was burning. ([issue #215](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/215))

## 3.3.4-4B (BTUCU 3.3.4 Beta 4)

- [Multiplayer] **Concrete Jungle ambushes should no longer break co-op battles.** A resync after an ambush could repeat until the guest lost the connection, and the next turn could start during an ambush and stop the battle. Turns now wait until the ambush is over, and after a resync or rejoin the battle may take up to one turn longer to reload. With Custom Ammo Categories, the battle can still stop if the guest's game reloads while the fire from an explosive ambush is burning and one of their 'Mechs ends its turn in it. ([issue #215](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/215))
- [Multiplayer] **In co-op battles, sensor contact now ends at normal sensor range.** The original game lets you keep a contact for another 50 m, but the two players' games could then disagree about who still had it. Single player keeps the extra 50 m.
- [Retail Bugfix] **A battle goes back to free movement once nobody can see an enemy any more.** The enemy side could keep an old sensor contact after a unit changed teams, or with mods that add units during a battle, even when those units were already destroyed. ([issue #215](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/215))
- [Multiplayer] **More of the random rolls that mods make should now match for all players.** This adds to the weapon jam fix in 3.3.3-4B, which covers playing a single-player battle and then a co-op battle without restarting the game. ([issue #217](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/217))
- [Retail Bugfix] **The game no longer freezes when it picks a reward and none of the possible items are installed.** You now get an empty rewards window and can continue. This could happen with mods whose reward lists name items from another mod. ([issue #218](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/218))
- [Mod Support] **The game no longer crashes when PanicSystem, which BTA includes, runs into an error during a battle.** This could happen when an enemy panicked and ejected just after you loaded a save made during a battle. It may be the crash in [issue #219](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/219).
- [Launcher] **On Windows, the launcher now tells you when an antivirus is probably blocking a ModTek file, and how to fix it.** It used to show only the error. The antivirus may still block the file. ([issue #213](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/213))

## 3.3.3-4B (BTUCU 3.3.3 Beta 4)

- [Multiplayer] **Guests can now save 'Mech paint.** The Save button was greyed out for everyone but the host. Guests the host allows into the Mech Bay can now paint 'Mechs, one at a time or all at once, and the other players see the new paint too.
- [Multiplayer] **Players on your local network can find your game before you load a campaign.** When you host a party from the main menu, it now shows in their list of games as "Waiting for the host to load". They can pick it right away and will join once you load.
- [Multiplayer] **In co-op with Concrete Jungle, ambushes no longer bring different units for each player.** The host could be fighting a Commando while the guest saw an UrbanMech, and the battle then had to resync. If a battle resyncs for another reason after an ambush, it can still need to resync again. ([issue #215](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/215))
- [UCU Bugfix] **With mods such as Mission Control, reinforcements no longer face the wrong way after you load a save made during a battle.** In co-op this could also happen to one player after a resync, which then caused another resync. ([issue #216](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/216))
- [Multiplayer] **In BTA co-op, a weapon should no longer jam for one player but not the other.** We found one way this could happen: playing a single-player battle and then a co-op battle without restarting the game. ([issue #217](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/217))
- [Multiplayer] The "Waiting for" text on the button in co-op conversations now fits, even with a long player name.
- [UCU Bugfix] **Multi-Target's A, B and C are no longer hidden behind the target panel.** This happened when the target was high on the screen.
- [Launcher] **If a ModTek update stops halfway, the launcher now finishes it when you press Play.** If you start the game without the launcher, it stops and tells you what to do. A half-finished update could leave two versions of ModTek mixed together, and mods then failed to load. ([issue #212](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/212))

## 3.3.2-4B (BTUCU 3.3.2 Beta 4)

- [Multiplayer] **Pilot training in the Barracks now reaches the other players right away.** When the host trained or customized a MechWarrior, guests only saw it after the host changed rooms. In BTA, a guest's training never reached the host at all; now it does, with the abilities they picked. Only the host can retrain a MechWarrior in BTA. ([issue #208](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/208))
- [UCU Bugfix] **On Macs, small black blocks should no longer flash on rocks.** One bad pixel in the reflections could be blurred into a block for a single frame, most often while zooming. If you still see it, turn Reflections off and tell us whether that stops it. ([issue #210](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/210))
- [Mod Support] **Battle saves with Battle Armor squads in BTA should no longer get stuck loading.** If a mod had added a unit during the battle, such as a squad you called in or one the enemy brought, loading the save could wait forever. The saves themselves were fine, and ones that got stuck this way should load again. ([issue #209](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/209), [issue #211](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/211))
- [Mod Support] **Large mod packs start faster.** ModTek 5.0.25 (included with this release) does less work at each start, most of all once a pack has been started before.

## 3.3.1-4B (BTUCU 3.3.1 Beta 4)

This update makes save files much smaller, most of all with big modpacks.

- [New Feature] **Save files are much smaller and multiplayer is smoother.** A BTA career save went from 10.9 MB to 0.29 MB, and one without mods from 0.39 MB to 0.045 MB. The original game writes the same star system data into a save over and over; UCU now writes it once. Old saves still load and no data is left out, but retail cannot load a UCU save anymore unless you check a box in the save popup to create a compatible save. 
- [Multiplayer] **Co-op syncs send much less data.** Outside of battle, co-op sends game state similar to how saves work, and they now use the new save format. This should make co-op much more responsive while on the Argo.
- [Official Mods] **A new optional mod, Retail ECM Tweak, makes the base game's ECM last longer against the AI.** In the retail game, the ECM field was heavily nerfed such that the first enemy to walk into an ECM field exposed your entire lance and the ECM carrier a round later. With UCU-RetailECMTweak, each unit can stay hidden for a round longer, and the AI is less eager to run in. Enemy units with ECM get the extra round too. It covers the Raven, the Cataphract CTF-0X and any 'Mech you fit with ECM. If another mod changes ECM (e.g. BTA), this mod is dormant.
- [Mod Support] **Battles should no longer freeze when you select a unit with Custom Ammo Categories, as in BTA.** The mod could keep refreshing the weapon panel without end. ([issue #207](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/207))
- [Mod Support] **BTSimpleMechAssembly follows its assembly rules again.** The mod couldn't read them on UCU 3.x, so BEX:T vehicles and 'Mechs that shouldn't share parts with other variants could do so. The fix is in ModTek 5.0.24 (included with this release). ([issue #205](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/205))
- [Launcher] **On Windows and Proton, the launcher now finds a new version that comes out while it's open.** It doesn't have to be restarted to find an update. Update should also no longer hang if you press it while the launcher is still checking your install folder. ([issue #206](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/206))

## 3.3.0-4B (BTUCU 3.3.0 Beta 4)

QoL improvements for multiplayer and additional lighting tweaks as UCU approaches a stable release.

- [Multiplayer] **The host no longer has to assign 'Mechs to players again before every drop.** The lance screen now starts with the assignments from your last drop, and the host can still change them.
- [Multiplayer] **Co-op battles with Custom Ammo Categories should no longer resync because an attack hit in one game and missed in the other.** The guest now takes the host's full result for each attack. ([issue #202](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/202))
- [Multiplayer] **In co-op with Custom Ammo Categories, area weapons no longer cause one resync after another.** After a first resync, the two games applied the blast damage in a different order, which could set off the next one. ([issue #203](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/203))
- [Multiplayer] **In co-op with CustomActivatableEquipment, effects such as ECM should no longer cause a resync when they differ for a moment.** UCU now corrects the difference before it compares the two games. ([issue #204](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/204))
- [Multiplayer] **After a co-op resync with the TisButAScratch mod, a pilot's earlier injuries are no longer forgotten.** The guest's game lost track of which injuries the pilot already had, so the next one could turn out differently for each player. ([issue #201](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/201))
- [Multiplayer] **After a co-op resync, critical hits should no longer destroy different parts for each player.** Crits pick a part by its place in the 'Mech's parts list, and the guest now uses the host's list. We couldn't reproduce the original report, so if it still happens, please send us a bug report from both players. ([issue #200](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/200))
- [UCU Bugfix] **Rocks and cliffs look closer to the original game.** Harsh red and green streaks on them are much weaker, and desert, jungle, lowland and Martian rocks have their fine surface detail back. ([issue #197](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/197))
- [UCU Bugfix] **On Linux and macOS, the game should now have the BATTLETECH icon.** It showed Unity's logo before.

## 3.2.13-3B (BTUCU 3.2.13 Beta 3)

This update fixes a cause of repeated resyncs in modded co-op battles, such as BTA.

- [Multiplayer] **Co-op battles with Custom Ammo Categories should no longer resync because the two games fire a unit's weapons in a different order.** The mod fires weapons in the order of your weapon panel, and that order could differ between players. With two of the same launcher, each game could then give one launcher the other's hits. Every game now uses the order of the player who controls the unit. ([issue #194](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/194))

## 3.2.12-3B (BTUCU 3.2.12 Beta 3)

This update thins out distant trees to match retail, stops ground flickering, and fixes the light in some BTA missions.

- [UCU Bugfix] **Distant trees are no longer fuller than in the original game.** UCU thickened their leaves with distance, which is probably why they looked blocky. You will see more trunks and ground between the leaves, and that is intended. ([issue #180](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/180), [issue #197](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/197))
- [UCU Bugfix] **The ground no longer flickers between light and dark as you turn the camera.** Where two ground patches overlap, UCU could swap which one was on top. ([issue #197](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/197))
- [Mod Support] **BTA missions with the mod's own weather or time of day should no longer look greenish and harsh.** UCU found no light data for them. If a mod's weather keeps the sun and sky of one from the original game, it now gets the same light. ([issue #197](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/197))
- [Launcher] **The launcher now has the UCU icon on Linux and macOS.** On Linux, a shortcut you already have gets the icon when you create it again in the launcher.

## 3.2.11-3B (BTUCU 3.2.11 Beta 3)

This update has two fixes for macOS and Linux.

- [UCU Bugfix] **On macOS, dark specks should no longer flash on the ground.** Players saw them on jungle and polar maps, even with the camera still. The likely cause is the fog effect, which could turn a single black pixel into a bad one on Macs. We couldn't test this on a Mac, so if you still see the specks, please tell us in the issue. ([issue #196](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/196))
- [Mod Support] **On macOS and Linux, mod campaigns that play a video should now continue when it ends.** Campaigns made with WarTechIIC could stop there, because UCU told the mod the wrong file name for the video. If you edited a mod's files to look for `.mp4` as a workaround, change them back to `.bk2`. ([issue #195](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/195))

## 3.2.10-3B (BTUCU 3.2.10 Beta 3)

This update fixes a false alarm that made co-op battles resync for no reason, and updates ModTek, which loads your mods.

- [Multiplayer] **Co-op battles should no longer resync just because an attack's targets are listed in a different order.** With Custom Ammo Categories, the two games could agree on every hit but list the targets in a different order. UCU mistook that for a mismatch. ([issue #193](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/193))
- [Multiplayer] **The log now shows what differs when the two games disagree about a unit.** This doesn't fix the mismatch in [issue #194](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/194), but adds logging to help diagnose the problem.
- [Mod Support] **UCU now comes with ModTek 5.0.23.** This is the first version of ModTek based on BattleHinge 0.6.0, a significant refactor made by @CptMoore. For mod authors: the file name of an injector must now end in `Injector.dll`, and ModTek no longer reads `Mods/ModTek/AssembliesOverride`.

## 3.2.9-3B (BTUCU 3.2.9 Beta 3)

This update brings back the forests beyond the map edge and lights the DropShip on the mission loading screen as in the original game. It also fixes some mod 'Mechs that stood with their upper body turned backwards, and blank slots in BTA's Mech Lab.

- [UCU Bugfix] **The forests beyond the edge of the map are back.** The hills around a map were bare in UCU. They are wooded again, as in the original game. ([issue #180](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/180))
- [UCU Bugfix] **The DropShip on the mission loading screen is lit as in the original game.** The spotlights no longer glare where they are close to the hull, the shadows are back, and the Leopard's blue trim no longer turns teal. ([issue #179](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/179))
- [Mod Support] **Some mod 'Mechs should no longer stand with their upper body turned backwards or sideways on macOS and Linux.** Their legs faced the right way, but the torso, arms and head didn't. It affected BTA's Wasp, Stinger and HBK-6S Hunchback, among others. ([issue #181](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/181))
- [Mod Adapter] **In BTA, reserved Endo-Steel and Ferro-Fibrous slots no longer turn blank in the Mech Lab.** This happened after you viewed a unit with fewer slots, such as a quad. ([issue #186](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/186))
- [Multiplayer] **In co-op with the MechAffinity mod, pilots should no longer gain the same bonus again each time a battle loads.** The two players' games then disagreed about a pilot's skills, and every resync brought the mismatch back. ([issue #184](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/184))
- [Mod Support] **A safeguard for a battle that freezes after you select a unit.** One BTA co-op player's log shows the melee row of the weapon list refreshing itself over and over. UCU now stops that and logs what caused it. We couldn't reproduce the freeze, so please send us your log if it still happens. ([issue #188](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/188))
- [Retail Bugfix] **Texts over a unit no longer get lost behind the turn banner.** A text that comes up while the banner is showing, or while you aim, now waits until you can see it.

## 3.2.8-3B (BTUCU 3.2.8 Beta 3)

This update fixes ground that visibly changed as you moved the camera, cut-off lights on the DropShip loading screen, and a battle freeze in BTA when you call in a Tank Airdrop after loading a save. The launcher's setup is also easier to follow, and it warns you when you link the wrong mod folder. 

- [UCU Bugfix] **The ground no longer changes its look in a square around the camera.** Steep slopes switched from a fine crosshatch to slabs of rock as you moved the camera. The ground near you now looks as it does in the original game, and the change farther out is gradual. ([issue #180](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/180))
- [UCU Bugfix] **Lights on the DropShip loading screen are no longer cut off along straight edges.** This left a white block at the thrusters of BTA's Union, and no engine light on parts of the Leopard. ([issue #179](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/179))
- [Mod Support] **Calling in a support unit after you load a battle save no longer freezes the battle.** In BTA, this could happen with *Tank Airdrop*: the turn never ended. Battle saves you made before this update work too. ([issue #178](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/178))
- [Launcher] **The launcher warns you when a mod pack is missing mods it needs.** This usually means you chose the pack's download folder instead of the installed one. In BTA, that led to a WarTechIIC error. ([issue #177](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/177))
- [Launcher] **The launcher asks for the Mods folder in your original BATTLETECH installation.** It won't accept UCU's own Mods folder, and it asks before using a folder with no game files beside it. You can still use a pack that you keep somewhere else.
- [Launcher] **Setup explains each choice more clearly.** If one of your original game files was modified, setup now recommends that you stop and repair the game in Steam or GOG Galaxy first. *No mod pack (Vanilla)* is now called *No external mod pack*.
- [Mod Support] **A mod can build one turret out of several parts.** Dormant in UCU unless activated by a mod.

## 3.2.7-3B (BTUCU 3.2.7 Beta 3)

This update fixes rivers and lakes that turned white in the rain, wrecks that lost their burnt look after a load, and a BTA solo duel that couldn't be saved. The rest is for mods, mostly infantry platoons.

- [UCU Bugfix] **Rivers and lakes no longer turn white in the rain.** They are dark blue again, as in the original game. On sunny days the water is also a little closer to the original, but still paler.
- [Retail Bugfix] **Destroyed vehicles and turrets stay burnt after you load a battle.** Before, their wrecks got their clean paint back.
- [Retail Bugfix] **An undamaged vehicle's structure reads full on the combat display.** The total beside the bar used to be too high, such as 45/75.
- [Mod Adapter] **In BTA, you can save during the "Life Lesson" solo duel.** Every save failed once that battle had started. ([issue #175](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/175))
- [Mod Support] **A missing or damaged asset bundle in a mod no longer stops the game from loading.** The game writes an error to the log and goes on without it.
- [Mod Support] **Infantry platoons work in battle.** You can see them, their attacks no longer hold up the battle, and the company keeps track of their losses after a co-op mission. Mods can give them their own figures. Dormant in UCU unless activated by a mod.

## 3.2.6-3B (BTUCU 3.2.6 Beta 3)

A small update. It fixes battles hanging on a Death From Above attack in BTA, and adds a desktop shortcut offer and a *Release notes* button to the launcher.

- [Mod Adapter] **In BTA, a Death From Above attack no longer hangs the battle.** The attack never started, and the battle stopped taking orders. It could happen in any modpack with CBTBehaviorsEnhanced. ([issue #174](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/174))
- [Launcher] **The launcher offers to put a shortcut on your desktop after your first install.** It asks once. Updates and repairs don't ask.
- [Launcher] **You can read the release notes while UCU installs or updates.** The new *Release notes* button opens the changelog on our website, and the install keeps going.
- [Mod Support] **A VTOL that is shot down falls to the ground.** Its wreck used to hang in the air. Dormant in UCU unless activated by a mod.

## 3.2.5-3B (BTUCU 3.2.5 Beta 3)

Mostly new hooks for mods and co-op fixes for BTA. It also fixes a crash when you switch FSR off and back on, and careers that wouldn't load after a mod update removed a star system.

- [UCU Bugfix] **Switching FSR off and back on during a battle no longer crashes the game.** We reproduced the crash and tested the fix on Windows.
- [Mod Support] **A career loads again when a mod update has removed one of its star systems.** If your company was in that system, it moves to another one nearby. 
- [Multiplayer] **From the second battle of a session on, the host waits for a guest who is still loading.** The battle no longer starts without them.
- [Multiplayer] **Co-op battles no longer get stuck on the briefing when a guest leaves or rejoins while a saved battle loads.**
- [Multiplayer] **A guest whose host leaves goes back to the main menu.** A guest who was still waiting for the campaign could be left on "Receiving the campaign...".
- [Multiplayer] **The guest's pilots keep their portraits after a resync.**
- [Mod Adapter] **In BTA co-op, battle armor calls and strafes work for both players.** BA drops and strafing are now correctly synced between clients.
- [Mod Adapter] **In BTA co-op, an emergency vent ends the turn in both games, and calling battle armor or a strafe costs its Resolve once.** The other player's game used to charge it twice.
- [Mod Support] **A pilot who ejected can crew another 'Mech without it counting as destroyed.** Dormant in UCU unless activated by a mod.
- [Mod Support] **Battle armor squads can jump on high ground.** A squad standing higher up than its jump distance had nowhere to land. Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can count vehicles, fighters and battle armor toward a full lance, and stop a drop with a message of their own.** Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can set their own rules for removing and installing parts in the Mech Lab, and refuse a refit.** Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can play voice lines from `.ogg` and `.wav` files.** On macOS and Linux, UCU also has new support for sound banks with PCM or ADPCM audio, which no mod has tested yet. Dormant in UCU unless activated by a mod.
- [Mod Support] **In co-op, a mod's ship call starts as soon as you confirm it.** It used to wait for the next order. Dormant in UCU unless activated by a mod.
- [Mod Support] **An enemy lance that a mod has cut off from communications no longer wakes up when another lance sees you.** Dormant in UCU unless activated by a mod.

## 3.2.4-3B (BTUCU 3.2.4 Beta 3) - Merry Christmas!

Fixes the mouse cursor blinking while a controller is plugged in, allied vehicles repeating their moves in BTA night battles, and finished battles staying in memory in modded games. Also fixes several co-op faults.

- [UCU Bugfix] **The mouse cursor no longer blinks while a controller is plugged in.**  Now only a button or a firm push of a stick switches to the controller.
- [New Feature] **Controller support can be turned off.** Untick *Controller* under *Settings > Gameplay*, and the game ignores every controller. 
- [Mod Support] **In BTA, allied vehicles no longer repeat the same move on dark maps until the AI runs out of time.** An error in reading the camera's settings for night vision kept their move from counting. It could happen in any modpack with LowVisibility.
- [Mod Support] **In modded games, finished battles no longer leave their map data in memory.** In our BTA test, the maps of three out of four finished battles stayed loaded, so memory use grew with each contract. Now none do. Some mods still hold on to a little data from past battles.
- [Multiplayer] **Both players start each round with the same units on the map.** When a mod brought in units at the start of a round, the two games could disagree about the turn order, and the guest had to reload the battle.
- [Multiplayer] **Missed support weapons in melee and death-from-above attacks hit the same thing for both players.** The guest's game now waits for the host's result.
- [Multiplayer] **A Mech Bay pop-up only acts on the 'Mech it names.** If a guest changed the bays while the host had a pop-up open, *Scrap*, *Store* or *Stop Task* could act on a different 'Mech, and a repair could be charged twice.
- [UCU Bugfix] **A repair or refit order for a 'Mech you no longer have is canceled and refunded.** It used to cause an error every day and skip the rest of that day's events.
- [Mod Adapter] **Mission Control reinforcements still arrive after a co-op resync.** The guest's game used to lose their countdowns.
- [Mod Support] **A fighter that has left the map no longer keeps a destroy objective open.** Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can keep their text in translation files.** It follows the game's language, and co-op players can use different languages. Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can give each unit type its own location names, armor diagram and leg equipment slots, and show a battle armor squad by its troopers.** Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can decide what happens to riders when their carrier is destroyed, and reveal an area to one team for a few rounds.** Dormant in UCU unless activated by a mod.
- [Mod Support] **A drop pod lands where a mod has moved the unit's spawn point, and a mod can play a missile launcher's effect outside an attack without an error.**
- [Launcher] **Updating UCU keeps your changes to `data/debug/settings.json`.** Every update used to replace the file, so debug settings were lost. If a release changes the file, the launcher adds the new settings and keeps yours. *Repair* still restores the original. Updating to this release with an older launcher can still replace the file one last time, so copy your settings first.
- [Launcher] **The launcher's pop-up windows are now the right size on high-resolution screens.** On a 4K monitor with Windows display scaling at 200%, the *Official mods* window showed only one line of its list. This fix is in Windows launcher 1.0.44, released after 3.2.4-3B came out. If you already have 3.2.4-3B, the launcher offers you the update.

## 3.2.3-3B (BTUCU 3.2.3 Beta 3)

Adds controller support, fixes the star map and 'Mech footprints, and makes co-op recover better when the host drops out.

- [New Feature] **You can play with a controller.** The left stick moves a pointer that works on every screen, the right stick moves the camera or scrolls lists, and the D-pad steps through menus and zooms the battle camera and star map. Your mouse takes over again as soon as you move it. We tested this with a simulated controller only, so please [tell us](https://issues.btucu.org) how yours works: the model, USB or Bluetooth, your system, and whether Steam Input is on.
- [UCU Bugfix] **The star map no longer leaves trails of stars while you scroll.** Lights from the room behind it no longer show over the map, and its colors are closer to the original game's.
- [UCU Bugfix] **'Mech footprints look like the original game's again.** Each step left flat smears beside the foot. On macOS, footprints were probably missing.
- [UCU Bugfix] **On macOS and Linux, one broken sound no longer silences every sound after it.** The game skips that sound and notes it in the log. It also notes when it has to refuse a sound, so if your effects go silent, please send us [a bug report](https://issues.btucu.org).
- [Retail Bugfix] **After a flashpoint briefing, the planet no longer cuts through the Leopard's rooms.** It covered most of the Command Center, the Barracks and Navigation.
- [Multiplayer] **A guest no longer gets stuck on the loading screen when the host drops out.** If the host is still there, the guest rejoins.
- [Multiplayer] **A guest gets back to the main menu cleanly when the host closes the session.**
- [Multiplayer] **A guest's Mech Lab always reserves the parts it takes from storage.** Another player could sometimes take the same part, and the refit was then refused.
- [Mod Adapter] **In BTA co-op, a guest keeps more of the mods' data after a resync.** This covers IRTweaks, CollateralDamage and CustomUnits.
- [Mod Adapter] **Mission Control countdowns keep running after you load a save made during a mission.** A loaded Combat Patrol never got its artillery or its time limit. Saves made before this release aren't repaired.
- [Mod Support] **The salvage screen no longer breaks when a mod leaves a destroyed row behind.** It showed "Select 0 items" and let you pick nothing. An old BattletechPerformanceFix did this after *Revert* in the Mech Lab.
- [Launcher] **The launcher asks once per release whether to update.**
- [Mod Support] **Mods can carry a battlefield into the next contract: damaged and destroyed buildings, wrecks, scorch marks and unit damage.** Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can add battle armor squads.** Each hit lands on one trooper, and the squad falls with its last one. Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can react when a unit's activation begins, give the units they add their own emblem, and see which parts open Mech Labs have reserved.** Dormant in UCU unless activated by a mod.
- [Mod Support] **In co-op, powering up, attaching, detaching and leaving or entering the map out of turn no longer cause a resync.** Dormant in UCU unless activated by a mod.
- [Mod Support] **The skirmish Mech Bay's filter buttons show the new cost limits when a mod raises them.**
- [Mod Support] **A stored vehicle or fighter shows its own icon in the Mech Bay's *Storage* tab.** Selecting one without an icon no longer causes an error.

## 3.2.2-3B (BTUCU 3.2.2 Beta 3)

Fixes dark blocks that flashed on rocks and cliffs on macOS, and a loading screen that never closed when a career save failed to load.

- [UCU Bugfix] **On macOS, dark blocks should no longer flash on rocks and cliffs while the camera moves.** They showed with *Reflections* on, when one bad pixel spread to its neighbors. A single dark pixel may still show now and then.
- [Retail Bugfix] **A career save that fails to load no longer leaves you on the loading screen.** You now see the error and return to the main menu.
- [Mod Support] **The skirmish Mech Bay's *Clash*, *Battle* and *War* filters list the right stock lances when a mod raises the cost limits.** *Clash* also listed the medium lances, and *War* listed none.

## 3.2.1-3B (BTUCU 3.2.1 Beta 3)

Fixes a new career's first Mech Lab opening empty, and co-op sessions hosted on Linux closing after a few seconds.

- [Retail Bugfix] **A new career's first Mech Lab no longer opens empty.** On some new careers it showed placeholder numbers instead of your 'Mech.
- [Multiplayer] **You can host co-op on Debian, Ubuntu and similar Linux systems.** The host's game couldn't connect to its own session, so after about six seconds every guest was told the host had left.
- [Mod Support] **In co-op, the host no longer pays for a refit whose part was just taken.** A guest refitting a mod's fighter could use the last spare first. The host is now told, and nothing is charged.
- [Mod Support] **A mod's hull decals now draw on the mission loading screen.**
- [Mod Support] **AI mods can change the values enemy units use to make decisions.** Dormant in UCU unless activated by a mod.

## 3.2.0-3B (BTUCU 3.2.0 Beta 3)

Adds AMD FSR upscaling on Windows, shortens several loading times, and lets enemy 'Mechs use Death From Above.

- [New Feature] **AMD FSR upscaling on Windows.** *FSR Quality*, *Balanced* and *Performance* under *Video > Upscaling* draw the battle at a lower resolution and scale it up, for a higher frame rate. FSR also runs on other makers' cards and needs DirectX 12, the launcher's default. If it can't run, the game uses STP.
- [UCU Bugfix] **Changing *Upscaling* with ray tracing on no longer turns the 3D scene black.**
- [Retail Bugfix] **Enemy 'Mechs with healthy legs can now use Death From Above.** In the original game, the AI only considered the attack once its legs were badly damaged, and then turned it down for that same damage. It also overrated its chance to hit.
- [Retail Bugfix] **An enemy unit no longer does nothing for the rest of a battle after an error in its AI.** It now starts fresh on its next turn.
- [Retail Bugfix] **The store's *Weapons*, *Ammo*, *Equipment* and *'Mechs* tabs list their items in order.** They now sort by type and name, as the *All* tab does. The original game showed them in no particular order.
- [Multiplayer] **In co-op, the store keeps your tab, filter and sort order when it refreshes.** It used to go back to *All*, for example after another player bought something.
- [Performance] **A new career reaches the commander appearance screen sooner.** The game drew every commander portrait before it showed the screen. It now draws the first page and fills in the rest while you choose. With BTA 21.0's 420 portraits, the wait after *Start* fell from 51 seconds to 18.
- [Performance] **Saved games load about a second faster with large modpacks (e.g. BTA 21.0).** While a scene had no sun, as on a loading screen, the game searched every object for one each time a camera drew. It now looks four times a second. A BTA 21.0 save that took 13.4 seconds to load takes 12.5.
- [Performance] **The game starts about a second sooner with the Mech Painter installed.** The painter used to decode every paint pattern's masks at startup. It now decodes a pattern's masks the first time a 'Mech shows it.
- [Performance] **13 character portraits use far less memory.** The original game stores them at four times the size of the others. Loading all 13 now takes 17 MB instead of 268, and they look the same on screen.
- [Performance] **On macOS, music no longer builds up in memory during long sessions.** The game kept every piece of music it had finished playing.
- [UCU Bugfix] **Save and Apply to All Mechs in the Mech Painter now paints every 'Mech that can wear the scheme.** Some Community Asset Bundle 'Mechs showed as saved but went back to their old colors when you opened them. If that happened to yours, apply the paint again.
- [UCU Bugfix] **The Travel Speed setting no longer lowers your difficulty score in BTA.** It took 1.00 off the score at every speed.
- [Mod Adapter] **You can load a save made in the middle of a Mission Control mission.** On contract types that Mission Control adds, such as Blackout, the battle never took a turn after the load. A save made before this release still can't be loaded; start the mission again from an earlier one.
- [Mod Support] **On macOS and Linux, CustomUnits no longer starts a unit's engine sound twice.** UCU's sound engine didn't tell the mod that the sound was already playing.
- [Launcher] **On macOS and Linux, you can try a failed install again without restarting the launcher.** The second try used to skip the downloads and then report thousands of failed checks.
- [Mod Support] **Mods can do more with units, ships and skirmish.** They can add units that start a contract off the map, let a unit ride on an enemy, keep chosen upgrades when you change ships, and raise the skirmish lance cost limits. Dormant in UCU unless activated by a mod.
- [Mod Support] **Saving a battle again after you load it keeps units off the map, attached units and ejected pilots as they were.** The second save lost them. Dormant in UCU unless activated by a mod.
- [Mod Support] **You can save during a mission while an ejected pilot is on foot.** The save used to fail. Dormant in UCU unless activated by a mod.
- [Mod Support] **A co-op battle with powered-down units no longer ends after a resync.** The two PCs disagreed about those units each time a guest reloaded the battle. Dormant in UCU unless activated by a mod.
- [Mod Support] **Leaving or boarding a 'Mech out of turn no longer causes a co-op resync.** It now happens on every PC at the same moment. Dormant in UCU unless activated by a mod.

## 3.1.14-2B (BTUCU 3.1.14 Beta 2)

Fixes a co-op campaign that couldn't start with the prologue on, and 'Mechs that turned bright pink when a mission began.

- [Multiplayer] **You can start a co-op campaign with the prologue on.** The first mission used to get stuck on the loading screen after the Coronation Day cutscene. ([issue #156](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/156))
- [Retail Bugfix] **'Mechs no longer turn bright pink when their drop pod lands.** It happened when a 'Mech started to fade in a second time before the first fade had finished. The original game has this bug too.
- [Mod Support] **In co-op, a guest who reconnects gets back pilots who left their 'Mechs during the disconnect.** They stayed with the host. Dormant in UCU unless activated by a mod.

## 3.1.13-2B (BTUCU 3.1.13 Beta 2)

Fixes company emblems, smoke and saving with mods, and changes the *ULTRA* graphics preset.

- [Settings] **The *ULTRA* preset now turns on NVIDIA DLAA.** It needs an NVIDIA RTX graphics card; on other cards *ULTRA* looks the same as before. If you already use *ULTRA*, the preset now shows as *CUSTOM* and nothing changes until you pick *ULTRA* again.
- [Mod Adapter] **Company emblems show again on 'Mechs in BTA.** Many had none, in the 'Mech Bay and in battle. Community Asset Bundle 'Mechs whose emblem missed the body now get it on the nearest surface that shows it.
- [Mod Support] **Mech Painter has full paint patterns for more than 260 more Community Asset Bundle 'Mechs.** 'Mechs whose own paint mask is blank no longer show bare metal.
- [Mod Adapter] **Explosions from CustomAmmoCategories show their dark smoke again,** such as BTA's Thunderbolt missiles.
- [Mod Adapter] **Wreck smoke is no longer pink on three Community Asset Bundle vehicles:** the Strix, Warrior and Yellow Jacket.
- [Mod Adapter] **Saving during a mission no longer crashes the game while Mission Control is waiting to trigger an event.**
- [Mod Support] **The 'Mech Bay shows vehicles, fighters and infantry when CustomComponents is installed.** Clicking one could leave its panel half empty.
- [Multiplayer] **Shots that hit a building land in the same place on every PC.** Each PC used to work out its own point.
- [Mod Support] **More fixes for infantry and aircraft.** Infantry can attack after moving, and battles with infantry load again. Aircraft no longer block the line of fire, and units that have left the map no longer see enemies. Dormant in UCU unless activated by a mod.

## 3.1.12-2B (BTUCU 3.1.12 Beta 2)

Fixes new 'Mechs you couldn't store when your bays were full, a BTA mission that got stuck after a save, and missing parts in the Mech Lab.

- [UCU Bugfix] **You can pick a new 'Mech again when your bays are full.** With BTA, BEX:T and other packs that use CustomUnits, it was missing from the No Empty Bays window, so you couldn't store or scrap it. Without mods, it now scrolls with the list if you have more than three rows of bays.
- [UCU Bugfix] **BTA's Training Day no longer gets stuck when reinforcements arrive.** Saving during the mission was enough to cause it.
- [UCU Bugfix] **The Mech Lab shows all of a 'Mech's parts after you've had a vehicle open.** In BTA, opening a vehicle such as the Demolisher left up to 20 parts missing from the next 'Mechs you opened.
- [UCU Bugfix] **Models from mods no longer appear pink at first on Linux and macOS.** They stayed that way until UCU replaced their shaders, which could take up to 30 seconds.
- [Launcher] **Quiet all mods stops mods from filling the disk with trace logs.** Several BTA mods write trace messages even with their own *Trace* option off. The new button in *Mod Options* sets every mod's *Log level* to the new *Normal* setting. *Reset logging* undoes it. ([issue #155](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/155))
- [Multiplayer] **Melee attacks no longer cause a resync in co-op with BTA.** It happened when you set a waypoint with Shift-click before the attack, or had a melee attack open while another unit fired. ([issue #154](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/154))
- [Mod Support] **A round no longer hangs after an enemy unit boards another.** The extra pilot portraits that infantry needs also show the right numbers. Dormant in UCU unless activated by a mod.
- [Mod Support] **In co-op, your pilot on foot stays yours.** When a guest's pilot left their 'Mech, only the host could move them. Dormant in UCU unless activated by a mod.

## 3.1.11-2B (BTUCU 3.1.11 Beta 2)

Fixes two retail combat locks, a slowdown with ray-traced shadows and two co-op sync problems.

- [Retail Bugfix] **Missions no longer freeze after the opening dialogue when an enemy turret or vehicle carries modded ammo.** Ammo with a built-in effect, such as BEX:T's Inferno SRMs, stopped the unit from being set up. The mission then had no fog of war and locked up when you pressed *Continue*. It only happened when the mission drew such a unit. ([issue #146](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/146))
- [Retail Bugfix] **A unit's move can no longer hang the battle while the camera follows it.** If the camera's wait added up to exactly one second, the move never ended and the turn stopped there. ([issue #148](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/148))
- [UCU Bugfix] **Ray-traced shadows no longer make the game suddenly slow in battle.** When a unit was destroyed, fell or arrived, a laser turret on the map could put broken shape data into the shadows, and every frame then took several times as long. Only games with *Ray Traced Shadows* turned on were affected.
- [Multiplayer] **The host decides which enemy units appear in a co-op battle.** Each PC used to pick them itself, and with mods the two could pick different units.
- [Mod Adapter] **Dropping a unit to the last phase with StrategicOperations works in co-op.** Shift-clicking *Brace* or *Done*, as in BTA, only ended the unit's turn on the PC that clicked, and that player then waited until they rejoined. ([issue #150](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/150))
- [Mod Adapter] **Plasma weapon hits from CustomAmmoCategories no longer show pink smoke.** The mod's smoke uses a material that UCU 3.x couldn't draw. ([issue #149](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/149))
- [Mod Adapter] **Enemy battle armor that sprints no longer causes an unneeded co-op resync.** With CustomUnits, as in BTA, the two PCs could briefly disagree about how far it had moved. ([issue #144](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/144))
- [Launcher] **A mod pack can bring its own updater.** If the pack you've linked has one, the launcher shows on *Home* when an update is available, with a button to start it. See [Mod packs and the launcher](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/blob/main/installer/docs/mod-packs.md).
- [Mod Support] **More fixes for infantry and pilots on foot.** Infantry can use ammo boxes and jump under AI control, survivors on the enemy's side act on their own, and a platoon can send troopers to board. Dormant in UCU unless activated by a mod.
- [Mod Support] **'Mechs no longer lose their bodies in the Mech Bay when a mod changes your ship.** If the bay was open during the change, only their weapons were left, floating in the air.

## 3.1.10-2B (BTUCU 3.1.10 Beta 2) -- The Trees Update

Co-op sync fixes, DX12 multi-core rendering removed as the default (but still available), trees respond to the environment, and several mod support items.

- [UCU Bugfix] **Trees and shrubs sway in the wind again.** Trunks bend, leaves flutter, and explosions push the trees around them, as in the original game.
- [Enhancement] **Better-looking foliage.** Distant trees keep their leaves instead of thinning to bare branches. With *Tree Quality* on Medium or higher, sunlight shines through the leaves and each tree has a slightly different color.
- [Enhancement] **Global Illumination works with Vulkan on Windows.** Previously limited to DX12. On Vulkan it costs slightly more performance.
- [Launcher] **DirectX 12 without multi-core rendering is now the default on every graphics card.** The screen flicker some players reported only happens with multi-core rendering on. If you've picked a graphics setting yourself, it stays as it is. ([issue #113](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/113), [issue #67](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/67))
- [Launcher] **The launcher tells you when there are new official mods.** It names them once and offers to open the list, so you can choose which ones you want. It works on Windows, macOS and Linux.
- [Multiplayer] **A co-op battle no longer gets stuck while the other player waits to be resynced.** If it was that player's turn, the host held back the orders they needed to finish it, so neither side could go on. ([issue #144](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/144))
- [UCU Bugfix] **Detailed mod logging can no longer freeze the game.** With trace logging on, an enemy turn could fill ModTek's log queue and lock the game up. ([issue #145](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/145))
- [Multiplayer] **A co-op guest who borrows the host's DLC meets the same enemies as the host.** ModTek didn't count the borrowed DLC as owned, so on the guest's PC a mod could pick a different enemy 'Mech. ([issue #144](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/144))
- [Mod Adapter] **MechAffinity's pilot effects are no longer doubled after a co-op resync.** With the MechAffinity version in BTA, the resynced player's copy of an effect could count twice, and the battle could go out of sync again. ([issue #144](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/144))
- [Multiplayer] **Orders given while a dialog is open play in the right order on both PCs.** A player who left a mission dialog open could see an attack before the move that led to it, and the battle then went out of sync.
- [Multiplayer] **If a co-op join is refused because the players' weapon mods differ, the message now says so.** Both players need the same download of each mod.
- [Mod Support] **Pilots who abandon a 'Mech or eject can leave it on foot,** if a mod supplies survivors. Dormant in UCU unless activated by a mod.
- [Mod Support] **Battles no longer hang after a pilot boards a 'Mech or after infantry moves,** and weapons now damage infantry. Dormant in UCU unless activated by a mod.
- [Mod Support] **Mods can read a full record of every attack:** the weapons, the rolls, and what each hit did. Dormant in UCU unless activated by a mod.
- [Mod Support] **Kills by splash, mines and fire report the right damage to mods.** The number used to include all the structure the unit had left, so a combat log could show far too much. Dormant in UCU unless activated by a mod.
- [Mod Support] **Weapon fixes.** A Streak launcher without a lock shows "NO LOCK" and doesn't fire, and a weapon whose ammo was used up by another launcher no longer builds heat. In co-op, the weapon mode you click stays selected, and mods' map effects survive a resync. Dormant in UCU unless activated by a mod.
- [Mod Support] **Four-legged 'Mechs can stand up without the to-hit penalty** while all four legs are intact, if the mod says so. Dormant in UCU unless activated by a mod.
- [Mod Support] **Aircraft that have left the map no longer hold up the round.** Dormant in UCU unless activated by a mod.

## 3.1.9-2B (BTUCU 3.1.9 Beta 2)

- [Official Mods] **Flashpoints widget on the starmap.** When flashpoints are on the map, a *Flashpoints* button appears beside the back button. It shows difficulty, name, employer, days until it expires and days of travel. Clicking a flashpoint in the list centers the map on its system and plots the route. It's in the official mod list and installed by default.
- [Launcher] **Keep several mod packs and switch between them.** Add your packs on the *Mods* tab, then choose one, or none, under *Play with* on *Home*. Play links the chosen pack before the game starts. Each pack is set up once and keeps its own links, saves and Mech Painter files, and a pack you already linked is added to the list for you. On macOS and Linux, `ucu packs` and `ucu switch` do the same from the command line.
- [Launcher] **Mod pack links are safer.** Play finishes a link that was interrupted instead of starting the game on half a pack. It also links a pack again when the pack's own version number changes.
- [Launcher] **Turn a mod off without removing it.** *Mod Options* now lists every mod, each with a *Load this mod* tick box. A mod you turn off stays installed but doesn't load the next time the game starts, and the launcher names any mods that need it. If the mod belongs to a linked mod pack, it's also off in the pack's own install.
- [Launcher] **Logging options for each mod, for troubleshooting.** *Mod Options* shows a mod's debug and log switches in their own section. For a mod that writes to the game's log, you can also set *Log level* to Debug or Trace; the messages go to `Mods/.modtek/battletech_log.txt`. *Reset logging* puts it all back.
- [Launcher] **The launcher asks before linking a mod pack that another program added to your list.** It shows the pack's name and folder, and nothing is linked if you say no.
- [Launcher] **A wider window.** The *Mods* tab has two columns, so you can add a mod pack without scrolling.
- [Launcher] **Mod pack authors can describe their pack and have an installer add it to the launcher.** See [Mod packs and the launcher](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/blob/main/installer/docs/mod-packs.md).
- [Mod Support] **Aerospace fighters.** A mod can give a ship fighter bays, with a Fighters tab in the Mech Bay to ready, store and repair them. In battle, a mod can fly a unit off the map and back, and give fighters attack runs that are saved and stay in sync in co-op. Dormant in UCU unless activated by a mod.
- [Mod Support] **A mod's own to-hit modifiers show in the shot tooltip.** They were already part of the hit chance, but the tooltip didn't list them. Dormant in UCU unless activated by a mod.
- [UCU Bugfix] **Flying vehicles no longer climb each time you load a save made during a mission.** A VTOL rose 12 meters with every load.

## 3.1.8-2B (BTUCU 3.1.8 Beta 2)

- [Mod Adapter] **WarTechIIC travel contracts start again after you reload a save.** With WarTechIIC and JwTweaks installed, as in BTA, launching such a contract on arrival did nothing if you had saved and loaded after it was offered. ([issue #142](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/142))
- [Enhancement] **The Mech Painter has Previous and Next buttons.** They move to the other 'Mechs in the Mech Bay. If you changed a colour, it asks whether to save, discard or cancel first.

## 3.1.7-2B (BTUCU 3.1.7 Beta 2)

Fixes three causes of co-op battles going out of sync, two of them with the mods in BTA.

- [Multiplayer] **Both players now meet the same random enemies.** With the same mods installed, the two PCs could list the available units in a different order and spawn different 'Mechs from the same roll. ([issue #141](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/141))
- [Multiplayer] **Abilifier abilities cost resolve on both PCs.** Using an ability such as Battlelord only took the resolve on the PC of the player who clicked it, and the battle fell out of sync soon after. ([issue #141](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/141))
- [Multiplayer] **The melee attack you choose with CBTBehaviorsEnhanced reaches the other player's PC.** A punch, kick or charge could hit on one PC and miss on the other, because only the attacker's PC knew which attack was chosen. ([issue #141](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/141))
- [Mod Support] **Repairing a company vehicle's destroyed weapon or ammo box uses a replacement from storage, as it does for 'Mechs.** Without one, the rest of the vehicle is repaired and that part stays destroyed. If a vehicle with a destroyed part is already being repaired in your save, cancel the repair before you update and start it again afterwards. Dormant in UCU unless activated by a mod.
- [Enhancement] **UCU's own Windows game files are now digitally signed.** Windows players download those 40 files again with this update.

## 3.1.6-2B (BTUCU 3.1.6 Beta 2)

Added an adapter to manage a non-functioning engineering screen in BTA, and adds mod support for player vehicles, boarding and powered facilities.

- [UCU Bugfix] **Saves made during a mission load again on Apple Silicon Macs with MissionControl.** After a long session, the mod's data could be written to the save incorrectly, and loading it hung on the mission loading screen. Some saves that were already broken may load now too, but MissionControl's extra objectives can be missing from that battle. ([issue #140](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/140))
- [UCU Bugfix] **Neon signs keep their destruction effect on Apple Silicon Macs with MissionControl.** On city maps, the effect could be missing after you loaded a save made during a mission. UCU's ModTek now keeps the MissionControl patch that supplies it.
- [UCU Bugfix] **Scrolling CustomAmmoCategories' weapon panel no longer zooms the camera.** This affected mod packs that use its scrolling panel, including BTA and BEX:T.
- [Retail Bugfix] **Hits near the edge of an arc count from the attacker's position.** The animated gun muzzle could change which side a shot came from, so overflow damage could reach the wrong front or rear torso and quirks could use the wrong side. In co-op, the two PCs could also record different sides for the same hit.
- [Mod Adapter] **The Argo's engineering upgrades respond again after you load a save.** With UsedDropshipSalesman installed, as in BTA, clicks on the upgrade icons went to the engineering screen of the career you had open before, so nothing happened. ([issue #137](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/137))
- [Multiplayer] **Co-op battles with mods stay in sync after a single-player battle.** UCU makes the random rolls in some mods match on both PCs. If the first battle after starting the game was single player, that protection stayed off for co-op battles until you restarted.
- [Mod Support] **Player vehicles.** A mod can have vehicles you own come back from a contract with their losses and damage recorded, down to each weapon and ammo box. Damaged vehicles must be repaired before they can be stored, and VTOLs and hovercraft can follow their own altitude and terrain rules. Dormant in UCU unless activated by a mod.
- [Mod Support] **Transport, boarding and abandoned 'Mechs.** A mod can let units carry others, start a battle with 'Mechs shut down, have pilots abandon a 'Mech, and send infantry or pilots to board one. Dormant in UCU unless activated by a mod.
- [Mod Support] **Linked facilities, lighting and false identification.** A mission can wire generators, turrets, searchlights, gates and radio relays together, so destroying one shuts down whatever depends on it. Mods can also make darkness shorten spotting range and hide a unit from the AI for a number of rounds. Dormant in UCU unless activated by a mod.
- [Mod Support] **More control over AI targeting.** A mod can reorder an AI unit's threats, change a lance's chosen target, make a unit's attack order, or stop it from charging an enemy. Dormant in UCU unless activated by a mod.

## 3.1.5-2B (BTUCU 3.1.5 Beta 2)

Fixes stuttering when your ship jumps between systems.

- [UCU Bugfix] **Jumping between systems no longer stutters.** For 20 seconds after you changed rooms on the ship, UCU stopped once a second to check every object in the scene. Setting a course counts as a room change, so the pauses ran into the jump, and lower graphics settings didn't help. The check is now spread over many frames. Large mod packs like BEX:T were hit hardest. ([issue #134](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/134))

## 3.1.4-2B (BTUCU 3.1.4 Beta 2)

Fixes 'Mechs that were missing one of their two company logos.

- [UCU Bugfix] **'Mechs with two company logos show both again.** Drawing the second logo erased the first. The Awesome, Griffin, Highlander, Jenner, Kintaro, Locust, Marauder, Stalker, Vindicator, Warhammer and Wolverine were affected, along with mod 'Mechs that have more than one logo.

## 3.1.3-2B (BTUCU 3.1.3 Beta 2)

Fixes mission lighting that came out far too bright or too dark after a wait on the briefing screen.

- [UCU Bugfix] **Waiting on the briefing screen no longer ruins a mission's lighting.** The longer you waited before starting, the further off the light could get: some maps turned white, and others went dark with deep purple shadows. The loading screen's own lights also showed up in the map's reflections, which turned 'Mechs, rocks and trees white. Night maps were hit hardest. ([issue #131](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/131), [issue #133](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/133))
- [Retail Bugfix] **The salvage screen no longer hides parts you didn't get.** If you claimed two of three identical parts, the third could vanish from the list of salvage left behind. What you receive hasn't changed.
- [Multiplayer] **The "Game data mismatch" message now says what to do.** It asks both players to install the same version of every mod, and names the file to compare (`mp-defhash.tsv`) if joining still fails.

## 3.1.2-2B (BTUCU 3.1.2 Beta 2)

Adds experimental Vulkan shaders to Windows builds as an alternative to D3D. 

- [Launcher] **Vulkan shaders implemented for Windows builds. *Settings* > *Graphics API* > *Vulkan (experimental)*.** Vulkan shaders were implemented for our native Linux release, and they're now available to Windows builds and will be weighed against D3D12 for stability. D3D12 is still the default.
- [Settings] **Quality presets set Upscaling and turn ray tracing off.** LOW uses STP PERFORMANCE, MEDIUM uses STP QUALITY, and HIGH and ULTRA draw at native resolution. Every preset and Restore Defaults also turn off Ray Traced Shadows and Reflections. 
- [UCU Bugfix] **'Mechs in motion no longer smear when Upscaling or anti-aliasing is on.** The picture was rebuilt from the wrong pixels of earlier frames. With STP upscaling, the same fix covers rubble from collapsing buildings, billboards knocked loose and the NARC missile.
- [Launcher] **GeForce RTX 30 and 40 cards now default to DirectX 12 without multi-core rendering.** Multi-core rendering made the screen flicker for some players on these cards. If multi-core rendering is saved on your PC, the launcher turns it off once; turn it back on under *Settings* and it stays on. A saved DirectX 11 setting doesn't change. This issue investigation is ongoing. ([issue #113](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/113))
- [Mod Adapter] **Mod models that use Unity's Standard shader draw instead of vanishing.** CAB's DropShips were among them.
- [Mod Support] **AI ground-target attacks and outside damage.** A mod can have the AI attack ground targets, and damage that comes from outside the game's weapons can apply status effects such as burning. Dormant in UCU unless activated by a mod.
- [Mod Support] **Extra evasion for vehicles.** A mod can give a vehicle extra evasion pips when it moves, as it already can for 'Mechs. Dormant in UCU unless activated by a mod.

## 3.1.1-2B (BTUCU 3.1.1 Beta 2)

Fixes for grainy cinematics, a black opening cinematic on Linux, lines on the battle map's ground and buttons that needed a second click, a clearer install wizard, and new mod support for quirk rules and conventional infantry.

- [Retail Bugfix] **A button no longer drops your click when the pointer reaches it in the same frame as the press.** Some buttons needed a second click.
- [UCU Bugfix] **Cinematics are no longer grainy and washed out.** Dark parts of the intro and story videos were drawn too bright. ([issue #122](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/122))
- [UCU Bugfix] **No more faint lines fixed to the camera on the battle map's ground.** They showed at Terrain Quality 2 and moved with zoom. ([issue #123](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/123))
- [UCU Bugfix] **Linux: the opening cinematic shows its picture.** It played sound over a black screen. ([issue #127](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/127))
- [Launcher] **The install wizard says why Next stays disabled** when it can't read the release online or check the folder, and offers Try again.
- [Launcher] **Linux: opening `ucu-linux-x64` with nothing after it now opens the launcher window.** It used to need the word `launcher` on the command line, so a double-click showed no window. Mark the file executable first (file Properties, or `chmod +x`); some desktops may still refuse to run a program by double-click.
- [Mod Support] **Quirks can carry situational rules.** A mod can make a quirk change to-hit after sprinting or jumping, jam a weapon after it fires, let hits crit through armor, or change melee, jump and ejection outcomes.  Dormant in UCU unless activated by a mod.
- [Mod Support] **Conventional infantry.** A mod can add infantry such as platoons, irregulars and civilians. An infantry unit can share a hex with one other unit, and a platoon you own gets an Infantry tab in the Mech Bay, where you ready or disband it. Dormant in UCU unless activated by a mod.

## 3.1.0-2B (BTUCU 3.1.0 Beta 2)

Co-op parties, dithering and film grain switches, launcher changes, and fixes for problems reported since 3.0.5-1B.

- [Multiplayer] **Co-op: host a party from the main menu.** Go to Campaign or Career > Multiplayer > HOST PARTY and invite friends on Steam or GOG. They wait, and join when you load a campaign or career, which is also when Multiplayer shows the party's address. Based on [mindattic](https://github.com/mindattic/Mods.BattletechUCU.SeamlessCoop)'s SeamlessCoop mod.
- [Multiplayer] **Co-op: the party stays together.** Invited friends join without approval unless you've kicked or banned them, their permissions carry from save to save, and guests who lose you rejoin by themselves. 
- [Multiplayer] **Co-op: see what the others are doing in battle.** The action another player is preparing shows under their name, a pulsing ring in their color marks the target, and everyone is told when a player is waiting to join.
- [Multiplayer] **Co-op: see who is editing a 'Mech or MechWarrior** on the Mech Bay and Barracks cards. A MechWarrior is locked to whoever has their page open, and the host can release the lock.
- [UCU Bugfix] **Co-op: Mech Lab and joining fixes.** A part in another player's open Mech Lab can't be scrapped, the host's Mech Lab pop-ups show in your language, and joining on the ship no longer replays a finished conversation.
- [New Feature] **Dithering and film grain switches** on the Advanced video tab. Dithering, on by default, reduces bands in smooth color gradients. Film grain is off by default.
- [UCU Bugfix] **Ray Traced Shadows work again.** With the option on, the sun cast no shadow, so a low sun made rock edges and crevices glow.
- [UCU Bugfix] **Crew hair in scenes no longer looks white or frosted.** It matches their portraits again.
- [UCU Bugfix] **Menu panels and buttons have their original borders again** instead of stretching.
- [UCU Bugfix] **The glow around bright text and buttons is back aboard the Argo.** The UI Bloom switch controls it.
- [UCU Bugfix] **Turning Bloom off now works in every scene.** Some scenes kept their glow.
- [UCU Bugfix] **Moss grows on rocks again** in mossy biomes, as in the original game.
- [UCU Bugfix] **The Mech Painter's card shows the unit's own tonnage and icon.** It used to read 100 tons.
- [UCU Bugfix] **Tooltips and panels no longer show long decimals** such as "take 10.000002% less damage".
- [Retail Bugfix] **Escort missions can finish when an ally spotted the enemy first.** The evac zone never opened, and the escorted lance waited forever. A save already stuck recovers on a move once that enemy lance is destroyed. ([issue #119](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/119))
- [Retail Bugfix] **Travel contracts changed by a mod start when you arrive,** even after you load a save. Saves that had already lost track of the contract recover. ([issue #114](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/114))
- [Mod Adapter] **Mod contracts, weapons and events that went missing come back,** such as BTA's "Failed to load Operation Stiletto" on Apple silicon Macs. ModTek 5.0.18 rebuilds its database once, so the first start takes longer. ([issue #120](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/120))
- [Mod Adapter] **Changes to mod files are noticed in timezones behind UTC,** such as the Americas. You no longer need to delete `Mods/.modtek`.
- [Launcher] **The launcher now installs only UCU 3.x.** If you have UCU 2.x, it offers to update that folder in place. Intel Macs can still manage an existing 2.x install.
- [Launcher] **New Graphics API choice: *DirectX 12 without multi-core rendering*.** Worth trying on the *Settings* tab if your screen flickers. Multi-core rendering stays the default. ([issue #113](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/113))
- [Launcher] **Linux (Proton): the Windows launcher's *Mods* tab now links mod packs,** and Play loads them without extra launch options. ([issue #118](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/118))
- [Launcher] **Linux: UCU keeps its sound if you switch retail BATTLETECH to Proton.** The launcher warns you if the sound file goes missing. ([issue #117](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/117))
- [Launcher] **Choosing a mod pack's own `Mods` folder now brings its saves and music too.**
- [Launcher] **Before linking a mod pack, the launcher asks you to confirm where to get support:** UCU's Discord or issues.btucu.org, not the pack's maintainers.
- [Launcher] **Mac: the setup app is the only download you need.**
- [Performance] **Missions prepare faster with large modpacks (e.g. BTA 21.0).** Shaved several more seconds off mission load time.
- [Enhancement] **UCU now runs on Unity 7 beta 2.**

## 3.0.5-1B (BTUCU 3.0.5 Beta 1)

A maintenance and bugfix release addressing Unity7 issues on some machines.

- [UCU Bugfix] **Global Illumination is off without full hardware ray tracing** as 'because it can' does not always mean 'it should.' This affects GPUs that are primarily D3D11 cards which have some (but not always full) D3D12 support. The setting is greyed out. ([issue #109](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/109))
- [UCU Bugfix] **Mac: the Music and Master volume sliders work on music that is already playing.** A saved music volume now also applies to music that starts very early. ([issue #110](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/110))
- [UCU Bugfix] **Mac: a shader for lit particle effects that failed to compile is fixed.** ([issue #111](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/111))
- [UCU Bugfix] **V-Sync and the frame cap stay in place while data loads in menus or combat,** and now drop only behind a loading screen.
- [UCU Bugfix] **Clouds dim the sun again.** Overcast and rainy missions no longer draw blown-out white ground. ([issue #115](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/115))
- [UCU Bugfix] **Linux and macOS: pilot and mod voice lines now play.** Some gave only radio static or nothing at all, and only the first of a modpack's sound banks loaded. ([issue #116](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/116))
- [UCU Bugfix] **Rocks and buildings blend into snow and ground again,** and rock surfaces show their full relief, as in the original game.
- [Retail Bugfix] **Saves keep a travel contract's details when a mod has changed the contract.** Losing them could leave a save that wouldn't load. Saves already damaged this way can load again. ([issue #114](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/114))
- [Mod Adapter] **Mac: BT Advanced Core loads in BTA and BTAU.** One of its mods was marked for Intel processors and failed to load, which turned off BT Advanced Core and every mod that needs it. ([issue #108](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/108))
- [Mod Adapter] **Attack Improvement Mod logs hits on buildings again.** ([issue #108](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/108))
- [Enhancement] **macOS now sees UCU as a game,** so Game Mode can turn on when you play in full screen.

## 3.0.4-1B (BTUCU 3.0.4 Beta 1)

A maintenance and bugfix release addressing some D3D12 visual issues and MacOS mod loading.

- [UCU Bugfix] **The campaign tutorial no longer gets stuck after your first move.** The prompt to fire never appeared. One story mission and three Restoration missions also played the wrong dialogue. ([issue #106](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/106))
- [Mod Adapter] **Linux: BattleTech Advanced no longer crashes as its mods finish loading.** The Linux and Mac versions were missing four .NET files that the Windows version already had. ([issue #107](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/107))
- [Mod Adapter] **Mac: the game starts with mods turned on.** It stopped on a black screen before the main menu. ([issue #105](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/105))
- [UCU Bugfix] **Windows: UCU no longer crashes at launch because of another program's SQLite,** such as the one the AWS command line tools install. ([issue #104](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/104))
- [UCU Bugfix] **Customize Company and the Mech Painter no longer slow the game down.** With Direct3D 12, opening either one left every screen on the ship at a low frame rate afterwards.
- [UCU Bugfix] **See-through crew hair keeps its color.** The outer layer of some crew members' hair could still take on the light of a star from an earlier scene. ([issue #100](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/100))
- [UCU Bugfix] **Rocks and city tree shadows fade when their level of detail changes,** as in retail, instead of switching in one step.
- [Enhancement] **Distant rocks keep their shadows** on High and Ultra shadow quality.
- [Enhancement] **The Mech Painter can paint 'Mechs that are being refitted, repaired or readied.**
- [Mod Support] **Mods can override more of a unit's behavior.** A mod's own unit class can now override 41 more members of `Mech`, `Vehicle` and `Turret`, such as armor, location damage, heat and stability, without Harmony. Nothing changes for units that don't use it.

## 3.0.3-1B (BTUCU 3.0.3 Beta 1) - 'When [no more] Doves Cry' Release

A compatibility update to accommodate [Battletech Advanced Universe](https://bta3062.com/) (BTAU) and all its dropship goodness.

- [UCU Bugfix] **BTAU 21.0 careers start normally.** Starting a new career with custom dropships no longer stalls on the spinning planet before character creation.
- [UCU Bugfix] **No more quirk clash with MechAffinity.** UCU's mod support for 1st-class quirk definitions no longer collides with MechAffinity's pilot quirks when loading BTAU 21.0 and other modpacks that include MechAffinity.
- [UCU Bugfix] **Tree shadows fade out as you pan the camera,** as in retail, instead of whole patches of them switching off at once.
- [Enhancement] **High tree quality draws farther.** Shrubs and tree shadows now stay visible much farther away. Medium and Low are unchanged.
- [Mod Adapter] **Weapon and ammo mods see all the game's data again.** In BTA and BEX, changes that CustomAmmoCategories and CustomLocalization make to game data could stop partway through loading. Some ammo types missed their custom settings, and games in other languages could show untranslated text.
- [Mod Adapter] **Mods keep their changes while you play.** Some changes from MissionControl, BattletechPerformanceFix and other mods could stop working partway through a session. This fix is for Windows and Linux. To turn it off, set `Harmony12XSharedGenericPatchesEnabled` to `false` in ModTek's `ModTekPreloader.config.json`.
- [Mod Adapter] **Linux: mods no longer lose changes at random on systems with SELinux,** such as Fedora.
- [Mod Adapter] **The MechLab no longer shows "-0 tons remaining"** in modpacks that include MechEngineer.
- [Mod Support] **ModTek reads `ModTekPreloader.config.json` again.** It used to ignore the settings in that file.

## 3.0.2-1B (BTUCU 3.0.2 Beta 1)

The remaining visual issues reported from our 3.0 release, along with some ModTek-UCU updates, and two long-standing retail bugs with the Griffin and the Thunderbolt.

Note that this release was built prior to the BTAU 21.0 update. 3.0.3 will include a pass for BTAU 21.0 compatibility!

- [Mod Adapter] **BTA and BEX salvage pays out again.** Missions where you destroyed an enemy vehicle could end with no salvage at all. ([issue #103](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/103))
- [Mod Adapter] **BTA no longer sometimes freezes while starting.** The game could hang as it loaded mods, with BTA and other packs that include IRBTModUtils.
- [UCU Bugfix] **Settings tabs always show their names.** Controls, Video, Audio and, with mods, Mods Settings no longer sometimes appear as blank buttons the first time you open Settings.
- [Retail Bugfix] **The Griffin now shows your company logo,** on its left torso and left shoulder. ([issue #99](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/99))
- [Retail Bugfix] **The Thunderbolt now shows its left torso lasers in the Mech Bay.** Blank covers no longer sit over them. ([issue #98](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/98))
- [UCU Bugfix] **Argo crew hair and eyes.** Crew hair no longer turns frosted in the colour of the planet outside, and eyes no longer turn white or take on the wrong colour. ([issue #100](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/100))
- [UCU Bugfix] **Frozen lakes look like retail's ice again,** instead of one texture stretched across the whole lake.
- [UCU Bugfix] **Ground decals follow the slope under them,** so sloped rock under a decal is no longer lit as if it were flat.
- [UCU Bugfix] **BTA Arrow IV explosions draw properly.** They came out as a white and magenta blob, and now show the flash, fireball and dark smoke. ([issue #101](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/101))
- [New Feature] **Grunge and scanlines are back** over the ship and battle interface, as in retail. Each has a switch on the Advanced video tab, on by default, and both need High Quality UI.
- [UI] **Every video option has a short tooltip** in non-technical speak.
- [Mod Support] **Mods can give the player a vehicle** that you select, move and fire like a 'Mech. Hover units from mods ride on the surface of water.
- [Mod Support] **Hooks for weapon and munitions mods.** Weapon modes, ammo and traits can change what a weapon does, and mods can add terrain overlays, interception and damage from outside a weapon attack. They do nothing unless a mod uses them.
- [Mod Adapter] **Mods that change a vehicle's jump distance work again.**
- [Mod Adapter] **Units that ignore terrain, such as some mod VTOLs,** can no longer move off the edge of the map.
- [Mod Adapter] **Saves no longer break in long BTA and BEX sessions.** After about 30 saves without restarting, autosaves included, new saves could be written wrong and go missing from the load list. 
- [Launcher] **Combat Saves** are now enabled by default for modpacks that disable them.
- [Launcher] **Linux and macOS:** typing or browsing to your BATTLETECH folder now fills in "Install to", so the Install button works.
- [Launcher] **Linux:** `ucu` opens on Home once UCU is installed. If only the Windows (Proton) version of BATTLETECH is installed, it says so and explains how to get the Linux version.
- [Launcher] **Collect bug report** now zips the logs of the install the game last ran from, whichever one the window shows. On Linux it includes `Player.log`.
- [Launcher] **Linux:** UCU now installs from the GOG version of BATTLETECH as well as Steam.

## 3.0.1-1B (BTUCU 3.0.1 Beta 1)

3.0.1-1B fixes the graphics and sound problems reported since 3.0.0-1B and adds new toggles to disable individual effects.

- [New Feature] **Effect switches.** The Advanced video tab can now turn off bloom, the main menu glow, vignette, fog, dust storms, rain, mist and pollen. All are on by default.
- [UCU Bugfix] **Gamma works during play.** Changing Gamma in the video settings now brightens or darkens the picture on the ship and in combat, not only on the title screen. ([issue #90](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/90))
- [UCU Bugfix] **Restored Screen fades.** The picture fades to black and back when you switch 'Mechs in the Mech Bay or move between rooms on the ship. Before, the old 'Mech was swapped for the new one in plain view. ([issue #88](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/88))
- [UCU Bugfix] **HUD panels.** Dark HUD panels are no longer see-through: the scene behind them shows through much less, closer to UCU 2.x.
- [UCU Bugfix] **Crew no longer turn white.** Hovering over a crew member aboard the Argo gives them the original game's soft highlight again instead of turning them solid white. ([issue #87](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/87))
- [UCU Bugfix] **Ray traced reflections.** RT Reflections no longer cover the Argo's Mech Bay in flickering white static. ([issue #92](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/92))
- [UCU Bugfix] **Ground details on maps.** Painted ground details, such as snow and dirt patches on rocks and roofs, show again on 44 maps, as in the original game.
- [UCU Bugfix] **Deployment rings.** Manual deployment in CustomUnits (BEX:T and other packs) shows its yellow ring on the ground again, and the ring of each unit you have placed. ([issue #93](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/93))
- [UCU Bugfix] **Attack Ground aiming ring.** In BTA, aiming Arrow IV at the ground shows the targeting ring under the cursor again, before you click. ([issue #97](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/97))
- [UCU Bugfix] **Sound in long battles.** On Windows, sound no longer goes quiet and then cuts out in long battles on jungle maps. ([issue #91](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/91))
- [UCU Bugfix] **Gameplay settings scroll all the way down.** The Attack Zoom and Zoom Type sliders at the bottom of the Gameplay settings tab can be reached again. ([issue #95](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/95))
- [UCU Bugfix] **Starting without Steam.** If Steam isn't running, the game now says so instead of staying on a black screen.
- [UCU Bugfix] **macOS: music.** Music now plays at the main menu, on the ship and in missions.
- [UCU Bugfix] **macOS: the launcher recognises 3.x.** The first launcher mistook a finished 3.x install for UCU 2.x, so it couldn't start or update it.
- [UCU Bugfix] **macOS: UCU starts UCU.** The game no longer asks Steam to start the original BATTLETECH instead. Or Solitaire.
- [Mod Support] **CustomUnitSpawn.** Fixed a cause of CustomUnitSpawn failing to load in large modpacks. ([issue #96](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/96))
- [Mod Support] **Unit movement and abilities.** Mods can define how a unit moves (terrain costs by propulsion type), its firing arc and fixed torso, what it can do (jump, melee, death from above, heat, stability), and which unit class the game builds for it. Dormant unless activated by mods.

## 3.0.0-1B (BTUCU 3.0.0 Beta 1)

The BTUCU team is pleased to announce the first beta release of Harebrained Studios' BATTLETECH with Unity 7 and CoreCLR support. This has two main components:

- Replacing the Mono runtime with CoreCLR -- the single lever with the largest anticipated performance increase of any change we could make.
- Replacing Unity's deprecated Built-in Rendering Pipeline (BiRP) with the Scriptable Render Pipeline, which leverages a greater selection of graphics settings and may improve the quality and performance of the game's visuals.

[3.0.0-1B](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/releases/tag/v3.0.0-1B) is a public beta for anyone who owns the game, through Steam, GOG or an access code.

### Saves

Saves should not be affected and are backwards-compatible with UCU 2.x and retail.

### Platforms and installer

- **Windows:** The 3.x launcher will manage both a 2.x install and a 3.x install and adds a GUI for mod linking along with our new mascot in the mech painter setup.
- **macOS:** Apple silicon (`arm64`) only. UCU 2.x keeps its Universal 2 build; Rosetta ends with 2.x.
- **Linux:** BTUCU now supports a native Linux install with Vulkan shaders.
- **Mech Painter Recycles**: When re-linking a mod pack after an update (or for any reason), Mech Painter will re-use geometery that hasn't changed since the previous run.
- **GOG installs count the DLC you own on Steam.** If for some reason you have a little of Column A and a little of Column B.

### Benchmarks

Performance testing (vanilla) with a prerelease build showed:

- **Boot to Main Menu**: 16.9 seconds to 11.4 seconds (32.5% faster)
- **Combat AI time per decision**: 285 miliseconds to 95 miliseconds (67% faster)
- **Mean Loading Time**: 13.4 seconds to 4.3 seconds (68% faster)

### Runtime and Performance

- **CoreCLR (.NET 10) replaces Mono.** UCU also retired the old JIT warm-up, `BinaryFormatter` and `Ionic.Zip` in the game code.
- **Faster combat and loading.** Faster combat encounter-object lookups, single-batch store population, capped salvage priority sorting, less per-frame rendering setup and per-camera scene searching, a smaller shader bundle (about 19 MB, down from about 36 MB) and no Surface Cache GI scene-load hitch. Post-mission memory use is lower: a fog cache no longer keeps finished battles in memory.
- **Smoother combat camera.** The combination of much faster rendering and the legacy combat camera made for a jumpy experience. Camera motion and mouse wheel zoom in/out have been smoothed.
- **Automatic save repair** for contracts and flashpoints whose mod defs were removed. Each of the performance changes can be turned off with `-ucu-perf-<name>=off` or `Mods/.port/ucu-perf-<name>.off`, and they switch themselves off when another mod patches the same method (for example BattletechPerfFixes), so they don't compete with modpacks.

### Graphics

- **Unity's Universal Render Pipeline (URP) with Deferred+ and Render Graph** replaces BiRP. The Argo, character portraits, 'Mechs, effects, terrain, fog and lighting are rebuilt on it to match retail and UCU 2.x.
- **New Advanced video settings.** Antialiasing (Off / FXAA / SMAA / TAA), Ambient Occlusion (Off / Low / High), Global Illumination (Off / Low / High) and STP Upscaling (Off / Quality / Balanced / Performance). New installs start with TAA; players coming from UCU 2.x keep their previous antialiasing choice (off unless it was enabled). UI, portrait and loading cameras stay at native resolution, so text stays sharp under STP.
- **NVIDIA DLAA** is a choice under Upscaling (NVIDIA RTX graphics cards; off by default), using Unity 7's own DLSS support. It replaces the launcher's DLSS setting from 2.x, which does nothing on Unity 7.
- **Optional DirectX Raytracing (Windows, DirectX 12, DXR-capable GPUs; off by default).** **RT Sun Shadows**, **RT Reflections** and **Combat RT Global Illumination**.
- **Reflections** now drive screen-space reflections in combat (off by default). Motion blur is new under URP: light in combat, strong in the space view, off in Argo rooms and portraits.
- **Depth of Field** on character close-ups, with a **Depth of Field** option on the Advanced video tab to turn it off (on by default).
- Advanced video settings now apply from the first frame of each scene, without a restart.
- **Scorch marks** are drawn again on Unity 7 as in retail, and mods can opt in to longer-lasting ones. Distant shrubs now sink into the ground before they are culled, as in retail.

### Gameplay options

- **Combat Speed.** Gameplay settings offer 1x, 2x, 3x or 5x combat speed. Co-op games use the host's setting.
- **Skip Travel Animations.** A Game setting (off by default) that skips the undock, jump and arrival animations.
- **Travel Speed.** A difficulty setting (1x to 5x, per career, no effect on difficulty score) that shortens the travel days of each jump and in-system transit.
- **Diagnostic Logging.** A Game setting that turns on detailed game logs for the current session and the next launch for even fatter bug reports.

### Fixes

- **Magistracy of Canopus heraldry error.** Loading a save whose contract employer is the Magistracy of Canopus no longer logs a heraldry interpolation error and an "Invalid custom heraldry id" the first time it loads.
- **MissionControl skirmishes** no longer stall before the briefing with a null-reference error on some maps when run with BTA Light (UCU 2.x has the same error; UCU's compatibility fix now covers it).

### Mods

Mods tested so far: BTAU (20.3) passed boot, new career, skirmish, career load and travel. BEX:T passed boot, new career, career load and travel. Please report any issues you find to [issues.btucu.org](https://issues.btucu.org).

- **ModTek5-UCU and BattleHinge.** Mod support starts through [BattleHinge](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleHinge) instead of Unity Doorstop and bundles ModTek 5.x, a universal ModTek build for CoreCLR. UCU will use it instead of the version bundled with a modpack, as ModTek 4.x will not work with CoreCLR. 
- **Compatibility with retail (Mono) mods.** Adapters let mods built for Unity (2018/retail or 6) and Mono load on CoreCLR, adjusting for mods that use copies of Unity's old built-in shaders (such as CustomAmmoCategories' forest fires) that now draw with UCU's replacement shaders. Mods also find the Unity 7 shader bundle.
- **UCU's compatibility fixes for mods carry over,** for mods in co-op, combat saves with MissionControl, and several other mods (including CustomUnits, Abilifier and CustomUnitsEngineAudio).
- **Text of BTA mods:** CustomAmmoCategories, CustomActivatableEquipment and AIM show their text instead of raw `__/CAC...__` and `__/AIM...__` keys.

### For Mod Authors

None of the following ships content of its own and the code is dormant unless used by a mod designed for it. Stop by our [Discord](https://discord.gg/EwjeK3WWdG) for more information about building mods for UCU.

- **Mod save data.** Each mod can keep its own data in the career save, carried to co-op guests and kept in combat saves. See [Mod save data: notes for mod authors](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/blob/main/docs/mod-authors-save-data.md).
- **Quirks.** First-class support for UCU-style quirks: shown in the Mech Bay, MechLab, tooltips and Combat HUD; weapon quirks bind to their mount, with new head-damage and range-band to-hit stats. Adds a `UCU` block on defs, `PropulsionDef` and `BodyPlanDef`, and a capability registry.
- **Stat registry.** `StatDeclarationDef` and `QuirkDef` resource types, default stat application on spawn, load-time validation of quirks against declared stats, `Quirks[]` on chassis and unit defs, and co-op stat-registry compatibility hashing.
- **Alternate base ships.** Hooks for ships besides the Argo and the Leopard (UCU does not supply them), with host/guest validation of custom dropship definitions in co-op.
- **Hooks for pilot, AI and mech bay mods.** Pilot hooks (per-unit sortie log, pilot trait tags, roster highlights), AI hooks (path cost, target choice, position scoring, weapon facts, cell overlays), and a `MechBayRoom` field that gives a non-Argo ship its own Mech bay room.
- **Mech Bay expansion.** `UcuMechBay` bay capacity and slot APIs, scrollable Mech Bay rows past three bays, bay-type tabs (Mechs, Vehicles, Battle Armor, Infantry; hidden unless a non-'Mech bay or infantry exists), battle armor slots starting at `1000`, company vehicle roster, storage, repair and readying orders (`WorkOrderType` `106`/`107`) with `VehicleCostPerQuarter` and `BattleArmorCostPerQuarter` upkeep, and co-op sync of vehicle orders. UCU does not enable expanded Mech bays on its own.

## 2.4.10-5B (BTUCU 2.4.10 Beta 5)

BTUCU 2.4.10 Beta 5 makes the Mech Painter's camera buttons appear.

- [UCU Bugfix] **Mech Painter: camera buttons.** The four camera buttons added in 5.0.9 were there but invisible, so the painter had no way to change the view. They now show above Reset and Save, and each one moves the camera to one of the Mech Lab's four views of the 'Mech.

## 2.4.9-5B (BTUCU 2.4.9 Beta 5)

2.4.9-5B incorporates a community contribution from [mindattic](https://github.com/mindattic/Mods.BattletechUCU.SeamlessCoop) to improve the co-op user experience by making host/client joins seamless and not tied to a save, so 'the party' can form at the boot menu and follow the host through whatever they load. A melee soft-lock fix thanks to a report from @Wizard37 and rendering issues with portraits and the holotable thanks to reports from @CatoHeresy. Added camera views to the mech painter and addressed an issue in which company logos would not appear on certain Community Asset Bundle mechs. 

- [Retail Bugfix] **Melee soft lock.** A melee order with no hex to attack from no longer locks up combat; a bug in the original game. ([issue #83](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/83))
- [UCU Bugfix] **Small portraits.** PNG and JPG portraits, such as modded crew portraits, no longer break up into bright jagged pixels when drawn small, as on the mission loading screen and in mission chatter. ([issue #80](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/80))
- [UCU Bugfix] **Ship map highlights.** The room highlights on the Argo's and Leopard's ship map now draw over the right rooms instead of being stretched across the whole map. ([issue #82](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/82))
- [UCU Bugfix] **XO room holotable with Direct3D 12.** The holotable map and Leopard in the XO's room now draw when the game runs on Direct3D 12. ([issue #68](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/68))
- [New Feature] **Mech Painter: company logo and camera views.** A "Show company logo" checkbox turns a 'Mech's company emblem on or off, and the painter has the Mech Lab's four camera buttons for viewing the 'Mech from each side.
- [UCU Bugfix] **Mech Painter: emblems on modded 'Mechs.** Emblems now land in the right place on 'Mechs from Community Asset Bundle mods.
- [Multiplayer] **Co-op: the host loading a save keeps the party.** Loading a save from the host's options menu no longer asks to end the session and drops every guest; only Quit and Main Menu end a session.
- [Multiplayer] **Co-op: guests come back to the ship.** When the host loads a ship save during a battle, guests return to the ship with the host instead of being dropped to the main menu.
- [Multiplayer] **Co-op: guests follow the host into another campaign.** When the host loads a different campaign, guests load that campaign fresh instead of getting nothing or mixing it with their own.
- [UCU Bugfix] **Co-op: loading a co-op battle save no longer hangs.** Loading the host's own co-op battle save now resumes the battle instead of stopping on the load.

## 2.4.8-5B (BTUCU 2.4.8 Beta 5)

BTUCU 2.4.8 Beta 5 makes the Steam overlay work in UCU on Windows.

- [Enhancement] **Steam overlay (Windows).** Shift+Tab now opens the Steam overlay in the game; GOG installs are unchanged, and macOS stays on 2.4.7-5B.

## 2.4.7-5B (BTUCU 2.4.7 Beta 5)

BTUCU 2.4.7 Beta 5 fixes the Mech Bay and Mech Lab overlapping when refitting a 'Mech with a custom paint pattern.

- [UCU Bugfix] **Mech Bay / Mech Lab overlap.** Opening the Mech Lab on a 'Mech with a custom paint pattern no longer leaves the Mech Bay drawn over an empty lab. ([issue #79](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/79))

## 2.4.6-5B (BTUCU 2.4.6 Beta 5)

BTUCU 2.4.6 Beta 5 brings the step-by-step launcher to macOS and makes a second fix for DLAA on DirectX 12.

- [Launcher] **Mac launcher in steps (macOS).** The Mac launcher installs one step at a time like the Windows one, and opens on Home with Mods, Mod Options, Settings and Tools tabs.
- [Launcher] **Official mods from the Mods tab.** On Windows and macOS, choose which official mods to use after UCU is installed, from the Mods tab.
- [Launcher] **Updating a damaged install.** The installer no longer stops with an error when its record of your install is damaged; it checks the files and updates as usual.
- [UCU Bugfix] **DLAA on DirectX 12.** Additional support for some hardware configurations with Unity 6 and DLAA on DirectX 12. ([issue #67](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/67))

## 2.4.5-5B (BTUCU 2.4.5 Beta 5)

BTUCU 2.4.5 Beta 5 brings a new step-by-step installer and launcher, and hardens DLAA (NVIDIA DLSS anti-aliasing) on DirectX 12.

- [Launcher] **New installer and launcher layout (Windows).** Installing goes one step at a time, and the launcher opens on Home with Mods, Mod Options, Settings and Tools tabs; the buttons stay inside the window on small and high-DPI screens.
- [Launcher] **Mod Options: defaults and reset.** On Windows and macOS, set a mod back to its defaults, or reset every mod at once.
- [UCU Bugfix] **DLAA on DirectX 12.** Hardened DLAA against screen flashing on DirectX 12. ([issue #67](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/67))

## 2.4.4-5B (BTUCU 2.4.4 Beta 5)

BTUCU 2.4.4 Beta 5 adds a Mod Options tab to the launcher, lets co-op players move together before contact, and fixes mod pack linking.

- [Launcher] **Mod Options tab.** Change your mods' settings from the launcher, outside the game, on Windows, macOS and Linux. (UCU version of the publicly available mod options mod at modoptions.btucu.org)
- [Multiplayer] **Co-op: move several 'Mechs at once before contact.** Players no longer wait for each other's moves until combat begins -- movement is only locked once engaged.
- [UI] **Blocked Players has its own window.** The Multiplayer settings tab was removed for spacing; open **Blocked Players** from the game browser or the campaign multiplayer panel.
- [Launcher] **Mod linking works on a fresh install.** Linking a mod pack no longer refuses because of the Mods folders UCU's own installer created. Link BTA is now **Link mods**, and names the pack you're linking. ([issue #76](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/76))
- [Mod Adapter] **No more error spam from PPC fire with CustomAmmoCategories.** ([issue #69](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/69))

## 2.4.3-5B (BTUCU 2.4.3 Beta 5)

BTUCU 2.4.3 Beta 5 improves the Mech Painter UI in Mech Bay, fixes the macOS launcher's "Check for updates" and self-update restart flow, and fixes a macOS ARM64 native Wwise audio bank release bug.

- [UI] **Mech Painter UI upgrades.** A scrollable paint-job dropdown with previews, an upward crest and decal flyout, and **Save and Apply to All Mechs** that matches paint schemes by livery name.
- [Launcher] **macOS launcher: Check for updates** now re-runs the update, and the launcher restarts into the new version correctly.
- [UCU Bugfix] **macOS ARM64 native audio fix (issue #75).** Stopped unloading a native Wwise bank that a retired audio snapshot still holds, preventing macOS audio from dropping out across bank transitions.

## 2.4.2-5B (BTUCU 2.4.2 Beta 5)

BTUCU 2.4.2 Beta 5 bundles the `MechPaint-ucu-patterns` transfer pack so MW5 patterns apply distinctly instead of falling back to stock textures, adds **Save and Apply to All Mechs**, and ships macOS Mech Painter staging and transfer support.

- [New Feature] **Bundled Mech Painter pattern pack and clear job labels.** Includes `MechPaint-ucu-patterns` with per-skin job mappings, marks unmapped entries `(colors only)`, and limits the bare-metal option to jobs with mapped bare coverage.
- [New Feature] **Save and Apply to All Mechs.** Bulk-applies the selected paint job and colors to compatible active/readying 'Mechs (preserving each recipient's decal) and reports any unsupported slots.
- [New Feature] **macOS Mech Painter support.** Stages `MechPaintProof`, bundled paint packs, and the `mech-painter-prep.sh` transfer wrapper on macOS installs, plus a mod-author guide in `docs/mod-authors-mech-painter.md`.

## 2.4.1-5B (BTUCU 2.4.1 Beta 5)

BTUCU 2.4.1 Beta 5 fixes Mech Bay UI layout overlapping the hardpoint summary and adds CustomUnits compatibility for BTA in Mech Painter.

- [UI] **Mech Bay hardpoint layout clearance.** Adjusted the Mech Bay nav and unit-info widgets so the info panel and hardpoints no longer crowd or overlap.
- [Mod Adapter] **BTA / CustomUnits Mech Painter compatibility.** Updated `MechPaintProof` (`PaintCustomization`, `CustomUnits.CustomMechRepresentationSimGame`, and `CustomPropertyBlockManager` hooks) so Mech Painter works cleanly on CustomUnits 'Mechs in BTA.

## 2.4.0-5B (BTUCU 2.4.0 Beta 5)

BTUCU 2.4.0 Beta 5 adds an in-game Mech Painter for per-'Mech custom paint jobs in Mech Bay, eliminates CustomAmmoCategories `_ColorBB` missing-property log spam during missile volleys, and fixes a crash on exit when ModTek 4.5.2+ unloads in-memory mod sound banks.

- [New Feature] **Mech Painter.** Paint individual 'Mechs from Mech Bay with MW5-style paint jobs, custom `#RRGGBB` colours, a bare-metal option and per-'Mech decals (saved per career).
- [Mod Adapter] **BTA / CustomAmmoCategories:** missile volleys no longer flood the log with missing-property errors. ([issue #69](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/69))
- [Mod Adapter] **ModTek 4.5.2+: fixed crash when unloading mod sound banks on exit.** ModTek's in-memory Wwise sound banks are now unloaded with their memory address so quitting with modded audio no longer crashes. ([issue #73](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/73))

## 2.3.18-4B (BTUCU 2.3.18 Beta 4)

BTUCU 2.3.18 Beta 4 fixes the Star Map getting stuck over other Argo rooms, Pacify Area objective soft-locks after loading an in-mission combat save, and MissionControl losing map triggers after loading a combat save.

- [UCU Bugfix] **The Star Map no longer gets stuck over other rooms** when you leave Navigation through the left menu. ([issue #54](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/54))
- [Mod Adapter] **Combat saves: Pacify Area and other objectives no longer soft-lock** after loading an in-mission save. ([issue #72](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/72))
- [Mod Adapter] **BTA: a battle loaded from an in-mission save no longer loses its mission events** (a third lance never dropped in). ([issue #71](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/71))

## 2.3.17-4B (BTUCU 2.3.17 Beta 4)

BTUCU 2.3.17 Beta 4 fixes local-network game discovery, co-op vehicle miss desyncs, move-preview weapon hit chances, duplicate screenshots, and post-mission memory leaks.

- [UCU Bugfix] **LAN multiplayer games now appear in the server list.** Local-network discovery broadcasts were being blocked on Windows; LAN games now show up reliably without needing Direct Address.
- [UCU Bugfix] **Fixed co-op desyncs when shots miss vehicles.** Missed non-LRM attacks against vehicles could disagree between host and guest; they now stay in sync.
- [UCU Bugfix] **Move-preview weapon hit chances now match firing lines.** Hovering over an enemy that your 'Mech would lose sight of at the chosen move tile (or cannot fire at) no longer shows a bogus hit percentage when no firing line is drawn to it.
- [UCU Bugfix] **No more duplicate screenshots on the Argo.** Taking a screenshot with `Ctrl+K` or `Ctrl+Shift+K` saved a second broken image from an inactive camera; it now saves only the active view. ([issue #66](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/66))
- [Performance] **Reduced memory growth across missions.** Fixed leaks where contract data and pilot stats kept finished battles in memory after returning to the Argo.

## 2.3.16-4B (BTUCU 2.3.16 Beta 4)

BTUCU 2.3.16 Beta 4 fixes local-network Campaign Multiplayer discovery, co-op guest transitions past post-mission cutscenes and story dialogue, GOG DLC shader overlays, and Reserve hover previews, alongside Windows installer 1.0.15.0 and macOS launcher 1.0.7.0 updates.

- [UCU Bugfix] **LAN discovery works for Campaign and Career Multiplayer** on machines with several network adapters (VPN, Hyper-V, WSL).
- [UCU Bugfix] **Co-op guests move on to the Argo after salvage instead of waiting on host cutscenes or story dialogue.** Guests are no longer held on the After Action screen until the host finishes post-mission story beats, and contracts that skip mission results release guests cleanly.
- [UCU Bugfix] **Co-op Reserve hover shows only your own 'Mechs.** Hovering Reserve in co-op now previews only the local player's deferrable 'Mechs instead of highlighting remote/enemy units.
- [UCU Bugfix] **GOG DLC shader overlay patches.** Added GOG-variant `.ucubp` overlay patches for Flashpoint, Urban Warfare, and Heavy Metal so GOG installs load UCU shaders cleanly instead of falling back to the unpatched retail bundles.
- [Launcher] **Installer and launcher updates.** Windows Setup `1.0.15.0` and macOS launcher `1.0.7.0` remember your BATTLETECH folder, select official UCU mods by default, and give the Install / Update tab more room.

## 2.3.15-4B (BTUCU 2.3.15 Beta 4)

BTUCU 2.3.15 Beta 4 fixes the combat map border, stops the Store list from going on forever, and brings the macOS fixes published since 2.3.14-4B into a full release.

- [UCU Bugfix] **The combat map border is retail's thin line again.** The edge of the battle area was drawn as a thick band, because UCU had changed how that line is computed. It now looks as it does in the base game. ([issue #64](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/64))
- [UCU Bugfix] **Store: the item list stops at its top and bottom again** instead of scrolling past either end. ([issue #63](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/63))
- [Retail Bugfix] **Reputation now pays the contract bonus its tooltip promises** (+15% when Honored to −90% when Loathed) on generated contracts. Contributed by @wyaeld.
- [Retail Bugfix] **The Store shows the price it actually charges.** An item in limited stock with its own discount or markup was charged at a different price from the one shown. The list, the cost panel, the funds check and the confirmation now use the charged price. This was a bug in the base game. Contributed by @wyaeld.
- [Retail Bugfix] **Reputation changes with a faction's enemies follow each enemy's own limits.** When limiting that change, the base game checked whether the faction you gained reputation with, rather than the enemy, was the Mercenary Review Board. Contributed by @wyaeld.
- [Launcher] **macOS: includes the two fixes published as updates to 2.3.14-4B:** mods run natively on Apple silicon, and the launcher is the notarized app. ([issue #62](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/62))

## 2.3.14-4B (BTUCU 2.3.14 Beta 4)

BTUCU 2.3.14 Beta 4 adds support for the UCU Official Mods repository, a launcher setting for retail's weighted hit numbers, off by default, and fixes backer 'Mech skins showing as solid pink in combat, a Store screen that showed one 'Mech's equipment on others, loading saves edited outside Steam, and co-op desynchronizations with mods, mostly in BTA.

- [Launcher] **UCU Official Mod Support** The launcher now includes an option for official UCU mods. These are mods that are in line with UCU's mission of optimization and bugfixes that do not conflict with modpacks or alter gameplay. A UCU fix becomes an Official Mod if it doesn't require changes to the game engine.
- [Launcher] **MacOS: GUI Launcher** MacOS now gets a graphical launcher automatically installed, similar to the Windows launcher.
- [Settings] **Launcher: new *Use Weighted Hit Numbers* setting, off by default.** Off removes retail's hidden shift of the real to-hit chance; *On* restores it (also `-use-weighted-hit-numbers=true|false`). Co-op always uses retail's weighting. Contributed by @wyaeld.
- [Retail Bugfix] **Store: one 'Mech's equipment no longer shows up on other complete 'Mechs** after visiting a store with none for sale; a bug in the original game. ([issue #60](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/60))
- [UCU Bugfix] **Backer 'Mech skins now draw in combat (e.g. the Umbra Shadow Hawk).** In combat they could show as solid pink while looking right in the 'Mech Bay. ([issue #61](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/61))
- [UCU Bugfix] **Saves edited outside Steam load again.** A save rewritten by an editor such as the BattleTech Save Editor is smaller than the size Steam recorded, and the game refused to load it from Steam Cloud. UCU now loads what the file holds and still rejects a truncated one.
- [Mod Adapter] **Co-op with mods, mostly BTA: fixed several desynchronizations and repeated resyncs.**
- [Launcher] **Launcher: linking a pack as *Another ModTek v4 pack* no longer adds a note that the folder looks like a different pack.**
- [New Feature] **macOS: mods run natively on Apple silicon** instead of under Rosetta. This needs ModTek 4.5.2 or newer; BTA 20.3's older one must be updated first. ([issue #62](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/62))
- [Launcher] **macOS: the launcher is no longer refused as "damaged".** It is now the same Apple-notarized app as the setup download; update the launcher, then press **Update / repair**.

## 2.3.13-4B (BTUCU 2.3.13 Beta 4)

BTUCU 2.3.13 Beta 4 fixes a co-op desynchronizations and crashes with BEX:T and BTA, and brings native audio output and an ambient-sound fix to Apple silicon Macs.

- [Enhancement] **macOS (Apple silicon): native audio output is on by default.** Sound is rendered and resampled on a dedicated native worker instead of the game's own thread, to avoid playback underruns during stalls. No launcher setting or opt-in is needed; Intel Macs keep the existing output. Contributed by @gkirkpatrick.
- [UCU Bugfix] **macOS: ambient sounds keep their volume and distance when their sound bank loads later.** A muted or far-away ambient sound set before its bank loaded was forgotten and played at full volume. Contributed by @gkirkpatrick.
- [Mod Adapter] **Co-op with mods (BEX:T and BTA): fixed several desynchronizations and repeated resyncs, and a guest that failed to apply the host's campaign.**


## 2.3.12-4B (BTUCU 2.3.12 Beta 4)

BTUCU 2.3.12 Beta 4 makes DirectX 12 with multi-core rendering and 30ms AI thinking the launcher defaults, fixes mod functionality on Apple silicon Macs, and fixes the ('totally unplayable') layout of the privacy notice's bullet points.

- [Settings] **DirectX 12 with multi-core rendering and 30ms AI thinking are the launcher defaults.** Choose *DirectX 11* or *20ms* on the Settings tab to go back.
- [Mod Adapter] **macOS (Apple silicon): Mod loading is fixed.** The mod loader was missing the Apple silicon fixes it needs, so a modded start stopped inside ModTek before the game loaded. They are now in the mod loader UCU installs. ([issue #57](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/57))
- [UCU Bugfix] **macOS: sound is produced ahead of time on its own thread,** so a game stall no longer makes sounds tick or repeat. Contributed by @gkirkpatrick.
- [Mod Adapter] **BEX:T co-op: the host's AUTO/MANUAL deploy choice now reaches the guest, and several desynchronizations and a guest crash after a resync are fixed.**
- [UI] **The privacy notice's bullet points line up.** Each bullet's first line began far into the panel instead of at the margin, because a tab in the text was drawn ten times too wide. It is now as wide as in the original game.

## 2.3.11-4B (BTUCU 2.3.11 Beta 4)

BTUCU 2.3.11 Beta 4 adds NVIDIA DLAA anti-aliasing on Windows, fixes a melee click bug from the original game and a Mac hang at Deploy, and makes Mac unlock errors clearer.

- [New Feature] **NVIDIA DLAA anti-aliasing on Windows.** A new launcher setting, NVIDIA DLSS (Off / DLAA), smooths edges with NVIDIA DLAA in place of the game's own TAA. It needs an NVIDIA RTX graphics card; without one, the game keeps its own anti-aliasing.
- [Retail Bugfix] **In a melee preview against a target with no evasion, the ATTACK button and approach markers take mouse clicks.** They ignored the mouse; Enter still worked. It was reported on macOS, but the cause is in the original game's code, so the fix applies on every platform. Contributed by @gkirkpatrick.
- [Settings] **A `-skip-intro` launch option skips the intro cinematics.** Add it to Extra launch options on the launcher's Settings tab.
- [UCU Bugfix] **macOS: the game finds the original game's audio on a GOG install,** so there is sound and Deploy works. ([issue #55](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/55))
- [Launcher] **macOS: when the install tool can't reach the unlock server, it says why.** It used to print only "The SSL connection could not be established" and drop the underlying cause. ([issue #53](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/53))

## 2.3.10-4B (BTUCU 2.3.10 Beta 4)

BTUCU 2.3.10 Beta 4 is a launcher update: the game itself is the same as in 2.3.9-4B.

- [Launcher] **The launcher checks a linked mod pack before it starts the game.** If the pack was moved or uninstalled, added or removed mods, or changed its ModTek version since it was linked, or a UCU update left old mod-loader files in place, Play says what changed and offers to link the pack again.
- [Launcher] **Browse opens the Windows folder picker.** Replaced the 'clicky on each individual folder to find the path to the directory' UI window with a proper click/type/paste navigation UI.

## 2.3.9-4B (BTUCU 2.3.9 Beta 4)

BTUCU 2.3.9 Beta 4 launches our first proper MacOS release and launcher, fixes a retail routing bug, an issue with GOG DLC mech skins, enhances SVG support, and fixes several issues in our MacOS prerelease in anticipation of a full release.

- [UCU Bugfix] **A mech wearing a backer skin no longer stops the lance spawn or loops in the Mech Bay.** The original game's backer skins and emblems are now in the game. ([issue #50](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/50))
- [Retail Bugfix] **AI units following a route walk the planned path to the edge of their reach.** A convoy on a base platform drove into the corner and stuck there; it now drives down the ramp. It is a fix to the original game. Contributed by @wyaeld.
- [UCU Bugfix] **An SVG file with a repeated attribute loads as it did in the original game.** Mod icons that carry one, such as BTA's clan star, were rejected and did not appear; they appear now.
- [Launcher] **The launcher explains the AI Thinking Time setting.** Hover over the setting to see what it does.
- [UCU Bugfix] **macOS: cinematics play once.** Every cinematic played twice. ([issue #29](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/29))
- [UCU Bugfix] **macOS: cinematics render and keep the original game's brightness.** A cinematic could show a black picture, and what it showed was about a third as bright as the original game's; it now shows the movie as the original game does. ([issue #28](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/28))
- [UCU Bugfix] **macOS: the game finds the original game's audio in any Steam library,** and starts without sound instead of stopping on a black screen when it finds none. ([issue #26](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/26))
- [UCU Bugfix] **macOS: mod SVG icons load.** Without the SVG importer's native library, a Mac player showed none of the icons that mods load as SVG.
- [Launcher] **macOS (rebuild): a launcher window,** *BattleTech UCU Launcher.app*, with the Windows launcher's tabs (Home, Install / Update, Mods, Settings, Tools).
- [New Feature] **macOS (rebuild): the GOG version of the game runs without GOG Galaxy.** DLC ownership is read from the game's own files, saves stay on the computer, and achievements and Galaxy co-op are off.
- [New Feature] **macOS (rebuild): ModTek mods run in the Mac app.** Turn on mod support from the launcher's Mods tab or with `ucu mods on`, put mods in `BattleTech.app/Contents/Resources/Mods`, and start the game with *BattleTech with mods.command*. A modded game runs as the Intel build, under Rosetta 2 on Apple silicon.

## 2.3.8-4B (BTUCU 2.3.8 Beta 4)

Almost entirely co-op updates, including one that blocks other players from starting a turn while another player is mid-turn (e.g. if you move a unit but have not fired yet, no other player can move until you have ended that unit's turn).

- [Multiplayer] **In co-op, only one unit at a time is in the middle of its turn.** One player's unit could move and fire while a teammate's unit had moved but not yet fired, which the single-player game never allows. While any unit on the shared team is mid-activation, the other players now wait and see "<player> is acting with <unit>".
- [Multiplayer] **In co-op, the guest's Argo follows the host more closely.** Guests return to the Argo with the host for story scenes after a mission, see the host's course right away, and their Timeline, finance and ship panels and time widget follow the host's clock.
- [UI] **The Join Campaign screen tells a Steam or GOG player how friends join.** Friends join through the store's own invite or Join, which this list never shows; the screen now says so, and the Direct Address box says a SteamID works there.
- [Retail Bugfix] **Every unit's turn-order icon shows in a modded encounter with more teams than the combat HUD has columns.** Empty placeholder teams no longer take columns, so every unit's turn-order icon shows. It is a fix to the original game, mostly reached with mods.


## 2.3.7-4B (BTUCU 2.3.7 Beta 4)

Some retail bugfixes and an improvement to save write performance.

- [Retail Bugfix] **A system owner's reputation is set to the value the game asks for.** The original game treated setting the owner's reputation as adding to it, so changing it from 80 to 50 stored 20. A save that holds a wrong value corrects itself the next time it loads or you arrive in a system. Contributed by @wyaeld.
- [Retail Bugfix] **The AI no longer reads vehicles without a turret as having no hit points left.** The LRM and SRM Carriers and both Swiftwinds counted a turret they don't have, at 0, when the AI weighed an attack on them; the AI now skips the turret on a vehicle that has none, as the game's own destruction check does. Contributed by @wyaeld.
- [Retail Bugfix] **Three checks no longer fail on data the original game doesn't ship:** the AI's exposed-unit check, the turn-order icons for an extra team, and the negotiation screen's priority salvage count. Contributed by @wyaeld.
- [Performance] **Saving copies less data.** Each part of a save is written straight into one buffer of the right size instead of a growing one that is then copied. Contributed by @gkirkpatrick.
- [Launcher] **macOS: the install tool no longer fails partway through a full install.** It saved its progress record while files were still being added, which could stop the install with an error.

## 2.3.6-4B (BTUCU 2.3.6 Beta 4)

- [Settings] **AI thinking time per frame is configurable.** The launcher's Settings tab has a new choice, AI Thinking Time: 20ms (the default, retail setting) or 30ms. At 30ms, the AI plans its moves in fewer frames for more responsive play. In co-op the host's setting is the one that counts. Contributed by @wyaeld.

## 2.3.5-4B (BTUCU 2.3.5 Beta 4)

- [UCU Bugfix] **In co-op, every player can Reserve again.** Reserve was hidden for everyone in co-op; it now moves only your own units in the current phase to the next one, as in the original game, and leaves your partner's units where they are.

## 2.3.4-4B (BTUCU 2.3.4 Beta 4)

- [Performance] **Maps load faster and the UI does less needless work.** Three speed-ups from a contributor to light sorting, UI animation and the draw list.
- [New Feature] **A macOS build is available for testing** as a separate pre-release at the same version. It is in testing and not yet approved.

## 2.3.3-4B (BTUCU 2.3.3 Beta 4)

- [UCU Bugfix] **Co-op: fixed several differences between host and guest** (movement reticle, pilot portraits, enemy initiative icons and turn banners, and an ambush objective).
- [Launcher] **The installer no longer writes over another copy of BATTLETECH.** A folder holding the original game, or a copy of it from another store or library, is now refused before anything is written.

## 2.3.2-4B (BTUCU 2.3.2 Beta 4)

This is a bugfix release that includes a fix to loud and/or repetitive Battle Armor sounds in modpacks like BTA that use battle armor, a D3D12 texture issue, a combat log fix, and an update to the installer for widescreen resolutions. 

- [Mod Adapter] **With mods, the Combat Log mod's window shows its resize grip again.** ([issue #31](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/31))
- [Mod Adapter] **With CustomUnits mods (BTA and others), engine sounds no longer pile up during a battle,** most noticeably with battle armor. Idle units sound quieter than before.
- [Mod Adapter] **With in-mission saves on and Abilifier (BTA and others), pilots keep their resolve when a battle is loaded.** Saves made before this update start at 0 and gain resolve as usual. ([issue #45](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/45))
- [UCU Bugfix] **D3D12 no longer draws red lines when a texture filter is forced from outside the game** ([issue #44](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/44)). The screen's colour-grading table was read in a way a forced filter blended into red lines; UCU now reads it so the filter cannot touch it.
- [Launcher] **The launcher window resizes and opens tall enough for Install / Update** ([issue #46](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/46)). It was a fixed size, so the Install / Update page scrolled even on a widescreen display.
- [Launcher] **This update changes the package format.** Players who update by hand download the full package once, and need the new installer.

## 2.3.1-4B (BTUCU 2.3.1 Beta 4)

This is a bugfix release that fixes a long-standing retail bug in which a mech could spawn on a tile and then not be able to move (see below for details!). Additional fixes clean up video playback, add better support for BEX:T (we left out submod compatibility last time! sorry about that), make the launcher a little more forgiving, it now recognizes Hyades Rim and BEX:T. 

- [UCU Bugfix] **Story and intro cinematics are no longer washed out and grainy** ([issue #37](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/37)). They were drawn with the wrong material, so their colours were converted twice; they now show the picture the video file contains.
- [Launcher] **An edited `settings.json` no longer stops the install, and GOG DLC is no longer lost.** Mod installers such as BEX:T's and BTA Universe's edit that file. ([issue #40](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/40))
- [Launcher] **A failed update no longer leaves a mixed install, and *Verify* can repair it.** ([issue #40](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/40))
- [Launcher] **The launcher offers a newer launcher and restarts into it.** An installed launcher updated the game but not itself; it now checks the release, asks, and restarts into the new one.
- [Launcher] **The launcher recognizes BattleTech Extended: Tactics (BEX:T)** ([issue #39](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/39)). The *Mods* tab has a *BEX:T* choice; before, a BEX:T install was mistaken for BattleTech Advanced.
- [Mod Adapter] **With BEX:T, the launcher's in-mission saves box now enables the save button in a mission.** BEX:T has its own block on mid-mission saving, which the box did not lift; a BEX:T save now also keeps its tabletop damage and no longer doubles the parts BEX:T adds.
- [Mod Adapter] **Co-op with mods (BEX:T, BTA, StrategicOperations, CustomUnits): fixed many desynchronizations and repeated resyncs, and a guest stuck on the mission load screen.**
- [Launcher] **Hyades Rim is a supported mod pack, and the launcher knows it.** The *Mods* tab has a *Hyades Rim* choice.
- [Mod Adapter] **With XAI or BTA Light, Barracks skill upgrades work again** ([issue #36](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/36)). Clicking a skill pip spent no experience and Confirm stayed grey, because the Abilifier mod found a hidden copy of the panel; UCU now hands it the panel you clicked.

- [UCU Bugfix] **Magenta effects on the Argo and the dropship no longer last the whole session** ([issue #38](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/38)). UCU gave up loading an effect shader after 20 failures; it now tries again on every new screen, and `Player.log` says why if it still fails.

- [UI] **Difficulty checkboxes show when they are ticked** on the difficulty, name and appearance screens and in the Skirmish MechBay. ([issue #41](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/41))
- [UCU Bugfix] **Bounced light now covers thin and overlapping surfaces on 20 maps.** The realtime GI bake left out thin strips and overlapping parts of props, so those parts took their bounced light from a nearby surface instead of their own; on Story mission 9 that cost the cement walls their light. 
- [Mod Adapter] **BEX:T's Expansion Pack loads again** ([issue #42](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/42)). The game showed an error popup at start and the mod's features did not load, because UCU's newer engine has a second, ambiguous version of a math function the mod looks up by name.
- [UCU Bugfix] **Co-op: the guest returns to the Argo cleanly after a mission, including when the host leaves first.**
- [Retail Bugfix] **'Mechs and vehicles no longer arrive on a hex they can't walk off.** An old bug in the original game, more likely with BTA's wider hexes.
- [Enhancement] **Shortened Release Notes**: It's a changelog, not a pulitzer entry. Pruned unnecessary explanation from all items.

## 2.3.0-4B (BTUCU 2.3.0 Beta 4)

### New BT-UCU Team Members

We'd like to welcome @wyaeld and @gkirkpatrick to the development team. Both have been very resourceful in helping triage issues even before they had access to do very much, and we're excited to grow the BTUCU tent and leverage their experience! Beta 4 incorporates several updates from @gkirkpatrick's BTATuneUp project. 

### Multi-core rendering with DirectX 12, new netcode, modpack + MP pass, camera fixes, MP speed-up enabled

The headline updates for Beta 4 are DirectX 12 with multi-core rendering (opt-in in the launcher), a from-scratch rewrite of the career/campaign netcode, a fix for 'why is this camera showing me nothing', and the many multiplayer and modpack fixes below from investigating issue #24, with expanded documentation on [what UCU changes so that mods will work in MP and with combat saves](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/blob/main/docs/mods/README.md).

- [New Feature] **Direct3D 12 with multi-core rendering is now an option in the launcher's *Settings* tab;** DirectX 11 remains the default. In one test on one PC it averaged about 104 frames per second against 87 on DirectX 11.
- [UCU Bugfix] **DLC, effects and 'Mech graphics now draw with UCU's updated shaders, including with ModTek and BattleTech Advanced.** Those asset bundles used shaders built for the 2018 game; they now use the same updated shaders as the rest of UCU. Nothing should look different; if something does, please tell us.
- [Retail Bugfix] **The percent and money text on contract results and in events no longer logs an error.** On installs with no mods (GOG included), the game logged an error while it built these lines.
- [Mod Adapter] **Mod map loading failures throw correctly.** A mod map in an asset bundle that was missing or failed to open used to count as loaded and never started; it now stops with an error, and mod maps in asset bundles now load.
- [Mod Adapter] **With mods, a mod's hover text no longer stays on the cursor,** and its coloured text draws in the intended colour. ([issue #21](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/21))
- [Mod Adapter] **With mods, a mod's coloured text now draws in its intended colour** ([issue #21](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/21)). Text a mod drew in a colour, such as the Combat Log mod's resize grip, came out too dark; it now draws as in the original game.
- [Mod Adapter] **In-mission saves with mods (MissionControl, BTA, CustomUnits, CustomAmmoCategories, CustomActivatableEquipment): saves made in custom contracts now load, and a loaded battle keeps its lances, effects, weapon modes and auras.** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24))
- [Mod Adapter] **Co-op with mods (BTA, MissionControl, CustomUnits, IRTweaks, CustomAmmoCategories, StrategicOperations, PanicSystem and others): many fixes for desynchronizations, repeated resyncs, rejoin failures, different enemy units and mismatched dice rolls. A resync also freezes the game for less time.** ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24))
- [New Feature] **Co-op over Steam: invite friends from the game.** The host's Multiplayer panel shows **INVITE FRIENDS**; friends join without an address or port forwarding. Direct and LAN connections still work. ([issue #29](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/29))
- [New Feature] **Co-op on GOG: invite friends from GOG Galaxy.** A GOG host gets a friends-only Galaxy lobby with **INVITE FRIENDS**, and friends join with **JOIN** from their Galaxy friends list. This is untested between two GOG accounts, so please report issues.
- [Multiplayer] **Co-op: *Speed up combat* and the fast-forward key now work.** The host's setting applies to everyone in the contract. ([issue #30](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/30))
- [Performance] **Co-op with large modpacks: shorter stalls when the campaign is sent.** UCU now builds and unpacks the campaign snapshot off the main thread, cutting the host's freeze on a room change from about 6 seconds to about 2 in one BTA session.
- [UCU Bugfix] **Co-op: the other player's jump jets, melee and death-from-above work again,** including orders mods add. ([issue #33](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/33))
- [Enhancement] **The melee camera shows the hit.** Courtesy of @wyaeld, the melee close-up camera now starts where it was meant to and rises above terrain that would hide the 'Mechs.
- [Retail Bugfix] **The Mech Bay no longer piles up hidden copies of 'Mech models.** (@gkirkpatrick's BTATuneUp project) Every visit added copies to the object pool, so a long session kept growing. The original game has this bug too.
- [Retail Bugfix] **Urban Warfare's building list is cleared when a battle ends.** (@gkirkpatrick's BTATuneUp project) It kept the first city map's buildings until you quit, so later maps' *urban cars* option changed the wrong ones. The original game has this bug too.
- [Performance] **The loader's cap on light loads in flight is 512 instead of 10.** (@gkirkpatrick's BTATuneUp project) The old cap left most of each frame's requests for the next frame during loads.
- [UCU Bugfix] **The first-launch welcome popup no longer appears.** It named online services UCU does not offer. The privacy notice still shows.
- [Retail Bugfix] **Leaving a battle no longer logs an error or leaves pilot voice-line objects behind.** After a battle ended, the original game kept its pilot voice-line queues running, which logged an error and kept them in memory.

## 2.2.3-3B (BTUCU 2.2.3 Beta 3)

- [UCU Bugfix] **With BTA, the drop ship on the mission briefing and loading screen no longer turns into a magenta rectangle** ([issue #28](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/28)). The 2.2.2-3B change that frees UCU's material copies ran too early; it now waits for the load to finish.

## 2.2.2-3B (BTUCU 2.2.2 Beta 3)

- [Mod Adapter] **Co-op with mods: both players' games now agree on the battle.** With BattleTech Advanced several mods rolled their own random numbers and IDs on each PC, so a joining player was dropped with "REJOIN FAILED"; UCU's mod loader now makes them the same, and fixes several stat and component-order differences. ([issue #24](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/24))
- [Mod Adapter] **Co-op with mods: stat and component-order differences between the two games no longer break the check.**
- [UCU Bugfix] **Objects and rocks no longer vanish for a frame as they change detail level.** Thanks to wyaeld, who found the cause and wrote the fix. ([issue #18](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/18))
- [Performance] **Less memory kept between contracts** ([issue #22](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/22)). UCU kept each played map's terrain textures and material copies until you quit; both are now released when the map unloads, as in the original game.

## 2.2.1-3B (BTUCU 2.2.1 Beta 3)

- [Launcher] **Linking BattleTech Advanced works with a missing Steam library drive** ([issue #25](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/25)). The Link-BTA script stopped with an error if a Steam library was on a drive that no longer exists; it now skips it.
- [Launcher] **Linking BattleTech Advanced no longer refuses UCU's own Mods folder** ([issue #25](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/25)). A Mods folder holding only UCU's own folders, which the in-mission saves checkbox creates, now counts as empty.
- [Launcher] **The launcher no longer calls every BattleTech Advanced install RogueTech.** It checked for RogueTech first, and BattleTech Advanced ships a mod with a similar name; it now checks for BattleTech Advanced first.
- [Launcher] **The launcher can update the install it sits in** ([issue #27](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/27)). It now refuses a folder only when that folder holds the installer package itself.
- [Launcher] **The launcher no longer freezes when you pick an existing install in "Install to".** It made the window stop responding for about 30 seconds; it now reads the folder in the background with a progress bar.

## 2.2.0-3B (BTUCU 2.2.0 Beta 3)

- [New Feature] **Experimental: in-mission saves with mod packs.** An option on the *Mods* tab (off by default) adapts several mods so mid-mission saves can load; keep saving before and after missions.
- [Performance] **Big drops no longer stall the battle.** With many units dropping at once the first player turn came after 26 seconds instead of 85. ([issue #14](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/14))
- [Mod Adapter] **Co-op with mods: the joining player's mission starts** ([issue #20](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/20)). With MissionControl the joining player's game never loaded the mission; UCU now starts the contract the way the original game does.
- [Mod Adapter] **Mods that change buying a 'Mech load again.** Some BattleTech Extended and Advanced mods (Quirks, Quirks Plus, Roles, IRTweaks, EngineSize) failed to load because UCU's co-op purchase check sat inside the game's add-a-'Mech code; it now runs from the caller.
- [UI] **Co-op chat can be minimized.** A "-" tab on the chat panel folds it to a "CHAT +" bar; messages that arrive meanwhile are there when you reopen it.
- [Performance] **Textures use the original game's image data.** Textures now use the 2018 game's own image data from your install instead of Unity 6's re-encoded copies, which cuts the build size by about a third and should fix some texture issues.
- [Mod Adapter] **BattleTech Extended: Tactics combat loads.** A battle stuck on "Preparing for Combat" because one of its mods (BTDebug) looks up two drawing shaders by name; UCU's mod loader now supplies them.
- [Mod Adapter] **RogueTech: CustomUnitSpawn loads.** It failed to start because Unity 6 renamed the `min` and `max` arguments it asks for; UCU's mod loader answers to the old names. RogueTech is incompatible: it requires the RT launcher, which requires the retail .exe.
- [UCU Bugfix] **Changing gamma or quality no longer minimizes the game.** The display mode is now re-applied only when the resolution (or, in fullscreen, the monitor) changes.
- [Retail Bugfix] **Cosmetic retail bug in contract results page fixed.** The expanded objectives could show an ERROR line instead of "Contract payment increased by ...". It was harmless.
- [Performance] **DLC 'Mechs select faster and use less memory.** Selecting a Heavy Metal, Flashpoint or Urban Warfare 'Mech no longer freezes the game for about four seconds. ([issue #12](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/12))


## 2.1.5-2B (BTUCU 2.1.5 Beta 2)

- [New Feature] **GOG support.** UCU runs on both the GOG and Steam editions. The installer copies the GOG files UCU needs, DLC follows your GOG ownership, and saves and achievements go to GOG; Steam isn't needed. Run the installer again after buying a DLC.
- [UCU Bugfix] **Co-op join stuck on "Receiving the campaign..." with big careers** (a BattleTech Advanced career is about 12 MB). The joining player now keeps the download, and sees a message if it can't be loaded. ([issue #9](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/9))
- [Launcher] **The installer is now a launcher.** One window with five tabs: *Home* (version and Play), *Install / Update*, *Mods* (mod support and linking a pack, replacing `Link BTA.cmd`), *Settings* (DirectX 11 or 12, launch options) and *Tools* (verify, logs, bug report, shortcuts). RogueTech has not been tested.
- [Mod Adapter] **Mod packs on Linux and Steam Deck.** Under Proton, BattleTech Advanced 20.3 and other ModTek 4.4.x packs no longer get stuck repeating "ModTek died" while loading; BTA loads and plays a skirmish. A BTA career and loading saves are not yet tested under Proton. ([issue #13](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/13))
- [Mod Adapter] **Mods that look for the game's popup layer** find it again: it has the original game's name, PopupRoot, so LootMagnet's shift-click sale should work (not yet re-tested). ([issue #16](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/16))
- [UCU Bugfix] **Mech Bay tile outlines** and the frame around the selected tile are drawn again. ([issue #15](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/15))

## 2.1.4-2B (BTUCU 2.1.4 Beta 2)

- [Retail Bugfix] **Skirmish launch.** Pressing Play right after the lances fill in could freeze the load; a bug in the original game.
- [UCU Bugfix] **Co-op game data check.** It no longer depends on file order or line endings, which had refused two BattleTech Advanced installs with identical content. `mp-defhash.tsv` next to `Player.log` lists the checked files if a join is refused.
- [Retail Bugfix] **Blank rows on the salvage screen** (and other item lists such as the Mech Lab inventory) no longer take up space showing nothing. ([issue #8](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/8))
- [Retail Bugfix] **Loading a mid-battle save with mods** no longer leaves the load screen stuck with BEGIN doing nothing; a bug in the original game.
- [Launcher] **Smaller installs on the same drive as BATTLETECH.** On the same NTFS drive the installer links the large files (10.8 GiB) to BATTLETECH's instead of copying them; files you might edit are still copied.
- [Launcher] **Link BTA with more than one UCU install.** Run from an install's `ModSupport` folder, `Link BTA.cmd` and
  `link-bta.sh` now link that install, instead of listing every UCU install in your Steam libraries and asking.
- [UCU Bugfix] **Ghosting and smeared ground with anti-aliasing and motion blur** on High settings are gone: trees and foliage now give only the camera's own movement, as on retail.
- [Enhancement] **Data folder renamed.** Saves, profiles, settings and `Player.log` now live in `AppData\LocalLow\BTUCU\BattleTechUCU`; the first start moves everything over from the old folder, which is kept if the move fails.
- [UCU Bugfix] **Unit picks with large mod packs.** With packs such as BattleTech Advanced, a lance or contract that picks units by tags no longer fails with "too many SQL variables"; UCU ships a newer SQLite.
- [UCU Bugfix] **Known issue: memory in long sessions.** Memory use grows during a long session, about 1.5 GB above the original
  game after three missions and then about 200 MB per mission (around 9 GB after twelve). The original game also grows
  as you play. Restarting the game returns the memory. We are still working on it.

## 2.1.3-2B (BTUCU 2.1.3 Beta 2)

- [Retail Bugfix] **Memory after loading a save.** Every career you loaded in one session (Continue, Load, or a new career after
  going back to the main menu) left the previous career in memory, star map and all, because two of the game's own
  listeners never let go of it. Loading a save now releases the career you left. This is a retail bug.
- [Launcher] **Link BTA without the copy.** `Link BTA.cmd` now links BTA's mod folders instead of copying about 20 GB; both games then share those folders. `Link BTA (copy).cmd` copies as before. Contributed by gkirkpatrick.
- [Launcher] **Link BTA on Linux and Steam Deck.** `link-bta.sh` links (or with `--copy`, copies) BTA's mod folders under Proton; BTA on UCU under Proton does not yet reach the main menu.
- [Mod Adapter] **BattleTech Advanced: fast preloading** works. CustomPrewarm's cache is written once and later starts read it (a save loaded in about 25 seconds against 62.5). Reported, with the fix, by gkirkpatrick. ([issue #4](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/4))
- [Mod Adapter] **BattleTech Advanced: fast preloading with BTA's backgrounds** no longer turns caching off. Caching stays off unless you or BTA turn it on. Reported, with the fix, by gkirkpatrick. ([issue #5](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/5))

## 2.1.1-2B (BTUCU 2.1.1 Beta 2)

- [UCU Bugfix] **Menu and billboard videos on Linux and Steam Deck** use VP8/WebM, so Proton no longer shows colour bars; Windows players get the same clips.
- [UCU Bugfix] **Russian text.** With the game set to Russian, menus showed a box for every Cyrillic letter, because the Russian
  fonts the game switches to were missing. Retail's five Russian fonts are back, so Russian menus and popups read
  properly again.
- [Mod Adapter] **BattleTech Advanced: ship menus after loading a save** work again; some saves arrived on the ship with the menu buttons doing nothing. ([issue #3](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU/issues/3))

## 2.1.0-2B (BTUCU 2.1.0 Beta 2)

Changes in version **2.1.0-2B** of the BattleTech: Unofficial Community Update (UCU)

- [New Feature] **Mod support is built in more explicitly.** The installer has a *Mod support* box, ticked by default, that puts the ModTek loader beside `BattleTech.exe`; put ModTek and your mods in a `Mods` folder there.
- [Launcher] **BattleTech Advanced.** BTA's own installer needs retail BattleTech, so `Link BTA.cmd`, in the install's `ModSupport` folder, copies the mods and saves from
  a BTA install you already have. This is a helper -- it's not required and you can manually move everything over.
- [Performance] **Memory in long sessions.** A first pass at the 'memory leak': a battle is now released when it ends, cutting the memory kept per contract from about 100 MB to about 27 MB. A separate gradual increase, also in the 2018 game, is still being investigated.
- [Performance] **Faster star map filters.** On a modded map the size of BattleTech Advanced's (about 3,300 systems), a biome, store or difficulty filter no longer freezes the screen for one to two seconds.
- [UCU Bugfix] **Saving could stop for a whole session.** A save icon could stay up with every later save skipped until you quit, because Steam Cloud's reply arrived before the game was ready; earlier saves were safe.
- [Retail Bugfix] **A new career keeps its company name.** The first save now holds your "{callsign}'s Marauders" and crest instead of the default "Mason's Marauders"; a career already reloaded as Mason's Marauders keeps that name.
- [New Feature] **Save backup.** BATTLETECH and UCU share one Steam cloud folder for saves and settings. After it installs or
  updates, the installer copies that folder once for each Steam account to `Documents\BattleTech UCU save backup`, with
  a README on putting it back. Steam's folder is only read.
- [Multiplayer] **Co-op join refused over a version difference** now names both releases, and two builds of the same version no longer join each other.
- [UCU Bugfix] **Crew in co-op story scenes.** When a guest replays one of the host's crew conversations, the Argo's rooms show
  the crew the host had at that moment, not crew from a later point in the story.
- [UCU Bugfix] **Direct Address takes IP addresses.** In Join Career, the Direct Address box dropped "." and ":", so a typed IP
  address or port never reached the host; only a host name worked. It now takes an address, with or without :port.
  (Also in 2.0.0-1B.)
- [UCU Bugfix] **Leaving an Ironman host.** A guest in an Ironman host's career can leave or quit from Game Options; before, both
  buttons stayed greyed outside combat.
- [Multiplayer] **Co-op desyncs are logged.** When the players' battles drift apart, the host's `Player.log` names the first unit
  whose state differs and the round it happened in. Include it when you report a co-op battle going wrong. The check
  never changes play.

## 2.0.0-1B (BTUCU 2.0.0 Beta 1)

Changes in version **2.0.0-1B** of the BattleTech: Unofficial Community Update (UCU), its first Beta build, from the final Alpha, 2.0.0-10A (see below for the complete list of changes between retail and the Alpha line).

- [Multiplayer] **Multiplayer text.** goes through the game's localization, so it can be translated. English reads the same as before.
- [New Feature] **Fallback shaders are logged.** A short while after each scene loads, `Player.log` names any object drawing with a missing
  or unsupported shader. Include it when you report something drawn wrong.
- [UI] **Chat and Settings.** The co-op chat sits below an open Settings menu or the host's Multiplayer panel, so its title no
  longer covers the KEYBINDINGS tab on wide screens or a guest's permission boxes.
- [Enhancement] **Game version for mods.** The game reports retail's version, 1.9.1, again, so mods that name 1.9 or 1.9.1 load as on retail; UCU's own version is 2.0.0. Saves from earlier builds still load.
- [New Feature] **Crew conversations in co-op.** Guests see the host's crew conversations and story cinematics on their own screen at their own pace, and a guest with the Decisions permission can pick replies.
- [UCU Bugfix] **New crew in co-op.** When the host's story brings in a new crew member, guests now see them in the Argo's rooms
  too, and crew conversations no longer point the camera at someone who isn't there.
- [UCU Bugfix] **Depth-of-field log warning.** Conversations no longer fill the log with an `R8_SRGB` warning every frame. The
  blur looks the same.
- [Enhancement] **Paradox analytics.** reports name the game as UCU and its version,
  for example `UCU-2.0.0-1B`, so they can't be mistaken for retail's.
  The game sends only the reports Paradox's server accepts, the session start and the hardware summary; Paradox was rejecting everything else in the retail build, so we just don't send it.
- [UI] **Title screen.** Added (Unofficial Community Update) to the version display.

## 2.0.0-10A

What versions **2.0.0-1A** through **2.0.0-10A** of BattleTech UCU added and changed from retail *BATTLETECH* 1.9.1 (build 686R).

## UCU Changes from the Retail Release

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

## Retail bugs fixed

Multiplayer:

- A networked mortar strike lost its target positions on the wire.
- A forwarded artillery activation ran again, firing a second strike on receiving peers.
- One lost datagram ended a join. The handshake now retries.
- The next team could activate while a peer's order was still running, which deadlocked whole Skirmish matches.
- A client sending an empty password hash skipped the host's password check.
- The handshake timeout fired off the main thread, leaving a client on the Argo with no message.

Elsewhere:

- `Shop.Purchase` lowered stock before checking funds, so a buy the company couldn't pay for still used up the item.
- The reputation with the local system owner was stored as if it were added to the last system's: 80 there and 50 here
  stored 20, so events gated on friendly standing with the owner could be refused. It is now stored as it is.
- The AI read 0 hit points for the LRM Carrier, SRM Carrier, Swiftwind and Armored Swiftwind, which have no turret, so it
  rated them as nearly dead whatever their armour. It now reads their weakest real location.
- A settings save made while another was still writing was refused, so the newer settings were lost. The newest one now waits
  its turn.
- Urban Warfare's opening conversation on New Jakobstad handed its music cue to the holo screen instead of the audio player, so
  the music never started and an error was logged. The music now plays, and the holo screen shows the same image as before.
- A joystick, throttle or pedal resting off-centre walked the menu selection, so an open dropdown showed a second highlight
  climbing from the hovered row to the top. Joystick axes no longer drive UI navigation.

## Changed from retail

- **Services.** Sift, AWS and ServiceStack callers are off, and so were analytics until 2.0.0-1B turned them back on. Paradox account sign-in is retail's. `S3Manager` is an offline shim with the same
  API, and the four AWSSDK DLLs are gone. Changing the callsign saves it locally instead of waiting on ComStar.
- **Saves and multiplayer.** Retail 1.9.1 saves load and are read as older, so an Ironman save is backed up on load. Multiplayer no longer matches retail clients.

[Enhancement]: https://btucu.org/changelog/?tag=enhancement
[Launcher]: https://btucu.org/changelog/?tag=launcher
[Mod Adapter]: https://btucu.org/changelog/?tag=mod-adapter
[Mod Support]: https://btucu.org/changelog/?tag=mod-support
[Multiplayer]: https://btucu.org/changelog/?tag=multiplayer
[New Feature]: https://btucu.org/changelog/?tag=new-feature
[Official Mods]: https://btucu.org/changelog/?tag=official-mods
[Performance]: https://btucu.org/changelog/?tag=performance
[Removed]: https://btucu.org/changelog/?tag=removed
[Retail Bugfix]: https://btucu.org/changelog/?tag=retail-bugfix
[Settings]: https://btucu.org/changelog/?tag=settings
[UCU Bugfix]: https://btucu.org/changelog/?tag=ucu-bugfix
[UI]: https://btucu.org/changelog/?tag=ui
