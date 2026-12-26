#!/usr/bin/env bash
# The desktop shortcut the macOS and Linux launchers offer after the first install, and only then (../mac/MacWindow.cs OfferShortcut): real
# installs through the window, on Linux, from a small package against the stand-in unlock server. The rule itself is shared code:
# first-shortcut.ps1. Needs python3, Xvfb, xdotool and ImageMagick.
#   bash first-shortcut.sh <ucu> <fixtures> <scratch folder>
# <fixtures>: for the Linux ucu the -Root of linux-pack.ps1; for UcuMac.csproj published for linux-x64 the -Root of mac-synth.ps1 -Three.
# Outside the repository, HASH_INSTALL names tools/mac-volunteer/hash-install.sh. The scratch folder is deleted and rebuilt; HOME, the settings and the Desktop are inside it.
set -u
HERE=$(cd "$(dirname "$0")" && pwd)
UCU=$(realpath "$1") FIX=$(realpath "$2") W=$3 fail=0
chk() { if eval "$2"; then echo "ok   $1"; else echo "FAIL $1"; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/home/.config" "$W/list" "$W/shots" "$W/tool" "$W/game"; W=$(realpath "$W")
cp "$UCU" "$W/tool/ucu"; chmod +x "$W/tool/ucu"; echo '{"schema":1,"mods":[]}' > "$W/list/mods.json"
export HOME="$W/home" XDG_CONFIG_HOME="$W/home/.config"; unset XDG_DESKTOP_DIR
echo 'XDG_DESKTOP_DIR="$HOME/Schreibtisch"' > "$XDG_CONFIG_HOME/user-dirs.dirs"     # a translated Desktop folder
RETAIL="$W/game/BATTLETECH" ROUTE= REPORT="$HERE/../../mac-volunteer/hash-install.sh"
if [ -d "$FIX/retail-mac" ]; then
    cp -r "$FIX/retail-mac" "$RETAIL"; cp -r "$FIX"/pkg3/* "$W/tool/"; LINK="$HOME/Schreibtisch/BattleTech UCU"
    python3 -I "$HERE/mac_ref_fingerprint.py" "$RETAIL" > "$W/report.txt"
else
    cp -r "$FIX/retail" "$RETAIL"; cp -r "$FIX"/pkg/* "$W/tool/"; LINK="$HOME/Schreibtisch/battletech-ucu.desktop" ROUTE=--linux
    chmod +x "$RETAIL/BattleTech"; sh "${HASH_INSTALL:-$REPORT}" -p "$RETAIL" -l linux --full-report -q -o "$W/report.txt" >/dev/null 2>&1
fi
awk '/^\[fingerprint\]/{getline; print}' "$W/report.txt" > "$W/fps.txt"
python3 -I "$HERE/mac_unlock_srv.py" --port 18812 --log "$W/unlock.log" --master "$FIX/master.txt" --fingerprints "$W/fps.txt" $ROUTE & SRV=$!
export DISPLAY=:78 PATH="$W/bin:$PATH"
# Links are written down instead of opened: by xdg-open, and for /usr/bin/open (the Mac code) as the sandbox's default browser.
mkdir -p "$W/bin" "$HOME/.local/share/applications"; printf '#!/bin/sh\necho "$1" >> "%s"\n' "$W/opened.txt" > "$W/bin/xdg-open"; chmod +x "$W/bin/xdg-open"
printf '[Desktop Entry]\nType=Application\nName=note\nExec=%s %%u\nMimeType=x-scheme-handler/https;\n' "$W/bin/xdg-open" > "$HOME/.local/share/applications/note.desktop"
printf '[Default Applications]\nx-scheme-handler/https=note.desktop\n' > "$XDG_CONFIG_HOME/mimeapps.list"
Xvfb :78 -screen 0 1200x1000x24 >/dev/null 2>&1 & XV=$!; sleep 1
trap 'kill $SRV $XV 2>/dev/null' EXIT
INI="$XDG_CONFIG_HOME/BattleTechUCU-U7/launcher.ini"
[ "$ROUTE" ] || INI="$HOME/Library/Application Support/BattleTechUCU-U7/launcher.ini"
settings() { mkdir -p "$(dirname "$INI")"; printf 'CheckOnStart=0\r\n' > "$INI"; }
wins() { xdotool search --onlyvisible --name 'UCU\) Launcher' 2>/dev/null; }
count() { wins | wc -l; }
await() { for _ in $(seq "$2"); do eval "$1" && return 0; sleep 0.5; done; return 1; }
shot() { import -window root "$W/shots/$1.png"; }
record() { find "$W/game" -maxdepth 2 -name .btu6-install.tsv | head -1; }
finished() { [ -n "$(record)" ] && [ ! -e "$(dirname "$(record)")/.btu6-updating" ] && grep -q '^Install=/' "$INI"; }
# The step's own button is the last one in the footer, at the window's bottom right corner.
press() { eval "$(xdotool getwindowgeometry --shell "$MAIN")"; xdotool mousemove $((X + WIDTH - 45)) $((Y + HEIGHT - 28)) click 1; sleep 2; }
# Opens the window on its install steps, types the BATTLETECH folder (a saved one opens a Linux install on Home) and presses Next, then
# Install or Update.
install() {
    "$W/tool/ucu" launcher --unlock-url http://127.0.0.1:18812 --steam-root "$W/nosteam" --official-mods-source "$W/list" > "$W/gui.txt" 2>&1 & G=$!
    await '[ "$(count)" = 1 ]' 60; MAIN=$(wins | head -1); sleep 3
    eval "$(xdotool getwindowgeometry --shell "$MAIN")"; xdotool mousemove $((X + 500)) $((Y + 164)) click 1; sleep 0.5; xdotool type --delay 20 "$RETAIL"; sleep 3; shot "$1-1"; press; shot "$1-2"; press
}
shut() { kill $G 2>/dev/null; wait $G 2>/dev/null; chk "  nothing thrown" '! grep -qiE "exception|unhandled" "$W/gui.txt"'; }
answer() { xdotool windowfocus "$(wins | grep -vx "$MAIN" | head -1)"; sleep 0.5; xdotool key "$@"; sleep 2; }

settings; install first
chk "first install: it finishes, and the question comes" 'await "[ \$(count) = 2 ]" 120 && finished'; sleep 1; shot first-question
chk "  nothing on the Desktop before the answer" '[ ! -e "$LINK" ] && [ ! -L "$LINK" ]'
answer Tab Return; shot first-yes
chk "  Yes makes the shortcut on the translated Desktop, and the question closes" '[ -e "$LINK" ] && [ "$(count)" = 1 ]'
D=$(dirname "$(record)")
if [ "$ROUTE" ]; then chk "  it starts this launcher on the install, and may run" '[ -x "$LINK" ] && grep -qxF "Exec=\"$W/tool/ucu\" launcher --dest \"$D\"" "$LINK"'
else chk "  it opens the install's launcher app" '[ "$(readlink "$LINK")" = "$D/BattleTech UCU Launcher.app" ]'; fi
shut

rm -f "$LINK"; settings; printf x >> "$(find "$D" -name own.bin -o -name 'Assembly-CSharp.dll' | head -1)"
kill -STOP $SRV; install update      # the unlock server answers late, so the update is still running
shot updating; eval "$(xdotool getwindowgeometry --shell "$MAIN")"; xdotool mousemove $((X + WIDTH - 140)) $((Y + HEIGHT - 28)) click 1
chk "while it updates, Release notes opens the website's changelog" 'await "[ -s \"$W/opened.txt\" ]" 20 && grep -qE "^https://btucu\.org/changelog/(#[0-9][^ ]*)?$" "$W/opened.txt" && ! finished'
kill -CONT $SRV
chk "an update of that install finishes" 'await "finished" 120'; sleep 8; shot update-after
chk "  without the question, and no shortcut" '[ "$(count)" = 1 ] && [ ! -e "$LINK" ] && [ ! -L "$LINK" ]'
shut

rm -rf "$D"; settings; install again
chk "another first install: the question comes" 'await "[ \$(count) = 2 ]" 120'
answer Tab Tab Return
chk "  No makes nothing, and the question closes" '[ "$(count)" = 1 ] && [ ! -e "$LINK" ] && [ ! -L "$LINK" ] && finished'
shut
if [ $fail = 0 ]; then echo "ALL OK"; else echo "FAILED: $fail check(s)"; fi
exit $fail
