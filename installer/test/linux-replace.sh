#!/bin/bash
# UCU in place of the original BATTLETECH on Linux (../src/ReplaceInstall.cs, ../mac/MacMain.cs), on the fixtures of linux-replace.ps1.
# After the swap a Steam install has no original files to prove, so its update asks the Steam running on this box for a ticket
# (the account must own BATTLETECH); with STEAM=no those steps expect the refusal instead.
#   bash linux-replace.sh <the linux-x64 ucu file> <fixtures> <keyserver/src/worker.js> <work folder, made new>
UCU=$1; FIX=$2; WORKER=$3; W=$4; HERE=$(cd "$(dirname "$0")" && pwd); STEAM=${STEAM:-yes}
fail=0
chk() { if eval "$2" >/dev/null 2>&1; then echo "ok   $1"; else echo "FAIL $1  [$2]"; echo "$OUT" | sed 's/^/     | /'; fail=$((fail + 1)); fi; }
rm -rf "$W"; mkdir -p "$W/t1" "$W/t2" "$W/home"
for v in 1 2; do cp "$UCU" "$W/t$v/ucu"; chmod +x "$W/t$v/ucu"; cp -r "$FIX/p$v/." "$W/t$v/"; done
PORT=18931
FP="$W/fps.txt"; : > "$FP"
for s in steam gog; do python3 -I "$HERE/mac_ref_fingerprint.py" "$FIX/$s" | awk '/^\[fingerprint\]/{getline; print}' >> "$FP"; done
node "$HERE/linux-replace.mjs" "$WORKER" "$FIX/master.txt" "$FP" $PORT "$W/server.log" & S=$!
trap 'kill $S' EXIT
sleep 1
common="--unlock-url http://127.0.0.1:$PORT --steam-root $W/nosteam --backup-root $W/nobackup --saved-root $W/saved --no-mods --official-mods none"
run() { local t=$1; shift; OUT=$("$W/t$t/ucu" "$@" 2>&1); CODE=$?; { echo "--- t$t $*"; echo "$OUT"; } >> "$W/all.txt"; }
has() { echo "$OUT" | grep -q -- "$1"; }
holds() { (cd "$2" && find . -type f) | while read -r f; do cmp -s "$1/$f" "$2/$f" || exit 1; done; }
export -f holds
last() { tail -1 "$W/server.log"; }
for s in steam gog; do
  O="$W/orig-$s"; cp -r "$FIX/$s" "$O"; chmod +x "$O/BattleTech"; G="$W/game-$s"; cp -a "$O" "$G"
  mkdir -p "$G/Mods/MyMod"; echo mine > "$G/Mods/MyMod/mod.json"; echo note > "$G/notes.txt"; echo clash > "$G/rand.bin"
  run 1 install --retail "$O" --dest "$W/beside-$s" $common; chk "$s: preserve installs beside it, by the file proof ($CODE, $(last))" "[ $CODE = 0 ] && holds $W/beside-$s $FIX/v1 && holds $O $FIX/$s && [ '$(last)' = 'files - 200' ]"
  run 1 install --retail "$G" --replace-original $common; chk "$s: UCU replaces the original ($CODE)" "[ $CODE = 0 ] && holds $G $FIX/v1"
  chk "$s: the original's other files are gone, and its program is kept" "[ ! -e $G/BattleTech_Data/level10 ] && [ ! -e $G/BattleTech_Data/level10.resS ] && cmp $G/.ucu-original/BattleTech $FIX/$s/BattleTech && [ ! -e $G.ucu-new ]"
  chk "$s: the player's files are kept" "[ -f '$G/Original mods/Mods/MyMod/mod.json' ] && [ -f $G/notes.txt ] && grep -q clash $G/.ucu-original/set-aside/rand.bin"
  chk "$s: the sound library is UCU's copy, and the settings name it where it is now" "cmp $G/ucu-wwise-codebook.so $FIX/$s/BattleTech_Data/Plugins/x86_64/libAkSoundEngine.so && grep -rq '$G/ucu-wwise-codebook.so' $G/ucu-wwise-audio.json && ! grep -q ucu-new $G/ucu-wwise-audio.json"
  # A second pack, beside an older one's Mods: a folder of its own, and back from there.
  N="$W/second-$s"; cp -a "$O" "$N"; mkdir -p "$N/Original mods/Mods/ModTek" "$N/Mods/BT_Extended"; echo old > "$N/Original mods/Mods/ModTek/a"; echo new > "$N/Mods/BT_Extended/mod.json"
  run 1 install --retail "$N" --replace-original $common; chk "$s: a second pack gets a folder with its name ($CODE)" "[ $CODE = 0 ] && grep -q new '$N/Original mods/BEX-T/Mods/BT_Extended/mod.json' && [ \"\$(ls '$N/Original mods/Mods')\" = ModTek ]"
  run 1 restore --dest "$N" --saved-root "$W/saved"; chk "$s: going back returns it, and the older one stays ($CODE)" "[ $CODE = 0 ] && grep -q new $N/Mods/BT_Extended/mod.json && [ \"\$(ls '$N/Original mods')\" = Mods ]"
  # The store's Play button.
  cp -a "$G" "$W/play-$s"; printf '#!/bin/sh\necho "player $PWD $*"\n' > "$W/play-$s/BattleTech.x86_64"
  OUT=$(cd /; "$W/play-$s/BattleTech" -a "b c"); chk "$s: Steam's Play starts UCU in its folder ($OUT)" "[ '$OUT' = 'player $W/play-$s -a b c' ]"
  printf '#!/bin/sh\necho "mods $*"\n' > "$W/play-$s/BattleTech with mods.sh"; rm -f "$W/play-$s/.ucu-mods-off"
  OUT=$("$W/play-$s/BattleTech" x); chk "$s: with mods when they are on ($OUT)" "[ '$OUT' = 'mods x' ]"
  touch "$W/play-$s/.ucu-mods-off"; OUT=$("$W/play-$s/BattleTech" x); chk "$s: and without when they are off ($OUT)" "echo '$OUT' | grep -q ^player"
  # An update, with no original on the PC.
  want=$([ $s = steam ] && echo 'steam ticket linux 200' || echo 'files - 200')
  run 2 update --dest "$G" $common
  if [ $s = steam ] && [ "$STEAM" = no ]; then chk "steam: without Steam the update says what is needed ($CODE)" "[ $CODE != 0 ] && has Steam"; continue; fi
  chk "$s: it updates without the original ($CODE, $(last))" "[ $CODE = 0 ] && holds $G $FIX/v2 && [ ! -e $G/gone.bin ] && [ '$(last)' = '$want' ]"
  run 2 verify --dest "$G"; chk "$s: verify passes ($CODE)" "[ $CODE = 0 ]"
  rm "$G/BattleTech_Data/own.bin"; run 2 repair --dest "$G" $common; chk "$s: a repair needs no original either ($CODE)" "[ $CODE = 0 ] && holds $G $FIX/v2"
  # A mod pack update.
  P="$W/pack-$s"; cp -a "$G" "$P"
  run 2 original-exe on --dest "$P" --saved-root "$W/saved"; chk "$s: the pack's installer finds the original's program and mods ($CODE)" "[ $CODE = 0 ] && cmp $P/BattleTech $FIX/$s/BattleTech && [ -f $P/Mods/MyMod/mod.json ]"
  run 2 update --dest "$P" $common; chk "$s: no update meanwhile ($CODE)" "[ $CODE != 0 ] && has 'Finish the modpack update'"
  run 2 original-exe off --dest "$P" --saved-root "$W/saved"; chk "$s: and UCU comes back ($CODE)" "[ $CODE = 0 ] && holds $P $FIX/v2 && cmp $P/BattleTech $G/BattleTech && [ -x $P/BattleTech ]"
  run 2 restore --dest "$P" --saved-root "$W/saved"; chk "$s: going back removes UCU and keeps the player's files ($CODE)" "[ $CODE = 0 ] && [ ! -e $P/BattleTech ] && [ ! -e $P/BattleTech.x86_64 ] && [ ! -e $P/ucu-wwise-codebook.so ] && [ ! -e $P/elsewhere ] && [ ! -e $P/.ucu-original/store-files.txt ] && [ -f $P/notes.txt ] && [ -f $P/Mods/MyMod/mod.json ] && [ -f $P/BattleTech_Data/resources.assets ]"
  # The store puts the original back.
  R="$W/restored-$s"; cp -a "$G" "$R"; cp -af "$O/." "$R/"
  run 2 update --dest "$R" $common; chk "$s: files the store put back are noticed ($CODE)" "[ $CODE != 0 ] && has 'store has put the original'"
  run 2 install --retail "$R" --replace-original $common; chk "$s: and it is replaced again ($CODE)" "[ $CODE = 0 ] && holds $R $FIX/v2 && [ ! -e $R/BattleTech_Data/level10 ] && grep -q '^#!/bin/sh' $R/BattleTech"
  # A side-by-side install moves in, updating first.
  C="$W/conv-$s"; cp -a "$O" "$C"; mkdir -p "$W/beside-$s/Mods/Mine"; echo a > "$W/beside-$s/Mods/Mine/a.json"
  run 2 convert --dest "$W/beside-$s" --retail "$C" $common; chk "$s: a side-by-side install is updated and moves in ($CODE)" "[ $CODE = 0 ] && holds $C $FIX/v2 && [ -f $C/Mods/Mine/a.json ] && [ ! -e $W/beside-$s ] && [ ! -e $C/BattleTech_Data/level10 ] && grep -q '$C/ucu-wwise-codebook.so' $C/ucu-wwise-audio.json"
done
echo "$fail failed"; exit $fail
