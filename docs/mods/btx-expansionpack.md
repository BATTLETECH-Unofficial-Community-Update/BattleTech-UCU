# BTX_ExpansionPack (BEX:T submods)

Mod source: part of the BattleTech Extended (BEX:T) 2.0 submods; seen with BTX_ExpansionPack 1.4.2 and 1.4.3.

Code: [`UnityInOverloadLookupCompat.cs`](../../tools/mod-bootstrap/UnityInOverloadLookupCompat.cs),
[`FullXotlTablesCoopDeterminism.cs`](../../tools/mod-bootstrap/FullXotlTablesCoopDeterminism.cs),
`BtxExpansionPackCoopAiAbility.cs` (not yet in the published source). Kind: Unity 7 difference, co-op.

**What broke.** Unity 7 has a second public `Vector3.Distance(in Vector3, in Vector3)` beside the `Vector3.Distance(Vector3,
Vector3)` that Unity 2018 had. 138 UnityEngine methods gained such an `in` twin. The ArtilleryCrits transpiler looks the method up
by name alone (`AccessTools.Method(typeof(Vector3), "Distance")`), which finds one method on the 2018 game and throws "ambiguous
match" on UCU. The throw fails the mod's whole Harmony setup, so none of its patches apply and the main menu shows "There was a
problem loading the Expansion Pack. Check your install, then restart the game." (GitHub issue 42).

**What UCU does.** When a mod looks up a UnityEngine method by name alone, and the only other methods of that name are the
`in` or `ref` twins of a by-value one, UCU returns the by-value method: the one the 2018 game returned and the one the mod's
code calls. Every other lookup is unchanged. This applies to every mod, not only this one.

**Upstream:** give the lookup its parameter types, for example `AccessTools.Method(typeof(Vector3), "Distance", new[] {
typeof(Vector3), typeof(Vector3) })`.

**Co-op: unit selection.** The `LanceOverrides` patches pick units with `UnityEngine.Random`: the artillery choice, the spotter
roll, ComStar and Clan compositions, and the unit table picks. Left alone, each player would roll separately and the two could
build different lances. In co-op UCU seeds `UnityEngine.Random` around the game's `UnitSpawnPointOverride.RequestUnit`, from the
contract, lance name and unit index, so both players get the same rolls inside it. The pack's `RequestUnit` patch needs no change
for this, although it replaces FullXotlTables' own patch ([bext.md](bext.md)).

**Co-op: AI abilities.** The pack's AI Tweaks activate Motive Repair and Careful Maneuvers directly while the AI thinks, which
happens only on the host. UCU records that decision on the host and replays it on the guest, so both see the same effects,
cooldown and use count.

**Upstream:** the `LanceOverride.RequestLance` patch changes difficulty only when the lance ID is exactly `lancedef_command` or
`lancedef_recon`. We found no lance with either ID in the game's or BEX:T's data files (the IDs there have suffixes, such as
`lancedef_command_dynamic_battle1`), so the change does not appear to run. If you widen the match, its roll needs a seed both
players share: the seeding above does not cover `RequestLance`.

**Not a UCU difference:** with BEX:T 2.0 base mods installed, ModTek also refuses CustomUnits and BTX_CAC_Compatibility (both
declare a conflict with MechResizer, and CAC_Compatibility with BTMLColorLOSMod), and so BTX_ExpansionPack, BTX_PlayableVehicles
and Lore_Pack_4SW, with the same message. The 2018 game does the same. Turn MechResizer and BTMLColorLOSMod off; Lore_Pack_4SW
also needs MoreMissions and CompanyDecorations.
