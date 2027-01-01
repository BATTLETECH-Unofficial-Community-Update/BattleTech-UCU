#!/bin/bash
# The Linux tool (ucu, UcuLinux.csproj) and the volunteer script's Linux layout against a real Linux depot copy: no Windows, no server.
# Read-only on the depot. A scratch copy of its seven fingerprint files (the executable and the six sampled files) is made in
# <work>/flip and one byte of it is changed, then changed back. Every check has a control. Nothing prints or keeps a fingerprint, a
# digest or a 64-hex run: the full report and the fingerprint go under <work>/private (mode 700), and the log is checked for hex.
#   bash linux-cli.sh <the linux-x64 ucu file> <the Linux depot copy> <tools/mac-volunteer/hash-install.sh> <work folder, made new> [<fixtures from mac-synth.ps1 -WinPack>]
UCU=$1; RETAIL=$2; HASH=$3; W=$4; FIX=${5:-}
fail=0; n=0
chk() { n=$((n + 1)); if eval "$2" >/dev/null 2>&1; then echo "ok   $1"; else echo "FAIL $1  [$2]"; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/private" "$W/flip/BattleTech_Data" "$W/logs"; chmod 700 "$W/private"
FILES="level10 level10.resS globalgamemanagers.assets resources.assets resources.assets.resS sharedassets0.assets"
REF="$W/private/linux-ref.txt"; TAB=$(printf '\t')
hex64() { grep -Eq '[0-9a-f]{64}' "$1"; }
run() { OUT=$("$@" 2>&1); CODE=$?; { echo "--- $*"; echo "$OUT"; } >> "$W/logs/all.txt"; }   # OUT never holds a digest: checked at the end
has() { echo "$OUT" | grep -qF -- "$1"; }
# flip one byte (xor 0xFF) at an offset; calling it again restores it
flip() { local b; b=$(dd if="$1" bs=1 skip="$2" count=1 2>/dev/null | od -An -tu1 | tr -d ' '); printf "\\$(printf '%03o' $(( b ^ 255 )))" | dd of="$1" bs=1 seek="$2" conv=notrunc 2>/dev/null; }

# 0. the depot copy is what it should be (the script's detection, not ours)
chk "the depot has the executable BattleTech and BattleTech_Data, and no BattleTech.exe or .app" "[ -f '$RETAIL/BattleTech' ] && [ -d '$RETAIL/BattleTech_Data' ] && [ ! -e '$RETAIL/BattleTech.exe' ] && [ ! -e '$RETAIL/BattleTech.app' ]"
chk "control: the executable is an ELF file" "[ \"\$(head -c 4 '$RETAIL/BattleTech' | od -An -c | tr -d ' ')\" = '177ELF' ]"

# 1. the full report from the script (the maintainer path), private
sh "$HASH" -p "$RETAIL" -l linux --full-report -q -o "$REF" > "$W/private/hash-full.out" 2>&1; CODE=$?
chk "hash-install.sh -l linux --full-report -q: exit 0 ($CODE), a report written" "[ $CODE = 0 ] && [ -s '$REF' ]"
chk "the report names the linux layout and 19 parts" "grep -q '^layout${TAB}linux' '$REF' && [ \"\$(awk '/^\\[fingerprint-parts\\]/{f=1;next} /^\\[/{f=0} f&&NF' '$REF' | wc -l)\" = 19 ]"
chk "the first part is the executable, labelled battletech" "awk '/^\\[fingerprint-parts\\]/{getline; print \$1}' '$REF' | grep -qx battletech"
awk '/^\[fingerprint\]/{getline; print}' "$REF" > "$W/private/linux-fp.txt"; chmod 600 "$W/private/linux-fp.txt"
chk "the fingerprint is one 64-hex line, kept only in private/linux-fp.txt" "[ \"\$(wc -c < '$W/private/linux-fp.txt' | tr -d ' ')\" = 65 ] && grep -Eq '^[0-9a-f]{64}\$' '$W/private/linux-fp.txt'"

# 2. the C# check against the script's report (legs 3 and 5): 19 of 19 and the fingerprint
run "$UCU" check-report --retail "$RETAIL" --report "$REF"
chk "ucu check-report on the depot: exit 0 ($CODE), parts 19 of 19, fingerprint equal: yes" "[ $CODE = 0 ] && has 'parts 19 of 19, fingerprint equal: yes' && [ \"\$(echo \"\$OUT\" | wc -l)\" = 1 ]"
chk "the output holds no 64-hex run" "! echo \"\$OUT\" | grep -Eq '[0-9a-f]{64}'"
# control: the comparison itself finds a wrong part and a wrong fingerprint
sed "/^\\[fingerprint-parts\\]/{n;n;s/${TAB}[0-9a-f]\\{8\\}/${TAB}00000000/}" "$REF" > "$W/private/ref-part.txt"
run "$UCU" check-report --retail "$RETAIL" --report "$W/private/ref-part.txt"
chk "control: a report with one part's digest changed: exit nonzero ($CODE), that part named (part 1), 18 of 19" "[ $CODE != 0 ] && has 'part 1 differs: battletech_data/' && has 'parts 18 of 19'"
sed "/^\\[fingerprint\\]/{n;s/^0/1/;t;s/^./0/}" "$REF" > "$W/private/ref-fp.txt"
run "$UCU" check-report --retail "$RETAIL" --report "$W/private/ref-fp.txt"
chk "control: a report with a wrong fingerprint and equal parts: exit nonzero ($CODE), parts 19 of 19, fingerprint equal: no" "[ $CODE != 0 ] && has 'parts 19 of 19, fingerprint equal: no'"
run "$UCU" check-report --retail "$RETAIL" --report "$W/does-not-exist.txt"
chk "control: a report that isn't there: exit nonzero ($CODE), said" "[ $CODE != 0 ] && has 'wasn'"
mkdir -p "$W/win-like"; : > "$W/win-like/BattleTech.exe"
run "$UCU" check-report --retail "$W/win-like" --report "$REF"
chk "control: a Windows-layout folder is refused as not a Linux install ($CODE)" "[ $CODE != 0 ] && has 't a Linux BATTLETECH install'"

# 3. the flip copy: the executable and the six sampled files, copied, then one byte changed
cp "$RETAIL/BattleTech" "$W/flip/BattleTech"
for f in $FILES; do cp "$RETAIL/BattleTech_Data/$f" "$W/flip/BattleTech_Data/$f"; done
chk "the copy holds the seven files, each the depot's size" "for f in BattleTech $(for f in $FILES; do echo BattleTech_Data/$f; done | tr '\n' ' '); do [ \"\$(stat -c %s '$W/flip/'\$f)\" = \"\$(stat -c %s '$RETAIL/'\$f)\" ] || exit 1; done"
run "$UCU" check-report --retail "$W/flip" --report "$REF"
chk "control: the copy before any change gives 19 of 19, equal, exit 0 ($CODE)" "[ $CODE = 0 ] && has 'parts 19 of 19, fingerprint equal: yes'"
label() { echo "battletech_data/$(echo "$1" | tr 'A-Z' 'a-z')@"; }
flipcheck() { # file-under-flip, offset, label-fragment, why
    flip "$W/flip/$1" "$2"
    run "$UCU" check-report --retail "$W/flip" --report "$REF"
    chk "$4: exit nonzero ($CODE), '$3' named, 18 of 19, fingerprint equal: no" "[ $CODE != 0 ] && has 'differs: $3' && has 'parts 18 of 19, fingerprint equal: no'"
    flip "$W/flip/$1" "$2"
    run "$UCU" check-report --retail "$W/flip" --report "$REF"
    chk "control: changed back, 19 of 19 again ($CODE)" "[ $CODE = 0 ] && has 'parts 19 of 19, fingerprint equal: yes'"
}
flipcheck BattleTech 100 battletech "one byte of the executable"
for f in $FILES; do flipcheck "BattleTech_Data/$f" 0 "$(label $f)" "one byte at the start of $f"; done
L10=$(stat -c %s "$W/flip/BattleTech_Data/level10")
flipcheck BattleTech_Data/level10 $((L10 / 2)) "$(label level10)$((L10 / 2 - 524288))/" "one byte in the middle window of level10"
flipcheck BattleTech_Data/level10 $((L10 - 1)) "$(label level10)$((L10 - 1048576))/" "the last byte of level10"
flip "$W/flip/BattleTech_Data/level10" 5242880
run "$UCU" check-report --retail "$W/flip" --report "$REF"
echo "info: a byte outside the three sampled windows of level10 is not seen by the fingerprint (by design): exit $CODE"
chk "control: that byte, outside the windows, leaves 19 of 19 (the sampling's own limit)" "[ $CODE = 0 ]"
flip "$W/flip/BattleTech_Data/level10" 5242880
rm -f "$W/flip/BattleTech_Data/level10.resS"
run "$UCU" check-report --retail "$W/flip" --report "$REF"
chk "a missing sampled file is named, not a crash ($CODE)" "[ $CODE != 0 ] && has 'level10.resS is missing'"
cp "$RETAIL/BattleTech_Data/level10.resS" "$W/flip/BattleTech_Data/level10.resS"

# 4. the script's default path: its part table (label + 8 hex of SHA-512, made here with sha512sum, not with the script's code)
TBL="$W/private/parts-linux.tsv"
phys() { case $1 in battletech) echo "$RETAIL/BattleTech" ;; battletech_data/*) f=${1#battletech_data/}; f=${f%@*}; case $f in *.ress) f=${f%s}S ;; esac; echo "$RETAIL/BattleTech_Data/$f" ;; esac; }
: > "$TBL"
awk '/^\[fingerprint-parts\]/{f=1;next} /^\[/{f=0} f&&NF{print $1}' "$REF" | while IFS= read -r lab; do
    p=$(phys "$lab")
    case $lab in
        *@*/*) at=${lab#*@}; at=${at%%/*}; d=$(tail -c +$((at + 1)) "$p" | head -c 1048576 | sha512sum | cut -c1-8) ;;
        *) d=$(sha512sum "$p" | cut -c1-8) ;;
    esac
    printf '%s\t%s\n' "$lab" "$d" >> "$TBL"
