# Mod save data: notes for mod authors

The 2018 game gives a mod no place of its own in a career save. Its reader skips any field it does not know, so bytes a
mod adds are gone on the next load, and mods fall back to company stats, tags or sidecar files. UCU's Unity 7 build
adds one: a per-mod store of strings that the career save carries, co-op hosts send to their guests, and a career
combat save keeps.

**Where this exists.** Only the Unity 7 build (3.x releases; UCU's `BattleTech.ModSaveData` class in the game's
`Assembly-CSharp`). The Unity 6 build and the 2018 game don't have it: check for it (below) and keep your old storage as the fallback.

## The API

`SimGameState.ModSaveData` is never null while a career is loaded.

```csharp
ModSaveData store = sim.ModSaveData;
string v = store.Get("MyMod", "lastShipyard");   // null when absent
store.Set("MyMod", "lastShipyard", "starsystemdef_Panzyr");
store.Set("MyMod", "lastShipyard", null);         // removes the entry
List<string> keys = store.Keys("MyMod");          // your keys only
store.Remove("MyMod");                            // clears everything of yours

ModSaveData.Saving += sim => store.Set("MyMod", "state", JsonConvert.SerializeObject(myState));
ModSaveData.Loaded += sim => myState = Parse(sim.ModSaveData.Get("MyMod", "state"));
```

- **Mod id:** use your ModTek mod id. It must be non-empty and contain no `/`; anything else throws
  `ArgumentException`. Keys are any string.
- **Values are strings you own.** UCU never reads them. Put JSON, base64 or a number in them, and version your own
  format: a player can load an old save after updating your mod.
- **`Saving`** runs at the start of every career save and every co-op snapshot. Write your current state there, and
  keep the handler quick.
- **`Loaded`** runs after a save loads and after each co-op snapshot reaches a guest.
- If your handler throws, the game logs `[UCU modsave]` with your assembly's name. The save or load still goes on.

## Checking for it

The member is absent on the 2018 game and on UCU's Unity 6 build, so look it up once:

```csharp
static readonly PropertyInfo ModSaveDataProp = typeof(SimGameState).GetProperty("ModSaveData");
```

If it is null, use your old storage. Compile against the Unity 7 `Assembly-CSharp.dll` only if your mod targets
Unity 7 alone.

## Co-op

The host's store is the one that counts. It travels in the host's campaign snapshot, and each guest's store is
replaced when a snapshot arrives. Only call `Set` on the host: a value a guest sets is overwritten by the next
snapshot. A `Set` alone does not send a snapshot; the value goes out with the next one.

## Combat saves and skirmish

- **Career combat saves:** a combat save made in a career mission holds the store as it was when the save was made,
  and loading the save restores it.
- **Not covered:** per-unit or per-battle state. Use statistics and tags for that, as `mod-authors-combat-saves.md`
  describes.
- **Skirmish:** there is no `SimGameState` in skirmish, so there is no store. Check `Simulation` for null.

## When a mod is removed

UCU keeps every entry whether or not its mod is loaded. If a player removes your mod, plays and saves, your entries
are still there when they add it back. Only your mod clears its data (`Remove`, or `Set` with null).

The one way data is lost: a build without this feature can still load such a save, but it drops the store, and if
that build saves again the entries are gone. Builds without it are the 2018 game, UCU's Unity 6 build and older
Unity 7 builds.

## Format, for tools

The store is `SimGameSave.ModSaveData`, a `Dictionary<string,string>` keyed `<modId>/<key>`. It is saved as contract
field 200 of `SimGameSaveDataContract`, a `map<string,string>`. A save with no entries writes no bytes for the field.
