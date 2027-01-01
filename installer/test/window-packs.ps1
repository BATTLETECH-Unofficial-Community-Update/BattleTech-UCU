# The Windows launcher's mod pack controls (src/PackTab.cs), driven by messages on a hidden desktop by mod-packs.ps1: the list and the
# choice beside Play on an install that never had a pack, adding one, Play that links first and then starts the game, Play that starts at
# once, a pack an installer registered while the window was open, back to none, and a signed pack that isn't asked about. Pictures go to <Root>\shots.
param([string]$Root, [string]$Install, [string]$Alpha, [string]$Beta, [string]$Signed, [string]$Log)
$ErrorActionPreference = 'Stop'
$script:fail = 0
function Say([string]$s) { Add-Content -LiteralPath $Log $s }
function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
. (Join-Path $PSScriptRoot 'win.ps1')
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class Combo {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, StringBuilder l);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowEnabled(IntPtr h);
    public struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    public static int Count(IntPtr h) { return (int)SendMessage(h, 0x146, IntPtr.Zero, IntPtr.Zero); }
    public static string Item(IntPtr h, int i) { var b = new StringBuilder(300); SendMessage(h, 0x148, (IntPtr)i, b); return b.ToString(); }
    public static int Selected(IntPtr h) { return (int)SendMessage(h, 0x147, IntPtr.Zero, IntPtr.Zero); }
    /// <summary>Chooses an item as a click does: CB_SETCURSEL, then CBN_SELCHANGE to the parent.</summary>
    public static void Choose(IntPtr h, int i) { SendMessage(h, 0x14E, (IntPtr)i, IntPtr.Zero); PostMessage(GetParent(h), 0x111, (IntPtr)(GetDlgCtrlID(h) & 0xFFFF | 1 << 16), h); }
    public static int Rows(IntPtr h) { return (int)SendMessage(h, 0x18B, IntPtr.Zero, IntPtr.Zero); }
    public static string Row(IntPtr h, int i) { var b = new StringBuilder(300); SendMessage(h, 0x189, (IntPtr)i, b); return b.ToString(); }
    public static void Pick(IntPtr h, int i) { SendMessage(h, 0x186, (IntPtr)i, IntPtr.Zero); PostMessage(GetParent(h), 0x111, (IntPtr)(GetDlgCtrlID(h) & 0xFFFF | 1 << 16), h); }
    /// <summary>What Windows sends when the window comes to the front.</summary>
    public static void Front(IntPtr h) { SendMessage(h, 6, IntPtr.Zero, IntPtr.Zero); SendMessage(h, 6, (IntPtr)1, IntPtr.Zero); }
}
'@
New-Item -ItemType Directory -Force "$Root\shots" | Out-Null
$settings = "$Root\profile\BattleTechUCU-U7"; $ini = "$settings\launcher.ini"; $started = "$Install\started.txt"
[IO.File]::WriteAllText($ini, "Install=$Install`r`nCheckOnStart=0`r`nCloseOnPlay=0`r`n")