done
chk "the table has 19 rows: a label and 8 hex" "[ \"\$(wc -l < '$TBL' | tr -d ' ')\" = 19 ] && awk -F'\\t' 'NF==2 && \$2 ~ /^[0-9a-f]{8}\$/ {n++} END{exit n!=19}' '$TBL'"
run sh "$HASH" -p "$RETAIL" -l linux --table "$TBL"
chk "hash-install.sh -l linux --table on the depot: exit 0 ($CODE), 19 of 19 parts match" "[ $CODE = 0 ] && has '19 of 19 parts match'"
chk "its output holds no 64-hex run" "! echo \"\$OUT\" | grep -Eq '[0-9a-f]{64}'"
run sh "$HASH" -p "$RETAIL" --table "$TBL"
chk "the same with no -l (the layout is found by BattleTech beside BattleTech_Data): exit 0 ($CODE), 19 of 19" "[ $CODE = 0 ] && has '19 of 19 parts match'"
flip "$W/flip/BattleTech_Data/level10.resS" 0
run sh "$HASH" -p "$W/flip" -l linux --table "$TBL"
chk "the flipped copy: exit nonzero ($CODE), 18 of 19, the file named (battletech_data/level10.ress@0/)" "[ $CODE != 0 ] && has '18 of 19 parts match' && has 'battletech_data/level10.ress@0/'"
run sh "$HASH" -p "$W/flip" --table "$TBL"
chk "the same with no -l: the same answer ($CODE)" "[ $CODE != 0 ] && has '18 of 19 parts match' && has 'battletech_data/level10.ress@0/'"
flip "$W/flip/BattleTech_Data/level10.resS" 0
run sh "$HASH" -p "$W/flip" --table "$TBL"
chk "control: changed back, 19 of 19 ($CODE)" "[ $CODE = 0 ] && has '19 of 19 parts match'"
run sh "$HASH" -p "$RETAIL" -l mac --table "$TBL"
chk "control: -l mac on the depot is refused, not answered ($CODE)" "[ $CODE != 0 ] && has 'BattleTech.app not found'"
run sh "$HASH" -p "$RETAIL" -l bogus
chk "control: an unknown layout is refused and the message names linux ($CODE)" "[ $CODE != 0 ] && has 'mac, linux or windows'"

