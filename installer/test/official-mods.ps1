# Official mods (OfficialMods.cs) on synthetic data: a local list (mods.json, the zips and a stand-in ModTek zip,
# --official-mods-source <folder>) and throwaway install folders. Covers install into Mods\UCU Official Mods, keep, update, a zip
# whose SHA-256 doesn't match, a zip that escapes its folder or has the wrong top folder, a mod the pack already has (skipped),
# removal, none, an unreachable list, and the github: source (read-only API call). ModTek (Sam, 2026-12-03): added from the list
# only when there is none, only its Mods/ModTek folder (never the zip's Doorstop), with LICENSE and the marker; kept at the
# list's version; a pack's ModTek (a folder UCU didn't write, or a junction) is never changed; UCU's copy goes with the last
# official mod. With -Retail, one whole install (make.ps1's v1 package) with --official-mods, then an update that keeps them.
# -Ucu <ucu.exe> runs the same checks through the macOS tool's command (`ucu official-mods`, Mods inside BattleTech.app); on
# Windows that is a stand-in: UcuMac.csproj built for win-x64. No window opens.
param(
    [Parameter(Mandatory)][string]$Root,
    [string]$Setup,
    [string]$Ucu,
    [string]$Retail,
    [string]$ModSupport,    # a release's ModSupport (Doorstop 4.6.0): also runs the install-then-link-a-pack sequence with link-mods.ps1
    [switch]$NoNetwork
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\..\UcuPaths.ps1')
if (-not $Setup) { $Setup = Join-Path $UcuRepo 'tools\release-gate\bin\BattleTechUCUSetup.exe' }
if (Test-Path $Root) { throw "Root exists: $Root" }
New-Item -ItemType Directory -Force $Root | Out-Null
# An exe run from tools/ can't write on the maintainer's workstation (README → Release Manager), so a copy runs.
if (-not $Ucu) { Copy-Item $Setup "$Root\setup-under-test.exe"; $Setup = "$Root\setup-under-test.exe" }
Add-Type -AssemblyName System.IO.Compression
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }

# A zip of entries (name -> text), and its SHA-256.
function Zip([string]$path, [hashtable]$entries) {
    $fs = [IO.File]::Create($path)
    $z = New-Object IO.Compression.ZipArchive($fs, [IO.Compression.ZipArchiveMode]::Create)
    foreach ($k in $entries.Keys) {
        $w = New-Object IO.StreamWriter($z.CreateEntry($k).Open())
        $w.Write($entries[$k]); $w.Dispose()
    }
    $z.Dispose(); $fs.Dispose()
    (Get-FileHash $path -Algorithm SHA256).Hash.ToLowerInvariant()
}
$script:modtek = $null
function Index([string]$dir, [object[]]$mods) {
    $o = @{ schema = 1; mods = $mods }
    if ($script:modtek) { $o.modtek = $script:modtek }
    $o | ConvertTo-Json -Depth 4 | Set-Content -Path "$dir\mods.json" -Encoding UTF8
}
function Mod($id, $ver, $asset, $sha, $folder, $ucu = '') {
    @{ id = $id; name = "$id Name"; description = "One line about $id."; author = 'tester'; version = $ver; asset = $asset; sha256 = $sha; folder = $folder; ucu = $ucu }
}
function ModsOf([string]$d) { if ($Ucu) { "$d\BattleTech.app\Contents\Resources\Mods" } else { "$d\Mods" } }
function Store([string]$d) { Join-Path (ModsOf $d) 'UCU Official Mods' }
function New-Install([string]$d) { New-Item -ItemType Directory -Force $d | Out-Null; Set-Content "$d\.btu6-install.tsv" 'synthetic' -Encoding ASCII }
$ErrorActionPreference = 'Continue'   # the tools report failures on stderr; exit codes are checked below
function Run([string]$dest, [string]$src, [string[]]$ids) {
    if ($Ucu) {
        $a = @('official-mods', $(if ($ids) { $ids[0] } else { $null }), '--dest', $dest, '--official-mods-source', $src)
        if (-not $ids) { $a = @('official-mods', ($(Rows $dest | ForEach-Object { ($_ -split "`t")[0] }) -join ','), '--dest', $dest, '--official-mods-source', $src); if ($a[1] -eq '') { $a[1] = 'none' } }
        $script:out = (& $Ucu @a 2>&1 | Out-String).Trim()
    } else {
        $a = @('--official-mods-only', '--dest', $dest, '--official-mods-source', $src)
        if ($ids) { $a += @('--official-mods', $ids[0]) }
        $script:out = (& $Setup @a 2>&1 | Out-String).Trim()
    }
    $script:code = $LASTEXITCODE
    $script:out = $script:out -replace '\s+', ' '   # PowerShell wraps a native command's stderr lines at the console width
    "     >$($ids -join ' ') -> exit $code : $out"
}
function Rows([string]$dest) { @(Get-Content "$dest\.ucu-official-mods.tsv" -ErrorAction SilentlyContinue | Where-Object { $_ -notmatch '^#' }) }

