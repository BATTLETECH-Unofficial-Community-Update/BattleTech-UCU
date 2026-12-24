#!/usr/bin/env bash
# The macOS and Linux launcher window's question about a newer release (../mac/MacWindow.cs AskUpdate): asked once per release, Not now,
# Update now, and a current install. The record itself is shared code: ask-update.ps1.
# Runs on Linux with the linux-x64 build against the published Linux feed; needs python3, curl, Xvfb, xdotool and ImageMagick.
#   bash ask-update.sh <ucu> <scratch folder>
# The scratch folder is deleted and rebuilt. The stand-in install and the launcher's settings are inside it.
set -u
UCU=$(realpath "$1") W=$2 fail=0 OUT=
chk() { if eval "$2"; then echo "ok   $1"; else echo "FAIL $1"; echo "$OUT" | tail -5 | sed "s/^/       /"; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/home" "$W/list" "$W/shots"; W=$(realpath "$W")
export HOME="$W/home" XDG_CONFIG_HOME="$W/home/.config"
INI="$XDG_CONFIG_HOME/BattleTechUCU-U7/launcher.ini" D="$W/UCU"
mkdir -p "$D/BattleTech_Data" "$(dirname "$INI")"; echo x > "$D/.btu6-install.tsv"; printf '#!/bin/sh\n' > "$D/BattleTech.x86_64"
echo '{"schema":1,"mods":[]}' > "$W/list/mods.json"
NEW=$(curl -fsS 'https://api.github.com/repos/BATTLETECH-Unofficial-Community-Update/BattleTech-UCU-linux-data/releases?per_page=30' |
    python3 -c 'import json,sys; print(max((r for r in json.load(sys.stdin) if any(a["name"]=="package-linux.vault" for a in r["assets"])), key=lambda r: r["published_at"])["tag_name"][1:].removesuffix("-linux"))') || exit 2
echo "newest published release: $NEW"
asked() { sed -n 's/^ReleaseAsked=\([^\r]*\)\r*$/\1/p' "$INI" 2>/dev/null; }

export DISPLAY=:78
Xvfb :78 -screen 0 1200x1000x24 >/dev/null 2>&1 & XV=$!; sleep 1
win() { xdotool search --name "$1" 2>/dev/null | head -1; }
await() { for _ in $(seq "${2:-60}"); do [ -n "$(win "$1")" ] && return 0; sleep 0.5; done; return 1; }
open() { "$UCU" launcher --dest "$D" --official-mods-source "$W/list" >"$W/gui.txt" 2>&1 & G=$!; await 'UCU\) Launcher'; }
shut() { kill $G 2>/dev/null; wait $G 2>/dev/null; OUT=$(cat "$W/gui.txt"); chk "  nothing thrown" '! grep -qiE "exception|unhandled" <<<"$OUT"'; }
Q='^UCU update$'
echo 0.0.1-1A > "$D/build-label.txt"
open; await "$Q"; chk "a newer release: asked and recorded" '[ -n "$(win "$Q")" ] && [ "$(asked)" = "$NEW" ]'
sleep 1; import -window root "$W/shots/question.png"
xdotool windowfocus "$(win "$Q")" key Escape; sleep 2; chk "  Not now closes it" '[ -z "$(win "$Q")" ]'; shut
open; sleep 12; chk "next start: not asked again" '[ -z "$(win "$Q")" ]'; shut
printf 'ReleaseAsked=0.0.2-1A\r\n' > "$INI"; open; await "$Q"; chk "asked about an older release: asked about this one" '[ -n "$(win "$Q")" ] && [ "$(asked)" = "$NEW" ]'
xdotool windowfocus "$(win "$Q")" key Return; sleep 3; import -window root "$W/shots/update.png"; chk "  Update now closes it (shots/update.png shows the update step)" '[ -z "$(win "$Q")" ]'; shut
rm -f "$INI"; echo "$NEW" > "$D/build-label.txt"; open; sleep 12; chk "a current install: not asked" '[ -z "$(win "$Q")" ] && [ -z "$(asked)" ]'; shut
kill $XV 2>/dev/null
if [ $fail = 0 ]; then echo "ALL OK"; else echo "FAILED: $fail check(s)"; fi
exit $fail
