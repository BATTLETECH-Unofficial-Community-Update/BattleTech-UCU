# A retail folder that holds a mod loader (ModSupport\, Mods\) must not turn the player's copies of those files into
# retail copies: Steam's depot has neither folder, so an install could not find them (GitHub issue 101).
param(
    [Parameter(Mandatory)][string]$Root,
    [string]$Bin
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\..\UcuPaths.ps1')
if (-not $Bin) { $Bin = Join-Path $UcuRepo 'tools\release-gate\bin' }
if (Test-Path $Root) { throw "Root exists: $Root" }
New-Item -ItemType Directory -Force "$Root\tools" | Out-Null
Copy-Item "$Bin\*.exe" "$Root\tools"

$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function WriteRand([string]$path, [int]$size, [int]$seed) {
    $b = [byte[]]::new($size)
    ([Random]::new($seed)).NextBytes($b)
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [IO.File]::WriteAllBytes($path, $b)
}

. (Join-Path $PSScriptRoot 'synth.ps1')
New-SynthInstalls "$Root\synth"
$retail = "$Root\retail"
robocopy "$Root\synth\steam" $retail /E /NFL /NDL /NJH /NJS /NP | Out-Null
$global:LASTEXITCODE = 0

# The same bytes in the player and in the retail folder, under the two folders a mod loader uses, plus a control file
# outside them that really is retail.
$same = [ordered]@{
    'ModSupport\ModTek\LICENSE' = 26526
    'ModSupport\ModTek\lib\mono472\fallback\netstandard.dll' = 84992
    'ModSupport\ModTek\modtekassetbundle' = 7302
    'Mods\SomeMod\SomeMod.dll' = 20000
    'BattleTech_Data\StreamingAssets\data\small.json' = 10240
}
$player = "$Root\player"
New-Item -ItemType Directory -Force "$player\BattleTech_Data" | Out-Null
Copy-Item "$retail\BattleTech.exe" "$player\BattleTech.exe"
[IO.File]::WriteAllText("$player\steam_appid.txt", '637090')
$seed = 500
foreach ($n in $same.Keys) {
    $seed++
    WriteRand "$retail\$n" $same[$n] $seed
    New-Item -ItemType Directory -Force (Split-Path "$player\$n") | Out-Null
    Copy-Item "$retail\$n" "$player\$n"
}

& "$Root\tools\ReleasePack.exe" --player $player --retail $retail --key "$Root\test.key" --out "$Root\pkg" 2>&1 | Out-Null
Check "pack exit 0 (got $LASTEXITCODE)" ($LASTEXITCODE -eq 0)

$rows = @{}
foreach ($l in Get-Content "$Root\pkg\ucu-manifest.tsv") { $c = $l -split "`t"; if ($c.Count -ge 4) { $rows[$c[0]] = $c[3] } }
foreach ($n in $same.Keys) {
    $rel = $n.Replace('\', '/')
    if ($rel -like 'ModSupport/*') {
        Check "$rel is in the package, not retail (origin '$($rows[$rel])')" ($rows.ContainsKey($rel) -and $rows[$rel] -ne 'retail')
    } elseif ($rel -like 'Mods/*') {
        Check "$rel is not shipped (Mods/ is skipped)" (-not $rows.ContainsKey($rel))
    } else {
        Check "$rel stays a retail copy (origin '$($rows[$rel])')" ($rows[$rel] -eq 'retail')
    }
}

if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
