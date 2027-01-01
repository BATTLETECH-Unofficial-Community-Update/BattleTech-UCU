# The launcher installs and updates UCU 3.x only; it replaces an existing UCU 2.x install in the same folder only with the
# player's agreement, manages a 3.x install when both exist, and leaves the 2.x uninstall as the only way to remove a 2.x
# folder. On synthetic folders under -Root: small 2.x and 3.x players packed from random bytes, a synthetic BATTLETECH, and
# installer builds whose settings live under -Root, so the user's own launcher.ini, installs and shortcuts are neither read nor
# written.
#   NEITHER     3.x installs in its default folder when no 2.x exists
#   TWO ONLY    a new 2.x install is refused; --line 2 updates an existing 2.x install; 3.x over 2.x needs --over-2x (and the refusal
#               names it); nothing changes without it
#   OVER        --over-2x turns a 2.x folder into 3.x: 2.x's files and loader gone; own mods, a linked pack and saves kept; a run that
#               failed halfway is finished as 3.x; the room 2.x's files give back is counted, linked BATTLETECH files aren't
#   BOTH        a 3.x install and a separate 2.x install: uninstalling 2.x leaves 3.x alone
#   UNINSTALL   2.x goes and what is the player's stays; a pack's own install, BATTLETECH and a 3.x install are as they were
#   WINDOW      the window offers 2.x -> 3.x with one confirmation, declines cleanly, manages 3.x when both exist, and uninstalls
#               a leftover 2.x only after its question (window-lines.ps1, on a hidden desktop of its own)
# -Root under EVID (an exe in tools/ can't write on this workstation).
param([Parameter(Mandatory)][string]$Root, [switch]$NoWindow)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root)
$gate = Split-Path $PSScriptRoot
. (Join-Path $PSScriptRoot 'synth.ps1')
New-Item -ItemType Directory -Force "$Root\no-steam", "$Root\profile", "$Root\src", "$Root\i" | Out-Null
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Rand([string]$path, [int]$size, [int]$seed) {
    $b = New-Object byte[] $size; (New-Object Random $seed).NextBytes($b)
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [IO.File]::WriteAllBytes($path, $b)
}
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null; [IO.File]::WriteAllText($path, $text) }
function Tree([string]$d) {
    if (-not (Test-Path -LiteralPath $d)) { return 'absent' }
    (Get-ChildItem -LiteralPath $d -Recurse -File -Force | Sort-Object FullName | ForEach-Object { $_.FullName.Substring($d.Length) + ' ' + $_.Length + ' ' + (Get-FileHash -LiteralPath $_.FullName).Hash.Substring(0, 16) }) -join "`n"
}