$src = "$Root\list"; New-Item -ItemType Directory -Force $src | Out-Null
# A stand-in of ModTek's release zip: Mods/ModTek (lib, LICENSE) plus the Doorstop files at its root, which must stay out.
$shaMT1 = Zip "$src\ModTek-1.zip" @{ 'Mods/ModTek/lib/ModTek.dll' = 'mt1'; 'Mods/ModTek/LICENSE' = 'GNU LESSER GENERAL PUBLIC LICENSE 2.1'; 'Mods/ModTek/config.json' = '{}'; 'winhttp.dll' = 'theirs'; 'doorstop_config.ini' = 'x' }
$script:modtek = @{ version = '9.9.1'; asset = 'ModTek-1.zip'; sha256 = $shaMT1; source = 'https://github.com/BattletechModders/ModTek/tree/v9.9.1' }
$shaA1 = Zip "$src\A-1.zip" @{ 'ModA/mod.json' = '{"Name":"ModA"}'; 'ModA/ModA.dll' = 'a1' }
$shaB1 = Zip "$src\B-1.zip" @{ 'ModB/mod.json' = '{"Name":"ModB"}'; 'ModB/sub/x.txt' = 'b1' }
Index $src @((Mod 'A' '1.0' 'A-1.zip' $shaA1 'ModA'), (Mod 'B' '1.0' 'B-1.zip' $shaB1 'ModB'))
$d = "$Root\install"; New-Install $d
$mt = Join-Path (ModsOf $d) 'ModTek'

Run $d $src @('A,B')
Check 'install A,B: exit 0' ($code -eq 0)
Check 'install A,B: both in Mods\UCU Official Mods' ((Test-Path "$(Store $d)\ModA\mod.json") -and (Test-Path "$(Store $d)\ModB\sub\x.txt"))
Check 'install A,B: record has 2 rows' ((Rows $d).Count -eq 2)
Check 'no ModTek before: UCU ModTek added with LICENSE and marker' ((Test-Path "$mt\lib\ModTek.dll") -and (Test-Path "$mt\LICENSE") -and (Select-String -Path "$mt\UCU-INSTALLED-MODTEK.txt" -Pattern '^Stock ModTek 9\.9\.1,' -Quiet) -and (Select-String -Path "$mt\UCU-INSTALLED-MODTEK.txt" -Pattern 'github.com/BattletechModders/ModTek/tree/v9.9.1' -Quiet))
Check "ModTek zip's Doorstop files left out" (-not (Test-Path "$d\winhttp.dll") -and -not (Test-Path "$d\doorstop_config.ini") -and -not (Test-Path "$(ModsOf $d)\winhttp.dll") -and -not (Test-Path "$d\Mods\..\winhttp.dll"))

Set-Content "$mt\config.json" '{"player":"setting"}'
Run $d $src @()
Check 'no change: exit 0, nothing installed again' ($code -eq 0 -and $out -notmatch 'installed|Installed')

