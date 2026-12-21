#!/usr/bin/env bash
# Link mods for Linux and Steam Deck: lets a BattleTech Advanced (BTA) pack, or any ModTek v4 pack, run on a BattleTech
# UCU install under Proton. The Linux counterpart of link-mods.ps1; both write the same .mod-link.json marker.
#
# By default each folder in BTA's Mods becomes a symbolic link in UCU's Mods (plus Mods_sfx and Music): seconds, no disk
# space, and BTA updates reach UCU without a re-run. The two games then share those folders, and mods write into them
# while the game runs (logs, Settings.last.json, ModTek's config.last.json, each mod's modstate.json), so UCU writes into
# the BTA install and a mod turned off in one game is off in the other. --copy copies instead (about 20 GiB, needs
# rsync) and shares nothing. Mods/.modtek and Mods/.port stay UCU's own in both modes (the two installs build different
# Assembly-CSharp), and saves are copied in both. A real folder in UCU's Mods with a mod's name is a local override and
# is kept. It also adds the three loader files: Doorstop 4.6.0's winhttp.dll, BattleTechPortBootstrap.dll and
# doorstop_config.ini. Proton only loads winhttp.dll with the launch option WINEDLLOVERRIDES="winhttp=n,b" %command%.
#
# Links are removed as links only (rm on the link, never a recursive delete through one).
#
# The BTA folder may also be a pack's Mods folder itself (one holding ModTek), such as BATTLETECH/Mods_HyadesRim beside
# retail's own Mods: then only its mods are taken, not the Mods_sfx, Music or saves beside it.
#
# Usage: bash link-mods.sh [BTA folder] [--bta DIR] [--ucu DIR] [--skip MOD]... [--no-saves] [--copy] [--unlink]
set -euo pipefail

LOADER_FILES=(winhttp.dll BattleTechPortBootstrap.dll doorstop_config.ini)
LINK_DIRS=(Mods Mods_sfx Music)
# BTA's NewSaveFolder mod keeps saves in the folder named by its mod.json Path: BTASaves in BTAU, BTALightSaves in BTA Light.
SAVE_DIRS=(BTASaves BTALightSaves ModSaves)
CACHE_DIRS=(.modtek .port)
# The installer's official mods (release-gate src/OfficialMods.cs; decision D-20261203-1): one folder of Mods that is UCU's,
# kept on a link, --copy and --unlink. A Mods/ModTek holding $UCU_MODTEK_MARKER is the copy the installer added because there
# was no other ModTek: the pack's own ModTek replaces it, never the other way round. As link-mods.ps1.
OFFICIAL_DIR='UCU Official Mods'
UCU_MODTEK_MARKER=UCU-INSTALLED-MODTEK.txt
FORK_MARKER=UCU-MODTEK-FORK.txt
MARKER=.mod-link.json
# The marker's name before the rename (2026-12-09): moved to $MARKER when the script starts.
LEGACY_MARKER=.bta-link.json
# The installer's index of every Mods folder it can place (release-gate Installer.PlacedModsIndex), one name a line: UCU's,
# like $OFFICIAL_DIR. A folder holding $BUNDLED_MARKER (the installer's Mech Painter copies) counts too, for an install the
# index predates. As link-mods.ps1.
PLACED_INDEX=.ucu-placed-mods.txt
BUNDLED_MARKER=.ucu-bundled
# Doorstop v4.6.0 x64/winhttp.dll. ModTek's own copy crashes every D3D12 start (tools/mod-bootstrap/README.md).
WINHTTP_SHA256=0f39399eba05dea9419781187ae2a6b0555afcdf1859f1319b6213be7729013b
SCRIPT_DIR=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)

fail() { printf '\nERROR: %s\n' "$*" >&2; exit 1; }
say() { printf '%s\n' "$*"; }
usage() { sed -n '2,19p' "${BASH_SOURCE[0]}" | sed 's/^# \{0,1\}//'; exit 0; }

