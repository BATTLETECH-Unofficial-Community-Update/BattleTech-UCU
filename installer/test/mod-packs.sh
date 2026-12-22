#!/usr/bin/env bash
# The macOS and Linux launchers' mod packs through ucu packs, ucu switch and ucu unlink (../src/ModPacks.cs with ../mac/PackLinker.cs):
# adopting a linked pack, an installer's registration, switching, setting a pack up once, none, a moved folder, a switch that was killed,
# copies. The Windows counterpart, with more of the shared code's cases, is mod-packs.ps1. Runs on Linux, on stand-ins only.
#   bash mod-packs.sh <ucu> linux|native|mac <scratch folder> [shots]
# <ucu> as in pack-linker.sh. The scratch folder is deleted and rebuilt; the launcher's settings are inside it. With shots (native only;
# needs Xvfb, xdotool and ImageMagick) it also opens the window and leaves pictures in <scratch>/shots.
set -u
UCU=$(realpath "$1") KIND=$2 W=$3 SHOTS=${4:-}
fail=0
chk() { if eval "$2"; then echo "ok   $1"; else echo "FAIL $1"; echo "$OUT" | tail -5 | sed "s/^/       /"; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/home"; W=$(realpath "$W")
export HOME="$W/home" XDG_CONFIG_HOME="$W/home/.config"
if [ "$KIND" = mac ]; then SET="$HOME/Library/Application Support/BattleTechUCU-U7"; else SET="$XDG_CONFIG_HOME/BattleTechUCU-U7"; fi
D="$W/UCU é 1" A="$W/packs/Alpha" B="$W/packs/Bét a" L="$W/packs/Many"
if [ "$KIND" = mac ]; then R="$D/BattleTech.app/Contents/Resources" AR="$A/BattleTech.app/Contents/Resources"; mkdir -p "$R/Data"; else R=$D AR=$A; fi
M="$R/Mods"
put() { mkdir -p "$(dirname "$1")"; printf '%s' "$2" > "$1"; }

put "$D/.btu6-install.tsv" x; mkdir -p "$D/BattleTech_Data"; if [ "$KIND" = native ]; then put "$D/BattleTech.x86_64" '#!/bin/sh'; else put "$D/BattleTech.exe" x; fi
S="$D/ModSupport"
put "$S/ModTek/lib/ModTek.Preloader.dll" ours; put "$S/ModTek/config.json" '{}'; put "$S/battlehinge_config.ini" cfg; put "$S/winhttp.dll" loader; put "$S/BattleTech with mods.command" '#!/bin/sh'
if [ "$KIND" = native ]; then rm "$S/winhttp.dll" "$S/BattleTech with mods.command"; put "$S/libbattlehinge.so" loader; put "$S/BattleTech with mods.sh" '#!/bin/sh'; fi
put "$S/MechPainterPrep/MechPaintProof/MechPaintProof.dll" p; put "$S/MechPainterPrep/MechPaintProof/mod.json" '{}'; put "$S/MechPainterPrep/MechPaintProof/.ucu-bundled" x
put "$S/MechPainterPrep/Packs/MechPaint-x/mod.json" '{}'; put "$S/MechPainterPrep/catalog.json.gz" one
# Mech Painter's stand-in counts its runs and writes the mods it saw.
put "$S/MechPainterPrep/mech-painter-prep.sh" 'while (($#)); do case $1 in --game) g=$2;; --mods) m=$2;; --output) o=$2;; esac; shift; done; printf x >> "$g/paint-runs.txt"; mkdir -p "$(dirname "$o")"; ls "$m" | tr "\n" , > "$o"'

put "$AR/Mods/ModTek/lib/ModTek.Preloader.dll" packs; put "$AR/Mods/ModTek/Injectors/AlphaInj.dll" i
put "$AR/Mods/ModA/mod.json" '{}'; put "$AR/Mods/Shared/mod.json" '{"a":1}'; put "$AR/Mods/alpha.xml" cfg; put "$AR/Music/m.ogg" m; put "$AR/BTASaves/one.sav" one; put "$AR/BTASaves/two.sav" two
put "$B/ucu-pack.json" '{ "schema": 1, "id": "beta", "name": "Beta Pack", "version": "1.4.0" }'; put "$B/Mods/ModB/mod.json" '{}'; put "$B/Mods/Shared/mod.json" '{"b":1}'
put "$L/Mods/ModTek/lib/ModTek.Preloader.dll" packs; for i in $(seq 4000); do mkdir "$L/Mods/M$i"; done
tree() { (cd "$W/packs" && find Alpha "Bét a" -type f -printf '%p %T@\n' -exec sha256sum {} + | sort; find Alpha "Bét a" -printf '%p %y\n' | sort) | sha256sum; }
BEFORE=$(tree)
run() { OUT=$("$UCU" "$@" 2>&1); CODE=$?; }
runs() { stat -c %s "$D/paint-runs.txt" 2>/dev/null || echo 0; }
mods() { (cd "$M" && ls -A | grep -vxE 'ModTek|MechPaintProof|MechPaint-x|UCU Official Mods|\.port'; cd "$R" && ls -d Music Mods_sfx 2>/dev/null) | LC_ALL=C sort | tr '\n' ,; }
state() { "$UCU" packs --dest "$D" | awk -F'\t' -v id="$1" '$1 == id { print $2 }'; }
register() { mkdir -p "$SET/add-packs"; printf '{ "schema": 1, "path": "%s", "select": true }' "$1" > "$SET/add-packs/x.tmp"; mv "$SET/add-packs/x.tmp" "$SET/add-packs/$2.json"; }
mkdir -p "$M/UCU Official Mods/x"

# Linked by an older launcher: the same link, with neither the list nor the setup folder.
run link --dest "$D" --pack "$A"; [ $CODE = 0 ] || { echo "$OUT"; exit 2; }
rm -r "$SET" "$D/.ucu-packs"; cp "$D/.mod-link.json" "$W/marker"
run packs --dest "$D"
chk "adopt: the linked pack is listed, chosen and in use ($OUT)" '[ $CODE = 0 ] && [ "$(cut -f1,2 <<<"$OUT")" = "$(printf "alpha\tIn use, chosen")" ] && cmp -s "$W/marker" "$D/.mod-link.json"'
register "$B" beta; run packs --dest "$D"
chk "register: Beta is listed with its name and version, the file is gone" 'grep -q "^beta	Not set up yet, chosen	Beta Pack	1.4.0	" <<<"$OUT" && [ ! -e "$SET/add-packs/beta.json" ] && [ -L "$M/ModA" ]'
chk "register: the window has to ask before it links Beta" 'grep "beta" "$SET/launcher.ini" | grep -q "\"unconfirmed\":true" && ! grep "alpha" "$SET/launcher.ini" | grep -q "\"unconfirmed\":true"'

put "$M/.modtek/cache" alpha; rm "$M/ModA"; put "$M/ModA/mod.json" mine; rm "$R/BTASaves/two.sav"; put "$R/BTASaves/one.sav" played; n=$(runs)
run switch beta --dest "$D"
chk "switch: only Beta's mods, UCU's own kept, painted once ($(mods))" '[ $CODE = 0 ] && [ "$(mods)" = ModB,Shared, ] && [ -d "$M/UCU Official Mods/x" ] && grep -q ours "$M/ModTek/lib/ModTek.Preloader.dll" && [ ! -e "$M/ModTek/Injectors/AlphaInj.dll" ] && [ "$(runs)" = $((n + 1)) ]'
chk "switch: naming the pack is agreeing to it" '! grep -q "\"unconfirmed\":true" "$SET/launcher.ini"'
run switch alpha --dest "$D"; n=$(runs)
chk "back: Alpha whole, with its cache, injector and the player's own folder ($(mods))" '[ $CODE = 0 ] && [ "$(mods)" = .modtek,ModA,Music,Shared,alpha.xml, ] && [ "$(cat "$M/ModA/mod.json")" = mine ] && [ -f "$M/.modtek/cache" ] && [ -f "$M/ModTek/Injectors/AlphaInj.dll" ]'
chk "back: the saves are as the player left them" '[ "$(cat "$R/BTASaves/one.sav")" = played ] && [ ! -e "$R/BTASaves/two.sav" ]'
run switch beta --dest "$D"; run switch alpha --dest "$D"
chk "setup once: two more switches, no painting" '[ $CODE = 0 ] && [ "$(runs)" = $n ] && grep -q "already prepared" <<<"$OUT"'
put "$S/MechPainterPrep/catalog.json.gz" "two, larger"; run switch beta --dest "$D"
chk "another catalog paints again" '[ "$(runs)" = $((n + 1)) ]'
run switch none --dest "$D"
chk "none: only UCU's own folders ($(mods))" '[ $CODE = 0 ] && [ -z "$(mods)" ] && [ ! -e "$D/.mod-link.json" ] && [ -d "$M/MechPaintProof" ]'
run switch none --dest "$D"
chk "none again: nothing to do, exit 0 ($CODE)" '[ $CODE = 0 ] && [ -z "$(mods)" ]'
[ "$(tree)" = "$BEFORE" ]; same=$?; chk "the packs are unchanged" '[ $same = 0 ]'

run switch alpha --dest "$D"; mv "$B" "$W/packs/Beta moved"; run switch beta --dest "$D"
chk "moved: refused, and Alpha stays in use ($(state beta))" '[ $CODE = 1 ] && [ "$(state alpha)" = "In use" ] && [ "$(mods)" = .modtek,ModA,Music,Shared,alpha.xml, ]'
register "$W/packs/Beta moved" beta; run switch beta --dest "$D"
chk "moved: registered again it is the same entry, and links from there" '[ $CODE = 0 ] && [ "$("$UCU" packs --dest "$D" | wc -l)" = 2 ] && [ -f "$M/ModB/mod.json" ]'
mv "$W/packs/Beta moved" "$B"; register "$B" beta; run switch beta --dest "$D"
chk "moved while linked: relinked, nothing left behind ($(mods))" '[ $CODE = 0 ] && [ -f "$M/ModB/mod.json" ] && [ "$(mods)" = ModB,Shared, ]'

register "$L" many; "$UCU" packs --dest "$D" >/dev/null
"$UCU" switch many --dest "$D" >/dev/null 2>&1 & P=$!
while kill -0 $P 2>/dev/null && [ ! -L "$M/M1500" ]; do :; done; kill -9 $P 2>/dev/null; wait $P 2>/dev/null
OUT="$(ls "$M" | grep -c '^M[0-9]') of 4000"
chk "killed: some of the mods are linked ($OUT), and it says it isn't finished ($(state many))" '[ "${OUT%% *}" -lt 4000 ] && [ "${OUT%% *}" -gt 0 ] && [ "$(state many)" = "Not finished, chosen" ] && grep -q incomplete "$D/.mod-link.json"'
run switch beta --dest "$D"
chk "killed, then another: Beta alone ($(mods))" '[ $CODE = 0 ] && [ "$(mods)" = ModB,Shared, ] && ! grep -q incomplete "$D/.mod-link.json"'
run switch many --dest "$D"
chk "killed, then finished: every mod" '[ $CODE = 0 ] && [ "$(ls "$M" | grep -c "^M[0-9]")" = 4000 ] && [ "$(state many)" = "In use, chosen" ]'

run link --dest "$D" --pack "$B" --copy; t=$(stat -c %i "$M/ModB/mod.json"); run switch alpha --dest "$D"; run switch beta --dest "$D"
chk "copy: real folders, moved in and out and not copied again" '[ $CODE = 0 ] && [ ! -L "$M/ModB" ] && [ "$(stat -c %i "$M/ModB/mod.json")" = "$t" ]'
run unlink --dest "$D"
chk "unlink: UCU's own folders only ($(mods))" '[ $CODE = 0 ] && [ -z "$(mods)" ]'
[ "$(tree)" = "$BEFORE" ]; same=$?; chk "the packs are unchanged at the end" '[ $same = 0 ]'

if [ -n "$SHOTS" ]; then
    mkdir -p "$W/shots"; run switch beta --dest "$D"; run switch alpha --dest "$D"
    printf 'CheckOnStart=0\n' >> "$SET/launcher.ini"
    # The first mod on the Mod Options tab logs through the game (as its DLL's name, no log yet) and has a debug switch.
    put "$M/MechPaint-x/mod.json" '{"Name":"MechPaint-x","DLL":"Px.dll","Settings":{"debugLog":false}}'; put "$M/MechPaint-x/Px.dll" 'x HBS.Logging x'
    Xvfb :78 -screen 0 1200x1000x24 >/dev/null 2>&1 & XV=$!; sleep 1
    DISPLAY=:78 "$UCU" launcher --dest "$D" >"$W/gui.txt" 2>&1 & G=$!
    for i in $(seq 40); do id=$(DISPLAY=:78 xdotool search --name 'UCU\) Launcher' 2>/dev/null | head -1); [ -n "$id" ] && break; sleep 0.5; done
    sleep 3; DISPLAY=:78 import -window root "$W/shots/$KIND-home.png"
    # The Mods tab is the second header; the window opens in the middle of the screen.
    eval "$(DISPLAY=:78 xdotool getwindowgeometry --shell "$id")"
    DISPLAY=:78 xdotool mousemove $((X + 130)) $((Y + 28)) click 1; sleep 2; DISPLAY=:78 import -window root "$W/shots/$KIND-mods.png"
    # Mod Options, the third: its first mod is chosen; the tick below its name turns it off.
    DISPLAY=:78 xdotool mousemove $((X + 270)) $((Y + 28)) click 1; sleep 2
    DISPLAY=:78 xdotool mousemove $((X + 318)) $((Y + 127)) click 1; sleep 1; DISPLAY=:78 import -window root "$W/shots/$KIND-options.png"
    chk "mod options: the first mod is turned off, by ModTek's own file, and still there" '[ "$(cat "$M/MechPaint-x/modstate.json")" = "{\"Enabled\":false}" ] && [ -f "$M/MechPaint-x/mod.json" ]'
    DISPLAY=:78 xdotool mousemove $((X + 620)) $((Y + 127)) click 1; sleep 1; DISPLAY=:78 xdotool key Down Return; sleep 1; DISPLAY=:78 import -window root "$W/shots/$KIND-level.png"
    chk "mod options: its log level is Debug, by the launcher's hidden mod" 'grep -q "\"k\": \"Px\"" "$M/UcuLogLevels/levels.json" && grep -q "\"v\": \"Debug\"" "$M/UcuLogLevels/levels.json"'
    OUT=$(cat "$W/gui.txt"); chk "the window opens and says nothing on standard error" '[ -n "$id" ] && ! grep -qiE "exception|unhandled" <<<"$OUT"'
    kill $G 2>/dev/null; wait $G 2>/dev/null

    # A pack's own updater: a program in the pack's folder that notes how it was run and says what say.txt holds. The window asks it when it
    # looks for updates, which it does on opening here.
    updater() { put "$1/$2" '#!/bin/sh
cd "$(dirname "$0")" && echo "$*" >> ran.txt && cat say.txt'; chmod +x "$1/$2"; printf '{ "text": "%s 9 is available.", "button": "Update %s" }' "$2" "$2" > "$1/say.txt"; }
    window() { DISPLAY=:78 "$UCU" launcher --dest "$D" >"$W/gui.txt" 2>&1 & G=$!; for i in $(seq 40); do id=$(DISPLAY=:78 xdotool search --name 'UCU\) Launcher' 2>/dev/null | head -1); [ -n "$id" ] && break; sleep 0.5; done; sleep 6; DISPLAY=:78 import -window root "$W/shots/$KIND-$1.png"; }
    shut() { kill $G 2>/dev/null; wait $G 2>/dev/null; }
    ran() { cat "$1/ran.txt" 2>/dev/null | tr '\n' ';'; }
    sed -i 's/^CheckOnStart=0/CheckOnStart=1/' "$SET/launcher.ini"
    window updater-none; shut; cp "$W/shots/$KIND-updater-none.png" "$W/none.png"
    updater "$A" "My updater"; put "$A/ucu-pack.json" '{ "schema": 1, "updater": "../My updater" }'; mkdir -p "$W/packs/New/Mods/N"; updater "$W/packs/New" "New updater"; put "$W/packs/New/ucu-pack.json" '{ "schema": 1, "id": "new", "name": "New", "updater": "New updater" }'
    put "$W/packs/My updater" '#!/bin/sh
echo outside >> "$(dirname "$0")/ran.txt"'; chmod +x "$W/packs/My updater"
    register "$W/packs/New" new; "$UCU" packs --dest "$D" > /dev/null
    window updater-refused; shut
    OUT="$(ran "$A")$(ran "$W/packs")$(ran "$W/packs/New")"; chk "updater: a program outside the pack, and one of a pack the player hasn't agreed to, aren't run" '[ -z "$OUT" ]'
    put "$A/ucu-pack.json" '{ "schema": 1, "updater": "My updater" }'; chmod -x "$A/My updater"; window updater-not-executable; shut
    OUT=$(ran "$A"); chk "updater: a file that isn't executable isn't run" '[ -z "$OUT" ]'
    chmod +x "$A/My updater"; window updater
    OUT=$(ran "$A"); chk "updater: an agreed pack's is asked when the window looks for updates" '[ "$OUT" = "--check-update;" ]'
    eval "$(DISPLAY=:78 xdotool getwindowgeometry --shell "$id")"
    DISPLAY=:78 xdotool mousemove $((X + 420)) $((Y + 303)) click 1; sleep 2; DISPLAY=:78 import -window root "$W/shots/$KIND-updater-started.png"; shut
    OUT=$(ran "$A"); chk "updater: its button starts it" '[ "$OUT" = "--check-update;--update;" ]'
    kill $XV 2>/dev/null
fi
if [ $fail = 0 ]; then echo "ALL OK"; else echo "FAILED: $fail check(s)"; fi
exit $fail
