# The desktop shortcut the launcher offers after the first install, and only then (Launcher.FirstInstall, SetupForm.OfferShortcut): the
# rule through the launcher's own code, then real installs through the window. The installer is built with its settings and the Desktop
# under -Root, so the user's own are neither read nor written, and nothing is downloaded.
#   test/first-shortcut.ps1 -Root <new folder>
# The window part (window-first-shortcut.ps1) runs on a hidden desktop; its pictures go to <Root>\shots. Linux: first-shortcut.sh.
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root)
$gate = Split-Path $PSScriptRoot; $link = Join-Path (Split-Path $gate) 'mod-link'
. (Join-Path $PSScriptRoot 'synth.ps1')
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName($path)) | Out-Null; [IO.File]::WriteAllText($path, $text) }

New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link", "$Root\profile", "$Root\desktop", "$Root\no-steam" | Out-Null
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"; Copy-Item "$link\link-mods.ps1", "$link\link-mods.sh" "$Root\mod-link\"
function Swap([string]$file, [string]$old, [string]$new) {
    $f = "$Root\src\src\$file"; $t = [IO.File]::ReadAllText($f); $n = $t.Replace($old, $new)
    if ($n -eq $t) { throw "not found in ${file}: $old" }
    [IO.File]::WriteAllText($f, $n)
}
foreach ($s in 'Launcher.cs', 'Unlock.cs') { Swap $s 'Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)' "@`"$Root\profile`"" }
Swap 'LauncherTabs.cs' 'Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)' "@`"$Root\desktop`""
Swap 'Launcher.cs' 'Process.Start(new ProcessStartInfo(pathOrUrl) { UseShellExecute = true });' "File.AppendAllText(@`"$Root\opened.txt`", pathOrUrl);"      # no browser opens
$source = [regex]::Match([IO.File]::ReadAllText("$Root\src\src\Remote.cs"), 'DefaultSource = "[^"]+"').Value
Swap 'Remote.cs' $source 'DefaultSource = "http://127.0.0.1:9/none.json"'
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }
$exe = "$Root\src\bin\BattleTechUCUSetup.exe"

# The rule.
$null = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
function First([string]$known, [string]$dest) { $s = New-Object ReleaseGate.LauncherSettings; $s.Install = $known; [ReleaseGate.Launcher]::FirstInstall($s, $dest) }
function Fake([string]$name) { Put "$Root\rule\$name\BattleTech.exe" 'x'; Put "$Root\rule\$name\.btu6-install.tsv" 'x'; Put "$Root\rule\$name\Managed\Assembly-CSharp.dll" 'x'; "$Root\rule\$name" }
$have = Fake 'have'; $half = Fake 'half'; Put "$half\.btu6-updating" ''
$two = "$Root\rule\two"; Put "$two\BattleTech.exe" 'x'; Put "$two\.btu6-install.tsv" 'x'; Put "$two\BattleTech_Data\Managed\Assembly-CSharp.dll" 'x'
Check 'nothing installed, a new folder: offered' (First '' "$Root\rule\new")
Check 'the known install is gone from the disk: offered' (First "$Root\rule\gone" "$Root\rule\new")
Check 'a first install that stopped halfway: offered when it finishes' (First '' $half)
Check 'an update of the known install: not offered' (-not (First $have $have))
Check 'an update that stopped halfway: not offered' (-not (First $half $half))
Check 'an install the settings don''t know: not offered' (-not (First '' $have))
Check 'a second copy in another folder: not offered' (-not (First $have "$Root\rule\new"))
Check '3.x over 2.x: not offered' (-not (First '' $two))

# Two small 3.x packages, each beside the installer, for the window: the second updates the first.
New-SynthInstalls "$Root\game"
$steam = "$Root\game\steam"; $p = "$Root\player"
Put "$p\steam_appid.txt" '637090'; Put "$p\Managed\Assembly-CSharp.dll" ('c' * 40000); Put "$p\CoreCLR\coreclr.dll" ('r' * 30000)
New-Item -ItemType Directory "$p\BattleTech_Data" | Out-Null; Copy-Item "$steam\BattleTech_Data\resources.assets" "$p\BattleTech_Data\"
Put "$p\ModSupport\winhttp.dll" 'w'; Put "$p\ModSupport\battlehinge_config.ini" "enabled=true`r`n"; Put "$p\ModSupport\ModTek\lib\ModTek.Preloader.dll" 'm'; Put "$p\ModSupport\ModTek\mod.json" '{"Name":"ModTek"}'
Add-Type -OutputAssembly "$p\BattleTech.exe" -OutputType ConsoleApplication -TypeDefinition 'using System.Reflection; [assembly: AssemblyFileVersion("7000.0.1.1")] [assembly: AssemblyVersion("1.0.0.0")] public static class Stub { public static void Main() { } }'
# The pack refuses an unsigned exe in a Unity 7 player unless the retail install holds the same file (as lines.ps1).
New-Item -ItemType Directory "$steam\stub" | Out-Null; Copy-Item "$p\BattleTech.exe" "$steam\stub\"
foreach ($k in 1, 2) {
    Put "$p\BattleTech_Data\three.bin" ("$k" * 50000)
    if ($k -eq 2) { $big = [IO.File]::Create("$p\BattleTech_Data\big.bin"); $big.SetLength(600MB); $big.Dispose() }     # an update that takes long enough to press a button in
    $o = & "$Root\src\bin\ReleasePack.exe" --player $p --retail $steam --key "$Root\key.txt" --out "$Root\pkg$k"
    if ($LASTEXITCODE -ne 0) { $o; throw "pack $k failed" }
    Copy-Item $exe "$Root\pkg$k\setup.exe"
}
Put "$Root\list\mods.json" '{"schema":1,"mods":[]}'
. (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
$exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\window-first-shortcut.ps1`" -Root `"$Root`" -Log `"$Root\window.log`"" 400
Get-Content "$Root\window.log"
Check "the window legs (exit $exit)" ($exit -eq 0)
if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
