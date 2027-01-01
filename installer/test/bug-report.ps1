# Which install "Collect bug report" reports on (src/BugReport.cs, Choose): a build whose profile folders are under -Root,
# on synthetic 2.x and 3.x installs, so the user's own launcher.ini, Player.log and installs are neither read nor written.
# -Root on C: (an exe in tools/ can't write on this workstation).
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root)
$gate = Split-Path $PSScriptRoot
New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link", "$Root\out" | Out-Null
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null; [IO.File]::WriteAllText($path, $text) }

Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"
Copy-Item (Join-Path (Split-Path $gate) 'mod-link\link-mods.ps1'), (Join-Path (Split-Path $gate) 'mod-link\link-mods.sh') "$Root\mod-link\"
foreach ($s in @{ File = 'Launcher.cs'; Folders = @{ ApplicationData = 'Roaming' } }, @{ File = 'BugReport.cs'; Folders = @{ LocalApplicationData = 'Local' } }) {
    $f = "$Root\src\src\$($s.File)"; $t = [IO.File]::ReadAllText($f)
    foreach ($k in $s.Folders.Keys) {
        $n = $t.Replace("Environment.GetFolderPath(Environment.SpecialFolder.$k)", "@`"$Root\profile\$($s.Folders[$k])`"")
        if ($n -eq $t) { throw "$k wasn't found in $($s.File)" }
        $t = $n
    }
    $t = $t.Replace('Path.GetTempPath()', "@`"$Root\profile\Temp`"")
    [IO.File]::WriteAllText($f, $t)
}
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }

$asm = [Reflection.Assembly]::LoadFile("$Root\src\bin\BattleTechUCUSetup.exe")
$all = [Reflection.BindingFlags]'Public,NonPublic,Static,Instance'
$report = $asm.GetType('ReleaseGate.BugReport')
$settings = $asm.GetType('ReleaseGate.LauncherSettings')
$record = $asm.GetType('ReleaseGate.Installer').GetField('RecordName', $all).GetValue($null)
function Choose([string[]]$known) {
    $shown = $settings.GetMethod('Load', $all).Invoke($null, @())
    $report.GetMethod('Choose', $all).Invoke($null, [object[]]@($known, $shown))
}
function Of($t, [string]$name) { $t.GetType().GetField($name, $all).GetValue($t) }

$two = "$Root\two"; $three = "$Root\three"
foreach ($d in $two, $three) { Put "$d\BattleTech.exe" 'x'; Put "$d\$record" '' }
Put "$two\BattleTech_Data\Managed\Assembly-CSharp.dll" 'x'
Put "$three\Managed\Assembly-CSharp.dll" 'x'
$data = "$Root\profile\LocalLow\BTUCU\BattleTechUCU"
function Played([string]$name, [string]$install, [int]$hoursAgo, [string]$lead) {
    Put "$data\$name" "$lead$($install.Replace('\', '/'))/BattleTech_Data/UnitySubsystems`r`n"
    (Get-Item "$data\$name").LastWriteTime = (Get-Date).AddHours(-$hoursAgo)
}
function Ran([string]$file, [int]$hoursAgo) { Put $file 'x'; (Get-Item $file).LastWriteTime = (Get-Date).AddHours(-$hoursAgo) }
$sub = '[Subsystems] Discovering subsystems at path '

Check 'no install: none picked' ($null -eq (Of (Choose @($null)) 'Install'))
$t = Choose @($two, $three)
Check 'no run anywhere: 3.x, though 2.x is shown first' ((Of $t 'Install') -eq $three -and (Of $t 'Line') -eq 3)

Played 'Player.log' $two 1 $sub
$t = Choose @($three, $two)
Check 'Player.log names 2.x: 2.x' ((Of $t 'Install') -eq $two -and (Of $t 'Line') -eq 2)
Check 'an install the window does not know is found by Player.log' ((Of (Choose @($null)) 'Install') -eq $two)

Ran "$three\battlehinge.log" 0
Check 'a later start of 3.x that wrote no Player.log: 3.x' ((Of (Choose @($two, $three)) 'Install') -eq $three)

Played 'Player.log' $three 1 $sub; Played 'Player-prev.log' $two 2 "Mono path[0] = '"
Ran "$three\battlehinge.log" 3; Ran "$two\Mods\.modtek\ModTek.log" 5
$t = Choose @($two, $three)
Check 'the newer of the two runs: 3.x, with its settings' ((Of $t 'Install') -eq $three -and (Of $t 'Line') -eq 3)

Put "$Root\profile\Roaming\BattleTechUCU-U7\launcher.ini" "Install=$three`r`nExtraArgs=-marker-u7`r`n"
Add-Type -AssemblyName System.IO.Compression.FileSystem
$t = Choose @($two)
$zip = $report.GetMethod('Collect', $all).Invoke($null, [object[]]@($t, "$Root\out"))
$z = [IO.Compression.ZipFile]::OpenRead($zip)
function Entry([string]$name) { $e = $z.GetEntry($name); if (-not $e) { return '' }; $r = New-Object IO.StreamReader $e.Open(); try { $r.ReadToEnd() } finally { $r.Dispose() } }
$sys = Entry 'system.txt'
Check 'system.txt names the 3.x install and line' ($sys.Contains("\three (") -and $sys.Contains('UCU 3.x;'))
Check 'the 3.x settings go in' ((Entry 'launcher/launcher.ini').Contains('-marker-u7') -and $sys.Contains('-marker-u7'))
Check 'the 3.x install logs and Player.log go in' ($null -ne $z.GetEntry('install/battlehinge.log') -and $null -ne $z.GetEntry('game/Player.log'))
$z.Dispose()

if ($fail) { "$fail failed"; exit 1 }
'all passed'