# B 2.0 replaces 1.0; A's new zip doesn't match its SHA-256 and is refused, 1.0 kept; ModTek 9.9.2 replaces UCU's 9.9.1, config kept.
$shaB2 = Zip "$src\B-2.zip" @{ 'ModB/mod.json' = '{"Name":"ModB","Version":"2"}' }
$null = Zip "$src\A-2.zip" @{ 'ModA/mod.json' = '{"Name":"ModA","Version":"2"}' }
$shaMT2 = Zip "$src\ModTek-2.zip" @{ 'Mods/ModTek/lib/ModTek.dll' = 'mt2'; 'Mods/ModTek/LICENSE' = 'LGPL' }
$script:modtek = @{ version = '9.9.2'; asset = 'ModTek-2.zip'; sha256 = $shaMT2; source = 'https://github.com/BattletechModders/ModTek/tree/v9.9.2' }
Index $src @((Mod 'A' '2.0' 'A-2.zip' ('0' * 64) 'ModA'), (Mod 'B' '2.0' 'B-2.zip' $shaB2 'ModB'))
Set-Content "$(Store $d)\ModB\modstate.json" '{"Enabled":false}' -NoNewline
Run $d $src @()
Check 'update: a mod the player turned off stays off' ((Get-Content "$(Store $d)\ModB\modstate.json" -Raw) -eq '{"Enabled":false}')
Check 'update: B at 2.0' ((Get-Content "$(Store $d)\ModB\mod.json" -Raw) -match '"Version":"2"' -and -not (Test-Path "$(Store $d)\ModB\sub"))
Check 'bad SHA-256: refused, exit 1, A 1.0 kept' ($code -eq 1 -and $out -match 'SHA-256' -and (Get-Content "$(Store $d)\ModA\ModA.dll" -Raw) -match 'a1')
Check 'bad SHA-256: record keeps A 1.0' (@(Rows $d | Where-Object { $_ -match "^A`t1\.0`t$shaA1`tModA`tA Name$" }).Count -eq 1)
Check "UCU ModTek updated to 9.9.2, player's config.json kept" ((Get-Content "$mt\lib\ModTek.dll" -Raw) -match 'mt2' -and (Get-Content "$mt\config.json" -Raw) -match 'player')

# A zip that escapes its folder, and one with the wrong top folder: nothing written.
$shaEvil = Zip "$src\E.zip" @{ 'ModE/mod.json' = '{}'; 'ModE/../../escaped.txt' = 'x' }
$shaWrong = Zip "$src\W.zip" @{ 'Other/mod.json' = '{}' }
Index $src @((Mod 'A' '1.0' 'A-1.zip' $shaA1 'ModA'), (Mod 'B' '2.0' 'B-2.zip' $shaB2 'ModB'), (Mod 'E' '1' 'E.zip' $shaEvil 'ModE'), (Mod 'W' '1' 'W.zip' $shaWrong 'ModW'))
Run $d $src @('A,B,E,W')
Check 'escaping zip: refused, nothing outside' ($out -match 'outside' -and -not (Test-Path "$(ModsOf $d)\escaped.txt") -and -not (Test-Path "$(Store $d)\escaped.txt") -and -not (Test-Path "$(Store $d)\ModE"))
Check 'wrong top folder: refused' ($out -match 'one folder named ModW' -and -not (Test-Path "$(Store $d)\ModW") -and -not (Test-Path "$(Store $d)\Other"))
Check 'no .incoming folder left' (@(Get-ChildItem (Store $d), (ModsOf $d) -Force -Filter '.incoming*').Count -eq 0)

Run $d $src @('B')
Check 'remove A: folder and row gone, B kept, ModTek kept' ($code -eq 0 -and -not (Test-Path "$(Store $d)\ModA") -and (Test-Path "$(Store $d)\ModB") -and (Rows $d).Count -eq 1 -and (Test-Path "$mt\lib\ModTek.dll"))

Run $d "$Root\no-such-list" @('B')
Check 'unreachable list: exit 1, B kept' ($code -eq 1 -and (Test-Path "$(Store $d)\ModB") -and (Rows $d).Count -eq 1)

Run $d $src @('none')
Check 'none: store, record and UCU ModTek gone' ($code -eq 0 -and -not (Test-Path (Store $d)) -and -not (Test-Path "$d\.ucu-official-mods.tsv") -and -not (Test-Path $mt))