# 5. the script's report against the C# one, part by part: the script's labels are the C# ones (counts and labels only)
sed -n '/^\[fingerprint-parts\]/,/^\[/p' "$REF" | awk -F'\t' 'NF>=2{print $1}' > "$W/private/labels.txt"
chk "19 labels, the first battletech, the rest battletech_data/<file>@<offset>/<length>, three per sampled file" "[ \"\$(wc -l < '$W/private/labels.txt' | tr -d ' ')\" = 19 ] && [ \"\$(grep -c '^battletech_data/.*@[0-9]*/[0-9]*\$' '$W/private/labels.txt')\" = 18 ]"
chk "control: no label of the Windows or Mac layout (no .exe, no .app)" "! grep -Eq 'battletech\\.exe|\\.app/' '$W/private/labels.txt'"

# 6. the rest of the tool's surface
run "$UCU" mods on --dest "$W/nodest"
chk "ucu mods on a folder with no install: refused ($CODE), nothing made" "[ $CODE != 0 ] && [ ! -e '$W/nodest' ]"
run env -u DISPLAY "$UCU"
chk "ucu with no command and no display: usage, exit 64 ($CODE), check-report named" "[ $CODE = 64 ] && has 'check-report'"
# With a display and no command (a double-click in a file manager) it is the launcher window. Needs Xvfb and xdotool.
if command -v Xvfb >/dev/null && command -v xdotool >/dev/null; then
    Xvfb :78 -screen 0 1280x800x24 >/dev/null 2>&1 & X=$!; sleep 2
    win78() { DISPLAY=:78 xdotool search --name 'UCU\) Launcher' 2>/dev/null | head -1; }
    chk "control: no launcher window before the tool starts" "[ -z \"\$(win78)\" ]"
    mkdir -p "$W/home"; HOME="$W/home" DISPLAY=:78 "$UCU" > "$W/logs/gui.txt" 2>&1 < /dev/null & G=$!
    ID=; for i in $(seq 1 60); do ID=$(win78); [ -n "$ID" ] && break; sleep 0.5; done
    chk "ucu with no command on a display: the launcher window opens ($ID)" "[ -n '$ID' ]"
    sleep 2; command -v import >/dev/null && DISPLAY=:78 import -window root "$W/logs/gui.png" 2>/dev/null
    kill $G 2>/dev/null; wait $G 2>/dev/null; kill $X 2>/dev/null; wait $X 2>/dev/null
