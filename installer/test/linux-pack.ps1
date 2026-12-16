# Packing a Linux player (Pack.cs, PublicManifest.cs, Installer.cs as the Linux build). Synthetic files and throwaway keys only.
# Checks the names a Linux package has, the public manifest's platform and execute bits, what --gog adds, and what the Linux
# packer refuses.
#   -Pack   the Linux ReleasePack.exe (mac/build-pack.ps1 -Linux)     -Root  a new scratch folder
param([Parameter(Mandatory)][string]$Pack, [Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
if (Test-Path $Root) { throw "$Root exists. Pick a new folder." }
$rng = New-Object Random 11
function Put([string]$rel, [int]$n, [byte[]]$head) {
    $b = New-Object byte[] $n; $rng.NextBytes($b); if ($head) { $head.CopyTo($b, 0) }
    $p = Join-Path $Root $rel; $null = New-Item -ItemType Directory -Force (Split-Path $p); [IO.File]::WriteAllBytes($p, $b)
}
$elf = [byte[]](0x7F, 0x45, 0x4C, 0x46)
Put 'retail\BattleTech' 5000 $elf
foreach ($f in 'level10', 'level10.resS', 'globalgamemanagers.assets', 'resources.assets', 'resources.assets.resS', 'sharedassets0.assets') { Put "retail\BattleTech_Data\$f" 3200000 }
$null = New-Item -ItemType Directory -Force "$Root\player\BattleTech_Data", "$Root\player\CoreCLR"
Put 'player\BattleTech.x86_64' 4824 $elf
Put 'player\UnityPlayer.so' 90000 $elf
Put 'player\CoreCLR\libcoreclr.so' 80000 $elf
Put 'player\BattleTech_Data\own.bin' 70000
Copy-Item "$Root\retail\BattleTech_Data\level10" "$Root\player\BattleTech_Data\level10"
[IO.File]::WriteAllText("$Root\player\steam_appid.txt", '637090')
[IO.File]::WriteAllText("$Root\master.txt", ('ab' * 32))
$common = @('--retail', "$Root\retail", '--master-secret', "$Root\master.txt", '--unlock-url', 'https://unlock.example.invalid')
$ErrorActionPreference = 'Continue'
function Tool([string[]]$a) { $o = & $Pack @a 2>&1 | ForEach-Object { "$_" }; [pscustomobject]@{ Code = $LASTEXITCODE; Text = ($o -join "`n") } }

$r = Tool (@('--player', "$Root\player", '--linux-key', "$Root\linux-key.txt", '--out', "$Root\pkg") + $common)
$r.Text | Out-File "$Root\pack.log"
Check "a Linux player packs (exit $($r.Code))" ($r.Code -eq 0)
Check 'the package is package-linux.vault, ucu-manifest-linux.tsv and data' (((Get-ChildItem "$Root\pkg" -Name | Sort-Object) -join ',') -eq 'data,package-linux.vault,ucu-manifest-linux.tsv')
Check 'its key file is tagged linux:' ([IO.File]::ReadAllText("$Root\linux-key.txt") -match '^linux:[0-9a-f]{64}\s*$')
$m = [IO.File]::ReadAllText("$Root\pkg\ucu-manifest-linux.tsv")
Check 'the public manifest says linux and names ELF, not macOS' ($m -match '(?m)^# platform: linux$' -and $m -match 'ELF' -and $m -notmatch '(?i)macos|mach-o')
Check 'it lists the player''s executable and no retail one' ($m -match '(?m)BattleTech\.x86_64' -and $m -notmatch '(?m)(^|\t)BattleTech(\t|$)')
$v = [IO.File]::ReadAllBytes("$Root\pkg\package-linux.vault")
$head = [Text.Encoding]::ASCII.GetString($v, 0, 200)
Check 'the vault is BTU6GAM4 for linux-steam' ($head.StartsWith('BTU6GAM4') -and $head.Contains('linux-steam'))

function Refused([string]$what, [string]$say, [string[]]$a) {
    $r = Tool ($a + @('--out', "$Root\no"))
    Check "refused: $what" ($r.Code -eq 1 -and $r.Text -match $say -and -not (Test-Path "$Root\no"))
}
$player = @('--player', "$Root\player"); $key = @('--linux-key', "$Root\linux-key.txt")
[IO.File]::WriteAllText("$Root\mac-key.txt", 'mac:' + ('cd' * 32))
Refused 'a Windows key option' 'its own content key' ($player + @('--key', "$Root\linux-key.txt") + $common)
Refused 'a macOS key file' "another platform's format" ($player + @('--linux-key', "$Root\mac-key.txt") + $common)
Refused '--gog with an install that isn''t GOG''s' 'must be a GOG install of BATTLETECH' ($player + $key + @('--gog', "$Root\retail") + $common)
Refused 'an unlocked package' 'always locked' ($player + $key + @('--retail', "$Root\retail"))
$null = New-Item -ItemType Directory -Force "$Root\mac\BattleTech.app\Contents", "$Root\half\BattleTech_Data", "$Root\half\CoreCLR"
Refused 'a macOS player' 'packs Linux players only' (@('--player', "$Root\mac") + $key + $common)
Copy-Item "$Root\retail\BattleTech" "$Root\half\BattleTech"
Refused 'a player with only retail''s executable name' 'has no BattleTech\.x86_64' (@('--player', "$Root\half") + $key + $common)
# --gog takes GOG's Linux game folder: a second fingerprint slot and a section for the files GOG has other bytes of.
$gog = "$Root\gog"; Copy-Item -Recurse "$Root\retail" $gog
[IO.File]::WriteAllText("$gog\goggame-1482783682.info", '{}')
$b = [IO.File]::ReadAllBytes("$gog\BattleTech_Data\level10"); $b[0] = $b[0] -bxor 1; [IO.File]::WriteAllBytes("$gog\BattleTech_Data\level10", $b)
$r = Tool ($player + $key + @('--gog', $gog, '--out', "$Root\pkg-gog") + $common)
Check "--gog with a GOG Linux install packs (exit $($r.Code))" ($r.Code -eq 0 -and $r.Text -match '; GOG: ')
Check 'the Steam manifest is the one packed without --gog' ((Get-FileHash "$Root\pkg-gog\ucu-manifest-linux.tsv").Hash -eq (Get-FileHash "$Root\pkg\ucu-manifest-linux.tsv").Hash)
$gm = [IO.File]::ReadAllText("$Root\pkg-gog\ucu-manifest-linux-gog.tsv")
Check 'the GOG manifest says linux and lists the differing file as data, not retail' ($gm -match '(?m)^# platform: linux$' -and $gm -match "(?m)^BattleTech_Data/level10`t\d+`t\w+`tdata`t" -and $m -match "(?m)^BattleTech_Data/level10`t\d+`t\w+`tretail`t")

[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes($Pack))
function Entries([string]$pkg, [string]$retail, [string]$store) {
    [ReleaseGate.Gate]::Use('linux-steam')
    $f = [IO.File]::OpenRead("$pkg\package-linux.vault")
    try {
        $lk = [ReleaseGate.Gate]::PeekLock($f); $f.Position = 0
        $share = [ReleaseGate.Gate]::Share([ReleaseGate.Gate]::FromHex(('ab' * 32)), $lk.ReleaseId)
        $e = $null
        $null = [ReleaseGate.Gate]::ReadVault($f, [ReleaseGate.Gate]::Fingerprint($retail), [Func[ReleaseGate.VaultLock, byte[]]] { param($l) $share }, $store, [ref]$e)
        $h = @{}; foreach ($x in $e) { $h[$x.Path] = $x }; $h
    } finally { $f.Dispose() }
}
$eg = Entries "$Root\pkg-gog" $gog 'gog'; $es = Entries "$Root\pkg-gog" "$Root\retail" 'steam'
$l = 'BattleTech_Data/level10'
Check 'a GOG install gets the differing file from the player''s bytes, and no Galaxy files' ($eg.Count -eq $es.Count -and $eg[$l].RetailPath.Length -eq 0 -and $eg[$l].Blob.Length -gt 0 -and @($eg.Keys | Where-Object { $_ -like '*Galaxy*' }).Count -eq 0)
Check 'control: a Steam install of the same package copies that file from retail' ($es[$l].RetailPath -eq $l -and $es[$l].Blob.Length -eq 0)
Check 'control: the package packed without --gog doesn''t open for the GOG install' ((Entries "$Root\pkg" $gog 'gog').Count -eq 0)
if ($fail) { "FAILED: $fail check(s)"; exit 1 } else { 'ALL OK' }