BTA= UCU= NO_SAVES=0 COPY=0 LINK=0 UNLINK=0
SKIP=()
while (($#)); do
    case $1 in
        --bta) BTA=${2:?--bta needs a folder}; shift ;;
        --ucu) UCU=${2:?--ucu needs a folder}; shift ;;
        --skip) SKIP+=("${2:?--skip needs a mod name}"); shift ;;
        --no-saves) NO_SAVES=1 ;;
        --copy) COPY=1 ;;
        --link | --junction) LINK=1 ;;
        --unlink) UNLINK=1 ;;
        -h | --help) usage ;;
        -*) fail "Unknown option $1. Run with --help." ;;
        *) [[ -z $BTA ]] || fail "Two BTA folders given: $BTA and $1."; BTA=$1 ;;
    esac
    shift
done
((COPY && LINK)) && fail '--copy and --link are opposites; pass one.'

is_ucu() { [[ -f $1/BattleTech.exe && -f $1/.btu6-install.tsv ]]; }
# The pack's mods folder: $1/Mods for an install, or $1 itself when it is a Mods folder.
pack_mods() {
    local m
    for m in "$1/Mods" "$1"; do [[ -f $m/ModTek/lib/ModTek.Preloader.dll ]] && { printf '%s' "$m"; return 0; }; done
    # A pack that says it is one needs no ModTek (release-gate/docs/mod-packs.md).
    [[ -f $1/ucu-pack.json && -d $1/Mods ]] && { printf '%s' "$1/Mods"; return 0; }
    return 1
}
is_bta() { pack_mods "$1" >/dev/null; }
sha() { sha256sum -- "$1" | cut -d' ' -f1; }
in_list() { local x=$1; shift; local e; for e; do [[ $e == "$x" ]] && return 0; done; return 1; }

# Every steamapps/common folder of every Steam library (native, Flatpak and Snap Steam).
steam_commons() {
    local root vdf lib
    for root in "$HOME/.steam/steam" "$HOME/.local/share/Steam" "$HOME/.var/app/com.valvesoftware.Steam/.local/share/Steam" \
        "$HOME/snap/steam/common/.local/share/Steam"; do
        [[ -d $root ]] || continue
        printf '%s\n' "$root"
        vdf=$root/steamapps/libraryfolders.vdf
        [[ -f $vdf ]] && sed -n 's/^[[:space:]]*"path"[[:space:]]*"\(.*\)"[[:space:]]*$/\1/p' "$vdf"
    done | while IFS= read -r lib; do
        [[ -d $lib/steamapps/common ]] && realpath -- "$lib/steamapps/common"
    done | sort -u
}

pick_folder() {
    local title=$1 p
    if command -v zenity >/dev/null && [[ -n ${DISPLAY:-}${WAYLAND_DISPLAY:-} ]]; then
        p=$(zenity --file-selection --directory --title="$title" 2>/dev/null) || fail 'No folder chosen.'
    else
        read -r -p "$title Folder path: " p || fail 'No folder chosen.'
    fi
    printf '%s' "$p"
}