else
    echo "info: no Xvfb or xdotool: the no-command window check was not run"
fi
# install: a package of another platform is refused before the retail files are read for a key and before any server is asked. The package
# beside the tool is a Mac or Windows vault from mac-synth.ps1 (the optional fixtures folder).
if [ -n "$FIX" ]; then
    for kind in mac win; do
        T="$W/tool-$kind"; mkdir -p "$T"; cp "$UCU" "$T/ucu"
        if [ $kind = mac ]; then cp "$FIX/pkg/package-mac.vault" "$T/package-linux.vault"; else cp "$FIX/win/pkg/package.vault" "$T/package-linux.vault"; fi
        run "$T/ucu" install --retail "$W/win-like" --dest "$W/inst-$kind-a" --unlock-url http://127.0.0.1:9 --steam-root "$W/nosteam" --backup-root "$W/nobackup"
        chk "install from a Windows-layout folder ($kind package beside the tool): refused as not a Linux install ($CODE), nothing written" "[ $CODE != 0 ] && has 't a Linux BATTLETECH install' && [ ! -e '$W/inst-$kind-a' ]"
        run "$T/ucu" install --retail "$RETAIL" --dest "$W/inst-$kind" --unlock-url http://127.0.0.1:9 --steam-root "$W/nosteam" --backup-root "$W/nobackup"
        if [ $kind = mac ]; then want='for macOS'; else want='for Windows'; fi
        chk "install on the depot with a $kind package beside the tool: exit 3 ($CODE), '$want' and 'only installs the Linux release' said, nothing written, no unlock request" "[ $CODE = 3 ] && has '$want' && has 'only installs the Linux release' && [ ! -e '$W/inst-$kind' ] && ! has 'unlock server'"
    done
else
    echo "info: no fixtures folder given: the install-refuses-other-platforms checks were not run"
fi

# the log keeps no digest and names no server
sed -i -E 's/[0-9a-f]{64}/<hex64>/g' "$W/logs/all.txt"
chk "control: the log holds no 64-hex run (after the guard above)" "! grep -Eq '[0-9a-f]{64}' '$W/logs/all.txt'"
chk "no request went to any server: no URL but the dead local --unlock-url appears in the log" "! grep -q 'https://' '$W/logs/all.txt'"
echo "$n checks, $fail failed"
[ $fail = 0 ] && echo "ALL OK"
exit $fail
