# Fixtures for linux-replace.sh: small synthetic Linux installs (Steam and GOG shape), two UCU versions and their locked packages, with
# throwaway keys. The player holds the real Linux Steam library, so that a replaced Steam install can ask the box's own Steam for a ticket.
#   -Pack       the Linux ReleasePack.exe (mac/build-pack.ps1 -Linux)
#   -SteamLib   libsteam_api.so of the Steamworks.NET package UCU ships (Project/Library/PackageCache)     -Root  a new folder
param([Parameter(Mandatory)][string]$Pack, [Parameter(Mandatory)][string]$SteamLib, [Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "$Root exists. Pick a new folder." }
$elf = [byte[]](0x7F, 0x45, 0x4C, 0x46)
function Put([string]$rel, [int]$n, [int]$seed, [byte[]]$head) {
    $b = New-Object byte[] $n; (New-Object Random $seed).NextBytes($b); if ($head) { $head.CopyTo($b, 0) }
    $p = Join-Path $Root $rel; $null = New-Item -ItemType Directory -Force (Split-Path $p); [IO.File]::WriteAllBytes($p, $b)
}
$data = 'level10', 'level10.resS', 'globalgamemanagers.assets', 'resources.assets', 'resources.assets.resS', 'sharedassets0.assets'
foreach ($s in 'steam', 'gog') {
    Put "$s\BattleTech" 5000 1 $elf
    $seed = 10; foreach ($f in $data) { $seed++; Put "$s\BattleTech_Data\$f" 3200000 $(if ($s -eq 'gog' -and $f -eq 'level10') { 99 } else { $seed }) }
    Put "$s\BattleTech_Data\Plugins\x86_64\libAkSoundEngine.so" 60000 30 $elf
}
[IO.File]::WriteAllText("$Root\gog\goggame-1482783682.info", '{"rootGameId":"1482783682"}')
foreach ($v in 1, 2) {
    Put "v$v\BattleTech.x86_64" 4824 (40 + $v) $elf
    Put "v$v\UnityPlayer.so" 90000 50 $elf
    Put "v$v\CoreCLR\libcoreclr.so" 80000 51 $elf
    Put "v$v\rand.bin" 70000 (60 + $v)
    Copy-Item "$Root\steam\BattleTech_Data\resources.assets" "$Root\$(New-Item -ItemType Directory -Force "$Root\v$v\BattleTech_Data" | ForEach-Object { "v$v\BattleTech_Data" })"
    $null = New-Item -ItemType Directory "$Root\v$v\elsewhere"; Copy-Item "$Root\steam\BattleTech_Data\resources.assets" "$Root\v$v\elsewhere\"     # the original's, at a path the store doesn't know
    # Two runs of level10 and, in v2, one of an original file v1 had none of.
    $a = [IO.File]::ReadAllBytes("$Root\steam\BattleTech_Data\level10"); $o = New-Object byte[] 2700000; (New-Object Random (70 + $v)).NextBytes($o)
    [Array]::Copy($a, 100000 * $v, $o, 50000, 1300000); [Array]::Copy($a, 1700000, $o, 1400000, 1200000); [IO.File]::WriteAllBytes("$Root\v$v\BattleTech_Data\own.bin", $o)
    $null = New-Item -ItemType Directory -Force "$Root\v$v\BattleTech_Data\Plugins\AnyCPU"; Copy-Item $SteamLib "$Root\v$v\BattleTech_Data\Plugins\AnyCPU\libsteam_api.so"
    [IO.File]::WriteAllText("$Root\v$v\steam_appid.txt", '637090')
}
Copy-Item "$Root\steam\BattleTech_Data\sharedassets0.assets" "$Root\v2\BattleTech_Data\"
Put 'v1\gone.bin' 1000 80
[IO.File]::WriteAllText("$Root\master.txt", ('ab' * 32))
foreach ($v in 1, 2) {
    & $Pack --player "$Root\v$v" --retail "$Root\steam" --gog "$Root\gog" --linux-key "$Root\key.txt" --out "$Root\p$v" --master-secret "$Root\master.txt" --unlock-url 'https://unlock.example.invalid' @(if ($v -eq 2) { '--previous', "$Root\p1" }) 2>&1 | ForEach-Object { "$_" }
    if ($LASTEXITCODE) { throw 'the pack failed' }
}
Get-ChildItem -Recurse -File "$Root\p1", "$Root\p2" | ForEach-Object { "$($_.FullName.Substring($Root.Length)) $($_.Length)" }
