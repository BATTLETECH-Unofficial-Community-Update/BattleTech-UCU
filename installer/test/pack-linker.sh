#!/usr/bin/env bash
# Tests ucu link and ucu unlink (../mac/PackLinker.cs) on stand-in installs: link, re-sync, copy, switching both ways, local
# overrides, refusals and unlink. After every step it checks that the pack is unchanged. Runs on Linux. The list and switching
# between packs: mod-packs.sh.
#   bash pack-linker.sh <ucu> linux|native|mac <scratch folder>
# <ucu>: the linux-x64 build of UcuLinux.csproj (linux: a Windows install under Proton; native: the Linux player), or of UcuMac.csproj with -p:UcuUnity7=true (mac: the Mac layout).
# The scratch folder is deleted and rebuilt.
set -u
UCU=$(realpath "$1") KIND=$2 W=$3
export UCU_PROGRESS=1
fail=0
chk() { if eval "$2"; then echo "PASS  $1"; else echo "FAIL  $1"; echo "$OUT" | tail -5 | sed "s/^/      /"; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/home"; W=$(realpath "$W")
export HOME="$W/home" XDG_CONFIG_HOME="$W/home/.config"     # the launcher's settings, with its list of packs
D="$W/UCU é 1" P="$W/BTA pack"
if [ "$KIND" = mac ]; then R="$D/BattleTech.app/Contents/Resources" PR="$P/BattleTech.app/Contents/Resources"; mkdir -p "$R/Data"; else R=$D PR=$P; fi
put() { mkdir -p "$(dirname "$1")"; printf '%s' "$2" > "$1"; }

put "$D/.btu6-install.tsv" x; mkdir -p "$D/BattleTech_Data"; if [ "$KIND" = native ]; then put "$D/BattleTech.x86_64" x; else put "$D/BattleTech.exe" x; fi
S="$D/ModSupport"
put "$S/ModTek/lib/ModTek.Preloader.dll" ours; put "$S/ModTek/config.json" '{}'; put "$S/ModTek/Injectors/ModTekInjector.dll" ours
put "$S/ModTek/ucu-mod-policy.json" '{ "DisabledInjectors": [ "Off.dll" ] }'
put "$S/battlehinge_config.ini" cfg; put "$S/winhttp.dll" loader; put "$S/BattleTech with mods.command" '#!/bin/sh'
if [ "$KIND" = native ]; then rm "$S/winhttp.dll" "$S/BattleTech with mods.command"; put "$S/libbattlehinge.so" loader; put "$S/BattleTech with mods.sh" '#!/bin/sh'; fi
put "$S/MechPainterPrep/MechPaintProof/MechPaintProof.dll" p; put "$S/MechPainterPrep/MechPaintProof/mod.json" '{}'; put "$S/MechPainterPrep/MechPaintProof/.ucu-bundled" x
put "$S/MechPainterPrep/mech-painter-prep.sh" 'echo "##ucu|paint|3|9|atlas"; echo painted "$@"; sleep "${PAINT_SLEEP:-0}"; exit "${PAINT_EXIT:-0}"'

put "$PR/Mods/ModTek/lib/ModTek.Preloader.dll" packs; put "$PR/Mods/ModTek/Injectors/Pack.dll" i; put "$PR/Mods/ModTek/Injectors/Off.dll" i; put "$PR/Mods/ModTek/Injectors/ModTekInjector.dll" packs
for m in ModA ModB ModC/sub; do put "$PR/Mods/$m/file.txt" "$m"; done
put "$PR/Mods/.modtek/cache" c; put "$PR/Mods/btaConfig.xml" cfg; put "$PR/Music/m.ogg" m; put "$PR/BTASaves/a.sav" old
tree() { (cd "$P" && find . -type f -print0 | sort -z | xargs -0 sha256sum; find . -printf '%p %y\n' | sort) | sha256sum; }
BEFORE=$(tree)
run() { OUT=$("$UCU" "$@" 2>&1); CODE=$?; }
same() { chk "$1: the pack is unchanged" '[ "$(tree)" = "$BEFORE" ]'; }
M="$R/Mods"

put "$M/Stranger/x" x
run link --dest "$D" --pack "$P"
chk "refuses a Mods folder holding someone else's mod ($CODE)" '[ $CODE = 1 ] && grep -q "Move them aside" <<<"$OUT" && [ ! -e "$D/.mod-link.json" ]'
rm -r "$M"
run link --dest "$D" --pack "$W"
chk "refuses a folder with no pack ($CODE)" '[ $CODE = 1 ] && grep -q "no ModTek v4 pack" <<<"$OUT"'

run link --dest "$D" --pack "$P/"
chk "link: exit 0 ($CODE)" '[ $CODE = 0 ]'
chk "link: mods are links, the loose file is a copy" '[ -L "$M/ModA" ] && [ -L "$M/ModC" ] && [ -f "$M/btaConfig.xml" ] && [ ! -L "$M/btaConfig.xml" ] && [ -L "$R/Music" ]'
chk "link: ModTek is UCU's own, the pack's cache stays out" '[ ! -L "$M/ModTek" ] && grep -q ours "$M/ModTek/lib/ModTek.Preloader.dll" && [ ! -e "$M/.modtek" ]'
chk "link: only the pack's own enabled injector is carried" '[ -f "$M/ModTek/Injectors/Pack.dll" ] && [ ! -e "$M/ModTek/Injectors/Off.dll" ] && grep -q ours "$M/ModTek/Injectors/ModTekInjector.dll"'
chk "link: the loader, the paint reader and the saves are in place" '[ -f "$R/battlehinge_config.ini" ] && [ -f "$M/MechPaintProof/.ucu-bundled" ] && [ "$(cat "$R/BTASaves/a.sav")" = old ]'
if [ "$KIND" = mac ]; then chk "mac: the mods launcher and the Data link" '[ -x "$D/BattleTech with mods.command" ] && [ "$(readlink "$R/BattleTech_Data")" = Data ]'
elif [ "$KIND" = native ]; then chk "native: the mods script, no Windows loader, the player's data folder untouched" '[ -x "$D/BattleTech with mods.sh" ] && [ ! -e "$D/winhttp.dll" ] && [ -d "$D/BattleTech_Data" ] && [ ! -L "$D/BattleTech_Data" ]'
else chk "linux: winhttp.dll beside the game" '[ -f "$D/winhttp.dll" ]'; fi
chk "link: every stage reports, and Mech Painter's count comes through" '[ "$(grep -o "^##ucu|[a-z]*" <<<"$OUT" | uniq | cut -c6- | tr "\n" " ")" = "|check |mods |modtek |saves |paint |done " ] && grep -qx "##ucu|paint|3|9|atlas" <<<"$OUT"'
chk "link: Mech Painter reads the linked mods" 'grep -q -- "--mods $M --after-link" <<<"$OUT"'
chk "link: link-mods.sh can read the marker" 'grep -q "\"junction\": true" "$D/.mod-link.json" && python3 -c "import json,sys; d=json.load(open(sys.argv[1])); assert d[\"source\"]==sys.argv[2] and d[\"injectors\"]==[\"Pack.dll\"]" "$D/.mod-link.json" "$P"'
same link

printf 'newer' > "$R/BTASaves/a.sav"
mv "$PR/Mods/ModB" "$PR/Mods/ModB2"; rm "$M/ModA"; put "$M/ModA/mine.txt" mine; BEFORE=$(tree)
run link --dest "$D" --pack "$P"
chk "re-sync: follows the pack and keeps a local override ($CODE)" '[ $CODE = 0 ] && [ -L "$M/ModB2" ] && [ ! -L "$M/ModB" ] && [ -f "$M/ModA/mine.txt" ] && grep -q "local overrides.*ModA" <<<"$OUT"'
chk "re-sync: a newer save is kept" '[ "$(cat "$R/BTASaves/a.sav")" = newer ]'
same re-sync

run link --dest "$D" --pack "$P" --copy
chk "copy over links: real folders, nothing linked ($CODE)" '[ $CODE = 0 ] && [ -z "$(find "$M" "$R/Music" -type l)" ] && [ "$(cat "$M/ModC/sub/file.txt")" = ModC/sub ] && [ ! -e "$M/ModA/mine.txt" ]'
chk "copy: UCU's ModTek and the paint reader are kept" 'grep -q ours "$M/ModTek/lib/ModTek.Preloader.dll" && [ -d "$M/MechPaintProof" ]'
chk "copy: files keep their time" '[ "$(stat -c %Y "$M/ModC/sub/file.txt")" = "$(stat -c %Y "$PR/Mods/ModC/sub/file.txt")" ]'
same copy
rm -r "$PR/Mods/ModB2"; rm "$PR/Mods/ModC/sub/file.txt"; put "$PR/Mods/ModC/sub/new.txt" n; BEFORE=$(tree)
run link --dest "$D" --pack "$P" --copy
chk "copy again: follows the pack ($CODE)" '[ $CODE = 0 ] && [ ! -e "$M/ModB2" ] && [ ! -e "$M/ModC/sub/file.txt" ] && [ -f "$M/ModC/sub/new.txt" ]'

PAINT_EXIT=3 run link --dest "$D" --pack "$PR/Mods"
chk "link over a copy, from the install's own Mods: links again, music and saves too; a Mech Painter failure is said and is no error ($CODE)" '[ $CODE = 0 ] && [ -L "$M/ModA" ] && [ -L "$R/Music" ] && grep -q "^##ucu|saves" <<<"$OUT" && ! grep -q "only its mods" <<<"$OUT" && grep -q "Mech Painter stopped (exit 3)" <<<"$OUT"'
cp -r "$PR/Mods" "$W/Mods_Renamed"
run link --dest "$D" --pack "$W/Mods_Renamed"
chk "link from a renamed Mods folder: its mods only, no music ($CODE)" '[ $CODE = 0 ] && [ -L "$M/ModA" ] && [ ! -e "$R/Music" ] && grep -q "only its mods" <<<"$OUT"'
run link --dest "$D" --pack "$M"
chk "refuses UCU's own Mods folder ($CODE)" '[ $CODE = 1 ]'

mkdir -p "$M/UCU Official Mods/x"
run unlink --dest "$D"
chk "unlink: UCU's own folders are kept, everything else goes ($CODE)" '[ $CODE = 0 ] && [ "$(ls -A "$M" | sort | tr "\n" ,)" = "MechPaintProof,ModTek,UCU Official Mods," ] && [ ! -e "$R/Music" ] && [ ! -e "$M/ModTek/Injectors/Pack.dll" ] && [ ! -e "$D/.mod-link.json" ] && [ -f "$R/BTASaves/a.sav" ]'
same unlink
run unlink --dest "$D"
chk "unlink again: nothing to remove ($CODE)" '[ $CODE = 1 ]'
if [ "$KIND" = native ]; then
    run mods off --dest "$D"
    chk "native: mods off takes the script and the loader's config, keeps Mods ($CODE)" '[ $CODE = 0 ] && [ ! -e "$D/BattleTech with mods.sh" ] && [ ! -e "$D/battlehinge_config.ini" ] && [ -d "$M" ] && [ -d "$D/BattleTech_Data" ]'
    run mods on --dest "$D"
    chk "native: mods on puts them back ($CODE)" '[ $CODE = 0 ] && [ -x "$D/BattleTech with mods.sh" ] && [ -f "$D/battlehinge_config.ini" ] && grep -q "BattleTech with mods.sh" <<<"$OUT"'
fi
rm -r "$S/ModTek"
run link --dest "$D" --pack "$P"
chk "refuses an install without the UCU 3.x mod loader ($CODE)" '[ $CODE = 1 ] && grep -q "no mod loader for this system" <<<"$OUT"'

if [ $fail = 0 ]; then echo "ALL OK"; else echo "FAILED: $fail check(s)"; fi
exit $fail