# The build under test, with its settings under -Root and no network.
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"
New-Item -ItemType Directory -Force "$Root\mod-link" | Out-Null; Copy-Item (Join-Path (Split-Path $gate) 'mod-link\link-mods.ps1'), (Join-Path (Split-Path $gate) 'mod-link\link-mods.sh') "$Root\mod-link\"
foreach ($s in 'Launcher.cs', 'Unlock.cs') {
    $f = "$Root\src\src\$s"; $t = [IO.File]::ReadAllText($f)
    $n = $t.Replace('Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)', "@`"$Root\profile`"")
    if ($n -eq $t) { throw "the settings folder wasn't found in $s" }
    [IO.File]::WriteAllText($f, $n)
}
$f = "$Root\src\src\Remote.cs"; $t = [IO.File]::ReadAllText($f); $n = $t -replace 'DefaultSource = "[^"]+"', 'DefaultSource = "http://127.0.0.1:9/none.json"'
if ($n -eq $t) { throw 'DefaultSource not found' }
[IO.File]::WriteAllText($f, $n)
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }
$bin = "$Root\src\bin"; $setup = "$bin\BattleTechUCUSetup.exe"

$n = 0
function New-Stub([string]$path, [string]$version) {
    $script:n++
    Add-Type -OutputAssembly $path -OutputType ConsoleApplication -TypeDefinition ('using System.Reflection; [assembly: AssemblyFileVersion("{0}")] [assembly: AssemblyVersion("1.0.0.0")] public static class Stub{1} {{ public static void Main() {{ }} }}' -f $version, $script:n)
}
New-SynthInstalls "$Root\game"
$steam = "$Root\game\steam"
New-Stub "$Root\retail.exe" '2018.4.2.14089'; New-Stub "$Root\u6.exe" '6000.6.9.9192'; New-Stub "$Root\u7.exe" '7000.0.1.1'

# 2.x: code in BattleTech_Data\Managed, a Doorstop loader. 3.x: code in Managed beside the player, BattleHinge and UCU's ModTek.
$p2 = "$Root\p2"; $p3 = "$Root\p3"
foreach ($p in $p2, $p3) {
    New-Item -ItemType Directory -Force "$p\BattleTech_Data" | Out-Null
    Copy-Item "$steam\BattleTech_Data\resources.assets" "$p\BattleTech_Data\"
    Put "$p\steam_appid.txt" '637090'
    Rand "$p\BattleTech_Data\both.bin" 700000 40
}
Copy-Item "$Root\u6.exe" "$p2\BattleTech.exe"; Copy-Item "$Root\u7.exe" "$p3\BattleTech.exe"
# The pack refuses an unsigned exe in a Unity 7 player unless the retail install holds the same file, so this one does.
New-Item -ItemType Directory "$steam\stub" | Out-Null; Copy-Item "$Root\u7.exe" "$steam\stub\BattleTech.exe"
Copy-Item "$steam\BattleTech_Data\sharedassets0.assets" "$p2\BattleTech_Data\"      # BATTLETECH's own, only in 2.x: may be a hard link
Rand "$p2\BattleTech_Data\Managed\Assembly-CSharp.dll" 400000 41; Rand "$p2\BattleTech_Data\two.bin" 3000000 42; Rand "$p2\MonoBleedingEdge\mono.dll" 200000 43
Rand "$p2\ModSupport\winhttp.dll" 1200 31; Rand "$p2\ModSupport\BattleTechPortBootstrap.dll" 900 32; Put "$p2\ModSupport\doorstop_config.ini" "target_assembly=BattleTechPortBootstrap.dll`r`n"
Rand "$p3\Managed\Assembly-CSharp.dll" 410000 51; Rand "$p3\BattleTech_Data\three.bin" 1500000 52; Rand "$p3\CoreCLR\coreclr.dll" 300000 53
Rand "$p3\ModSupport\winhttp.dll" 1300 61; Put "$p3\ModSupport\battlehinge_config.ini" "enabled=true`r`n"
Rand "$p3\ModSupport\ModTek\lib\ModTek.Preloader.dll" 2000 62; Put "$p3\ModSupport\ModTek\mod.json" '{"Name":"ModTek"}'
foreach ($x in 2, 3) {
    $o = & "$bin\ReleasePack.exe" --player "$Root\p$x" --retail $steam --key "$Root\key.txt" --out "$Root\pkg$x" 2>&1
    if ($LASTEXITCODE -ne 0) { $o; throw "pack $x failed" }
    Copy-Item $setup "$Root\pkg$x\setup.exe"        # the same 3.x launcher installs either package's player, only 3.x by default
}
$ErrorActionPreference = 'Continue'   # the installer reports on stderr; exit codes are checked
function Run([int]$line, [string]$dest, [string[]]$more = @(), [string]$pkg = "") {
    $a = @(); if ($line -ne 0) { $a += '--line', $line }
    if (-not $pkg) { $pkg = if ($line -eq 2) { "$Root\pkg2" } else { "$Root\pkg3" } }
    $lines = & "$pkg\setup.exe" @a --retail $steam --dest $dest --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" @more 2>&1 | ForEach-Object { "$_" }
    $script:code = $LASTEXITCODE; $script:out = ($lines -join ' ')
}
function Verify([string]$d) { & $setup --verify $d *> $null; $LASTEXITCODE -eq 0 }
$setupAsm = [Reflection.Assembly]::LoadFrom($setup)
function LineOf([string]$d) { [ReleaseGate.Lines]::Of($d) }
function Uninstall([string]$d, [string[]]$more = @()) { $script:out = (& $setup --uninstall $d @more 2>&1 | ForEach-Object { "$_" }) -join ' '; $script:code = $LASTEXITCODE }
function Left([string]$d) { if (Test-Path $d) { (Get-ChildItem $d -Recurse -Force | Where-Object { -not $_.PSIsContainer -or $_.LinkType } | ForEach-Object { $_.FullName.Substring($d.Length + 1) } | Sort-Object) -join ',' } else { 'absent' } }
# Every file of a player is in the install, byte for byte; what else the install holds is returned.
function Extra([string]$d, [string]$player) {
    $have = @{}; Get-ChildItem -LiteralPath $d -Recurse -File -Force | Where-Object { $_.FullName -notmatch '\\Mods\\' } | ForEach-Object { $have[$_.FullName.Substring($d.Length + 1)] = $true }
    foreach ($f in Get-ChildItem $player -Recurse -File) {
        $rel = $f.FullName.Substring($player.Length + 1)
        if (-not $have[$rel]) { "missing $rel"; continue }
        if ((Get-FileHash -LiteralPath "$d\$rel").Hash -ne (Get-FileHash -LiteralPath $f.FullName).Hash) { "differs $rel" }
        $have.Remove($rel)
    }
    $have.Keys | Sort-Object
}
# An existing UCU 2.x install, made the way the old installer left it: its player files, its record from its release's manifest,
# the manifest itself, and the Doorstop loader it placed beside the game (those loader files are not in the record).
function Record([string]$d, [string]$manifest) {
    $lines = Get-Content -LiteralPath $manifest | Where-Object { $_ -and ($_ -notlike '#*') } | ForEach-Object {
        $c = $_ -split "`t"
        $f = Join-Path $d ($c[0] -replace '/', '\')
        if (Test-Path -LiteralPath $f -PathType Leaf) {
            $it = Get-Item -LiteralPath $f
            $sha = (Get-FileHash -Algorithm SHA256 -LiteralPath $f).Hash.ToLowerInvariant()
            "$($c[0])`t$($it.Length)`t$sha`t$($it.LastWriteTimeUtc.Ticks)"
        }
    }
    [IO.File]::WriteAllLines("$d\.btu6-install.tsv", [string[]]$lines)
}
function MakeTwo([string]$d, [string]$player = "$Root\p2") {
    if (Test-Path -LiteralPath $d) { Remove-Item -Recurse -Force -LiteralPath $d }
    New-Item -ItemType Directory -Force $d | Out-Null
    Copy-Item -Recurse -Force "$player\*" $d
    Copy-Item "$Root\pkg2\ucu-manifest.tsv" "$d\ucu-manifest.tsv"
    Record $d "$Root\pkg2\ucu-manifest.tsv"
    foreach ($f in 'winhttp.dll', 'BattleTechPortBootstrap.dll', 'doorstop_config.ini') {
        if (Test-Path -LiteralPath "$player\ModSupport\$f") { Copy-Item "$player\ModSupport\$f" $d -Force }
    }
    return $d
}
$gameBefore = Tree $steam

'--- NEITHER'
$three = "$Root\i\three"
Run 3 $three @('--no-mods')
Check "3.x installs when no 2.x exists (exit $code)" ($code -eq 0 -and (Verify $three) -and (LineOf $three) -eq 3); if ($code) { $out }
$defDest = $setupAsm.GetType('ReleaseGate.SetupForm').GetMethod('DefaultDest').Invoke($null, [object[]]@([string]$steam))
Check "its default folder is UCU 3.x's: $defDest" ($defDest -eq "$Root\game\BATTLETECH-UCU")
Put "$Root\game\BATTLETECH-UCU-U7\Managed\Assembly-CSharp.dll" 'x'
function DefDest { $setupAsm.GetType('ReleaseGate.SetupForm').GetMethod('DefaultDest').Invoke($null, [object[]]@([string]$steam)) }
Check 'a 3.x install from before the rename stays the default' ((DefDest) -eq "$Root\game\BATTLETECH-UCU-U7")
Put "$Root\game\BATTLETECH-UCU\Managed\Assembly-CSharp.dll" 'x'
Check '  until one is in the new folder' ((DefDest) -eq "$Root\game\BATTLETECH-UCU")
Remove-Item -Recurse -Force "$Root\game\BATTLETECH-UCU-U7", "$Root\game\BATTLETECH-UCU"
$t3 = Tree $three
Run 0 $three @('--no-mods')
Check "without --line it updates the 3.x install (exit $code)" ($code -eq 0 -and (Verify $three)); if ($code) { $out }
Check 'and leaves the folder byte for byte as it was' ((Tree $three) -eq $t3)

'--- TWO ONLY'
$n2 = "$Root\i\new-two"
Run 2 $n2 @('--no-mods')
Check "a new 2.x install is refused, nothing written (exit $code): $out" ($code -eq 1 -and -not (Test-Path $n2) -and $out -match "can't be installed")
$two = MakeTwo "$Root\i\two"
Check "an existing 2.x install is read as 2.x ($(LineOf $two))" ((LineOf $two) -eq 2 -and (Test-Path "$two\BattleTech_Data\Managed\Assembly-CSharp.dll"))
$t2 = Tree $two
Run 3 $two @('--no-mods')
Check "3.x onto a 2.x folder without --over-2x is refused, names it, unchanged (exit $code)" ($code -eq 1 -and $out -match '--over-2x' -and (Tree $two) -eq $t2); if (-not $code) { $out }
Run 2 $three @('--no-mods')
Check "2.x onto a 3.x folder: refused, unchanged (exit $code)" ($code -eq 1 -and $out -match "can't be installed over it" -and (Tree $three) -eq $t3)
Run 2 $three @('--no-mods', '--over-2x')
Check "2.x onto a 3.x folder with --over-2x: still refused (exit $code)" ($code -eq 1 -and (Tree $three) -eq $t3)
Run 2 $two @('--mods')
Check "2.x updates its own existing folder (exit $code)" ($code -eq 0 -and (Verify $two)); if ($code) { $out }
Check '  and stays a 2.x install' ((LineOf $two) -eq 2)

# A lived-in 2.x folder: mod support on, the player's own mod, a linked pack, ModTek's cache, saves, a file of theirs, the launcher.
$pack = "$Root\pack"
Rand "$pack\Mods\ModTek\lib\ModTek.Preloader.dll" 2500 70; Rand "$pack\Mods\PackMod\p.dll" 5000 71; Put "$pack\Mods\PackMod\mod.json" '{}'; Put "$pack\Mods\loose.txt" 'pack'
$packBefore = Tree $pack
function Lived([string]$name, [bool]$copied = $false) {
    $d = "$Root\i\$name"
    MakeTwo $d | Out-Null
    Put "$d\Mods\MyMod\mod.json" '{"Name":"MyMod"}'; Put "$d\Mods\.modtek\Cache\c.json" '{}'; Put "$d\BTASaves\s.sav" 'save'; Put "$d\notes.txt" 'mine'
    if ($copied) { Copy-Item -Recurse "$pack\Mods\PackMod" "$d\Mods\PackMod"; (Get-Item "$d\Mods\PackMod\p.dll").IsReadOnly = $true; Copy-Item "$pack\Mods\loose.txt" "$d\Mods\" }
    else { New-Item -ItemType Junction -Path "$d\Mods\PackMod" -Target "$pack\Mods\PackMod" | Out-Null }
    Put "$d\.mod-link.json" ('{"source":"' + $pack.Replace('\', '\\') + '","mode":"' + $(if ($copied) { 'copy' } else { 'junction' }) + '"}')
    Copy-Item $setup "$d\BattleTech UCU Launcher.exe"
    $d
}

'--- COMBAT SAVES'
$saver = "$Root\i\saver"; $mark = "$saver\Mods\.port\bta-combat-saves"
Run 3 $saver @('--mods')
Check "in-mission saves are on after an install with mod support (exit $code)" ($code -eq 0 -and (Test-Path "$mark.on"))
Check 'and not in an install without it' (-not (Test-Path "$three\Mods\.port\bta-combat-saves.on"))
[void][ReleaseGate.Launcher]::SetCombatSavesEnabled($saver, $false)
Run 3 $saver @('--mods')
Check "unticked: running the install again leaves them off (exit $code)" ($code -eq 0 -and -not (Test-Path "$mark.on") -and (Test-Path "$mark.off"))
[void][ReleaseGate.Launcher]::SetCombatSavesEnabled($saver, $true)
Check 'ticked again: on, the off choice gone' ((Test-Path "$mark.on") -and -not (Test-Path "$mark.off"))

'--- DEFAULT FOLDER'
$own = MakeTwo "$Root\game\BATTLETECH-UCU"; Put "$own\BTASaves\s.sav" 'save'
$out = (& "$Root\pkg3\setup.exe" --retail $steam --no-mods --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" 2>&1 | ForEach-Object { "$_" }) -join ' '; $code = $LASTEXITCODE
Check "with no --dest, 3.x replaces a 2.x install in the default folder and says so (exit $code)" ($code -eq 0 -and $out -match 'UCU 2\.x in .* is replaced' -and (LineOf $own) -eq 3 -and (Verify $own) -and (Get-Content "$own\BTASaves\s.sav") -eq 'save'); if ($code) { $out }
Remove-Item -Recurse -Force $own; Remove-Item -Recurse -Force "$Root\profile\*"

'--- OVER'
$over = Lived 'over'
Check "a lived-in 2.x folder is ready, its loader in place" ((LineOf $over) -eq 2 -and (Test-Path "$over\BattleTechPortBootstrap.dll"))
Put "$Root\profile\BattleTechUCU\launcher.ini" "Install=$over`r`nGraphicsApi=d3d11`r`n"
Put "$over\Mods\ModTek\lib\mine.dll" 'own'      # a ModTek the player installed
Run 3 $over @('--mods', '--over-2x')
Check "3.x installs over it (exit $code)" ($code -eq 0 -and (LineOf $over) -eq 3 -and (Verify $over)); if ($code) { $out }
$left = @(Extra $over $p3)
Check "  it holds 3.x and no file of 2.x's: $($left -join ', ')" (-not ($left | Where-Object { $_ -match '^(missing|differs)|two\.bin|sharedassets0|mono|Bootstrap|doorstop|ucu-manifest\.tsv|btu6-updating' }))
Check '  the loader beside the game is 3.x''s' ((Get-FileHash "$over\winhttp.dll").Hash -eq (Get-FileHash "$p3\ModSupport\winhttp.dll").Hash)
Check '  own mod, pack link, saves and own file stay; ModTek''s 2.x cache is gone' ((Test-Path "$over\Mods\MyMod\mod.json") -and (Get-Item "$over\Mods\PackMod").LinkType -eq 'Junction' -and (Get-Content "$over\BTASaves\s.sav") -eq 'save' -and (Test-Path "$over\notes.txt") -and -not (Test-Path "$over\Mods\.modtek"))
Check '  the player''s own ModTek is kept aside' ((Get-Content "$over\ModTek from UCU 2.x\lib\mine.dll") -eq 'own')
Check '  the pack is as it was' ((Tree $pack) -eq $packBefore)
Check '  2.x''s settings no longer name the folder, and keep the rest' ((Get-Content "$Root\profile\BattleTechUCU\launcher.ini") -join '|' -eq 'GraphicsApi=d3d11')
Check '  the launcher in the folder is this 3.x one (old shortcuts keep working)' ((Get-FileHash "$over\BattleTech UCU Launcher.exe").Hash -eq (Get-FileHash $setup).Hash)
$t = Tree $over
Run 2 $over @('--no-mods')
Check "  2.x can't go back over it (exit $code)" ($code -eq 1 -and (Tree $over) -eq $t)
Run 3 $over @('--mods')
Check "  the next 3.x update needs no choice (exit $code)" ($code -eq 0 -and (Verify $over))
$behind = Lived 'behind'; Move-Item "$behind\MonoBleedingEdge" "$Root\elsewhere3"; New-Item -ItemType Junction -Path "$behind\MonoBleedingEdge" -Target "$Root\elsewhere3" | Out-Null
Run 3 $behind @('--mods', '--over-2x')
Check "over a 2.x folder with a linked folder inside: nothing behind the link is deleted (exit $code)" ($code -eq 0 -and (Test-Path "$Root\elsewhere3\mono.dll"))

# The room: 2.x-only files count, except those that are BATTLETECH's (a hard link's removal frees nothing).
$room = Lived 'room'
# A small exe beside the package, where the installer looks for it.
Copy-Item $setup "$Root\pkg3\"; Copy-Item $setup "$Root\room-ref.dll"
Add-Type -OutputAssembly "$Root\pkg3\room.exe" -OutputType ConsoleApplication -ReferencedAssemblies "$Root\room-ref.dll" -TypeDefinition @'
using ReleaseGate;
public static class Room { public static void Main(string[] a) {
    Lines.Use(3); Lines.Over2x = true;
    var p = Installer.PlanInstall(Installer.Check(a[0]), a[1]);
    System.Console.WriteLine(p.Reclaim + " " + p.Space + " " + string.Join(",", p.Gone)); } }
'@
$plan = & "$Root\pkg3\room.exe" $steam $room
function ManifestMap([string]$m) { $h = @{}; foreach ($l in Get-Content -LiteralPath $m) { if (-not $l -or $l.StartsWith('#')) { continue }; $c = $l -split "`t"; if ($c.Count -eq 5) { $h[$c[0]] = $c[3] } }; $h }
$m2 = ManifestMap "$Root\pkg2\ucu-manifest.tsv"; $m3 = ManifestMap "$Root\pkg3\ucu-manifest-u7.tsv"
$rec = @{}; foreach ($l in Get-Content "$room\.btu6-install.tsv") { $c = $l -split "`t"; if ($c.Count -eq 4) { $rec[$c[0]] = [int64]$c[1] } }
$own = [int64]0; $goneExpected = @()
foreach ($k in $rec.Keys) { if (-not $m3.ContainsKey($k)) { $goneExpected += $k; if ($m2[$k] -ne 'retail') { $own += $rec[$k] } } }
Check "room given back is 2.x's own $own bytes, not BATTLETECH's file: $plan" ("$plan" -match "^$own " -and $plan -match 'sharedassets0')

# Halfway: one blob of the 3.x package damaged. The folder is an unfinished 3.x install, and the good package finishes it unasked.
$half = Lived 'half'
robocopy "$Root\pkg3" "$Root\pkg3bad" /E /NFL /NDL /NJH /NJS /NP | Out-Null
$b = Get-ChildItem "$Root\pkg3bad\data" -File | Sort-Object { [Math]::Abs($_.Length - 1500000) } | Select-Object -First 1
$x = [IO.File]::ReadAllBytes($b.FullName); $x[100000] = $x[100000] -bxor 255; [IO.File]::WriteAllBytes($b.FullName, $x)
Run 3 $half @('--mods', '--over-2x') "$Root\pkg3bad"
Check "a damaged install over 2.x: exit $code, marked as 3.x" ($code -eq 4 -and (Test-Path "$half\.btu6-updating") -and (LineOf $half) -eq 3)
Run 2 $half @('--no-mods')
Check "  2.x is refused there (exit $code)" ($code -eq 1)
Put "$half\BattleTech UCU Launcher.exe" 'an older launcher'
Put "$half\BattleTech UCU Unity 7 Launcher.exe" 'an older legacy launcher'
Run 3 $half @('--mods')
Check "  the good package finishes it (exit $code)" ($code -eq 0 -and (Verify $half) -and -not (Test-Path "$half\ucu-manifest.tsv") -and -not (Test-Path "$half\.btu6-updating") -and (Test-Path "$half\Mods\MyMod\mod.json")); if ($code) { $out }
Check '  and both old launcher copies become this one (shortcuts to them keep working)' ((Get-FileHash "$half\BattleTech UCU Launcher.exe").Hash -eq (Get-FileHash $setup).Hash -and (Get-FileHash "$half\BattleTech UCU Unity 7 Launcher.exe").Hash -eq (Get-FileHash $setup).Hash)

'--- BOTH'
$both3 = "$Root\i\both3"; Run 3 $both3 @('--no-mods')
$both2 = Lived 'both2'
Check "both installed side by side: 3.x is $(LineOf $both3), 2.x is $(LineOf $both2)" ((LineOf $both3) -eq 3 -and (LineOf $both2) -eq 2)
$tb3 = Tree $both3
Uninstall $both2
Check "uninstalling the 2.x leftover (exit $code) leaves 3.x untouched and the player's files" ($code -eq 0 -and (Tree $both3) -eq $tb3 -and (Left $both2) -eq 'BTASaves\s.sav,Mods\MyMod\mod.json,notes.txt')

'--- UNINSTALL'
$gone = Lived 'gone'; $t = Tree $gone
Put "$Root\profile\BattleTechUCU\launcher.ini" "Install=$gone`r`nWidth=1280`r`n"
Uninstall $gone @('--dry-run')
Check "dry run (exit $code) names what stays and changes nothing: $($out -replace '^.*These are preserved', 'These are preserved')" ($code -eq 0 -and $out -match 'BTASaves' -and $out -match 'MyMod' -and $out -match 'notes\.txt' -and $out -notmatch 'preserved in the folder:.*PackMod' -and (Tree $gone) -eq $t)
Uninstall $gone
Check "uninstall (exit $code) leaves only what is the player's: $(Left $gone)" ($code -eq 0 -and (Left $gone) -eq 'BTASaves\s.sav,Mods\MyMod\mod.json,notes.txt')
Check '  the linked pack is as it was' ((Tree $pack) -eq $packBefore)
Check '  the settings no longer name the folder' ((Get-Content "$Root\profile\BattleTechUCU\launcher.ini") -join '|' -eq 'Width=1280')
Uninstall $gone
Check "  a second uninstall is refused (exit $code)" ($code -eq 1 -and (Test-Path "$gone\notes.txt"))
$copied = Lived 'copied' $true
Uninstall $copied
Check "a copied pack goes too, read-only files included (exit $code): $(Left $copied)" ($code -eq 0 -and (Left $copied) -eq 'BTASaves\s.sav,Mods\MyMod\mod.json,notes.txt' -and (Tree $pack) -eq $packBefore)
$clean = MakeTwo "$Root\i\clean"
Uninstall $clean
Check "a 2.x install with nothing of the player's: the folder is gone (exit $code)" ($code -eq 0 -and -not (Test-Path $clean))
$ownmod = Lived 'ownmod' $true; Put "$ownmod\.mod-link.json" ('{"source":"' + $pack.Replace('\', '\\') + '","junction":false,"skipped":["PackMod"]}')
Uninstall $ownmod
Check "a mod the pack link skipped, because the player had it, stays (exit $code)" ($code -eq 0 -and (Test-Path "$ownmod\Mods\PackMod\p.dll"))
# A game folder that is a link: what is behind it isn't ours.
$linked = Lived 'linked'; Move-Item "$linked\MonoBleedingEdge" "$Root\elsewhere"; New-Item -ItemType Junction -Path "$linked\MonoBleedingEdge" -Target "$Root\elsewhere" | Out-Null
Uninstall $linked
Check "a folder of the install that is a link: nothing behind it is deleted (exit $code)" ((Test-Path "$Root\elsewhere\mono.dll"))
$t = Tree $three; Uninstall $three
Check "a 3.x folder: refused, unchanged (exit $code)" ($code -eq 1 -and (Tree $three) -eq $t)
Uninstall $steam
Check "BATTLETECH itself: refused (exit $code)" ($code -eq 1)
Copy-Item -Recurse $steam "$Root\copy"; Copy-Item "$Root\retail.exe" "$Root\copy\BattleTech.exe" -Force; Copy-Item "$two\.btu6-install.tsv", "$two\ucu-manifest.tsv" "$Root\copy"; $t = Tree "$Root\copy"
New-Item -ItemType Directory -Force "$Root\copy\BattleTech_Data\Managed" | Out-Null
Uninstall "$Root\copy"
Check "a BATTLETECH copy that holds our record: refused, unchanged (exit $code)" ($code -eq 1 -and (Tree "$Root\copy") -eq $t)
New-Item -ItemType Junction -Path "$Root\i\link" -Target $two | Out-Null; $t = Tree $two
Uninstall "$Root\i\link"; Check "an install reached through a link: refused (exit $code)" ($code -eq 1 -and (Tree $two) -eq $t)
# A row that points outside the folder, or climbs out of it, is never followed.
$evil = Lived 'evil'; Put "$Root\victim.txt" 'v'; Add-Content "$evil\.btu6-install.tsv" "..\..\victim.txt`t1`t1`tx"; Add-Content "$evil\.btu6-install.tsv" "$Root\victim.txt`t1`t1`tx"
# .NET Framework takes "..." and ".. " for the parent folder.
Put "$Root\i\victim.txt" 'v'; foreach ($up in '...', '....', '.. ') { Add-Content "$evil\.btu6-install.tsv" "$up\victim.txt`t1`t1`tx" }
Uninstall $evil; Check "a record row outside the folder is ignored (exit $code)" ($code -eq 0 -and (Test-Path "$Root\victim.txt") -and (Test-Path "$Root\i\victim.txt"))
# The launcher in the folder uninstalls it: its temp copy finishes after it closed.
$self = Lived 'self'; Remove-Item -Recurse "$self\BTASaves", "$self\notes.txt", "$self\Mods\MyMod"
$p = Start-Process "$self\BattleTech UCU Launcher.exe" -ArgumentList '--uninstall', "`"$self`"" -WindowStyle Hidden -PassThru -Wait
for ($i = 0; $i -lt 60 -and (Test-Path $self); $i++) { Start-Sleep -Milliseconds 500 }
Check "the launcher in the folder uninstalls it and itself (exit $($p.ExitCode)): $(Left $self)" ($p.ExitCode -eq 0 -and -not (Test-Path $self))
Check 'BATTLETECH is as it was after all of it' ((Tree $steam) -eq $gameBefore)

'--- INTEL MAC, PURE CHECKS'
$linesT = [ReleaseGate.Lines]
Check 'Intel Mac: 3.x is refused with the Apple silicon reason' (($linesT::NotHereFor(3, $true, $false, $true)) -match 'UCU 3\.x needs a Mac with Apple silicon')
Check 'Intel Mac: 2.x is not refused' ($linesT::NotHereFor(2, $true, $false, $true) -eq $null)
Check 'Intel Mac: replacing 2.x is never offered' (-not $linesT::CanOfferReplace($true, $linesT::Three, $linesT::Two))
Check 'Apple silicon: replacing 2.x is offered' ($linesT::CanOfferReplace($false, $linesT::Three, $linesT::Two))
Check 'Linux: a new 2.x install is refused' (($linesT::NotHereFor(2, $false, $true, $false)) -match 'no Linux version')

if (-not $NoWindow) {
    '--- WINDOW'
    Remove-Item "$Root\profile\*" -Recurse -Force
    $w = Lived 'window'; Remove-Item -Recurse "$w\BTASaves"
    Put "$w\.ucu-mods-off" ''
    $wo = Lived 'window-offer'; Remove-Item -Recurse "$wo\BTASaves"
    Put "$wo\.ucu-mods-off" ''
    $w3 = "$Root\i\window3"; Run 3 $w3 @('--no-mods'); Copy-Item $setup "$w3\BattleTech UCU Launcher.exe"
    . (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
    $log = "$Root\window.log"
    $exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\window-lines.ps1`" -Root `"$Root`" -Two `"$w`" -TwoOffer `"$wo`" -Three `"$w3`" -Log `"$log`"" 400
    Get-Content $log
    Check "the window legs (exit $exit)" ($exit -eq 0)
}
if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
