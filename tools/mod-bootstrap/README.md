# UCU mod bootstrap

Runs ModTek v4 mods on UCU. UCU ships [its own ModTek fork](https://github.com/BATTLETECH-Unofficial-Community-Update/ModTek)
and starts it with [BattleHinge](https://github.com/BATTLETECH-Unofficial-Community-Update/BattleHinge). The
[ModTek notes](../../docs/mods/modtek.md) say what happens at start.

## This folder

The adapter sources: Harmony patches applied in memory when their mod's assembly loads, described mod by mod in
[`docs/mods/`](../../docs/mods/README.md). The 3.x entry point that registers them, and the adapters added since this
copy was taken, aren't published here yet.

`ModBootstrap.cs`, `PR308Guard.cs`, `BattleTechPortBootstrap.csproj`, `doorstop_config.ini`, `stage-modsupport.ps1` and
`ModSupport-README.txt` belong to an older loader that the latest release doesn't use. `DOORSTOP-LICENSE.txt` covers
that loader's UnityDoorstop.

## In a release

The player's `ModSupport` folder holds BattleHinge, its `battlehinge_config.ini` and UCU's ModTek with the bootstrap in
`Mods/ModTek/lib`. The launcher's mod support option puts them in place. Without it, the game runs without ModTek.

## On macOS

The Mac build is for Apple silicon. `ucu mods on` installs ModTek as `BattleTech.app/Contents/Resources/Mods/ModTek`,
puts `battlehinge_config.ini` in `Contents/Resources` and writes `BattleTech with mods.command` beside the app. The
script inserts `libbattlehinge.dylib` with `DYLD_INSERT_LIBRARIES`.

## On Linux

`ucu mods on` installs ModTek as `Mods/ModTek`, puts `battlehinge_config.ini` beside `BattleTech.x86_64` and writes
`BattleTech with mods.sh`, which preloads `libbattlehinge.so`.
