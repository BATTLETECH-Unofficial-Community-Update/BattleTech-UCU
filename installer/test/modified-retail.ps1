# Modified whole retail files: refused by default (exit 4), copied on --accept-modified-retail (never hard-linked,
# remembered across reruns, flagged by --verify), while fingerprint, ranged, missing and packed failures still fail.
param(
    [Parameter(Mandatory)][string]$Root,
    [string]$Bin
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\..\UcuPaths.ps1')
if (-not $Bin) { $Bin = Join-Path $UcuRepo 'tools\release-gate\bin' }
if (Test-Path $Root) { throw "Root exists: $Root" }
New-Item -ItemType Directory -Force "$Root\tools", "$Root\no-steam" | Out-Null
Copy-Item "$Bin\*.exe" "$Root\tools"

$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Sha([string]$p) { (Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash.ToLowerInvariant() }
function WriteRand([string]$path, [int]$size, [int]$seed) {
    $b = [byte[]]::new($size)
    ([Random]::new($seed)).NextBytes($b)
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [IO.File]::WriteAllBytes($path, $b)
}
function ReadRun([string]$path, [long]$off, [int]$len) {
    $b = [byte[]]::new($len)
    $f = [IO.File]::OpenRead($path)
    try { $f.Position = $off; $got = 0; while ($got -lt $len) { $n = $f.Read($b, $got, $len - $got); if ($n -le 0) { throw "short read: $path" }; $got += $n } }
    finally { $f.Dispose() }
    return ,$b
}
function CopyTree([string]$src, [string]$dst) {
    if (Test-Path $dst) { Remove-Item -Recurse -Force $dst }
    robocopy $src $dst /E /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy $src -> $dst failed: $LASTEXITCODE" }
    $global:LASTEXITCODE = 0
}
function RunSetup([string]$pkg, [string]$retailDir, [string]$dest, [string[]]$extra) {
    $script:out = (& "$pkg\BattleTechUCUSetup.exe" --retail $retailDir --dest $dest --no-mods --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" @extra 2>&1 | Out-String).Trim()
    $script:code = $LASTEXITCODE
}

# --- Synthetic retail + player + package (never touches the user's real retail install) ---
. (Join-Path $PSScriptRoot 'synth.ps1')
New-SynthInstalls "$Root\synth"
$retail = "$Root\retail"
CopyTree "$Root\synth\steam" $retail
WriteRand "$retail\BattleTech_Data\StreamingAssets\Audio\music.bnk" (2MB) 201
WriteRand "$retail\BattleTech_Data\StreamingAssets\data\small.json" 10240 202
WriteRand "$retail\BattleTech_Data\donor.bin" (3MB) 203

$player = "$Root\player"
New-Item -ItemType Directory -Force "$player\BattleTech_Data\StreamingAssets\Audio", "$player\BattleTech_Data\StreamingAssets\data" | Out-Null
# ReleasePack detects a Unity 7 player by its CoreCLR folder. The installer defaults to that line.
WriteRand "$player\CoreCLR\coreclr.dll" 4096 304
Copy-Item "$retail\BattleTech.exe" "$player\BattleTech.exe"
[IO.File]::WriteAllText("$player\steam_appid.txt", '637090')
Copy-Item "$retail\BattleTech_Data\StreamingAssets\Audio\music.bnk" "$player\BattleTech_Data\StreamingAssets\Audio\music.bnk"
Copy-Item "$retail\BattleTech_Data\StreamingAssets\data\small.json" "$player\BattleTech_Data\StreamingAssets\data\small.json"
WriteRand "$player\BattleTech_Data\packed.bin" (1MB) 301

# Ranged player file using two unaligned runs from donor.bin.
$r1 = ReadRun "$retail\BattleTech_Data\donor.bin" 100123 500000
$r2 = ReadRun "$retail\BattleTech_Data\donor.bin" 1500321 600000
$gap1 = 80003; $gap2 = 60017; $gap3 = 40009
$buf = [byte[]]::new($gap1 + $r1.Length + $gap2 + $r2.Length + $gap3)
([Random]::new(302)).NextBytes($buf)
[Array]::Copy($r1, 0, $buf, $gap1, $r1.Length)
[Array]::Copy($r2, 0, $buf, $gap1 + $r1.Length + $gap2, $r2.Length)
[IO.File]::WriteAllBytes("$player\BattleTech_Data\ranged.bin", $buf)

$packOut = & "$Root\tools\ReleasePack.exe" --player $player --retail $retail --key "$Root\test.key" --out "$Root\pkg" 2>&1 | Out-String
Check "pack exit 0 (got $LASTEXITCODE)" ($LASTEXITCODE -eq 0)
Check "pack created ranged entry (ranged 1 files)" ($packOut -match 'ranged 1 files')

# --- Modified retail copy: music.bnk (linkable .bnk >= 1 MiB) and small.json changed ---
$retailMod = "$Root\retail-mod"
CopyTree $retail $retailMod
WriteRand "$retailMod\BattleTech_Data\StreamingAssets\Audio\music.bnk" 1500000 401
WriteRand "$retailMod\BattleTech_Data\StreamingAssets\data\small.json" 8192 402
$modMusicSha = Sha "$retailMod\BattleTech_Data\StreamingAssets\Audio\music.bnk"
$modSmallSha = Sha "$retailMod\BattleTech_Data\StreamingAssets\data\small.json"

$ErrorActionPreference = 'Continue'

# A standalone installer without its package must name the vault it actually looks for.
RunSetup "$Root\tools" $retail "$Root\missing-package" @()
Check "missing package names the Unity 7 vault" ($code -eq 3 -and $out -match 'package-u7\.vault')

# 1. Without --accept-modified-retail: fails (exit 4), leaves .btu6-updating, does not write modified files
$d1 = "$Root\inst-default"
RunSetup "$Root\pkg" $retailMod $d1 @()
Check "1. default refuses modified retail (exit $code)" ($code -eq 4 -and $out -match '2 file\(s\) failed their check')
Check "1. .btu6-updating present" (Test-Path "$d1\.btu6-updating")
Check "1. modified files not written" (-not (Test-Path "$d1\BattleTech_Data\StreamingAssets\Audio\music.bnk") -and -not (Test-Path "$d1\BattleTech_Data\StreamingAssets\data\small.json"))

# 2. With --accept-modified-retail: succeeds (exit 0), copies modified bytes, clears .btu6-updating, reports override
$d2 = "$Root\inst-accept"
RunSetup "$Root\pkg" $retailMod $d2 @('--accept-modified-retail')
Check "2. accept-modified-retail exits 0 (got $code)" ($code -eq 0)
Check "2. .btu6-updating cleared" (-not (Test-Path "$d2\.btu6-updating"))
Check "2. music.bnk matches modified retail" ((Sha "$d2\BattleTech_Data\StreamingAssets\Audio\music.bnk") -eq $modMusicSha)
Check "2. small.json matches modified retail" ((Sha "$d2\BattleTech_Data\StreamingAssets\data\small.json") -eq $modSmallSha)
Check "2. message names modified count and omits public manifest match" ($out -match '2 modified retail file\(s\) were copied' -and $out -notmatch 'Files written match the public manifest')

# 3. Overridden file is a copy, NOT a hard link
WriteRand "$retailMod\BattleTech_Data\StreamingAssets\Audio\music.bnk" 1400000 499
Check "3. mutating retail music.bnk does not alter installed copy" ((Sha "$d2\BattleTech_Data\StreamingAssets\Audio\music.bnk") -eq $modMusicSha)

# 4. Re-running WITHOUT --accept-modified-retail succeeds and keeps the copied modified file
RunSetup "$Root\pkg" $retailMod $d2 @()
Check "4. rerun without flag exits 0 (got $code)" ($code -eq 0)
Check "4. rerun keeps modified music.bnk" ((Sha "$d2\BattleTech_Data\StreamingAssets\Audio\music.bnk") -eq $modMusicSha)
Check "4. rerun keeps modified small.json" ((Sha "$d2\BattleTech_Data\StreamingAssets\data\small.json") -eq $modSmallSha)

# 5. --verify flags the 2 modified retail files (exit 4)
$vOut = (& "$Root\pkg\BattleTechUCUSetup.exe" --verify $d2 2>&1 | Out-String).Trim()
Check "5. --verify reports 2 differing files (exit $LASTEXITCODE)" ($LASTEXITCODE -eq 4 -and $vOut -match '\b2 of \d+ files differ' -and $vOut -match 'music\.bnk')

# 6a. Integrity even with --accept-modified-retail: damaged packed blob -> exit 4
$pkgBadBlob = "$Root\pkg-bad-blob"
CopyTree "$Root\pkg" $pkgBadBlob
# Flip a byte in the largest blob (packed.bin, 1 MB vs ranged residual ~180 KB)
$blob = Get-ChildItem "$pkgBadBlob\data" -File | Sort-Object Length -Descending | Select-Object -First 1
$fs = [IO.File]::Open($blob.FullName, 'Open', 'ReadWrite')
try { $fs.Position = 1000; $b = $fs.ReadByte(); $fs.Position = 1000; $fs.WriteByte(($b -bxor 0xFF)) } finally { $fs.Dispose() }
RunSetup $pkgBadBlob $retailMod "$Root\inst-bad-blob" @('--accept-modified-retail')
Check "6a. damaged packed blob fails even with --accept-modified-retail (exit $code)" ($code -eq 4)

# 6b. Missing whole retail file -> exit 4
$retailMissing = "$Root\retail-missing"
CopyTree $retailMod $retailMissing
Remove-Item "$retailMissing\BattleTech_Data\StreamingAssets\data\small.json"
RunSetup "$Root\pkg" $retailMissing "$Root\inst-missing" @('--accept-modified-retail')
Check "6b. missing whole retail file fails even with --accept-modified-retail (exit $code)" ($code -eq 4 -and $out -match 'small\.json')

# 6c. Modified ranged-donor retail file -> exit 4, ranged.bin not written
$retailRanged = "$Root\retail-ranged"
CopyTree $retailMod $retailRanged
$fs = [IO.File]::Open("$retailRanged\BattleTech_Data\donor.bin", 'Open', 'ReadWrite')
try { $fs.Position = 200000; $b = $fs.ReadByte(); $fs.Position = 200000; $fs.WriteByte(($b -bxor 0xFF)) } finally { $fs.Dispose() }
RunSetup "$Root\pkg" $retailRanged "$Root\inst-ranged" @('--accept-modified-retail')
Check "6c. modified ranged donor fails even with --accept-modified-retail (exit $code)" ($code -eq 4 -and $out -match 'ranged\.bin' -and -not (Test-Path "$Root\inst-ranged\BattleTech_Data\ranged.bin"))

# 6d. Modified fingerprint file (BattleTech.exe) -> exit 3 (RetailRefused)
$retailFp = "$Root\retail-fp"
CopyTree $retailMod $retailFp
$fs = [IO.File]::Open("$retailFp\BattleTech.exe", 'Open', 'ReadWrite')
try { $fs.Position = 100; $b = $fs.ReadByte(); $fs.Position = 100; $fs.WriteByte(($b -bxor 0xFF)) } finally { $fs.Dispose() }
RunSetup "$Root\pkg" $retailFp "$Root\inst-fp" @('--accept-modified-retail')
Check "6d. modified fingerprint file refused even with --accept-modified-retail (exit $code)" ($code -eq 3)

if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