# Decides one folder: the one given, the single candidate found, one picked from several, or one browsed to.
resolve_folder() {
    local given=$1 what=$2 test=$3 hint=$4 p n i
    shift 4
    local found=("$@")
    if [[ -n $given ]]; then
        p=$(realpath -e -- "$given" 2>/dev/null) || fail "$given is not $what. $hint"
        "$test" "$p" || fail "$given is not $what. $hint"
        printf '%s' "$p"; return
    fi
    if ((${#found[@]} == 1)); then say "Found $what at ${found[0]}" >&2; printf '%s' "${found[0]}"; return; fi
    if ((${#found[@]} > 1)); then
        for i in "${!found[@]}"; do say "  [$((i + 1))] ${found[i]}" >&2; done
        read -r -p "Which one is $what? Number, or Enter to browse: " n || n=
        if [[ $n =~ ^[0-9]+$ ]] && ((n >= 1 && n <= ${#found[@]})); then printf '%s' "${found[n - 1]}"; return; fi
    fi
    p=$(pick_folder "Choose $what. $hint") || exit 1
    p=$(realpath -e -- "$p" 2>/dev/null) || fail "$p is not $what. $hint"
    "$test" "$p" || fail "$p is not $what. $hint"
    printf '%s' "$p"
}

# Removes a folder that may itself be a link, or a real folder that may hold some: links first, as links.
remove_link() { rm -f -- "$1"; }
clear_links() {
    local d=$1 n=0 e
    [[ -d $d && ! -L $d ]] || { printf 0; return; }
    while IFS= read -r -d '' e; do remove_link "$e"; n=$((n + 1)); done < <(find "$d" -mindepth 1 -maxdepth 1 -type l -print0)
    printf '%s' "$n"
}
remove_dir() {
    local p=$1
    if [[ -L $p ]]; then remove_link "$p"; return; fi
    [[ -e $p ]] || return 0
    clear_links "$p" >/dev/null
    rm -rf -- "$p"   # GNU rm never follows a symbolic link it meets on the way down.
}

folder_bytes() { [[ -e $1 ]] && du -sbL -- "$1" | cut -f1 || printf 0; }

json_str() { local s=${1//\\/\\\\}; printf '"%s"' "${s//\"/\\\"}"; }
read_json_strings() {
    local key=$1 file=$2
    [[ -f $file ]] || return 0
    awk -v k="\"$key\"" '
        $0 ~ k "[[:space:]]*:" { in_arr=1 }
        in_arr {
            s = $0
            if (s ~ k "[[:space:]]*:") sub(".*" k "[[:space:]]*:[[:space:]]*\\[", "", s)
            while (match(s, /"[^"]+"/)) {
                print substr(s, RSTART+1, RLENGTH-2)
                s = substr(s, RSTART+RLENGTH)
            }
            if (index($0, "]")) in_arr=0
        }
    ' "$file"
}

# --- find the UCU install ---
mapfile -t COMMONS < <(steam_commons)
UCU_FOUND=()
if [[ -z $UCU ]]; then
    # Run from an install's ModSupport folder, that install is the one meant; search the Steam libraries otherwise.
    for d in "$SCRIPT_DIR" "$(dirname -- "$SCRIPT_DIR")"; do is_ucu "$d" && UCU_FOUND+=("$d"); done
    if ((${#UCU_FOUND[@]} == 0)); then
        for c in "${COMMONS[@]}"; do for n in BATTLETECH-UCU BATTLETECH-Unity6; do is_ucu "$c/$n" && UCU_FOUND+=("$c/$n"); done; done
    fi
    mapfile -t UCU_FOUND < <(printf '%s\n' "${UCU_FOUND[@]}" | sed '/^$/d' | sort -u)
fi
# A failure inside $( ) ends only the subshell, so each call passes it on.
UCU=$(resolve_folder "$UCU" 'your BattleTech UCU install' is_ucu \
    'It holds BattleTech.exe and .btu6-install.tsv; run the UCU installer first.' "${UCU_FOUND[@]}") || exit 1

if pgrep -f 'BattleTech\.exe' >/dev/null 2>&1; then fail 'BattleTech is running (UCU or BTA). Close it and run this again.'; fi
MARKER_PATH=$UCU/$MARKER
[[ ! -f $MARKER_PATH && -f $UCU/$LEGACY_MARKER ]] && mv -- "$UCU/$LEGACY_MARKER" "$MARKER_PATH"
LINKED=0; [[ -f $MARKER_PATH ]] && LINKED=1
PAYLOAD=$UCU/ModSupport
CORECLR=0
[[ -f $PAYLOAD/ModTek/lib/ModTek.Preloader.dll ]] && CORECLR=1
# BattleHinge's config; 3.0.0-16A and older carry a loader that reads doorstop_config.ini.
if ((CORECLR)); then LOADER_FILES=(winhttp.dll doorstop_config.ini); [[ -f $PAYLOAD/battlehinge_config.ini ]] && LOADER_FILES[1]=battlehinge_config.ini; fi
# The Mods folders that are UCU's own, never the pack's: kept on a link, --copy and --unlink, and never "someone else's".
UCU_OWN=("$OFFICIAL_DIR" .modoptions)   # .modoptions: the launcher's and Mod Options' default settings (ModOptionsCore.cs)
((CORECLR)) && UCU_OWN+=(ModTek)
if [[ -f $UCU/$PLACED_INDEX ]]; then
    while IFS= read -r l || [[ -n $l ]]; do l=${l%$'\r'}; [[ -n $l && $l != */* && $l != *\\* ]] && UCU_OWN+=("$l"); done <"$UCU/$PLACED_INDEX"
fi
for e in "$UCU/Mods"/*/; do e=${e%/}; [[ ! -L $e && -f $e/$BUNDLED_MARKER ]] && UCU_OWN+=("${e##*/}"); done
# A real folder with a UCU-owned name; a link with that name is the pack's.
is_ucu_own() { [[ ! -L $1 ]] && in_list "${1##*/}" "${UCU_OWN[@]}"; }

# --- unlink ---
if ((UNLINK)); then
    ((LINKED)) || fail "Nothing to remove: $UCU was not linked by this script."
    if ((CORECLR)) && [[ -f $MARKER_PATH ]]; then
        ucu_inj=$UCU/Mods/ModTek/Injectors
        if [[ -d $ucu_inj ]]; then
            while IFS= read -r inj; do
                [[ -n $inj ]] && rm -f -- "$ucu_inj/$inj"
            done < <(read_json_strings injectors "$MARKER_PATH")
        fi
    fi
    # With a ModSupport folder the installer owns the loader files (its mod support setting); with no Mods they do nothing.
    if [[ ! -d $UCU/ModSupport ]]; then for f in "${LOADER_FILES[@]}"; do rm -f -- "$UCU/$f"; done; fi
    for d in "${LINK_DIRS[@]}"; do
        # Mods keeps UCU's own folders (official mods, Mech Painter, and on Unity 7 UCU's ModTek); everything else the link brought goes.
        own=0; for e in "$UCU/Mods"/*; do is_ucu_own "$e" && own=1; done
        if [[ $d == Mods && $own == 1 && ! -L $UCU/Mods ]]; then
            shopt -s dotglob nullglob
            for e in "$UCU/Mods"/*; do is_ucu_own "$e" || remove_dir "$e"; done
            shopt -u dotglob nullglob
        else remove_dir "$UCU/$d"; fi
    done
    rm -f -- "$MARKER_PATH"
    say ''
    has_off=0; [[ -d $UCU/Mods/$OFFICIAL_DIR ]] && has_off=1
    has_mt=0; ((CORECLR)) && [[ -d $UCU/Mods/ModTek ]] && has_mt=1
    if ((has_mt && has_off)); then
        say "Unlinked. The pack's mods are gone; UCU's ModTek and the official mods in Mods/$OFFICIAL_DIR were kept. BTASaves and ModSaves, if any, were left in place."
    elif ((has_mt)); then
        say "Unlinked. The pack's mods are gone; UCU's ModTek in Mods/ModTek was kept. BTASaves and ModSaves, if any, were left in place."
    elif ((has_off)); then
        say "Unlinked. The pack's mods are gone; the official mods in Mods/$OFFICIAL_DIR were kept. They need ModTek: run the installer's Update, or OK in its Official mods window, to add UCU's. BTASaves and ModSaves, if any, were left in place."
    else
        say "Unlinked. $UCU has no mods now. BTASaves and ModSaves, if any, were left in place."
    fi
    exit 0
fi

# --- find the BTA install ---
BTA_FOUND=()
if [[ -z $BTA ]]; then
    for c in "${COMMONS[@]}"; do
        for d in "$c"/*/; do
            d=${d%/}
            [[ $d != "$UCU" ]] || continue
            [[ -f $d/Mods/ModTek/lib/ModTek.Preloader.dll ]] && BTA_FOUND+=("$d")
            # A pack kept beside the install's own Mods, such as BATTLETECH/Mods_HyadesRim.
            for m in "$d"/Mods?*/; do m=${m%/}; [[ -f $m/ModTek/lib/ModTek.Preloader.dll ]] && BTA_FOUND+=("$m"); done
        done
    done
fi
BTA=$(resolve_folder "$BTA" 'your BTA install' is_bta 'It holds Mods/ModTek, or is a Mods folder holding ModTek.' "${BTA_FOUND[@]}") || exit 1
[[ $BTA != "$UCU" ]] || fail 'The BTA and UCU folders are the same folder.'
BTA_MODS=$(pack_mods "$BTA")
[[ $BTA_MODS != "$UCU/Mods" ]] || fail "$BTA_MODS is UCU's own Mods folder. Choose the pack's folder in its retail install."
# The install's own Mods chosen directly is that install: the Mods_sfx, Music and saves beside it are the pack's.
[[ $BTA_MODS == "$BTA" && ${BTA##*/} == Mods ]] && BTA=$(dirname -- "$BTA")
# Any other Mods folder (Mods_HyadesRim) brings its mods only; what is beside it belongs to the pack in the install's own Mods.
BTA_ROOT=$BTA; [[ $BTA_MODS == "$BTA" ]] && BTA_ROOT=

# A marker without "junction": true was a copy run (Windows or Linux, before links became the default).
PREV_COPY=0
if ((LINKED)) && ! grep -q '"junction"[[:space:]]*:[[:space:]]*true' "$MARKER_PATH"; then PREV_COPY=1; fi
JUNCTION=$((COPY ? 0 : 1))

# --- checks before anything is written ---
if ((CORECLR)); then
    for f in "${LOADER_FILES[@]}"; do
        [[ -f $PAYLOAD/$f ]] || fail "$PAYLOAD has no $f. Run the UCU installer with mod support ticked."
    done
else
    for f in "${LOADER_FILES[@]}"; do [[ -f $PAYLOAD/$f ]] || { PAYLOAD=$SCRIPT_DIR/payload; break; }; done
    for f in "${LOADER_FILES[@]}"; do
        [[ -f $PAYLOAD/$f ]] || fail "This copy of the tool is incomplete: payload/$f is missing, and $UCU has no ModSupport folder."
    done
    [[ $(sha "$PAYLOAD/winhttp.dll") == "$WINHTTP_SHA256" ]] || fail 'payload/winhttp.dll is not Doorstop 4.6.0. Get a fresh copy of the tool.'
fi
if ((!LINKED)); then
    # A Mods folder, or a loader file other than ours, belongs to someone else: don't overwrite it.
    for n in "${LINK_DIRS[@]}"; do
        # A Mods folder holding only the folders the installer places, the ModTek it added and UCU's caches is UCU's.
        if [[ $n == Mods && -d $UCU/Mods && ! -L $UCU/Mods ]]; then
            own=1 ucus=0
            shopt -s dotglob nullglob
            for e in "$UCU/Mods"/*; do
                b=${e##*/}
                is_ucu_own "$e" && { ucus=1; continue; }
                ((CORECLR)) && [[ $b == ModTek ]] && { ucus=1; continue; }
                [[ $b == ModTek && ! -L $e && -f $e/$UCU_MODTEK_MARKER ]] && { ucus=1; continue; }
                in_list "$b" "${CACHE_DIRS[@]}" && continue
                own=0
            done
            shopt -u dotglob nullglob
            # Only when the installer's folder is there: any other Mods (even an empty one) is refused, as before.
            ((own && ucus)) && continue
        fi
        [[ -e $UCU/$n || -L $UCU/$n ]] && fail "$n already exists in $UCU and this script did not create it. Move it aside and run again."
    done
    for f in "${LOADER_FILES[@]}"; do
        if [[ -f $UCU/$f && $(sha "$UCU/$f") != "$(sha "$PAYLOAD/$f")" ]]; then
            fail "$f already exists in $UCU and is not UCU's mod loader. Move it aside and run again."
        fi
    done
fi
COPY_HINT='To copy the mods instead (about 20 GiB), run this again with --copy.'
if ((JUNCTION)); then
    # The links live in UCU's folder, so its filesystem must hold symbolic links (exFAT and FAT cards can't).
    probe=$UCU/.mod-link-probe.$$
    if ! ln -s -- "$BTA" "$probe" 2>/dev/null || [[ ! -L $probe ]]; then
        rm -f -- "$probe"
        fail "Linking needs a Linux filesystem (ext4, btrfs) for $UCU; it can't hold symbolic links. $COPY_HINT"
    fi
    remove_link "$probe"
    in_steam=0
    for c in "${COMMONS[@]}"; do [[ $BTA == "$c"/* ]] && in_steam=1; done
    ((in_steam)) || say "Note: $BTA is not in a Steam library. If mods don't load under Proton, Steam's container can't see it: use --copy."
    need=0
else
    command -v rsync >/dev/null || fail 'Copying needs rsync (install it, or link instead: run this without --copy).'
    need=$(folder_bytes "$BTA_MODS")
    if [[ -n $BTA_ROOT ]]; then for d in Mods_sfx Music; do need=$((need + $(folder_bytes "$BTA_ROOT/$d"))); done; fi
fi
if ((!NO_SAVES)) && [[ -n $BTA_ROOT ]]; then for d in "${SAVE_DIRS[@]}"; do need=$((need + $(folder_bytes "$BTA_ROOT/$d"))); done; fi
free=$(df -B1 --output=avail -- "$UCU" | tail -1 | tr -d ' ')
if ((free < need + need / 20)); then
    fail "$(awk -v n="$need" -v f="$free" -v p="$UCU" 'BEGIN { printf "Needs %.1f GiB free for %s, has %.1f GiB.", n / 2^30, p, f / 2^30 }')"
fi

verb=Linking; ((JUNCTION)) || verb=Copying
say ''
say "BTA: $BTA"
say "UCU: $UCU"
say "$verb Mods. $(awk -v n="$need" 'BEGIN { printf "%.1f", n / 2^30 }') GiB to copy. This script only reads the BTA folder."
say ''

[[ -n $BTA_ROOT ]] || { say "$BTA is a Mods folder: only its mods are taken, not Mods_sfx, Music or saves beside it."; say ''; }
UCU_MODS=$UCU/Mods
# What is linked: write_marker incomplete|done [injector...]. Written as incomplete before the first change and whole at the end:
# a run that stops in between can be run again, and the launcher doesn't start the game on it. Until the end a copy run's mods
# count as copies, so the next run replaces them.
write_marker() {
    local state=$1 skipped='' saves=true junction=false injectors='' s extra=
    shift
    for s in "${SKIP[@]}"; do skipped+=${skipped:+,}$(json_str "$s"); done
    for s; do injectors+=${injectors:+,}$(json_str "$s"); done
    if ((NO_SAVES)) || [[ -z $BTA_ROOT ]]; then saves=false; fi
    ((JUNCTION)) && junction=true
    if [[ $state == incomplete ]]; then
        extra=$',\n    "incomplete": true'
        ((PREV_COPY)) && junction=false
    fi
    ((CORECLR)) && extra=$',\n    "modtek": null'$extra
    printf '{\n    "linkedAt": "%s",\n    "source": %s,\n    "skipped": [%s],\n    "saves": %s,\n    "junction": %s,\n    "injectors": [%s],\n    "os": "linux"%s\n}\n' \
        "$(date +%Y-%m-%dT%H:%M:%S)" "$(json_str "$BTA")" "$skipped" "$saves" "$junction" "$injectors" "$extra" >"$MARKER_PATH"
}
PREV_INJECTORS=()
((LINKED)) && mapfile -t PREV_INJECTORS < <(read_json_strings injectors "$MARKER_PATH")
write_marker incomplete "${PREV_INJECTORS[@]}"
for s in "${SKIP[@]}"; do remove_dir "$UCU_MODS/$s"; done
shopt -s dotglob nullglob

if ((JUNCTION)); then
    # --- link ---
    # Mods is a real folder of links, one per BTA mod, so .modtek and .port stay UCU's own. A re-run follows the pack:
    # new mods are linked, removed ones unlinked, loose files refreshed. A real folder with a mod's name is kept.
    mkdir -p -- "$UCU_MODS"
    declare -A want=()
    linked_n=0 kept=()
    for e in "$BTA_MODS"/*; do
        name=${e##*/}
        in_list "$name" "${CACHE_DIRS[@]}" "${UCU_OWN[@]}" && continue
        ((${#SKIP[@]})) && in_list "$name" "${SKIP[@]}" && continue
        want[$name]=1
        dst=$UCU_MODS/$name
        if [[ -d $e ]]; then
            if [[ -L $dst ]]; then remove_link "$dst"
            elif [[ -e $dst ]] && ((PREV_COPY)); then remove_dir "$dst"
            elif [[ -f $dst/$UCU_MODTEK_MARKER ]]; then remove_dir "$dst"   # the installer's ModTek: the pack's wins
            elif [[ -e $dst ]]; then kept+=("$name"); continue
            fi
            ln -s -- "$e" "$dst"; linked_n=$((linked_n + 1))
        else
            [[ -L $dst ]] && remove_link "$dst"
            cp -f -- "$e" "$dst"
        fi
    done
    # Links to mods the pack no longer has.
    for e in "$UCU_MODS"/*; do [[ -L $e && -z ${want[${e##*/}]:-} ]] && remove_link "$e"; done
    say "Linked $linked_n mod folders."
    ((${#kept[@]})) && say "Kept as local overrides (real folders): $(IFS=,; printf '%s' "${kept[*]}" | sed 's/,/, /g')"
    for d in Mods_sfx Music; do
        # A link left from an earlier run against a pack install points at that install, not this pack.
        if [[ -z $BTA_ROOT ]]; then [[ -L $UCU/$d ]] && remove_link "$UCU/$d"; continue; fi
        [[ -d $BTA_ROOT/$d ]] || continue
        [[ -L $UCU/$d ]] || remove_dir "$UCU/$d"
        [[ -e $UCU/$d || -L $UCU/$d ]] || ln -s -- "$BTA_ROOT/$d" "$UCU/$d"
    done
else
    # --- copy ---
    # Mods is mirrored so a re-run follows the pack; .modtek and .port are UCU's own. Links left by a link run are removed
    # first, so the mirror never writes through one into the BTA install.
    if [[ -d $BTA_MODS ]]; then
        n=$(clear_links "$UCU_MODS")
        ((n)) && say "Replaced $n linked mod folder(s) from an earlier run with copies."
        for d in Mods_sfx Music; do [[ -L $UCU/$d ]] && remove_link "$UCU/$d"; done
        say 'Copying Mods ...'
        mkdir -p -- "$UCU_MODS"
        excl=()
        # An excluded folder is also protected from --delete on the UCU side: UCU's own folders stay.
        for c in "${CACHE_DIRS[@]}" "${UCU_OWN[@]}" "${SKIP[@]}"; do excl+=(--exclude="/$c/"); done
        rsync -a --delete "${excl[@]}" -- "$BTA_MODS/" "$UCU_MODS/" || fail 'Copying Mods failed.'
    fi
    for d in Mods_sfx Music; do
        if [[ -n $BTA_ROOT && -d $BTA_ROOT/$d ]]; then say "Copying $d ..."; mkdir -p -- "$UCU/$d"; cp -a -- "$BTA_ROOT/$d/." "$UCU/$d/" || fail "Copying $d failed."; fi
    done
fi
CARRIED=()
if ((CORECLR)); then
    ucu_modtek=$UCU_MODS/ModTek
    [[ -L $ucu_modtek ]] && remove_link "$ucu_modtek"
    payload_modtek=$PAYLOAD/ModTek
    need_modtek=0
    if [[ ! -f $ucu_modtek/lib/ModTek.Preloader.dll ]]; then
        need_modtek=1
    elif [[ -f $payload_modtek/$FORK_MARKER ]]; then
        if [[ ! -f $ucu_modtek/$FORK_MARKER ]] || [[ $(sha "$payload_modtek/$FORK_MARKER") != "$(sha "$ucu_modtek/$FORK_MARKER")" ]]; then
            need_modtek=1
        fi
    fi
    if ((need_modtek)); then
        say "Installing UCU's ModTek ..."
        cfg_tmp=
        if [[ -f $ucu_modtek/config.json ]]; then
            cfg_tmp=$UCU/.mod-link-cfg.$$
            cp -f -- "$ucu_modtek/config.json" "$cfg_tmp"
        fi
        mkdir -p -- "$ucu_modtek"
        cp -a -- "$payload_modtek/." "$ucu_modtek/"
        if [[ -n $cfg_tmp ]]; then mv -f -- "$cfg_tmp" "$ucu_modtek/config.json"; fi
        if [[ -d $ucu_modtek/lib && -d $payload_modtek/lib ]]; then
            while IFS= read -r -d '' f; do
                rel=${f#"$ucu_modtek/lib/"}
                [[ -f $payload_modtek/lib/$rel ]] || rm -f -- "$f"
            done < <(find "$ucu_modtek/lib" -type f -print0)
        fi
    fi
    ucu_inj=$ucu_modtek/Injectors
    pack_inj=$BTA_MODS/ModTek/Injectors
    own_inj=(ModTekInjector.dll ModTekSimpleInjector.dll ModTekSimpleInjector.Example.xml)
    policy=
    for p in "$ucu_modtek/ucu-mod-policy.json" "$payload_modtek/ucu-mod-policy.json"; do
        [[ -f $p ]] && { policy=$p; break; }
    done
    disabled_inj=()
    if [[ -n $policy ]]; then mapfile -t disabled_inj < <(read_json_strings DisabledInjectors "$policy"); fi
    for inj in "${PREV_INJECTORS[@]}"; do rm -f -- "$ucu_inj/$inj"; done
    if [[ -d $pack_inj ]]; then
        mkdir -p -- "$ucu_inj"
        for f in "$pack_inj"/*; do
            [[ -f $f ]] || continue
            b=${f##*/}
            in_list "$b" "${own_inj[@]}" && continue
            ((${#disabled_inj[@]})) && in_list "$b" "${disabled_inj[@]}" && continue
            CARRIED+=("$b")
        done
        write_marker incomplete "${CARRIED[@]}"   # before the first is copied, so a run that stops here leaves none that nothing names
        for b in "${CARRIED[@]}"; do cp -f -- "$pack_inj/$b" "$ucu_inj/$b"; done
    fi
    carried_list=$(if ((${#CARRIED[@]})); then IFS=,; printf '%s' "${CARRIED[*]}" | sed 's/,/, /g'; fi)
    say "Carried ${#CARRIED[@]} injector file(s) from the pack's ModTek into UCU's: $carried_list"
    ((${#disabled_inj[@]})) && say "Left out (their mods are off in UCU's mod policy): $(IFS=,; printf '%s' "${disabled_inj[*]}" | sed 's/,/, /g')"
fi
if ((!NO_SAVES)) && [[ -n $BTA_ROOT ]]; then
    # -u: a file newer in UCU than in BTA is a save made since the last run, so it is never replaced.
    for d in "${SAVE_DIRS[@]}"; do
        if [[ -d $BTA_ROOT/$d ]]; then say "Copying $d ..."; mkdir -p -- "$UCU/$d"; cp -a -u -- "$BTA_ROOT/$d/." "$UCU/$d/" || fail "Copying $d failed."; fi
    done
fi
for f in "${LOADER_FILES[@]}"; do cp -f -- "$PAYLOAD/$f" "$UCU/$f"; done
# The installer's "mod support off" marker would remove the loader again on the next update; linking means on.
rm -f -- "$UCU/.ucu-mods-off"

# --- check what was written ---
bad=()
for f in "${LOADER_FILES[@]}"; do [[ $(sha "$PAYLOAD/$f") == "$(sha "$UCU/$f")" ]] || bad+=("$f"); done
is_bta "$UCU" || bad+=('Mods/ModTek/lib/ModTek.Preloader.dll')
((${#bad[@]} == 0)) || fail "These did not arrive intact: ${bad[*]}"

write_marker done "${CARRIED[@]}"

say ''
say "Done. The first start builds ModTek's cache and is slow; later starts are quicker."
say 'Under Proton the mod loader needs this in UCU'"'"'s Steam launch options (Properties > General > Launch Options):'
say '    WINEDLLOVERRIDES="winhttp=n,b" %command%'
if ((CORECLR)); then
    say "If the game opens without mods, read UcuCoreClrBootstrap.log and Mods/.modtek/ModTekPreloader.log in $UCU ."
else
    say "If the game opens without mods, read BattleTechPortBootstrap.log in $UCU : a good run ends with 'done|retargeted=5'."
fi
if ((JUNCTION)); then
    say 'Mods are linked: BTA updates reach UCU without a re-run, but run this again when the pack adds or removes a mod.'
    say 'Both games now share the linked mod folders: mod logs and settings, and which mods are on, are the same in both.'
    ((LINKED && PREV_COPY)) && say 'The copied mods from an earlier run were replaced with links.'
    say 'To keep the two games apart, run this again with --copy: it copies the mods (about 20 GiB).'
else
    say 'Run this again after the pack updates.'
fi
say "To go back to vanilla: bash \"$SCRIPT_DIR/link-mods.sh\" --unlink"
