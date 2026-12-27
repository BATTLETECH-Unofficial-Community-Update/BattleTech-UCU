# The launcher window: manages the 3.x install when both exist and mentions the 2.x leftover for removal through the existing
# uninstall; with only 2.x it offers updating that folder to 3.x with one plain confirmation (Yes replaces, No changes nothing);
# with neither it is the 3.x flow with UCU 3.x's default folder. Driven by messages on a hidden desktop by lines.ps1. -Two is a
# lived-in 2.x install (leftover), -TwoOffer another (the replacement offer), -Three a 3.x install with its launcher copy.
# Pictures go to <Root>\shots.
param([string]$Root, [string]$Two, [string]$TwoOffer, [string]$Three, [string]$Log)
$ErrorActionPreference = 'Stop'
$script:fail = 0
function Say([string]$s) { Add-Content -LiteralPath $Log $s }
function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
. (Join-Path $PSScriptRoot 'win.ps1')
New-Item -ItemType Directory -Force "$Root\shots" | Out-Null
$steam = "$Root\game\steam"; $ini2 = "$Root\profile\BattleTechUCU\launcher.ini"; $ini3 = "$Root\profile\BattleTechUCU-U7\launcher.ini"
function Ini([string]$path, [string]$install) { New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null; [IO.File]::WriteAllText($path, "Install=$install`r`nRetailFolder=$steam`r`nCheckOnStart=0`r`n") }
function Open([string]$exe, [string]$arguments = '') {
    $script:wp = [Win]::Start($exe, "--no-detect $arguments", (Split-Path $exe))
    if (-not (WaitFor { $script:top = Main; $script:top } 40)) { throw 'no window' }
    Start-Sleep 3
}
function Main { [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -like 'WindowsForms10.Window*' } | Select-Object -First 1 }
function Kids { [Win]::Children($top) }
function Texts { (Kids | Where-Object { [Win]::Visible($_) } | ForEach-Object { [Win]::Text($_) }) -join "`n" }
function Button([string]$like) { Kids | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Visible($_) -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
function Press([string]$like) { $b = Button $like; if (-not $b) { throw "no button $like" }; [Win]::Click($b); Start-Sleep -Milliseconds 1500 }
function Dest { [Win]::Text((Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' -and [Win]::Visible($_) } | Select-Object -First 1)) }
function Shot([string]$name) { [Win]::Shot($top, "$Root\shots\$name.png") }
function Quit { Stop-Process -Id $wp -Force -ErrorAction SilentlyContinue; Start-Sleep 1 }
# The question box: its text, a picture when asked, then the answer (Yes or No).
function Answer([string]$like, [string]$shot = '') {
    if (-not (WaitFor { $script:box = [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -eq '#32770' } | Select-Object -First 1; $script:box } 30)) { throw "no question for $like" }
    $t = ([Win]::Children($box) | ForEach-Object { [Win]::Text($_) }) -join ' '
    if ($shot) { Start-Sleep 2; [Win]::Shot($box, "$Root\shots\$shot.png") }
    [Win]::Click(([Win]::Children($box) | Where-Object { [Win]::Text($_) -like $like } | Select-Object -First 1)); Start-Sleep 1
    $t
}

# 1. Both installed: the launcher manages 3.x, mentions the 2.x leftover once, and Tools removes it only after its question.
Ini $ini2 $Two; Ini $ini3 $Three
Open "$Three\BattleTech UCU Launcher.exe"; Shot 'home-3x-both'
$t = Texts
Check 'both installed: Home shows the 3.x install and the 2.x leftover once' ($t -match [regex]::Escape($Three) -and $t -match ('UCU 2\.x is still in ' + [regex]::Escape($Two) + ' and can be removed from the Tools tab') -and $t -notmatch 'Keep UCU 2\.x|Install 3\.x over|UCU 3\.x is optional|\(not installed\)' -and $t -cnotmatch 'Version:')
$tabs = Kids | Where-Object { [Win]::Class($_) -like '*SysTabControl32*' } | Select-Object -First 1
$i = 0
foreach ($k in 1..5) { [Win]::Tab($tabs, $k); Start-Sleep 1; if ((Button 'Uninstall UCU 2.x*')) { $i = $k; break } }
Shot 'tools-3x-both'
Check 'Tools offers the 2.x uninstall while a 2.x leftover exists' ($i -gt 0)
[Win]::Click((Button 'Uninstall UCU 2.x*'))
$q = Answer '*No'
Check "the question names what stays ($($q -replace '\s+', ' '))" ($q -match 'MyMod' -and $q -match 'notes\.txt')
Check '  No removes nothing' ((Texts) -match 'Nothing was removed' -and (Test-Path "$Two\ucu-manifest.tsv"))
[Win]::Click((Button 'Uninstall UCU 2.x*')); Start-Sleep 1
$null = Answer '*Yes'
$gone2 = WaitFor { -not (Test-Path "$Two\ucu-manifest.tsv") -and -not (Test-Path "$Two\.btu6-install.tsv") } 30
$left = (Get-ChildItem $Two -Recurse -Force -File | ForEach-Object { $_.Name } | Sort-Object) -join ','
$still3 = WaitFor { (Test-Path "$Three\ucu-manifest-u7.tsv") -and (Test-Path "$Three\.btu6-install.tsv") } 10
Shot 'home-3x-after-uninstall'
Check "Yes uninstalls the 2.x leftover and leaves 3.x and the player's files: $left" ($gone2 -and $still3 -and $left -eq 'mod.json,notes.txt' -and (Texts) -notmatch 'UCU 2\.x is still')
[Win]::Tab($tabs, $i); Start-Sleep 1; Shot 'tools-3x-no-2x'
Check '  and Tools no longer offers a 2.x uninstall' (-not (Button 'Uninstall UCU 2.x*'))
Quit

# 2. 2.x only: step 2 targets that folder and offers updating it to 3.x; one confirmation, No changes nothing, Yes replaces it.
Remove-Item "$Root\profile\*" -Recurse -Force
Ini $ini2 $TwoOffer; Remove-Item (Split-Path $ini3) -Recurse -Force -ErrorAction SilentlyContinue
# The launcher copy in that folder (a 2.x launcher that updated itself to this one) has no package beside it: step 1 reads the release by
# itself, or Next could never be pressed. The test's release source refuses the connection, so a read that was started ends in Try again.
Open "$TwoOffer\BattleTech UCU Launcher.exe"
[Win]::SetText((Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' -and [Win]::Visible($_) } | Select-Object -First 1), $steam); Start-Sleep 2
$read = WaitFor { [bool](Button 'Try again') } 60
Shot 'step1-2x-launcher-copy'
Check "2.x only, its own launcher copy: step 1 reads the release: $((Texts) -replace '\s+', ' ')" ($read -and (Texts) -notmatch 'UCU needs the release information')
Quit
Open "$Root\pkg3\setup.exe" "--backup-root `"$Root\no-steam`""
[Win]::SetText((Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' -and [Win]::Visible($_) } | Select-Object -First 1), $steam)
if (-not (WaitFor { $b = Button '*Next*'; $b -and [Win]::IsWindowEnabled($b) } 60)) { Shot 'stuck'; throw 'Next stays disabled' }
Press '*Next*'
if (-not (WaitFor { $b = Button 'Update to UCU 3.x'; $b -and [Win]::IsWindowEnabled($b) } 60)) { Shot 'stuck'; throw 'Update stays disabled' }
Shot 'step2-2x-offer'
$t = Texts
Check "step 2 offers only the update of that 2.x folder: $(Dest) ($([bool](Button 'Update to UCU 3.x')))" ((Dest) -eq $TwoOffer -and [bool](Button 'Update to UCU 3.x') -and $t -match 'UCU 2\.x is here and will be replaced by UCU 3\.x' -and $t -notmatch 'Keep UCU 2\.x|Install 3\.x over' -and $t -cnotmatch 'Version:')
[Win]::Click((Button 'Update to UCU 3.x'))
$q = Answer '*No' 'confirm-2x-to-3x'
Check "it asks once, plainly: $($q -replace '\s+', ' ')" ($q -match 'Update UCU 2\.x to UCU 3\.x' -and $q -match "replaced and can't be played from there any more" -and $q -match 'mods, a linked mod pack and the saves in that folder stay' -and $q -match "BATTLETECH isn't changed" -and $q -match 'ModTek from UCU 2\.x')
Check '  No changes nothing (2.x still there, no 3.x manifest)' ((Test-Path "$TwoOffer\ucu-manifest.tsv") -and -not (Test-Path "$TwoOffer\ucu-manifest-u7.tsv") -and -not (Test-Path "$TwoOffer\.btu6-updating"))
[Win]::Click((Button 'Update to UCU 3.x')); $null = Answer '*Yes'
$done = WaitFor { (Test-Path "$TwoOffer\ucu-manifest-u7.tsv") -and -not (Test-Path "$TwoOffer\ucu-manifest.tsv") -and -not (Test-Path "$TwoOffer\.btu6-updating") } 90
$forgot = WaitFor { -not ((Get-Content $ini2) -match '^Install=.') } 60
Shot 'after-over'
Check 'Yes replaces the 2.x folder with 3.x' $done
Check '  2.x''s settings no longer name the folder' $forgot
Quit

# 3. Neither: exactly the 3.x flow, with the same default folder.
Remove-Item "$Root\profile\*" -Recurse -Force
Open "$Root\pkg3\setup.exe" "--backup-root `"$Root\no-steam`""
[Win]::SetText((Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' -and [Win]::Visible($_) } | Select-Object -First 1), $steam)
if (-not (WaitFor { $b = Button '*Next*'; $b -and [Win]::IsWindowEnabled($b) } 60)) { Shot 'stuck'; throw 'Next stays disabled' }
Press '*Next*'
if (-not (WaitFor { $b = Button '*Install*'; $b -and [Win]::IsWindowEnabled($b) } 60)) { Shot 'stuck'; throw 'Install stays disabled' }
Shot 'step2-neither'
$t = Texts
Check "neither installed: step 2 is the 3.x flow in UCU 3.x's default folder: $(Dest)" ((Dest) -eq "$Root\game\BATTLETECH-UCU-U7" -and [bool](Button '*Install*') -and -not [bool](Button 'Update to UCU 3.x') -and $t -notmatch 'UCU 2\.x|Keep UCU 2\.x|Install 3\.x over' -and $t -cnotmatch 'Version:')
Quit
if ($script:fail) { exit 1 } else { exit 0 }