# A pack's ModTek (a real folder UCU didn't write): used, never changed. The pack's copy of ModA wins.
$p = "$Root\packed"; New-Install $p
$pm = ModsOf $p
New-Item -ItemType Directory -Force "$pm\ModTek\lib", "$pm\PackModA", "$pm\Group\InnerB" | Out-Null
Set-Content "$pm\ModTek\lib\ModTek.dll" 'packs-own'
Set-Content "$pm\PackModA\mod.json" '{ "Name" : "ModA", "Version": "pack" }'
Set-Content "$pm\Group\InnerB\mod.json" '{"Name":"SomethingElse"}'
$before = (Get-FileHash "$pm\ModTek\lib\ModTek.dll").Hash
Run $p $src @('A,B')
Check "pack's ModTek: used and unchanged, no marker" ($code -eq 0 -and $out -match 'ModTek already installed' -and (Get-FileHash "$pm\ModTek\lib\ModTek.dll").Hash -eq $before -and -not (Test-Path "$pm\ModTek\UCU-INSTALLED-MODTEK.txt"))
Check "pack's copy of ModA wins: A skipped, B installed" ($out -match 'skipped A Name' -and -not (Test-Path "$(Store $p)\ModA") -and (Test-Path "$(Store $p)\ModB\mod.json") -and @(Rows $p | Where-Object { $_ -match "^A`tskipped`t" }).Count -eq 1)
Remove-Item -Recurse -Force "$pm\PackModA"
Run $p $src @()
Check 'pack drops ModA: A installed on the next run' ($code -eq 0 -and (Test-Path "$(Store $p)\ModA\mod.json"))
Run $p $src @('none')
Check "none with a pack's ModTek: ModTek untouched" ((Get-FileHash "$pm\ModTek\lib\ModTek.dll").Hash -eq $before)

# A junction to a pack's ModTek (link-mods' layout), even one that holds a marker: the pack's, never changed.
if (-not $Ucu) {
    $j = "$Root\junctioned"; New-Install $j
    New-Item -ItemType Directory -Force "$Root\pack\Mods\ModTek\lib", "$j\Mods" | Out-Null
    Set-Content "$Root\pack\Mods\ModTek\lib\ModTek.dll" 'pack'
    Set-Content "$Root\pack\Mods\ModTek\UCU-INSTALLED-MODTEK.txt" 'Stock ModTek 1.0, planted'
    cmd /c mklink /J "$j\Mods\ModTek" "$Root\pack\Mods\ModTek" | Out-Null
    $tree = (Get-ChildItem "$Root\pack" -Recurse -File | Get-FileHash | ForEach-Object Hash) -join ','
    Run $j $src @('B')
    Check 'junctioned ModTek: the pack is untouched' ($code -eq 0 -and $out -match 'ModTek already installed' -and ((Get-ChildItem "$Root\pack" -Recurse -File | Get-FileHash | ForEach-Object Hash) -join ',') -eq $tree)
    Run $j $src @('none')
    Check 'junctioned ModTek, none: the link and the pack stay' ((Test-Path "$j\Mods\ModTek\lib\ModTek.dll") -and ((Get-ChildItem "$Root\pack" -Recurse -File | Get-FileHash | ForEach-Object Hash) -join ',') -eq $tree)
    cmd /c rmdir "$j\Mods\ModTek"
}

# Sam, 2026-12-03: a player installs UCU with official mods (no ModTek yet, so UCU's is added), then links a mod pack: the
# pack's ModTek must take over and UCU must never touch it again. The real installer and the real link-mods.ps1, in sequence.
if ($ModSupport -and -not $Ucu) {
    $k = "$Root\later-link"; New-Install $k
    Set-Content "$k\BattleTech.exe" 'x'; Copy-Item $ModSupport "$k\ModSupport" -Recurse
    $pk = "$Root\later-pack"
    New-Item -ItemType Directory -Force "$pk\Mods\ModTek\lib", "$pk\Mods\PackMod" | Out-Null
    Set-Content "$pk\Mods\ModTek\lib\ModTek.Preloader.dll" 'pack-pre'; Set-Content "$pk\Mods\ModTek\lib\ModTek.dll" 'pack-modtek'
    Set-Content "$pk\Mods\PackMod\mod.json" '{"Name":"PackMod"}'
    $packTree = { (Get-ChildItem $pk -Recurse -File | Get-FileHash | ForEach-Object Hash) -join ',' }
    $pack0 = & $packTree
    $link = Join-Path $UcuRepo 'tools\mod-link\link-mods.ps1'
    function LinkRun([string[]]$a) { $script:lout = (& powershell -NoProfile -ExecutionPolicy Bypass -File $link @a 2>&1 | Out-String) -replace '\s+', ' '; $script:lcode = $LASTEXITCODE }
    Run $k $src @('B')
    Check "later link 1: install with no ModTek adds UCU's" ($code -eq 0 -and (Test-Path "$k\Mods\ModTek\UCU-INSTALLED-MODTEK.txt"))
    LinkRun @('-Bta', $pk, '-Ucu', $k, '-NoSaves')
    $ji = Get-Item "$k\Mods\ModTek" -Force
    Check "later link 2: linking the pack replaces UCU's ModTek with the pack's ($lcode)" ($lcode -eq 0 -and ($ji.Attributes -band 'ReparsePoint') -and (Get-Content "$k\Mods\ModTek\lib\ModTek.dll") -eq 'pack-modtek' -and (Test-Path "$(Store $k)\ModB\mod.json"))
    Run $k $src @('B')
    Check "later link 3: the next install or update uses the pack's ModTek and changes nothing in the pack" ($code -eq 0 -and $out -match 'ModTek already installed' -and $out -notmatch 'Installed ModTek' -and (& $packTree) -eq $pack0)
    LinkRun @('-Bta', $pk, '-Ucu', $k, '-NoSaves', '-Copy')
    Run $k $src @('B')
    Check "later link 4: -Copy, then an update: the pack's copied ModTek is used, no marker, pack unchanged" ($lcode -eq 0 -and $out -match 'ModTek already installed' -and -not (Test-Path "$k\Mods\ModTek\UCU-INSTALLED-MODTEK.txt") -and (Get-Content "$k\Mods\ModTek\lib\ModTek.dll") -eq 'pack-modtek' -and (& $packTree) -eq $pack0)
    LinkRun @('-Ucu', $k, '-Unlink')
    Run $k $src @('B')
    Check "later link 5: -Unlink keeps the official mods; the next run adds UCU's ModTek again" ($lcode -eq 0 -and (Test-Path "$(Store $k)\ModB\mod.json") -and (Test-Path "$k\Mods\ModTek\UCU-INSTALLED-MODTEK.txt") -and (& $packTree) -eq $pack0)
}

