# UCU in place of the original BATTLETECH (src/ReplaceInstall.cs), on small synthetic installs: no game data, no network, no Steam.
#   v1  own exe and code, own.bin (two runs of level10: ranged), whole copies of a large and a small original file, rand.bin
#   v2  own.bin rebuilt from other runs, another original file copied whole for the first time, rand.bin changed, gone.bin dropped
# -OldBin holds the exes of a build from before the replace section: the packer's data/ must not change, and its installer must still
# install a new package. Then the ways out of a replaced install and into one: the store restoring files, a side-by-side install moving in,
# a mod pack update, and going back. Every step runs for the Steam and the GOG shape.
# -OtherDrive, a folder on another drive, adds the conversion from there.
param([Parameter(Mandatory)][string]$Root, [string]$Bin, [string]$OldBin, [string]$OtherDrive)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'synth.ps1')
if (-not $Bin) { $Bin = Join-Path (Split-Path $PSScriptRoot) 'bin' }
if (Test-Path $Root) { throw "Root exists: $Root" }
New-Item -ItemType Directory -Force "$Root\tools", "$Root\none", "$Root\saved" | Out-Null
$Root = (Resolve-Path $Root).Path
Copy-Item "$Bin\ReleasePack.exe", "$Bin\BattleTechUCUSetup.exe", "$Bin\BattleTechUCUSetup-u7.exe" "$Root\tools"
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Sha([string]$p) { (Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash }
function Rand([string]$path, [int]$size, [int]$seed) { $b = [byte[]]::new($size); ([Random]::new($seed)).NextBytes($b); New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null; [IO.File]::WriteAllBytes($path, $b) }
function WithRuns([string]$dst, [string]$src, [int]$a, [int]$b, [int]$seed) {
    $s = [IO.File]::ReadAllBytes($src); $o = [byte[]]::new(100003 + 1200000 + 73727 + 1300000 + 50021)
    ([Random]::new($seed)).NextBytes($o); [Array]::Copy($s, $a, $o, 100003, 1200000); [Array]::Copy($s, $b, $o, 100003 + 1200000 + 73727, 1300000); [IO.File]::WriteAllBytes($dst, $o)
}
function Tree([string]$d) { $h = @{}; Get-ChildItem -Recurse -File -Force $d | ForEach-Object { $h[$_.FullName.Substring($d.TrimEnd('\').Length + 1)] = Sha $_.FullName }; $h }
function SameTree($a, $b) { $a.Count -eq $b.Count -and -not ($a.Keys | Where-Object { $a[$_] -ne $b[$_] }) }
function Holds([string]$dest, [string]$player) { $t = Tree $player; -not ($t.Keys | Where-Object { -not (Test-Path -LiteralPath "$dest\$_") -or (Sha "$dest\$_") -ne $t[$_] }) }
function Pack([string]$exe, [string]$player, [string]$out, [string[]]$more) {
    $script:last = & $exe --player $player --retail "$Root\orig\steam" --gog "$Root\orig\gog" --out $out --key "$Root\k.key" @more 2>&1 | Out-String; $script:code = $LASTEXITCODE
    if ($code -or $last -notmatch 'supplements|old') { $last }
    if ($code) { throw 'the pack failed' }
}
function Setup([string]$pkg, [string[]]$more, [string]$exe = "$Root\tools\BattleTechUCUSetup-u7.exe") {
    Copy-Item $exe "$pkg\s.exe" -Force
    $script:last = & "$pkg\s.exe" @more --no-mods --official-mods none --steam-root "$Root\none" --backup-root "$Root\none" 2>&1 | ForEach-Object { "$_" } | Out-String; $script:code = $LASTEXITCODE
    "  setup ($code): $($last.Trim() -replace '\s+', ' ')"
}
$saved = @('--saved-root', "$Root\saved")
New-SynthInstalls "$Root\orig"
# A CoreCLR folder makes the player 3.x; the packer takes an unsigned exe only when the original holds the same file.
Add-Type -OutputAssembly "$Root\u7.exe" -OutputType ConsoleApplication -TypeDefinition 'using System.Reflection; [assembly: AssemblyFileVersion("7000.0.1.1")] public static class Stub { public static void Main() { } }'
foreach ($s in 'steam', 'gog') { Rand "$Root\orig\$s\BattleTechLauncher.exe" 30000 900; Rand "$Root\orig\$s\BattleTech_Data\small.txt" 5000 901; Rand "$Root\orig\$s\BattleTech_Data\only\a.dat" 40000 902; New-Item -ItemType Directory "$Root\orig\$s\stub" | Out-Null; Copy-Item "$Root\u7.exe" "$Root\orig\$s\stub\BattleTech.exe" }
# The packing PC's original can hold a mod loader and mods. Neither is the store's, so a player's own must not go with the original.
foreach ($s in 'steam', 'gog') { Rand "$Root\orig\$s\winhttp.dll" 3000 21; Rand "$Root\orig\$s\Mods\MyMod\mod.json" 200 20; Rand "$Root\orig\$s\notes.txt" 100 22 }
$steam = "$Root\orig\steam"; $v1 = "$Root\v1"; $v2 = "$Root\v2"
New-Item -ItemType Directory $v1 | Out-Null; Copy-Item "$Root\u7.exe" "$v1\BattleTech.exe"; Rand "$v1\Managed\Assembly-CSharp.dll" 90000 2; Rand "$v1\CoreCLR\coreclr.dll" 30000 6; Rand "$v1\rand.bin" 1500000 3; Rand "$v1\gone.bin" 90000 4; [IO.File]::WriteAllText("$v1\steam_appid.txt", '637090')
Rand "$v1\ModSupport\winhttp.dll" 1300 7; [IO.File]::WriteAllText("$v1\ModSupport\battlehinge_config.ini", "enabled=true`r`n")
WithRuns "$v1\own.bin" "$steam\BattleTech_Data\level10" 100123 2000777 5
New-Item -ItemType Directory "$v1\BattleTech_Data" | Out-Null
Copy-Item "$steam\BattleTech_Data\resources.assets", "$steam\BattleTech_Data\small.txt" "$v1\BattleTech_Data"
New-Item -ItemType Directory "$v1\elsewhere" | Out-Null; Copy-Item "$steam\BattleTech_Data\small.txt" "$v1\elsewhere"     # the original's, at a path the store doesn't know
Copy-Item -Recurse $v1 $v2; Remove-Item "$v2\gone.bin"; Rand "$v2\rand.bin" 1500000 13
WithRuns "$v2\own.bin" "$steam\BattleTech_Data\level10" 300321 2300111 15
Copy-Item "$steam\BattleTech_Data\sharedassets0.assets" "$v2\BattleTech_Data"
$ErrorActionPreference = 'Continue'

# Steam's library is loaded from a copy, so the one in the game's folder can go while the launcher runs. Any DLL does for that.
New-Item -ItemType Directory "$Root\lib\BattleTech_Data\Plugins" | Out-Null; $dll = "$Root\lib\BattleTech_Data\Plugins\steam_api64.dll"
[IO.File]::WriteAllBytes($dll, [IO.File]::ReadAllBytes("$env:WINDIR\System32\version.dll"))
$copy = powershell -NoProfile -Command "`$t = [Reflection.Assembly]::LoadFile('$Root\tools\BattleTechUCUSetup-u7.exe').GetType('ReleaseGate.SteamTicket'); [void]`$t.GetMethod('Load', [Reflection.BindingFlags]'NonPublic,Static').Invoke(`$null, @('$Root\lib')); Remove-Item '$dll'; (Get-Process -Id `$PID).Modules | Where-Object ModuleName -eq 'steam_api64.dll' | ForEach-Object FileName"
Check 'the library is loaded, and the one in the game folder can be removed' ($copy -like '*\BattleTechUCU\steam\*' -and -not (Test-Path $dll))
if ($copy -like '*\BattleTechUCU\steam\*') { Remove-Item (Split-Path $copy) -Recurse }

Pack "$Root\tools\ReleasePack.exe" $v1 "$Root\p1" @(); Check "v1 packs ($code)" ($code -eq 0)
Pack "$Root\tools\ReleasePack.exe" $v2 "$Root\p2" @('--previous', "$Root\p1"); Check "v2 packs over v1 ($code)" ($code -eq 0)
foreach ($s in 'steam', 'gog') { Remove-Item "$Root\orig\$s\winhttp.dll", "$Root\orig\$s\notes.txt"; Remove-Item -Recurse "$Root\orig\$s\Mods" }
Check 'v2 carries whole supplements only for what v1 lacked' ($last -match 'and 2 whole files')
if ($OldBin) {
    Copy-Item "$OldBin\ReleasePack.exe" "$Root\tools\old-pack.exe"
    Pack "$Root\tools\old-pack.exe" $v1 "$Root\p1old" @(); Check "the older packer packs v1 ($code)" ($code -eq 0)
    Check 'data/ is the same with and without the replace section' (SameTree (Tree "$Root\p1old\data") (Tree "$Root\p1\data"))
    foreach ($s in 'steam', 'gog') {
        Setup "$Root\p1" @('--retail', "$Root\orig\$s", '--dest', "$Root\old-$s") "$OldBin\BattleTechUCUSetup-u7.exe"
        Check "$s`: an older installer installs a new package ($code)" ($code -eq 0 -and (Holds "$Root\old-$s" $v1))
    }
}
foreach ($s in 'steam', 'gog') {
    $o = "$Root\orig\$s"; $before = Tree $o
    Setup "$Root\p1" @('--retail', $o, '--dest', "$Root\beside-$s"); Check "$s`: preserve installs and leaves the original alone ($code)" ($code -eq 0 -and (Holds "$Root\beside-$s" $v1) -and (SameTree $before (Tree $o)))
    Setup "$Root\p1" (@('--retail', $o, '--dest', "$o\UCU") + $saved); Check "$s`: an install inside the original is still refused ($code)" ($code -ne 0 -and (SameTree $before (Tree $o)))

    # A modified original is never replaced.
    $bad = "$Root\bad-$s"; Copy-Item -Recurse $o $bad; $f = [IO.File]::Open("$bad\BattleTech_Data\resources.assets", 'Open', 'ReadWrite'); $f.Position = 2000000; $f.WriteByte(1); $f.WriteByte(2); $f.WriteByte(3); $f.Dispose(); $was = Tree $bad
    Setup "$Root\p1" (@('--retail', $bad, '--replace-original') + $saved); Check "$s`: a modified original is refused and unchanged ($code)" ($code -ne 0 -and (SameTree $was (Tree $bad)))

    # The replacement, stopped once by a file another program holds.
    $g = "$Root\game-$s"; Copy-Item -Recurse $o $g
    Rand "$g\Mods\MyMod\mod.json" 200 20; Rand "$g\winhttp.dll" 3000 21; Rand "$g\notes.txt" 100 22; Rand "$g\rand.bin" 77 23
    Rand "$g\BattleTech_Data\only\a.dat" 40000 24          # an original file the player edited: same size, other bytes
    $mine = @{}; 'Mods\MyMod\mod.json', 'winhttp.dll', 'notes.txt', 'rand.bin', 'BattleTech_Data\only\a.dat' | ForEach-Object { $mine[$_] = Sha "$g\$_" }
    $exe = Sha "$g\BattleTech.exe"
    $hold = [IO.File]::Open("$g\BattleTech_Data\level10.resS", 'Open', 'Read', 'Read')
    Setup "$Root\p1" (@('--retail', $g, '--replace-original') + $saved)
    Check "$s`: a held file stops the swap, and it says so ($code)" ($code -ne 0 -and $last -match 'finish it' -and (Get-Content "$g\.ucu-replace.json" -Raw) -match 'swapping')
    $hold.Dispose()
    Setup "$Root\p1" (@('--retail', $g) + $saved); Check "$s`: the next run finishes it ($code)" ($code -eq 0 -and (Get-Content "$g\.ucu-replace.json" -Raw) -match '"replaced"')
    Check "$s`: UCU is there, whole" (Holds $g $v1)
    Check "$s`: the original's other files are gone" (-not (Test-Path "$g\BattleTech_Data\level10") -and -not (Test-Path "$g\BattleTech_Data\level10.resS") -and -not (Test-Path "$g\BattleTech_Data\sharedassets0.assets"))
    Check "$s`: the staging folder is gone" (-not (Test-Path "$g.ucu-new"))
    Check "$s`: the original exe is kept" ((Sha "$g\.ucu-original\BattleTech.exe") -eq $exe)
    Check "$s`: the player's files are all still there" ((Sha "$g\Original mods\Mods\MyMod\mod.json") -eq $mine['Mods\MyMod\mod.json'] -and (Sha "$g\Original mods\winhttp.dll") -eq $mine['winhttp.dll'] -and
        (Sha "$g\notes.txt") -eq $mine['notes.txt'] -and (Sha "$g\.ucu-original\set-aside\rand.bin") -eq $mine['rand.bin'] -and (Sha "$g\BattleTech_Data\only\a.dat") -eq $mine['BattleTech_Data\only\a.dat'])
    Check "$s`: the store's Play button starts UCU's launcher" ((Sha "$g\BattleTechLauncher.exe") -eq (Sha "$Root\p1\s.exe"))
    if ($s -eq 'gog') { Check 'gog: the GOG file stays' (Test-Path "$g\goggame-1482783682.info") }
    & "$Root\p1\s.exe" --verify $g 2>&1 | Out-Null; Check "$s`: verify passes ($LASTEXITCODE)" ($LASTEXITCODE -eq 0)

    # Updates with no original on the PC.
    $copy = "$Root\broken-$s"; Copy-Item -Recurse $g $copy
    Setup "$Root\p2" (@('--retail', $g, '--dest', $g) + $saved); Check "$s`: updates to v2 without the original ($code)" ($code -eq 0 -and (Holds $g $v2) -and -not (Test-Path "$g\gone.bin"))
    if ($code) { $last }
    Setup "$Root\p2" (@('--dest', $g) + $saved); Check "$s`: a second update finds nothing to do ($code)" ($code -eq 0 -and $last -match '0 old file')
    Remove-Item "$copy\own.bin"
    Setup "$Root\p1" (@('--dest', $copy) + $saved); Check "$s`: a ranged file is repaired from its supplement ($code)" ($code -eq 0 -and (Holds $copy $v1))
    Remove-Item "$copy\BattleTech_Data\resources.assets"
    Setup "$Root\p1" (@('--dest', $copy) + $saved); Check "$s`: a lost file only the original has names the way out ($code)" ($code -ne 0 -and $last -match 'only the retail game has')

    # The store's Verify puts the original's files back: told, then replaced again.
    $r = "$Root\restored-$s"; Copy-Item -Recurse $g $r; Rand "$r\Mods\Mine\a.json" 50 31; Copy-Item -Recurse -Force "$o\*" $r
    Setup "$Root\p2" (@('--dest', $r) + $saved); Check "$s`: files the store put back are noticed ($code)" ($code -ne 0 -and $last -match 'put the original')
    $r2 = "$Root\goback2-$s"; Copy-Item -Recurse $r $r2
    Setup "$Root\p2" (@('--retail', $r, '--replace-original') + $saved); Check "$s`: and it is replaced again ($code)" ($code -eq 0 -and (Holds $r $v2) -and (Test-Path "$r\Mods\Mine\a.json") -and -not (Test-Path "$r\BattleTech_Data\level10"))
    Check "$s`: with nothing of UCU's set aside" (-not (Test-Path "$r\.ucu-original\set-aside\own.bin") -and -not (Test-Path "$r\.ucu-original\set-aside\BattleTech.exe"))
    Setup "$Root\p2" (@('--dest', $r2, '--restore-original') + $saved); Check "$s`: or UCU goes and the store's files stay ($code)" ($code -eq 0 -and (Sha "$r2\BattleTech.exe") -eq $exe -and (Holds $r2 $o) -and -not (Test-Path "$r2\own.bin") -and -not (Test-Path "$r2\.ucu-replace.json"))

    # A mod pack update: the pack's own installer sees the original's exe and its Mods, changes both, and UCU comes back whole.
    $u = "$Root\pack-$s"; Copy-Item -Recurse $g $u; Rand "$u\Mods\Mine\a.json" 50 31; $ucu = Tree $u
    Setup "$Root\p2" (@('--dest', $u, '--original-exe', 'on') + $saved); Check "$s`: the pack's installer finds the original's exe and mods ($code)" ($code -eq 0 -and (Sha "$u\BattleTech.exe") -eq $exe -and (Test-Path "$u\Mods\MyMod\mod.json") -and -not (Test-Path "$u\Mods\Mine"))
    Setup "$Root\p2" (@('--dest', $u, '--original-exe', 'on') + $saved); Check "$s`: preparing twice changes nothing ($code)" ($code -eq 0 -and (Test-Path "$u\Mods\MyMod\mod.json"))
    Setup "$Root\p2" (@('--dest', $u) + $saved); Check "$s`: no UCU update meanwhile ($code)" ($code -ne 0 -and $last -match 'Finish the modpack update')
    Rand "$u\Mods\NewMod\mod.json" 60 33; Remove-Item -Recurse "$u\Mods\MyMod"; Rand "$u\winhttp.dll" 3100 34
    Setup "$Root\p2" (@('--dest', $u, '--original-exe', 'off') + $saved)
    $now = Tree $u; $diff = @($ucu.Keys | Where-Object { $now[$_] -ne $ucu[$_] }) | Sort-Object
    Check "$s`: afterwards UCU is as it was, and the pack is updated ($code; $diff)" ($code -eq 0 -and "$diff" -eq 'Original mods\Mods\MyMod\mod.json Original mods\winhttp.dll' -and (Test-Path "$u\Original mods\Mods\NewMod\mod.json"))
    # Stopped between two renames: UCU's Mods is shelved and the exe is not yet.
    Setup "$Root\p2" (@('--dest', $u, '--original-exe', 'on') + $saved); Move-Item "$u\.ucu-original\ucu\BattleTech.exe" "$u\BattleTech.exe" -Force; Move-Item "$u\Mods" "$u\Original mods\Mods"
    Setup "$Root\p2" (@('--dest', $u, '--original-exe', 'off') + $saved); $now2 = Tree $u; Check "$s`: a preparation that stopped is undone ($code)" ($code -eq 0 -and (SameTree $now $now2))

    # Going back: UCU's files go, the player's and the original's mods stay for the store to complete.
    Setup "$Root\p2" (@('--dest', $u, '--restore-original') + $saved)
    Check "$s`: going back leaves the player's files and what is still the original's ($code)" ($code -eq 0 -and -not (Test-Path "$u\own.bin") -and -not (Test-Path "$u\BattleTech.exe") -and -not (Test-Path "$u\BattleTechLauncher.exe") -and -not (Test-Path "$u\.ucu-replace.json") -and -not (Test-Path "$u\elsewhere") -and -not (Test-Path "$u\.ucu-original") -and
        (Test-Path "$u\BattleTech_Data\resources.assets") -and (Test-Path "$u\Mods\NewMod\mod.json") -and (Test-Path "$u\Mods\Mine\a.json") -and (Sha "$u\notes.txt") -eq $mine['notes.txt'] -and (Sha "$u\rand.bin") -eq $mine['rand.bin'])
    "    left: $((Tree $u).Keys | Sort-Object)"

    # An older pack's folder is still in "Original mods", with only ModTek in it: the new pack gets a folder of its own there, also when the swap
    # stops after the first of its folders, and the launcher, a pack update and going back all use that one.
    $n = "$Root\second-$s"; Copy-Item -Recurse $o $n; $own = "$n\Original mods\BEX-T"; Rand "$n\Original mods\Mods\ModTek\lib\ModTek.Preloader.dll" 200 40; $old = Tree "$n\Original mods"
    Rand "$n\Mods\ModTek\lib\ModTek.Preloader.dll" 200 41; Rand "$n\Mods\BT_Extended\mod.json" 200 42; Rand "$n\Mods_sfx\a.wem" 200 43; Rand "$n\winhttp.dll" 3000 44
    $pack = @{}; 'Mods\ModTek\lib\ModTek.Preloader.dll', 'Mods\BT_Extended\mod.json', 'Mods_sfx\a.wem', 'winhttp.dll' | ForEach-Object { $pack[$_] = Sha "$n\$_" }
    function OldStays { -not ($old.Keys | Where-Object { -not (Test-Path "$n\Original mods\$_") -or (Sha "$n\Original mods\$_") -ne $old[$_] }) }
    $hold = [IO.File]::Open("$n\Mods_sfx\a.wem", 'Open', 'Read', 'Read')
    Setup "$Root\p2" (@('--retail', $n, '--replace-original') + $saved); Check "$s`: a second pack: a held mod folder stops the swap ($code)" ($code -ne 0 -and $last -match 'finish it' -and -not (Test-Path "$n\Mods"))
    $hold.Dispose()
    Setup "$Root\p2" (@('--retail', $n) + $saved)
    Check "$s`: the second pack is whole in a folder with its name, and the older one is as it was ($code; $((Get-ChildItem "$n\Original mods").Name -join ', '))" ($code -eq 0 -and (Holds $n $v2) -and (Test-Path $own) -and (SameTree $pack (Tree $own)) -and (OldStays))
    $linked = powershell -NoProfile -Command "`$a = [Reflection.Assembly]::LoadFile('$Root\tools\BattleTechUCUSetup-u7.exe'); `$s = New-Object ReleaseGate.LauncherSettings; foreach (`$f in '$n', '$n\Original mods') { `$p = New-Object ReleaseGate.ModPack; `$p.Folder = `$f; `$s.Packs.Add(`$p) }; [ReleaseGate.ReplaceInstall]::Follow(`$s, '$n', `$null); `$s.Packs | ForEach-Object { [ReleaseGate.Launcher]::PackMods(`$_.Folder) }"
    Check "$s`: the launcher finds each pack's mods ($($linked -join ', '))" (($linked -join '|') -eq "$own\Mods|$n\Original mods\Mods")
    $ucu = Tree $n
    Setup "$Root\p2" (@('--dest', $n, '--original-exe', 'on') + $saved); Check "$s`: the second pack's installer finds its mods ($code)" ($code -eq 0 -and (Sha "$n\BattleTech.exe") -eq $exe -and (Test-Path "$n\Mods\BT_Extended\mod.json") -and (Sha "$n\winhttp.dll") -eq $pack['winhttp.dll'] -and (OldStays))
    Setup "$Root\p2" (@('--dest', $n, '--original-exe', 'off') + $saved); Check "$s`: and it goes back to its folder ($code)" ($code -eq 0 -and (SameTree $ucu (Tree $n)))
    Copy-Item -Recurse -Force "$o\*" $n
    Setup "$Root\p2" (@('--retail', $n, '--replace-original') + $saved); Check "$s`: replaced again after the store's repair, the pack is still known ($code)" ($code -eq 0 -and (Get-Content "$n\.ucu-replace.json" -Raw) -match 'BEX-T')
    Setup "$Root\p2" (@('--dest', $n, '--restore-original') + $saved); Check "$s`: going back returns the second pack, and the older one stays ($code)" ($code -eq 0 -and -not (Test-Path $own) -and (OldStays) -and -not ($pack.Keys | Where-Object { -not (Test-Path "$n\$_") -or (Sha "$n\$_") -ne $pack[$_] }))

    # A side-by-side install moves in, with the player's mods, a linked pack from the original, and settings.
    foreach ($way in @('here') + @(if ($OtherDrive) { 'other drive' })) {
        $c = "$Root\conv-$s-$($way.Length)"; Copy-Item -Recurse $o $c; Rand "$c\Mods\MyMod\mod.json" 200 20; Rand "$c\Mods\ModTek\lib\ModTek.Preloader.dll" 200 25; Rand "$c\notes.txt" 100 22
        $side = if ($way -eq 'here') { "$Root\side-$s" } else { "$OtherDrive\side-$s" }
        Setup "$Root\p2" @('--retail', $c, '--dest', $side)
        Rand "$side\Mods\Mine\a.json" 50 31; New-Item -ItemType Junction "$side\Mods\MyMod" -Target "$c\Mods\MyMod" | Out-Null; Rand "$side\my.cfg" 40 32
        [IO.File]::WriteAllText("$side\.mod-link.json", (@{ source = $c; junction = $true; linkedAt = '2026-12-31T00:00:00' } | ConvertTo-Json))
        Setup "$Root\p1" (@('--retail', $c, '--dest', $side, '--convert-to-replace') + $saved); Check "$s`, $way`: an install that isn't this release is refused ($code)" ($code -ne 0 -and (Holds $c $o))
        $hold = [IO.File]::Open("$c\BattleTech_Data\level10.resS", 'Open', 'Read', 'Read')
        Setup "$Root\p2" (@('--retail', $c, '--dest', $side, '--convert-to-replace') + $saved); Check "$s`, $way`: a held file stops the conversion ($code)" ($code -ne 0 -and $last -match 'finish it')
        $hold.Dispose()
        Setup "$Root\p2" (@('--retail', $c, '--dest', $side, '--convert-to-replace') + $saved); Check "$s`, $way`: the next run finishes it ($code)" ($code -eq 0 -and (Holds $c $v2) -and -not (Test-Path "$c\BattleTech_Data\level10"))
        Check "$s`, $way`: the player's files moved along" ((Test-Path "$c\Mods\Mine\a.json") -and (Test-Path "$c\my.cfg") -and (Test-Path "$c\notes.txt") -and (Test-Path "$c\Original mods\Mods\MyMod\mod.json"))
        Check "$s`, $way`: the old folder is gone" (-not (Test-Path $side))
        Check "$s`, $way`: the pack's link is there to be remade" ((Test-Path "$c\.mod-link.json") -and $(if ($way -eq 'here') { (Get-Item "$c\Mods\MyMod" -Force).LinkType -eq 'Junction' } else { (Get-Content -Raw "$c\.mod-link.json") -match 'incomplete' }))
        Setup "$Root\p2" (@('--dest', $c) + $saved); Check "$s`, $way`: an update finds nothing to do ($code)" ($code -eq 0 -and $last -match '0 old file')
    }
    Setup "$Root\p2" @('--dest', $g, '--saved-root', "$Root\none"); Check "$s`: another user's PC has no proof, and is told ($code)" ($code -ne 0 -and $last -match 'another user or device')
}
if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
