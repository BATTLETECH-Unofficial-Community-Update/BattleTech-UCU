# The Windows launcher's question about new official mods, driven by messages on a hidden desktop by new-official-mods.ps1: no question on
# the first start, one for a new mod, Play while it is open, Review, Not now, offline and a damaged record. Pictures go to <Root>\shots.
param([string]$Root, [string]$Install, [string]$Log)
$ErrorActionPreference = 'Stop'
$script:fail = 0
function Say([string]$s) { Add-Content -LiteralPath $Log $s }
function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
. (Join-Path $PSScriptRoot 'win.ps1')
New-Item -ItemType Directory -Force "$Root\shots" | Out-Null
$ini = "$Root\profile\BattleTechUCU-U7\launcher.ini"; $list = "$Root\list"

function Index([string[]]$ids) {
    $mods = @($ids | ForEach-Object { @{ id = $_; name = "$_ Name"; description = "One line about $_."; author = 'tester'; version = '1.0'; asset = 'm.zip'; sha256 = '0' * 64; folder = "Mod$_" } })
    [IO.File]::WriteAllText("$list\mods.json", (ConvertTo-Json @{ schema = 1; mods = $mods } -Depth 4))
}
function Settings([string]$more) { [IO.File]::WriteAllText($ini, "Install=$Install`r`nCloseOnPlay=0`r`n$more") }
function Seen { ([regex]::Match([IO.File]::ReadAllText($ini), 'OfficialSeen=([^\r\n]*)')).Groups[1].Value }
function Window([string]$like) { [Win]::Tops($wp) | Where-Object { [Win]::Text($_) -like $like } | Select-Object -First 1 }
function Kids($w) { [Win]::Children($w) | Where-Object { [Win]::Visible($_) } }
function Texts($w) { (Kids $w | ForEach-Object { [Win]::Text($_) }) -join "`n" }
function Button([string]$like, $w) { Kids $w | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
function Ask { Window 'New official mods' }
# Starts the launcher and waits until Home shows that the update check is over, which is when the list is read.
function Open([string]$source = $list) {
    $script:wp = [Win]::Start("$Install\BattleTech UCU Launcher.exe", "--no-detect --official-mods-source `"$source`"", $Install)
    if (-not (WaitFor { $script:top = Window '*(UCU) Launcher*'; $script:top -and (Texts $script:top) -match "Couldn't read the newest release" } 40)) { throw 'the window or its update check never came' }
}
function Quit { Stop-Process -Id $wp -Force; $null = WaitFor { -not (Get-Process -Id $wp -ErrorAction SilentlyContinue) } 10 }
# No question within a time in which the ones below appear many times over.
function Silent { -not (WaitFor { Ask } 5) }

Index 'A', 'B'; Settings ''; Open
Check 'first start: no question, the list is recorded' ((Silent) -and (Seen) -eq 'A,B'); Quit

Index 'A', 'B', 'C'; Open
Check 'a new mod: one question, naming only it' ((WaitFor { $script:q = Ask; $script:q } 15) -and (Texts $q) -match 'C Name by tester' -and (Texts $q) -notmatch 'A Name')
Start-Sleep -Milliseconds 500; [Win]::Shot($q, "$Root\shots\new-official-mods.png"); [Win]::Shot($top, "$Root\shots\home-behind.png")
[Win]::Click((Button 'Play' $top))
Check 'Play starts the game while the question is open' ((WaitFor { Test-Path "$Install\started.txt" } 15) -and [bool](Ask))
[Win]::Click((Button 'Review' $q))
Check 'Review: the official list opens and the question closes' ((WaitFor { $script:o = Window 'Official mods'; $script:o -and (Button '*C Name*' $script:o) } 15) -and -not (Ask))
$boxes = @(Kids $o | Where-Object { [Win]::Text($_) -like '* Name 1.0 by *' } | ForEach-Object { [Win]::Text($_) })
Check "Review: the new mod is first and marked, the others aren't ($($boxes -join ' | '))" ($boxes.Count -eq 3 -and $boxes[0] -like 'NEW: C Name*' -and @($boxes -like 'NEW:*').Count -eq 1)
Start-Sleep -Milliseconds 500; [Win]::Shot($o, "$Root\shots\review.png")
[Win]::Click((Button 'Cancel' $o)); Start-Sleep -Milliseconds 500
Check 'nothing was installed' (-not (Test-Path "$Install\Mods") -and -not (Test-Path "$Install\.ucu-official-mods.tsv")); Quit
Open; Check 'reviewed: not asked at the next start' (Silent); Quit

Index 'A', 'B', 'C', 'D'; Open; $null = WaitFor { $script:q = Ask; $script:q } 15
[Win]::Click((Button 'Not now' $q)); Check 'Not now: it closes' (WaitFor { -not (Ask) } 5); Quit
Open; Check 'dismissed: not asked at the next start' (Silent); Quit

$before = Seen; Index 'A', 'B', 'C', 'D', 'E'; Open "$Root\no-such-list"
Check 'the list can''t be read: no question, the record as it was' ((Silent) -and (Seen) -eq $before); Quit
Settings "OfficialSeen=$([char]1)<<x>>`r`n"; Open; Check 'a damaged record: the window opens, no question, a good record again' ((Silent) -and (Seen) -eq 'A,B,C,D,E'); Quit
Settings "CheckOnStart=0`r`nOfficialSeen=A`r`n"
$script:wp = [Win]::Start("$Install\BattleTech UCU Launcher.exe", "--no-detect --official-mods-source `"$list`"", $Install)
$null = WaitFor { Window '*(UCU) Launcher*' } 40; Check 'the check on opening turned off: nothing read, no question' ((Silent) -and (Seen) -eq 'A'); Quit
if ($script:fail) { exit 1 } else { exit 0 }