function Main { [Win]::Tops($wp) | Where-Object { [Win]::Text($_) -like '*(UCU) Launcher*' -and [Win]::Class($_) -like 'WindowsForms10.Window*' } | Select-Object -First 1 }
function Window([string]$like) { [Win]::Tops($wp) | Where-Object { [Win]::Text($_) -like $like } | Select-Object -First 1 }
function Kids($w = $top) { [Win]::Children($w) | Where-Object { [Win]::Visible($_) } }
function Texts($w = $top) { (Kids $w | ForEach-Object { [Win]::Text($_) }) -join "`n" }
function Button([string]$like, $w = $top) { Kids $w | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
function Shot([string]$name, $w = $top) { Start-Sleep -Milliseconds 400; [Win]::Shot($w, "$Root\shots\$name.png") }
function Box($w) { $r = New-Object Combo+RECT; [void][Combo]::GetWindowRect($w, [ref]$r); [Drawing.Rectangle]::FromLTRB($r.L, $r.T, $r.R, $r.B) }
function Tab([int]$i) { [Win]::Tab((Kids | Where-Object { [Win]::Class($_) -like '*SysTabControl32*' } | Select-Object -First 1), $i); Start-Sleep -Milliseconds 600 }
function Choice { Kids | Where-Object { [Win]::Class($_) -like '*COMBOBOX*' } | Select-Object -First 1 }
function Linked { if (Test-Path "$Install\.mod-link.json") { (Get-Content "$Install\.mod-link.json" -Raw -Encoding UTF8 | ConvertFrom-Json) } }
# Presses Play, answers Yes or No to the question about a pack another program added when $agree says so, answers the support notice when a first link is expected, and waits for the game.
function Play([bool]$notice, [string]$shot = '', [string]$agree = '') {
    Remove-Item $started -ErrorAction SilentlyContinue
    [Win]::Click((Button 'Play'))
    if ($agree) {
        if (-not (WaitFor { $script:ask = Window 'Link this modpack?'; $script:ask } 15)) { throw 'no question about the added pack' }
        $script:asked = Texts $ask; Shot "added-pack-$agree" $ask
        [Win]::Click((Button "*$agree" $ask))
        if ($agree -eq 'No') { return (WaitFor { Test-Path $started } 4) }
    }
    if ($notice) {
        if (-not (WaitFor { $script:ask = Window 'Before you link'; $script:ask } 15)) { throw 'no support notice' }
        [Win]::Click((Button 'I Understand' $ask))
    }
    if ($shot) { if (WaitFor { $script:lw = Window 'Linking*'; $script:lw } 15) { Shot $shot $lw } }
    $went = WaitFor { Test-Path $started } 40
    $w = Window 'Linking*'; if (-not $w) { $w = Window 'Putting*' }
    if ($w) { if ($shot) { Shot "$shot-done" $w }; [Win]::Click((Button 'Close' $w)); Start-Sleep -Milliseconds 500 }
    $went
}

$script:wp = [Win]::Start("$Install\BattleTech UCU Launcher.exe", '--no-detect', $Install)
if (-not (WaitFor { $script:top = Main; $script:top } 40)) { throw 'no window' }
if (-not (WaitFor { (Choice) -and [Combo]::Count((Choice)) -gt 0 } 20)) { throw 'no choice beside Play' }
Start-Sleep 1
Check "fresh: the only choice is no pack ($([Combo]::Item((Choice), 0)))" ([Combo]::Count((Choice)) -eq 1 -and [Combo]::Item((Choice), 0) -eq 'No external modpack')
Check 'fresh: Play starts the game at once' ((Play $false) -and -not (Linked))

Shot 'home-first'
# Add Alpha by its folder on the Mods tab.
$h0 = (Box $top).Height; Tab 1
Check 'mods tab: the whole form that adds a pack shows without scrolling, and the window stays as tall' ((Box (Button 'Add pack')).Bottom -lt (Box $top).Bottom -and (Box $top).Height -eq $h0)
$about = Kids | Where-Object { [Win]::Text($_) -like 'Modpacks disable*' }
Check 'mods tab: the in-mission saves text wraps and shows too' ((Box $about).Height -gt 40 -and (Box $about).Bottom -lt (Box $top).Bottom)
$box = Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' } | Select-Object -First 1
Check 'picker: names the original game' ((Texts) -match 'Mods folder in your retail install')
[Win]::SetText($box, "$Install\Mods"); Start-Sleep -Milliseconds 400
Check 'picker: cannot add UCU itself' ((Texts) -match "UCU's own Mods folder" -and -not [Combo]::IsWindowEnabled((Button 'Add pack')))
[Win]::SetText($box, $Alpha); Start-Sleep -Milliseconds 500
Check 'add: the form says what it found' ((Texts) -match 'Modpack found')
[Win]::Click((Button 'Add pack'))
if (-not (WaitFor { $script:ask = Window 'Check the mod folder'; $script:ask } 10)) { throw 'no source confirmation' }
Shot 'unusual-source' $ask
Check 'picker: shows the source before saving' ((Texts $ask).Contains("$Alpha\Mods"))
[Win]::Click((Button '*No' $ask)); Start-Sleep -Milliseconds 400
Check 'picker: declining preserves the choice without adding or linking' (([Win]::Text($box) -eq $Alpha) -and (Get-Content $ini -Raw) -notmatch 'PackSelected=alpha' -and -not (Linked))
[Win]::Click((Button 'Add pack'))
if (-not (WaitFor { $script:ask = Window 'Check the mod folder'; $script:ask } 10)) { throw 'no second source confirmation' }
[Win]::Click((Button '*Yes' $ask)); Start-Sleep 1
Check 'add: on the list and chosen, not linked yet' ((Texts) -match 'Alpha is on the list and chosen' -and (Get-Content $ini -Raw) -match 'PackSelected=alpha' -and -not (Linked))
Shot 'mods-tab-added'

Tab 0
Check "home: chosen beside Play, and Home says what Play does ($([Combo]::Item((Choice), [Combo]::Selected((Choice)))))" ([Combo]::Selected((Choice)) -eq 1 -and (Texts) -match 'Play links Alpha first')
Shot 'home-alpha-chosen'
Check 'play: links Alpha, then starts the game' ((Play $true 'link-window') -and (Linked).source -eq $Alpha -and -not (Linked).incomplete)
Check 'home: Alpha in use' (WaitFor { (Texts) -match 'Alpha in use' } 10)
$at = (Linked).linkedAt; $ok = Play $false
Check 'play again: starts at once, nothing linked again' ($ok -and (Linked).linkedAt -eq $at)

# Packs' own updaters. Each notes the arguments it was run with, and says what say.txt beside it holds.
$updater = 'using System; using System.IO; public static class U { public static void Main(string[] a) { string d = AppDomain.CurrentDomain.BaseDirectory; File.AppendAllText(d + "ran.txt", string.Join(" ", a) + ";"); if (File.Exists(d + "slow.txt")) System.Threading.Thread.Sleep(60000); if (File.Exists(d + "say.txt")) Console.Write(File.ReadAllText(d + "say.txt")); } }'
function Ran([string]$d) { if (Test-Path "$d\ran.txt") { Get-Content "$d\ran.txt" -Raw } }
function CheckNow { $script:was = Ran $Beta; [Win]::Click((Button 'Check for updates')); $null = WaitFor { (Texts) -match "Couldn't read the newest release" -and [Combo]::IsWindowEnabled((Button 'Check for updates')) } 20; Start-Sleep 2 }
$packs = Split-Path $Alpha
Add-Type -OutputAssembly "$packs\Outside.exe" -OutputType WindowsApplication -TypeDefinition $updater
CheckNow; Check 'updater: no pack has one, so Home shows nothing about it' (-not (Button '*Pack') -and (Texts) -notmatch 'available')
Shot 'home-no-updater'
[IO.File]::WriteAllText("$Alpha\ucu-pack.json", '{ "schema": 1, "updater": "..\\Outside.exe" }'); [IO.File]::WriteAllText("$packs\say.txt", '{ "text": "Outside is available.", "button": "Update Pack" }')
CheckNow; Check 'updater: a program outside the pack''s folder is not run' (-not (Ran $packs) -and -not (Button 'Update Pack'))
Remove-Item "$Alpha\ucu-pack.json"
Copy-Item "$packs\Outside.exe" "$Beta\Update Beta.exe"
[IO.File]::WriteAllText("$Beta\ucu-pack.json", '{ "schema": 1, "id": "beta", "name": "Beta Pack", "version": "1.4.0", "minUcu": "3.1.8-1B", "updater": "Update Beta.exe" }')
[IO.File]::WriteAllText("$Beta\say.txt", '{ "text": "Beta Pack 1.5.0 is available.", "button": "Update Beta & Co" }')

# An installer registers Beta while the window is open.
New-Item -ItemType Directory -Force "$settings\add-packs" | Out-Null
[IO.File]::WriteAllText("$settings\add-packs\beta.json", ('{ "schema": 1, "path": "' + $Beta.Replace('\', '\\') + '", "select": true }'))
[Combo]::Front($top)
Check 'installer: Beta appears and is chosen when the window comes to the front' (WaitFor { [Combo]::Count((Choice)) -eq 3 -and [Combo]::Item((Choice), [Combo]::Selected((Choice))) -eq 'Beta Pack' } 10)
Check 'installer: No links nothing and starts no game' (-not (Play $false '' 'No') -and (Linked).source -eq $Alpha)
CheckNow; Check 'updater: a pack the player has not agreed to is not asked' (-not (Ran $Beta) -and -not (Button 'Update Beta*'))
Check "installer: the question names the pack and its folder" ($asked -match 'Beta Pack' -and $asked.Contains($Beta))
Check 'play: asks again, and after Yes switches to Beta and starts the game' ((Play $true '' 'Yes') -and (Linked).source -eq $Beta)
Tab 1; Shot 'mods-tab-two-packs'; Check 'mods tab: the mod support box has its text' ([bool](Button 'Mod support: *')); Tab 0
Shot 'home-beta-in-use'
CheckNow; Check 'updater: an agreed pack is asked, and its line and button show' ((Ran $Beta) -eq '--check-update;' -and (Button 'Update Beta & Co') -and (Texts) -match 'Beta Pack 1\.5\.0 is available\.')
Shot 'home-updater'
[Win]::Click((Button 'Update Beta & Co'))
Check 'updater: the button starts it and goes away' ((WaitFor { (Ran $Beta) -eq '--check-update;--update;' } 10) -and -not (Button 'Update Beta*') -and (Texts) -notmatch '1\.5\.0 is available')
[IO.File]::WriteAllText("$Beta\say.txt", '{}'); CheckNow; Check 'updater: nothing to say shows nothing' ((Ran $Beta) -eq "$($was)--check-update;" -and -not (Button 'Update Beta*'))
[IO.File]::WriteAllText("$Beta\say.txt", 'not json'); CheckNow; Check 'updater: nonsense shows nothing' (-not (Button 'Update Beta*'))
[IO.File]::WriteAllText("$Beta\slow.txt", ''); CheckNow
Check 'updater: one that hangs is stopped, and the launcher goes on' ((WaitFor { -not (Get-Process 'Update Beta' -ErrorAction SilentlyContinue) } 40) -and -not (Button 'Update Beta*') -and [Combo]::IsWindowEnabled((Button 'Play')))
Remove-Item "$Beta\slow.txt", "$Beta\say.txt", "$Beta\ran.txt", "$Beta\Update Beta.exe", "$packs\Outside.exe", "$packs\say.txt"

# Mod Options: Beta's linked mod turned off and on. NeedsB depends on it; Off is an official mod with no settings.
[IO.Directory]::CreateDirectory("$Install\Mods\NeedsB") | Out-Null; [IO.File]::WriteAllText("$Install\Mods\NeedsB\mod.json", '{ "Name": "NeedsB", "DependsOn": ["ModB"] }')
[IO.File]::WriteAllText("$Beta\Mods\ModB\mod.json", '{ "Name": "ModB", "DLL": "ModB.dll", "Settings": { "speed": 3, "dialogSpeed": 1, "Fixes": { "CombatLog": true }, "Debug": { "showHits": false }, "LogLevel": "Info" } }')
# ModB's own code logs as ModB.Core, which the last game log names; the game's own DLL names UI, which ModB's holds too.
Add-Type -OutputAssembly "$Beta\Mods\ModB\ModB.dll" -OutputType Library -TypeDefinition 'namespace HBS.Logging { public class L { public string[] N = { "ModB.Core", "UI", "Other text" }; } }'
[IO.File]::WriteAllBytes("$Install\Managed\Assembly-CSharp.dll", [byte[]](1, 5, 85, 0, 73, 0, 0))
New-Item -ItemType Directory -Force "$Install\Mods\.modtek" | Out-Null
[IO.File]::WriteAllText("$Install\Mods\.modtek\battletech_log.txt", "17:25:30.2949 [ThreadId=2] ModB.Core [LOG] hello`n17:25:30.2950 [ThreadId=2] UI [ERROR] x`n17:25:30.2951 Elsewhere [LOG] y`n")
Tab 2
$rows = Kids | Where-Object { [Win]::Class($_) -like '*LISTBOX*' } | Select-Object -First 1
function Rows { 0..([Combo]::Rows($rows) - 1) | ForEach-Object { [Combo]::Row($rows, $_) } }
Check "mod options: every mod is listed, with settings or without ($((Rows) -join ', '))" ((Rows) -contains 'ModB (5)' -and (Rows) -contains 'NeedsB' -and (Rows) -notcontains 'ModTek')
$i = [array]::IndexOf(@(Rows), 'ModB (5)'); [Combo]::Pick($rows, $i); Start-Sleep -Milliseconds 500
$state = "$Beta\Mods\ModB\modstate.json"; [Win]::Click((Button 'Load this mod')); $null = WaitFor { (Rows) -contains 'ModB (off)' } 10
Check 'mod options: ModB is off, by ModTek''s own file, and still installed' ((Test-Path $state) -and (Get-Content $state -Raw) -eq '{"Enabled":false}' -and (Test-Path "$Beta\Mods\ModB\mod.json") -and (Rows) -contains 'ModB (off)')
Check 'mod options: says that the pack''s own install shares it and that NeedsB won''t load' ((Texts) -match "same goes for the pack's own install" -and (Texts) -match "won't load either: NeedsB")
Shot 'mod-options-off'
Tab 0; Tab 2; [Combo]::Pick($rows, $i); Start-Sleep -Milliseconds 500
Check 'mod options: still off when the tab is opened again' ((Rows) -contains 'ModB (off)')
[Win]::Click((Button 'Load this mod')); Start-Sleep -Milliseconds 700
Check 'mod options: on again' ((Get-Content $state -Raw) -eq '{"Enabled":true}' -and (Rows) -contains 'ModB (5)')
Check 'logging: its own section, last, with the hidden and nested switches' ((Texts) -match '(?s)Speed.*Combat Log.*Logging and debugging.*Debug: Show Hits.*Log Level')
Shot 'mod-options-logging'
$tick = Kids | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -eq '' } | Select-Object -Last 1; [Win]::Click($tick); Start-Sleep -Milliseconds 300
[Win]::Click((Button 'Save')); Start-Sleep -Milliseconds 500
Check 'logging: turned on in the mod''s own settings, the rest as it was' ((Get-Content "$Beta\Mods\ModB\mod.json" -Raw) -match '"showHits":\s*true' -and (Get-Content "$Beta\Mods\ModB\mod.json" -Raw) -match '"speed":\s*3')
[Win]::Click((Button 'Reset logging')); Start-Sleep -Milliseconds 500
Check 'logging: Reset logging turns it off again' ((Get-Content "$Beta\Mods\ModB\mod.json" -Raw) -match '"showHits":\s*false' -and (Texts) -match 'Reset 1 logging')
$level = Kids | Where-Object { [Win]::Class($_) -like '*COMBOBOX*' } | Select-Object -First 1; $lv = "$Install\Mods\UcuLogLevels"
[Combo]::Choose($level, 1); $null = WaitFor { Test-Path "$lv\mod.json" } 10; Start-Sleep -Milliseconds 300
Check 'log level: Normal turns a mod down' ((Get-Content "$lv\levels.json" -Raw) -match '"v":\s*"Log"')
[Combo]::Choose($level, 2); $null = WaitFor { (Get-Content "$lv\levels.json" -Raw) -match '"v":\s*"Debug"' } 10; Start-Sleep -Milliseconds 300
Check "log level: chosen for the name ModB logs under, and only that ($((Get-Content "$lv\levels.json" -Raw) -replace '\s+', ' '))" ((Get-Content "$lv\levels.json" -Raw) -match '"k":\s*"ModB.Core"' -and (Get-Content "$lv\levels.json" -Raw) -notmatch '"UI"|Elsewhere' -and (Get-Content "$lv\mod.json" -Raw) -match '"Hidden":\s*true')
Shot 'mod-options-level'
Tab 0; [Combo]::Choose((Choice), 1); $a = Play $false; Check 'log level: Play on another pack puts it aside with Beta' ($a -and (Linked).source -eq $Alpha -and -not (Test-Path $lv))
[Combo]::Choose((Choice), 2); $a = Play $false; Check 'log level: and it comes back with Beta' ($a -and (Test-Path "$lv\levels.json"))
Tab 2; [Combo]::Pick($rows, [array]::IndexOf(@(Rows), 'ModB (5)')); Start-Sleep -Milliseconds 500
Check 'log level: remembered, and not a mod on the list' ([Combo]::Selected((Kids | Where-Object { [Win]::Class($_) -like '*COMBOBOX*' } | Select-Object -First 1)) -eq 2 -and (Rows) -notcontains 'UcuLogLevels')
[Win]::Click((Button 'Reset logging')); $null = WaitFor { -not (Test-Path $lv) } 10; Check 'log level: Reset logging removes it' (-not (Test-Path $lv))
[Win]::Click((Button 'Quiet all mods')); $null = WaitFor { Test-Path "$lv\mod.json" } 10; Start-Sleep -Milliseconds 500
Check 'log level: Quiet all mods sets Normal, and the selected mod shows it' ((Get-Content "$lv\levels.json" -Raw) -match '"k":\s*"ModB.Core",\s*"v":\s*"Log"' -and (Texts) -match 'Set 1 mod\(s\)' -and [Combo]::Selected((Kids | Where-Object { [Win]::Class($_) -like '*COMBOBOX*' } | Select-Object -First 1)) -eq 1)
Shot 'mod-options-quiet'
[Win]::Click((Button 'Reset logging')); $null = WaitFor { -not (Test-Path $lv) } 10; Check 'log level: Reset logging undoes Quiet all mods' (-not (Test-Path $lv))
Remove-Item "$Beta\Mods\ModB\ModB.dll"; Remove-Item "$Install\Mods\NeedsB" -Recurse -ErrorAction SilentlyContinue; Remove-Item $state; Tab 0

# A pack whose mods need a mod it doesn't have: warned about on Home and in the form that adds a pack.
$was = [IO.File]::ReadAllText("$Beta\Mods\ModB\mod.json"); [IO.File]::WriteAllText("$Beta\Mods\ModB\mod.json", '{ "Name": "ModB", "DependsOn": ["CAB-Misc"] }')
[Combo]::Choose((Choice), 0); [Combo]::Choose((Choice), 2)
Check 'incomplete pack: Home warns and names the mod' (WaitFor { (Texts) -match "need a mod it doesn't have \(CAB-Misc\)" } 10)
Shot 'home-incomplete-pack'
Tab 1; [Win]::SetText($box, $Beta); Start-Sleep -Milliseconds 500
Check 'incomplete pack: so does the form' ((Texts) -match "On the list as Beta Pack.*need a mod it doesn't have")
Shot 'mods-tab-incomplete-pack'
[IO.File]::WriteAllText("$Beta\Mods\ModB\mod.json", $was); [Win]::SetText($box, ''); Tab 0
[Combo]::Choose((Choice), 0); [Combo]::Choose((Choice), 2)
Check 'incomplete pack: no warning once it is whole' (WaitFor { (Texts) -notmatch "doesn't have" } 10)

# None again, by the choice beside Play.
[Combo]::Choose((Choice), 0)
Check 'none: Home says the pack is put aside first' (WaitFor { (Texts) -match 'Play puts the pack aside first' } 10)
Check 'none: Play puts it aside, then starts the game' ((Play $false) -and -not (Linked) -and -not (Test-Path "$Install\Mods\ModB"))
[Combo]::Choose((Choice), 1)
Check 'back to Alpha: no notice the second time' ((Play $false) -and (Linked).source -eq $Alpha)
[Combo]::Choose((Choice), 2)
Check 'back to Beta: not asked again' ((Play $false) -and (Linked).source -eq $Beta)

# An installer registers a signed pack: Play goes to the support notice of a first link, with no question before it.
[IO.File]::WriteAllText("$settings\add-packs\delta.json", ('{ "schema": 1, "path": "' + $Signed.Replace('\', '\\') + '", "select": true }'))
[Combo]::Front($top)
Check 'signed pack: it appears and is chosen' (WaitFor { [Combo]::Count((Choice)) -eq 4 -and [Combo]::Item((Choice), [Combo]::Selected((Choice))) -eq 'Signed Pack' } 10)
Check 'signed pack: Play links it without asking, then starts the game' ((Play $true) -and (Linked).source -eq $Signed)
Stop-Process -Id $wp -Force
if ($script:fail) { exit 1 } else { exit 0 }