$e = "$Root\not-an-install"; New-Item -ItemType Directory -Force $e | Out-Null
Run $e $src @('A')
Check 'folder without an install: refused, nothing written' ($code -eq 1 -and -not (Test-Path (Store $e)))

if (-not $NoNetwork) {
    Run $d 'github:BATTLETECH-Unofficial-Community-Update/Official-Mods' @('A')
    "     (github: source; the result depends on whether a release with mods.json exists yet)"
    Check 'github source: answered, no partial write' ($out -match 'Official mods|official mods' -and ($code -eq 0 -or -not (Test-Path "$(Store $d)\ModA")))
}

if ($Retail -and -not $Ucu) {
    # A whole install of make.ps1's v1 package with --official-mods, then an update with no choice that keeps them.
    & (Join-Path $PSScriptRoot 'make.ps1') -Root "$Root\set" -Retail $Retail | Out-Null
    New-Item -ItemType Directory -Force "$Root\no-steam" | Out-Null
    Copy-Item $Setup "$Root\set\pkg1\setup-under-test.exe" -Force
    $w = "$Root\whole"
    $out = (& "$Root\set\pkg1\setup-under-test.exe" --retail $Retail --dest $w --no-mods --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" --official-mods 'A,B' --official-mods-source $src 2>&1 | Out-String).Trim()
    "     whole install -> exit $LASTEXITCODE : $out"
    Check 'whole install: exit 0, both mods and ModTek' ($LASTEXITCODE -eq 0 -and (Test-Path "$(Store $w)\ModA\mod.json") -and (Test-Path "$(Store $w)\ModB\mod.json") -and (Test-Path "$w\Mods\ModTek\lib\ModTek.dll"))
    Check 'whole install: none of it in the install record' (-not (Select-String -Path "$w\.btu6-install.tsv" -Pattern 'UCU Official Mods|Mods\\ModTek' -Quiet))
    Copy-Item $Setup "$Root\set\pkg2\setup-under-test.exe" -Force
    $out = (& "$Root\set\pkg2\setup-under-test.exe" --retail $Retail --dest $w --no-mods --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" --official-mods-source $src 2>&1 | Out-String).Trim()
    "     update to v2 -> exit $LASTEXITCODE : $out"
    Check 'update: exit 0, mods, ModTek and record kept' ($LASTEXITCODE -eq 0 -and (Test-Path "$(Store $w)\ModA\mod.json") -and (Test-Path "$w\Mods\ModTek\lib\ModTek.dll") -and (Rows $w).Count -eq 2)
}

if ($fail) { "$fail FAILED"; exit 1 } else { 'ALL OK' }
