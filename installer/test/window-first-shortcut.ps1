# Installs through the Windows launcher's window, driven by messages on a hidden desktop by first-shortcut.ps1: the desktop shortcut
# question after a first install (Yes, then No on another first install), and none after an update. Pictures go to <Root>\shots.
param([string]$Root, [string]$Log)
$ErrorActionPreference = 'Stop'
$script:fail = 0
function Say([string]$s) { Add-Content -LiteralPath $Log $s }
function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
. (Join-Path $PSScriptRoot 'win.ps1')
New-Item -ItemType Directory -Force "$Root\shots" | Out-Null
$steam = "$Root\game\steam"; $dest = "$Root\game\BATTLETECH-UCU-U7"; $lnk = "$Root\desktop\BattleTech UCU.lnk"; $ini = "$Root\profile\BattleTechUCU-U7\launcher.ini"
function Kids($w) { [Win]::Children($w) | Where-Object { [Win]::Visible($_) } }
function Texts($w) { (Kids $w | ForEach-Object { [Win]::Text($_) }) -join "`n" }
function Button([string]$like, $w = $top) { Kids $w | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
function Ready([string]$like) { if (-not (WaitFor { $b = Button $like; $b -and [Win]::IsWindowEnabled($b) } 60)) { [Win]::Shot($top, "$Root\shots\stuck.png"); throw "$like never came" }; Button $like }
function Question { [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -eq '#32770' } | Select-Object -First 1 }
function Quit { Stop-Process -Id $wp -Force; $null = WaitFor { -not (Get-Process -Id $wp -ErrorAction SilentlyContinue) } 10 }
# The installer beside its package, through step 1 and 2; the install itself has started when it returns.
function Install([int]$package, [string]$button) {
    $script:wp = [Win]::Start("$Root\pkg$package\setup.exe", "--no-detect --backup-root `"$Root\no-steam`" --official-mods-source `"$Root\list`"", "$Root\pkg$package")
    if (-not (WaitFor { $script:top = [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -like 'WindowsForms10.Window*' } | Select-Object -First 1; $script:top } 40)) { throw 'no window' }
    Start-Sleep 2
    [Win]::SetText((Kids $top | Where-Object { [Win]::Class($_) -like '*EDIT*' } | Select-Object -First 1), $steam)
    [Win]::Click((Ready '*Next*')); [Win]::Click((Ready $button))
}
function Finished { WaitFor { (Test-Path $ini) -and (Get-Content $ini) -contains "Install=$dest" -and -not (Test-Path "$dest\.btu6-updating") } 60 }

Install 1 'Install'
Check 'first install: the question comes' ((WaitFor { $script:q = Question; $script:q } 90) -and (Texts $q) -match 'Create a shortcut to the launcher on your desktop\?')
Start-Sleep 3; [Win]::Shot($q, "$Root\shots\question.png"); [Win]::Shot($top, "$Root\shots\behind.png")
Check '  nothing on the desktop before the answer' (-not (Test-Path $lnk))
[Win]::Click((Button '*Yes' $q))
Check '  Yes makes the shortcut' (WaitFor { Test-Path $lnk } 15)
$s = (New-Object -ComObject WScript.Shell).CreateShortcut($lnk)
Check "  it opens the install's launcher: $($s.TargetPath)" ($s.TargetPath -eq "$dest\BattleTech UCU Launcher.exe" -and (Test-Path $s.TargetPath) -and $s.WorkingDirectory -eq $dest)
Check '  and no further box' (-not (WaitFor { Question } 4)); Quit

Remove-Item $lnk
Install 2 'Update'
$null = WaitFor { $script:n = Button 'Release notes'; $script:n -and (Button 'Cancel') } 30
[Win]::Shot($top, "$Root\shots\updating.png"); if ($n) { [Win]::Click($n) }
Check 'while it updates, Release notes opens the website''s changelog' ((WaitFor { Test-Path "$Root\opened.txt" } 5) -and [IO.File]::ReadAllText("$Root\opened.txt") -match '^https://btucu\.org/changelog/(#\d\S*)?$' -and [bool](Button 'Cancel'))
Check 'an update runs to its end' (WaitFor { [IO.File]::ReadAllText("$dest\BattleTech_Data\three.bin")[0] -eq '2' -and -not (Button 'Cancel') -and -not (Test-Path "$dest\.btu6-updating") } 90)
Check '  without the question, and no shortcut' (-not (WaitFor { Question } 8) -and -not (Test-Path $lnk))
[Win]::Shot($top, "$Root\shots\after-update.png"); Quit

Remove-Item $dest, "$Root\profile\*" -Recurse -Force
Install 1 'Install'
Check 'another first install: the question comes' (WaitFor { $script:q = Question; $script:q } 90)
[Win]::Click((Button '*No' $q)); Start-Sleep 2
Check '  No makes nothing, and the install is remembered' (-not (Question) -and -not (Test-Path $lnk) -and (Finished))
Quit
if ($script:fail) { exit 1 } else { exit 0 }
