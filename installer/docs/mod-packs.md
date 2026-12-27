# Mod packs and the launcher: contract for pack authors and installers

The UCU 3.x launcher keeps a list of mod packs and links the one the player chose when they press Play. This page is the
contract for a pack that wants to describe itself, and for an installer that wants to put its pack on that list. Both are
optional: a pack with neither works, and the player adds it by its folder. Contract version 1.

## What counts as a pack

A folder is a pack when one of these is true:

- it holds `Mods/ModTek/lib/ModTek.Preloader.dll` (an install such as BTA's), or `ModTek/lib/ModTek.Preloader.dll` (a Mods
  folder itself);
- it holds `ucu-pack.json` and a `Mods` folder. Such a pack needs no ModTek of its own: UCU 3.x always runs its own ModTek
  and never the pack's.

Each folder and loose file directly in the pack's `Mods` is linked into UCU's `Mods`. `Mods_sfx` and `Music` beside `Mods`
are linked too. `BTASaves`, `BTALightSaves` and `ModSaves` beside it are copied the first time the pack is set up. From
`Mods/ModTek` only the `Injectors` files are used. The pack must be on a drive in this computer (NTFS on Windows).

UCU never changes, moves or deletes the pack's files. Mods do write their logs and settings into their own folders while
the game runs, as they do in any ModTek install, unless the player chose to copy the pack.

A pack should hold every mod its own mods need. When an enabled mod's `DependsOn` names a mod the pack doesn't have, ModTek
won't load it, so the launcher warns on Home and in the form that adds a pack. BTA's download folder (`BtalCache\BtaCache`) is
such a pack: its installer adds the `CAB-*` mods to the folder it installs into.

When the player adds a pack or moves one to another folder, the launcher refuses UCU's own `Mods` folder. It asks them to
confirm a folder with a missing dependency or no mods, and one with neither the game's files beside its `Mods` nor an `id` in
`ucu-pack.json`. A standalone pack that gives itself an `id` is not asked about its layout.

## ucu-pack.json: the pack describes itself

At the top of the pack's folder, beside `Mods` (or inside the folder itself when the pack is a bare Mods folder). UTF-8 JSON:

```json
{
  "schema": 1,
  "id": "my-pack",
  "name": "My Pack",
  "version": "1.4.0",
  "minUcu": "3.1.9"
}
```

| Field | Needed | Meaning |
|---|---|---|
| `schema` | yes | `1`. The launcher ignores a file with any other value. |
| `id` | no | Stable for the life of the pack: lower-case letters, digits and `-`, 40 characters at most, not `none`. It lets a pack that moved be recognised instead of listed twice. |
| `name` | no | Shown in the list. The player can rename it there. Without it the launcher uses the folder's name. |
| `version` | no | Shown in the list as it is written. Read each time, so an update only has to replace the file. When it differs from the version that was linked, Play links the pack again first, so mods an update added come in and removed ones go. |
| `minUcu` | no | The lowest UCU version the pack runs on. The launcher refuses to link the pack to an older one and says so. Only the numbers count: `3.1.9-1B` means 3.1.9. |

| `updater` | no | The file name of a program directly in the pack's folder that can update it. See *A pack's own updater*. |

Unknown fields are ignored.

## A pack's own updater

A pack can bring the program that updates it. The launcher runs it with every update check, and only for a pack the player has
agreed to link:

- `<updater> --check-update` runs without a window. It writes one JSON object to its output and ends with exit code 0 within 30 seconds.
  `{ "text": "My Pack 1.5.0 is available.", "button": "Update My Pack" }` puts that line and that button on the launcher's Home tab.
  Without both, or when it fails, the launcher shows nothing. The text is cut at 160 characters and the button at 24.
- `<updater> --update` runs when the player presses the button. Everything from there on is the program's own work: signing in,
  downloading, checking what it downloaded and installing it. The launcher doesn't wait for it.

The name is letters, digits, spaces, `_`, `.` and `-`. On Windows it ends in `.exe`. On macOS and Linux it doesn't, and the file has to be
executable, so a pack's installer writes the name that fits the system it installs on. The Windows launcher doesn't run an updater under Wine
or Proton.

## Registering a pack from an installer

Write one JSON file into the launcher's `add-packs` folder. No launcher has to be running or installed, and an older
launcher leaves the file alone.

