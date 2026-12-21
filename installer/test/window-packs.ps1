# The Windows launcher's mod pack controls (src/PackTab.cs), driven by messages on a hidden desktop by mod-packs.ps1: the list and the
# choice beside Play on an install that never had a pack, adding one, Play that links first and then starts the game, Play that starts at
# once, a pack an installer registered while the window was open, and back to none. Pictures go to <Root>\shots.
param([string]$Root, [string]$Install, [string]$Alpha, [string]$Beta, [string]$Log)
$ErrorActionPreference = 'Stop'
$script:fail = 0
function Say([string]$s) { Add-Content -LiteralPath $Log $s }
function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
. (Join-Path $PSScriptRoot 'win.ps1')
Add-Type -TypeDefinition @'
using System; using System.Runtime.InteropServices; using System.Text;
public static class Combo {
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, StringBuilder l);
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr h);
    [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr h);
    public static int Count(IntPtr h) { return (int)SendMessage(h, 0x146, IntPtr.Zero, IntPtr.Zero); }
    public static string Item(IntPtr h, int i) { var b = new StringBuilder(300); SendMessage(h, 0x148, (IntPtr)i, b); return b.ToString(); }
    public static int Selected(IntPtr h) { return (int)SendMessage(h, 0x147, IntPtr.Zero, IntPtr.Zero); }
    /// <summary>Chooses an item as a click does: CB_SETCURSEL, then CBN_SELCHANGE to the parent.</summary>
    public static void Choose(IntPtr h, int i) { SendMessage(h, 0x14E, (IntPtr)i, IntPtr.Zero); PostMessage(GetParent(h), 0x111, (IntPtr)(GetDlgCtrlID(h) & 0xFFFF | 1 << 16), h); }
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
function Tab([int]$i) { [Win]::Tab((Kids | Where-Object { [Win]::Class($_) -like '*SysTabControl32*' } | Select-Object -First 1), $i); Start-Sleep -Milliseconds 600 }
function Choice { Kids | Where-Object { [Win]::Class($_) -like '*COMBOBOX*' } | Select-Object -First 1 }
function Linked { if (Test-Path "$Install\.mod-link.json") { (Get-Content "$Install\.mod-link.json" -Raw -Encoding UTF8 | ConvertFrom-Json) } }
# Presses Play, answers the support notice when a first link is expected, and waits for the game.
function Play([bool]$notice, [string]$shot = '') {
    Remove-Item $started -ErrorAction SilentlyContinue
    [Win]::Click((Button 'Play'))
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
Check "fresh: the only choice is no pack ($([Combo]::Item((Choice), 0)))" ([Combo]::Count((Choice)) -eq 1 -and [Combo]::Item((Choice), 0) -like 'No mod pack*')
Check 'fresh: Play starts the game at once' ((Play $false) -and -not (Linked))

# Add Alpha by its folder on the Mods tab.
Tab 1
$box = Kids | Where-Object { [Win]::Class($_) -like '*EDIT*' } | Select-Object -First 1
[Win]::SetText($box, $Alpha); Start-Sleep -Milliseconds 500
Check 'add: the form says what it found' ((Texts) -match 'Mod pack found')
[Win]::Click((Button 'Add pack')); Start-Sleep 1
Check 'add: on the list and chosen, not linked yet' ((Texts) -match 'Alpha is on the list and chosen' -and (Get-Content $ini -Raw) -match 'PackSelected=alpha' -and -not (Linked))
Shot 'mods-tab-added'

Tab 0
Check "home: chosen beside Play, and Home says what Play does ($([Combo]::Item((Choice), [Combo]::Selected((Choice)))))" ([Combo]::Selected((Choice)) -eq 1 -and (Texts) -match 'Play links Alpha first')
Shot 'home-alpha-chosen'
Check 'play: links Alpha, then starts the game' ((Play $true 'link-window') -and (Linked).source -eq $Alpha -and -not (Linked).incomplete)
Check 'home: Alpha in use' (WaitFor { (Texts) -match 'Alpha in use' } 10)
$at = (Linked).linkedAt; $ok = Play $false
Check 'play again: starts at once, nothing linked again' ($ok -and (Linked).linkedAt -eq $at)

# An installer registers Beta while the window is open.
New-Item -ItemType Directory -Force "$settings\add-packs" | Out-Null
[IO.File]::WriteAllText("$settings\add-packs\beta.json", ('{ "schema": 1, "path": "' + $Beta.Replace('\', '\\') + '", "select": true }'))
[Combo]::Front($top)
Check 'installer: Beta appears and is chosen when the window comes to the front' (WaitFor { [Combo]::Count((Choice)) -eq 3 -and [Combo]::Item((Choice), [Combo]::Selected((Choice))) -eq 'Beta Pack' } 10)
Check 'play: switches to Beta, then starts the game' ((Play $true) -and (Linked).source -eq $Beta)
Tab 1; Shot 'mods-tab-two-packs'; Tab 0
Shot 'home-beta-in-use'

# None again, by the choice beside Play.
[Combo]::Choose((Choice), 0)
Check 'none: Home says the pack is put aside first' (WaitFor { (Texts) -match 'Play puts the pack aside first' } 10)
Check 'none: Play puts it aside, then starts the game' ((Play $false) -and -not (Linked) -and -not (Test-Path "$Install\Mods\ModB"))
[Combo]::Choose((Choice), 1)
Check 'back to Alpha: no notice the second time' ((Play $false) -and (Linked).source -eq $Alpha)
Stop-Process -Id $wp -Force
if ($script:fail) { exit 1 } else { exit 0 }
