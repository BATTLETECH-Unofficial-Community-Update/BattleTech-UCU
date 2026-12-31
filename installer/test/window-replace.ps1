# Drives the launcher window through replacing the original, a mod pack update, files the store put back, going back, and moving a
# side-by-side install in. Started by replace-window.ps1 on a hidden desktop. Pictures go to <Root>\shots.
param([string]$Root, [string]$Original, [string]$Player, [string]$Log)
$ErrorActionPreference = 'Stop'
$script:fail = 0
function Say([string]$s) { Add-Content -LiteralPath $Log $s }
function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { if ($script:top) { Say "     $((Texts) -replace '\s+', ' ')"; Shot 'stopped' }; Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
. (Join-Path $PSScriptRoot 'win.ps1')
New-Item -ItemType Directory -Force "$Root\shots" | Out-Null
$ini = "$Root\profile\BattleTechUCU-U7\launcher.ini"; $quiet = "--no-detect --steam-root `"$Root\none`" --backup-root `"$Root\none`""
function Ini([string]$install, [string]$retail) { Remove-Item "$Root\profile\BattleTechUCU-U7" -Recurse -Force -ErrorAction SilentlyContinue; New-Item -ItemType Directory -Force (Split-Path $ini) | Out-Null; [IO.File]::WriteAllText($ini, "Install=$install`r`nRetailFolder=$retail`r`nCheckOnStart=0`r`n") }
function Main { [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -like 'WindowsForms10.Window*' -and [Win]::Visible($_) } | Select-Object -First 1 }
function Open([string]$exe) {
    $script:wp = [Win]::Start($exe, $quiet, (Split-Path $exe))
    if (-not (WaitFor { $script:top = Main; $script:top } 40)) { throw 'no window' }
    Start-Sleep 2
}
function Kids { [Win]::Children($top) | Where-Object { [Win]::Visible($_) } }
function Texts { (Kids | ForEach-Object { [Win]::Text($_) }) -join "`n" }
function Button([string]$like) { Kids | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
function On([string]$like) { $b = Button $like; [bool]($b -and [Win]::IsWindowEnabled($b)) }
function Press([string]$like) { if (-not (WaitFor { On $like } 40)) { throw "$like can't be pressed" }; [Win]::Click((Button $like)); Start-Sleep -Milliseconds 700 }
function Edit([string]$text) { [Win]::SetText((Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' } | Select-Object -First 1), $text) }
function Shot([string]$name, $w = $top) { [Win]::Shot($w, "$Root\shots\$name.png") }
function Tab([int]$i) { [Win]::Tab((Kids | Where-Object { [Win]::Class($_) -like '*SysTabControl32*' } | Select-Object -First 1), $i); Start-Sleep -Milliseconds 700 }
function Quit { Stop-Process -Id $wp -Force -ErrorAction SilentlyContinue; Start-Sleep -Milliseconds 700 }
function Asked { [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -eq '#32770' -and [Win]::Visible($_) } | Select-Object -First 1 }
function Answer([string]$like, [string]$shot = '') {
    if (-not (WaitFor { $script:box = Asked; $script:box } 60)) { throw "no question for $like" }
    Start-Sleep -Milliseconds 300
    $t = ([Win]::Children($box) | ForEach-Object { [Win]::Text($_) }) -join ' '
    if ($shot) { Shot $shot $box }
    [Win]::Click(([Win]::Children($box) | Where-Object { [Win]::Text($_) -like $like } | Select-Object -First 1)); Start-Sleep -Milliseconds 700
    $t -replace '\s+', ' '
}
function Sha([string]$p) { (Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash }
function Tree([string]$d) { (Get-ChildItem -LiteralPath $d -Recurse -File -Force | Sort-Object FullName | ForEach-Object { $_.FullName.Substring($d.Length) + ' ' + (Sha $_.FullName) }) -join "`n" }
function Holds([string]$d) { -not (Get-ChildItem -LiteralPath $Player -Recurse -File | Where-Object { $f = "$d\" + $_.FullName.Substring($Player.Length + 1); -not (Test-Path -LiteralPath $f) -or (Sha $f) -ne (Sha $_.FullName) }) }
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null; [IO.File]::WriteAllText($path, $text) }
function Game([string]$name) { $g = "$Root\i\$name"; Copy-Item -Recurse $Original $g; Put "$g\Mods\MyMod\mod.json" '{"Name":"MyMod"}'; Put "$g\Mods\ModTek\lib\ModTek.Preloader.dll" 'x'; Put "$g\winhttp.dll" 'the pack''s loader'; Put "$g\notes.txt" 'mine'; $g }
function ToStep2([string]$game) { Edit $game; Press '*Next*'; if (-not (WaitFor { Button '*Install*' } 40)) { throw 'no step 2' } }

# 1. The choice: Preserve by default, Replace asks first, and Cancel changes nothing.
$g = Game 'game'; $was = Tree $g
Open "$Root\pkg\setup.exe"; ToStep2 $g; Start-Sleep 1; Shot '1-preserve'
Check 'step 2 offers both, Preserve chosen, with its own folder' ((Button 'Preserve*') -and (Button 'Replace my*') -and (Texts) -match 'UCU folder' -and (Texts) -notmatch 'less than keeping both')
[Win]::Click((Button 'Replace my*')); if (-not (WaitFor { On 'Replace...' } 40)) { throw 'Replace... stays off' }
Shot '2-replace'
Check 'Replace names the folder and the space, and hides the UCU folder' ((Texts) -match [regex]::Escape($g) -and (Texts) -match 'less than keeping both' -and (Texts) -notmatch 'UCU folder')
Press 'Replace...'; $q = Answer '*Cancel' '3-confirm'
Check "it asks: $q" ($q -match 'Replace the original' -and $q -match "can't be undone here" -and $q -match 'saves, mods and other files are kept')
Check '  Cancel changes nothing' ((Tree $g) -eq $was -and -not (Get-ChildItem "$Root\i" -Directory | Where-Object Name -ne 'game'))
[Win]::Click((Button 'Preserve*')); Start-Sleep 1
Check '  Preserve again shows its folder' ((Texts) -match 'UCU folder' -and (On '*Install*'))
[Win]::Click((Button 'Replace my*')); Press 'Replace...'; $null = Answer 'OK'
$q = Answer '*No'; Check "it offers the shortcut as for any new install: $($q.Substring(0, 60))" ($q -match 'shortcut')
if (-not (WaitFor { Button 'No external mod pack*' } 30)) { throw 'no mod pack step' }
Start-Sleep 1; Shot '4-pack'
Check 'UCU replaced the original' ((Holds $g) -and -not (Test-Path "$g\BattleTech_Data\level10") -and (Test-Path "$g\notes.txt") -and (Test-Path "$g\BattleTechLauncher.exe") -and (Sha "$g\winhttp.dll") -eq (Sha "$Player\ModSupport\winhttp.dll"))
Check "the pack step has the original's own mods filled in" ((Kids | ForEach-Object { [Win]::Text($_) }) -contains "$g\Original mods")
[Win]::Click((Button 'No external mod pack*')); Press 'Continue'; Start-Sleep 1; Shot '5-home'
Check 'Home is ready to play from there' ((On 'Play*') -and (Texts) -match [regex]::Escape($g))
Quit

# 2. A mod pack update from the Mods tab, finished from Home.
Open "$g\BattleTechLauncher.exe"; Tab 1; Shot '6-mods'; Press 'Prepare for a mod pack update'; Start-Sleep 1; Shot '7-prepared'
Check 'prepared: Home says so, and Play is off' ((Texts) -match 'Ready for a mod pack update' -and -not (On 'Play*') -and (Sha "$g\BattleTech.exe") -eq (Sha "$Original\BattleTech.exe") -and (Test-Path "$g\Mods\MyMod\mod.json") -and (Get-Content "$g\winhttp.dll") -eq "the pack's loader")
Press 'Finish the mod pack update'
$back = WaitFor { (Holds $g) -and (Sha "$g\winhttp.dll") -eq (Sha "$Player\ModSupport\winhttp.dll") -and (Test-Path "$g\Original mods\Mods\MyMod\mod.json") } 20; Start-Sleep 3; Shot '8-finished'
Check "finished: UCU is back, and its files were checked: $((Texts) -replace '\s+', ' ')" ($back -and (Texts) -match 'passed the file check')
Quit

# 3. The store put the original back: Home says so; Replace again goes to step 2; Go back leaves the store's files and opens the store.
Copy-Item -Recurse -Force "$Original\*" $g
$copy = "$Root\i\again"; Copy-Item -Recurse $g $copy
Open "$g\BattleTech UCU Launcher.exe"; Shot '9-restored'
Check 'restored: Home says so, Play is off, both ways out are there' ((Texts) -match 'has put the original' -and -not (On 'Play*') -and (On 'Replace it again*') -and (On 'Go back to the original*'))
Press 'Go back to the original*'; $null = Answer '*Cancel' '10-goback'; Check '  Cancel changes nothing' (Test-Path "$g\.ucu-replace.json")
Press 'Go back to the original*'; $null = Answer 'OK'; $q = Answer 'OK'
$gone = WaitFor { -not (Test-Path "$g\BattleTech UCU Launcher.exe") -and (Test-Path "$Root\steam-opened.txt") } 40
Check "gone back: the original is whole, the player's mods are home, the store opened: $q" ($gone -and (Sha "$g\BattleTech.exe") -eq (Sha "$Original\BattleTech.exe") -and (Test-Path "$g\BattleTech_Data\level10") -and (Test-Path "$g\Mods\MyMod\mod.json") -and -not (Test-Path "$g\own.bin") -and -not (Test-Path "$g\.ucu-original") -and (Get-Content "$g\winhttp.dll") -eq "the pack's loader")
Start-Sleep 1; Stop-Process -Id $wp -Force -ErrorAction SilentlyContinue

Ini $copy $copy; Open "$Root\pkg\setup.exe"
Press 'Cancel'; Press 'Replace it again*'
Press '*Next*'; if (-not (WaitFor { On 'Replace...' } 40)) { throw 'Replace again does not lead to Replace...' }
Shot '11-again'; Press 'Replace...'; $null = Answer 'OK'
$done = WaitFor { (Holds $copy) -and -not (Test-Path "$copy\BattleTech_Data\level10") } 40
Check 'and UCU replaces the restored original again' $done
Start-Sleep 2; Quit

# 4. A side-by-side install moves in from Tools; the original's launcher copy is the package's here.
$h = Game 'conv'; $side = "$Root\i\side"
$p = Start-Process "$Root\pkg\setup.exe" -ArgumentList "--retail `"$h`" --dest `"$side`" --no-mods --official-mods none --steam-root `"$Root\none`" --backup-root `"$Root\none`"" -PassThru -Wait
if ($p.ExitCode) { throw "the side install failed ($($p.ExitCode))" }
Put "$side\Mods\Mine\a.json" '{}'
Ini $side $h; Open "$Root\pkg\setup.exe"
if (-not (WaitFor { Kids | Where-Object { [Win]::Class($_) -like '*SysTabControl32*' } } 5)) { Press 'Cancel' }
Tab 4; Start-Sleep 1; Shot '12-tools'
Press 'Replace my original BATTLETECH...'; $q = Answer '*Cancel' '13-convert'
Check "Tools asks with both folders named: $q" ($q -match [regex]::Escape($side) -and $q -match [regex]::Escape($h))
Start-Sleep 1; Check '  Cancel changes nothing and says so' ((Holds $side) -and (Test-Path "$h\BattleTech_Data\level10") -and (Texts) -match 'Nothing was changed')
Press 'Replace my original BATTLETECH...'; $null = Answer 'OK'
$done = WaitFor { (Holds $h) -and -not (Test-Path $side) } 40; Start-Sleep 2; Shot '14-converted'
Check 'the install moved in, with its mods' ($done -and (Test-Path "$h\Mods\Mine\a.json") -and -not (Test-Path "$h\BattleTech_Data\level10") -and (Test-Path "$h\Original mods\Mods\MyMod\mod.json"))
Check '  Home shows it there, ready to play' ((Texts) -match [regex]::Escape($h) -and (On 'Play*'))
Check '  the settings name it' ((Get-Content $ini -Raw) -match [regex]::Escape("Install=$h"))
Quit
if ($script:fail) { exit 1 } else { exit 0 }