| System | Folder |
|---|---|
| Windows | `%APPDATA%\BattleTechUCU-U7\add-packs\` |
| macOS | `~/Library/Application Support/BattleTechUCU-U7/add-packs/` |
| Linux | `${XDG_CONFIG_HOME:-~/.config}/BattleTechUCU-U7/add-packs/` |

```json
{ "schema": 1, "path": "/home/me/Games/My Pack", "select": true }
```

- `path` (needed): the pack's folder, absolute. In JSON a Windows path's backslashes are doubled. On Windows it starts with a drive
  letter; the launcher ignores a network path (`\\server\share`).
- `select` (default false): makes it the pack that Play starts. The launcher shows the choice and links the pack when the
  player presses Play. Nothing is linked before that.
- The launcher asks the player before it first links a registered pack, or a listed pack whose folder a registration changed. It
  shows the pack's name and folder and says that another program added it. `ucu switch <id>` doesn't ask, because it names the pack.
- Registering a pack doesn't mean UCU has checked it. Mods are programs and run with everything the player's account can do. Only a
  [signed pack](#signed-packs) isn't asked about.
- The file's name is free but must end in `.json`; use the pack's id. Create the folder if it isn't there. Write to another
  extension first and rename, so the launcher never reads half a file.
- Write it last, after the pack's files are complete.

The launcher reads the folder when it opens, when its window comes to the front and when Play is pressed. It adds the pack
and deletes the file. Registering a folder that is already listed adds nothing and keeps the player's name and choices, so an
updater may write the file every time. A pack with an `id` whose listed folder is gone gets the new folder. A file the
launcher can't read, or whose `path` holds no pack yet, stays and is tried again.

An update that adds or removes mod folders should raise `version` in `ucu-pack.json` and write that file last. Without a version,
the Windows launcher asks on Play whether to link again when linked mods were added or removed, and elsewhere the player presses
*Re-sync*.

Nothing has to be unregistered, and a pack may be uninstalled while it is linked: delete its folder and nothing in the UCU
install. The launcher shows it as missing, Play says so instead of starting the game, and choosing *No external mod pack* or another pack
clears its links. The player can then remove it from the list. A pack the player chose to copy goes on working.

The list and the folder belong to one user of the computer. An installer that runs as another account (elevated with other
credentials) must write to the player's folder, not its own. Any number of installers may write files there at the same time,
each its own. Whether a pack is linked or copied, and whether its saves come across, is the player's choice; a registered pack
starts as linked, with saves.

A pack's folder may lie inside the UCU install, but not in its `Mods` or `.ucu-packs`.

Outside the pack's own folder, don't write anything into the UCU install, and never change `launcher.ini` or `.mod-link.json`. An installer that wants to know where UCU is
may read the `Install=` line of `launcher.ini` in the settings folder above; it is empty or missing until UCU is installed.
The launcher itself is `BattleTech UCU Launcher.exe` (`.app` on macOS) in that folder.

## Signed packs

A pack the project signed is linked without that question. The pack holds `ucu-pack.sig` at its top: the line `ucu-pack-signature 1`,
a line with the base64 RSA signature (SHA-256, PKCS#1) of everything after it, then one line per file: the hash, two spaces, and the
path from the pack's folder with `/`. The hash is SHA-256, or git's blob id for a file pinned that way. Lines end in LF.

The list has to name, with these contents, every file of the pack that is a program or says which programs to load: each `mod.json`,
each Windows, .NET, ELF or Mach-O file, everything in `Mods/ModTek/Injectors`, and the `updater`. Files in the list may be missing
(a player can leave mods out) and data files may differ. A link or junction inside `Mods`, `Mods_sfx` or `Music` makes the pack
unsigned. `Mods/.modtek`, `Mods/.port` and the rest of `Mods/ModTek` aren't linked, so they aren't looked at.

The launcher reads the files when the player presses Play for the first time. A pack that fails the check is asked about like any
other. The public key is in `src/PackSignature.cs`; only its private half can sign, so a pack can't sign itself.

## Inside the launcher (not part of the contract)

- **The list** is the `Pack=` lines of `launcher.ini` (`src/ModPacks.cs`), one JSON object each: id, name, folder, copy or
  link, saves, and whether the player still has to agree to a pack another program added (`unconfirmed`).
  `PackSelected=` is the pack Play starts, empty for none.
- **`.mod-link.json`** in the install stays the record of what is linked. `"incomplete": true` marks a link that started
  and hasn't finished: Play finishes or replaces it and never starts the game on it.
- **`.ucu-packs/<id>/`** in the install keeps each pack's setup while another is linked: its links or copies, its ModTek
  cache, folders the player replaced by hand, the marker (`link.json`) and the paint map. `setup.json` there records which
  inputs the paint map was made from. `none` holds the same for UCU without a pack. A switch renames these in and out, so
  nothing is copied or prepared twice.
- **The paint map is made again** when something the tool reads changed: a file in the linked mods other than logs and
  `*.last.json`, the Mech Painter tool or its catalog, or UCU's own mech definitions. A UCU update that touches none of
  those keeps it.
