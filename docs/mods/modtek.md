# ModTek

Mod source: [ModTek](https://github.com/BattletechModders/ModTek). UCU ships
[its own fork](https://github.com/BATTLETECH-Unofficial-Community-Update/ModTek).

Code: the fork, plus UCU's adapters in [`tools/mod-bootstrap/`](../../tools/mod-bootstrap/). Install notes:
[`README.md`](../../tools/mod-bootstrap/README.md).

UCU runs on Unity 7 and CoreCLR, where the 2018 game ran on Mono. Each UCU build carries the newest release of the fork
at the time it was built, and mod support installs it as `Mods/ModTek`. `Mods/ModTek/UCU-MODTEK-FORK.txt` names the
release.

## How it starts

[BattleHinge](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleHinge), which comes in the same ModTek
package, loads UCU's bootstrap, `Mods/ModTek/lib/UcuCoreClrBootstrap.dll`, as named in `battlehinge_config.ini`. The
bootstrap registers UCU's mod adapters, applies UCU's mod policy and then starts ModTek's preloader. It writes
`UcuCoreClrBootstrap.log` in the game folder.

- **Windows:** BattleHinge is `winhttp.dll` beside `BattleTech.exe`. It logs to `battlehinge.log`.
- **macOS:** `BattleTech with mods.command` inserts `libbattlehinge.dylib`.
- **Linux:** `BattleTech with mods.sh` preloads `libbattlehinge.so`.

## Differences the fork handles

- `UnityEngine.Input` moved to another module with no forwarder, so a mod that touches it would throw. ModTek's preloader
  adds the forwarder.
- Unity 7 refuses block-compressed textures whose sides aren't multiples of 4 ([irbtmodutils.md](irbtmodutils.md)).
  The preloader turns such a request into RGBA32.
- Newtonsoft.Json is version 13 where the 2018 game had 10. The fork is built against 13.

The first two changes go into a copy of `UnityEngine.CoreModule.dll` that the loader uses in its place. The game's own
file stays as it was.

## Mod policy

`Mods/ModTek/ucu-mod-policy.json` lists mods UCU doesn't load, currently CrystalClear. Mods that depend on a listed mod
still load. Reinstalling mod support puts UCU's list back, and your own `config.json` entries are kept.

## Custom sound banks (2018 game too)

ModTek loads a mod's sound bank from memory. The game unloads banks with a null memory pointer, and Wwise finds a bank
loaded from memory only by its address, so stock ModTek's banks are never unloaded: each mission loads another copy.
ModTek 4.5.1 and earlier keep the bank's memory forever; 4.5.2 and later free it while Wwise still holds the bank. UCU's
fork unloads each bank by its address.

**Upstream:** [BattletechModders/ModTek#259](https://github.com/BattletechModders/ModTek/pull/259) makes ModTek do the
same.
