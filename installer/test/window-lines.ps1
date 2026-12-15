# The launcher window's two lines, driven by messages; lines.ps1 starts it on a hidden desktop. -Two is a lived-in 2.x install with the
# launcher in it, -Three a 3.x install. The exes keep their settings under <Root>\profile. Pictures go to <Root>\shots.
param([string]$Root, [string]$Two, [string]$Three, [string]$Log)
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
# The Yes/No box: its text, then the answer (6 Yes, 7 No).
function Answer([string]$like) {
    if (-not (WaitFor { $script:box = [Win]::Tops($wp) | Where-Object { [Win]::Class($_) -eq '#32770' } | Select-Object -First 1; $script:box } 30)) { throw "no question for $like" }
    $t = ([Win]::Children($box) | ForEach-Object { [Win]::Text($_) }) -join ' '
    [Win]::Click(([Win]::Children($box) | Where-Object { [Win]::Text($_) -like $like } | Select-Object -First 1)); Start-Sleep 1
    $t
}

# The launcher in a 2.x folder.
Ini $ini2 $Two
Open "$Two\BattleTech UCU Launcher.exe"; Shot 'home-2x'
$t = Texts
Check 'a 2.x launcher opens on 2.x and calls 3.x optional' ($t -match 'UCU 3\.x \(not installed\)' -and $t -match 'UCU 3\.x is optional' -and $t -match 'Play')
Press 'UCU 3.x*'; Shot 'home-3x-none'
Check '3.x with none installed: says so, 2.x still named' ((Texts) -match "UCU 3\.x isn't installed" -and (Texts) -match 'UCU 2\.x is also installed')
Check '  looking changed nothing in the folder' ([IO.File]::Exists("$Two\ucu-manifest.tsv") -and -not (Test-Path "$Two\ucu-manifest-u7.tsv"))
Quit; Open "$Two\BattleTech UCU Launcher.exe"
Check 'with no 3.x install it opens on 2.x again' ((Texts) -match 'UCU 3\.x is optional')
Quit; Ini $ini3 $Three
Open "$Two\BattleTech UCU Launcher.exe"; Press 'UCU 3.x*'; Shot 'home-3x'
Check '3.x installed: its folder is shown' ((Texts) -match [regex]::Escape($Three) -and (Texts) -notmatch 'not installed')
Quit; Open "$Two\BattleTech UCU Launcher.exe"
Check 'the choice is remembered: the same launcher opens on 3.x' ((Texts) -match 'UCU 2\.x is also installed')
Press 'UCU 2.x*'
$tabs = Kids | Where-Object { [Win]::Class($_) -like '*SysTabControl32*' } | Select-Object -First 1
foreach ($i in 1..5) { [Win]::Tab($tabs, $i); Start-Sleep 1; if ((Button 'Uninstall UCU 2.x*')) { break } }
Shot 'tools-2x'
Check 'Tools offers the 2.x uninstall' ([bool](Button 'Uninstall UCU 2.x*'))
Press 'UCU 3.x*'
Check 'switching on another tab shows Home' ((Texts) -match 'UCU 2\.x is also installed')
[Win]::Tab($tabs, $i); Start-Sleep 1; Shot 'tools-3x'
Check '  and not on 3.x' (-not (Button 'Uninstall UCU 2.x*'))
Press 'UCU 2.x*'; [Win]::Tab($tabs, $i); Start-Sleep 1
[Win]::Click((Button 'Uninstall UCU 2.x*'))
$q = Answer '*No'
Check "the question names what stays ($($q -replace '\s+', ' '))" ($q -match 'MyMod' -and $q -match 'notes\.txt')
Check '  No removes nothing' ((Texts) -match 'Nothing was removed' -and (Test-Path "$Two\ucu-manifest.tsv"))
[Win]::Click((Button 'Uninstall UCU 2.x*')); Start-Sleep 1
$null = Answer '*Yes'; $q = Answer 'OK'
$closed = WaitFor { -not (Get-Process -Id $wp -ErrorAction SilentlyContinue) } 30
$cleared = WaitFor { -not (Test-Path "$Two\BattleTech UCU Launcher.exe") } 30
$left = (Get-ChildItem $Two -Recurse -Force -File | ForEach-Object { $_.Name } | Sort-Object) -join ','
Check "Yes uninstalls, the launcher closes and clears itself: $left" ($closed -and $cleared -and $left -eq 'mod.json,notes.txt' -and $q -match 'uninstalled')
Check '  3.x is still there' (Test-Path "$Three\ucu-manifest-u7.tsv")

# Step 2's choice, beside a 3.x package, with a 2.x install known.
$n = "$Root\i\win-over"
$null = & "$Root\pkg2\setup.exe" --line 2 --retail $steam --dest $n --no-mods --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" 2>&1
Ini $ini2 $n; Remove-Item (Split-Path $ini3) -Recurse -Force
Open "$Root\pkg3\setup.exe" "--line 3 --backup-root `"$Root\no-steam`""
[Win]::SetText((Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' -and [Win]::Visible($_) } | Select-Object -First 1), $steam)
if (-not (WaitFor { $b = Button '*Next*'; $b -and [Win]::IsWindowEnabled($b) } 60)) { Shot 'stuck'; throw 'Next stays disabled' }
Press '*Next*'; Shot 'step2-beside'
$beside = Dest
Check "step 2 offers both, beside first: $beside" ([bool](Button 'Keep UCU 2.x*') -and [bool](Button 'Install 3.x over*') -and $beside -like '*BATTLETECH-UCU-U7')
Press 'Install 3.x over*'
$ready = WaitFor { (Button 'Replace 2.x') -and [Win]::IsWindowEnabled((Button 'Replace 2.x')) } 30
Shot 'step2-over'
Check "over 2.x: the folder is 2.x's and Install is enabled ($(Dest))" ($ready -and (Dest) -eq $n)
Press 'Keep UCU 2.x*'
Check 'back to beside: the folder goes back' ((Dest) -eq $beside)
Press 'Install 3.x over*'; $null = WaitFor { [Win]::IsWindowEnabled((Button 'Replace 2.x')) } 30
[Win]::Click((Button 'Replace 2.x'))
$q = Answer '*No'
Check 'it asks first, and No changes nothing' ($q -match 'over UCU 2\.x' -and (Test-Path "$n\ucu-manifest.tsv") -and -not (Test-Path "$n\ucu-manifest-u7.tsv"))
[Win]::Click((Button 'Replace 2.x')); $null = Answer '*Yes'
$done = WaitFor { (Test-Path "$n\ucu-manifest-u7.tsv") -and -not (Test-Path "$n\ucu-manifest.tsv") -and -not (Test-Path "$n\.btu6-updating") } 90
$forgot = WaitFor { -not ((Get-Content $ini2) -match '^Install=.') } 60
Shot 'after-over'
Check 'Yes replaces 2.x' $done
Check '  2.x''s settings no longer name the folder' $forgot
Quit
if ($script:fail) { exit 1 } else { exit 0 }
