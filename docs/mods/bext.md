# BattleTech Extended: Tactics (BEX:T)

Mod source: [FullXotlTables](https://github.com/Haree78/FullXotlTables) and [MechAffinity](https://github.com/wmtorode/mechaffinity),
as BEX:T ships them (see the [BEX:T wiki](https://battletech-extended-3025.fandom.com/wiki/Getting_Started)).

Code: [`FullXotlTablesCoopDeterminism.cs`](../../tools/mod-bootstrap/FullXotlTablesCoopDeterminism.cs),
[`MechAffinityLoadDedupe.cs`](../../tools/mod-bootstrap/MechAffinityLoadDedupe.cs). Kind: combat saves, co-op.

**Co-op: enemy selection.** FullXotlTables skips the original `UnitSpawnPointOverride.RequestUnit` for a tagged mech or vehicle
with a date and picks from its own era and faction tables with `UnityEngine.Random`. UCU's seeded shuffle never ran for those
units, so each peer drew its own stream and built different opposing lances. `FullXotlTablesCoopDeterminism` seeds the draw from
the contract, lance name and unit index, and clears XotlTable's list of its last three picks at each contract's first pick, so
a peer's earlier picks no longer change its next ones.

**After a load: MechAffinity effects.** MechAffinity applies its passive pilot quirk and affinity effects from a postfix on
`AbstractActor.AddToTeam`. A combat save already holds them, and a load calls `AddToTeam` again, so each load added a second
copy. A co-op host never reloads, so after a resync its guest held the unit's quirk effects twice. `MechAffinityLoadDedupe`
cancels the passive effect a load's `AddToTeam` created when the save already holds one with the same id, target and creator.

**Upstream:** FullXotlTables could seed its draws from the lance and unit index; MechAffinity could skip applying an effect the
unit already holds.
