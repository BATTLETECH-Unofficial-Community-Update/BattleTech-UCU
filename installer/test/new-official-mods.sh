#!/usr/bin/env bash
# Official mods that are new to the player, in the macOS and Linux launchers: the line ucu prints at a terminal and the window's question
# (../mac/MacMain.cs NoteNewOfficial, ../mac/MacWindow.cs CheckOfficial). The comparison itself is shared code: new-official-mods.ps1.
# Runs on Linux with the linux-x64 build; needs script, python3, Xvfb, xdotool and ImageMagick.
#   bash new-official-mods.sh <ucu> <scratch folder>
# The scratch folder is deleted and rebuilt. The list, the stand-in install and the launcher's settings are inside it.
set -u
UCU=$(realpath "$1") W=$2 fail=0 OUT=
chk() { if eval "$2"; then echo "ok   $1"; else echo "FAIL $1"; echo "$OUT" | tail -5 | sed "s/^/       /"; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/home" "$W/list" "$W/shots"; W=$(realpath "$W")
export HOME="$W/home" XDG_CONFIG_HOME="$W/home/.config"
INI="$XDG_CONFIG_HOME/BattleTechUCU-U7/launcher.ini" D="$W/UCU"
mkdir -p "$D/BattleTech_Data" "$(dirname "$INI")"; echo x > "$D/.btu6-install.tsv"; printf '#!/bin/sh\n' > "$D/BattleTech.x86_64"
# One zip serves every entry: only A is ever installed, because the command reads the list only when it has a mod to install or keep.
python3 -c 'import sys, zipfile; z = zipfile.ZipFile(sys.argv[1], "w"); z.writestr("ModA/mod.json", "{\"Name\":\"ModA\"}"); z.close()' "$W/list/m.zip"
SHA=$(sha256sum "$W/list/m.zip" | cut -d' ' -f1)
index() {
    local m='' id
    for id in "$@"; do m="$m${m:+,}{\"id\":\"$id\",\"name\":\"$id Name\",\"description\":\"About $id.\",\"author\":\"tester\",\"version\":\"1.0\",\"asset\":\"m.zip\",\"sha256\":\"$SHA\",\"folder\":\"Mod$id\"}"; done
    echo "{\"schema\":1,\"mods\":[$m]}" > "$W/list/mods.json"
}
seen() { sed -n 's/^OfficialSeen=\([^\r]*\)\r*$/\1/p' "$INI" 2>/dev/null; }
piped() { OUT=$("$UCU" official-mods A --dest "$D" --official-mods-source "$W/list" 2>&1); CODE=$?; }
term() { OUT=$(script -qec "'$UCU' official-mods A --dest '$D' --official-mods-source '$W/list'" /dev/null </dev/null 2>&1); CODE=$?; }

index A B
piped; chk "piped, first run: no line, nothing recorded, exit 0 ($CODE)" '[ $CODE = 0 ] && ! grep -q "New official" <<<"$OUT" && [ -z "$(seen)" ]'
term; chk "terminal, first run: the list is recorded without a line" '[ $CODE = 0 ] && ! grep -q "New official" <<<"$OUT" && [ "$(seen)" = A,B ]'
index A B C
piped; chk "piped, a new mod: no line, and it stays new" '[ $CODE = 0 ] && ! grep -q "New official" <<<"$OUT" && [ "$(seen)" = A,B ]'
term; chk "terminal, a new mod: one line that names it" '[ $CODE = 0 ] && [ "$(grep -c "New official mods: C Name (C)\." <<<"$OUT")" = 1 ] && [ "$(seen)" = A,B,C ]'
term; chk "terminal again: no line" '[ $CODE = 0 ] && ! grep -q "New official" <<<"$OUT"'
index A; term; index A B C; term; chk "removed and returned: no line" '! grep -q "New official" <<<"$OUT"'
echo '<html>' > "$W/list/mods.json"; term; chk "an unreadable list: no line, the record as it was" '! grep -q "New official" <<<"$OUT" && [ "$(seen)" = A,B,C ]'
printf 'OfficialSeen=<<garbage>>\r\n' > "$INI"; index A B C; term; first=$OUT; term
chk "a damaged record: no line, a good record again" '! grep -q "New official" <<<"$first$OUT" && [ "$(seen)" = A,B,C ]'

# The window, on a display of its own. Buttons are pressed by keyboard: Review is the default, Not now is Escape.
export DISPLAY=:79
Xvfb :79 -screen 0 1200x1000x24 >/dev/null 2>&1 & XV=$!; sleep 1
win() { xdotool search --name "$1" 2>/dev/null | head -1; }
await() { for _ in $(seq "${2:-60}"); do [ -n "$(win "$1")" ] && return 0; sleep 0.5; done; return 1; }
open() { "$UCU" launcher --dest "$D" --official-mods-source "$W/list" >"$W/gui.txt" 2>&1 & G=$!; await 'UCU\) Launcher'; }
shut() { kill $G 2>/dev/null; wait $G 2>/dev/null; OUT=$(cat "$W/gui.txt"); chk "  nothing thrown" '! grep -qiE "exception|unhandled" <<<"$OUT"'; }
Q='^New official mods$'
# An install's own launcher reads the release feed before this; ucu's window does too, so the wait covers the network's answer.
index A B C D; open; await "$Q"; chk "window: a new mod is asked about" '[ -n "$(win "$Q")" ] && [ "$(seen)" = A,B,C,D ]'
sleep 1; import -window root "$W/shots/question.png"
xdotool windowfocus "$(win "$Q")" key Return; await '^Official mods'; sleep 2; import -window root "$W/shots/review.png"
chk "  Review closes the question and opens the list" '[ -z "$(win "$Q")" ] && [ -n "$(win "^Official mods")" ]'
shut
open; sleep 12; chk "window, next start: not asked again" '[ -z "$(win "$Q")" ]'; shut
index A B C D E; open; await "$Q"; xdotool windowfocus "$(win "$Q")" key Escape; sleep 2
chk "window: Not now closes the question, and the mod counts as seen" '[ -z "$(win "$Q")" ] && [ "$(seen)" = A,B,C,D,E ]'
shut
printf 'CheckOnStart=0\r\nOfficialSeen=A\r\n' > "$INI"; open; sleep 12; chk "window, check on opening turned off: not asked" '[ -z "$(win "$Q")" ] && [ "$(seen)" = A ]'; shut
kill $XV 2>/dev/null
if [ $fail = 0 ]; then echo "ALL OK"; else echo "FAILED: $fail check(s)"; fi
exit $fail
