# The question about official mods that are new to the player (OfficialMods.TakeNew, SetupForm.CheckOfficial): the comparison and the saved
# record through the launcher's own code, then the window. A made-up list, a stand-in install and the launcher's settings are all under
# -Root, so the user's own launcher.ini and install are neither read nor written, and no network is asked.
#   test/new-official-mods.ps1 -Root <new folder>
# The window part (window-new-official.ps1) runs on a hidden desktop; its pictures go to <Root>\shots. macOS and Linux: new-official-mods.sh.
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root)
$gate = Split-Path $PSScriptRoot; $link = Join-Path (Split-Path $gate) 'mod-link'
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName($path)) | Out-Null; [IO.File]::WriteAllText($path, $text) }

# The build under test, with its settings under -Root and no release to read (as mod-packs.ps1).
New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link", "$Root\profile\BattleTechUCU-U7" | Out-Null
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"; Copy-Item "$link\link-mods.ps1", "$link\link-mods.sh" "$Root\mod-link\"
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
$exe = "$Root\src\bin\BattleTechUCUSetup.exe"

# The launcher's own code. Lists are read from <Root>\list as the launcher reads a local source.
$null = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
$OM = [ReleaseGate.OfficialMods]; $ini = "$Root\profile\BattleTechUCU-U7\launcher.ini"; $OM::Source = "$Root\list"
function Index([string[]]$ids, [string]$version = '1.0') {
    Put "$Root\list\m.zip" 'x'
    $mods = @($ids | Where-Object { $_ } | ForEach-Object { @{ id = $_; name = "$_ Name"; description = "One line about $_."; author = 'tester'; version = $version; asset = 'm.zip'; sha256 = '0' * 64; folder = "Mod$_" } })
    Put "$Root\list\mods.json" (ConvertTo-Json @{ schema = 1; mods = $mods } -Depth 4)
}
function Load { [ReleaseGate.LauncherSettings]::Load() }
# One start of the launcher: the settings from disk, the list, and the ids it would ask about.
function Start-Once { (@($OM::TakeNew((Load), $OM::ReadIndex([Threading.CancellationToken]::None)) | ForEach-Object { $_.Id }) -join ',') }
function Seen { (Load).OfficialSeen }

Index 'A', 'B'
Check 'first run: nothing to ask, the list is recorded' ((Start-Once) -eq '' -and (Seen) -eq 'A,B')
Put $ini "Install=$Root\x`r`nOfficialKnown=A`r`nOfficialChosen=A`r`nExtraArgs=-keep`r`n"
Check 'after a launcher without the record: the same, and the other settings stay' ((Start-Once) -eq '' -and (Seen) -eq 'A,B' -and (Load).OfficialKnown -eq 'A' -and (Load).ExtraArgs -eq '-keep')
$at = (Get-Item $ini).LastWriteTimeUtc; Check 'nothing new: nothing asked, nothing written' ((Start-Once) -eq '' -and (Get-Item $ini).LastWriteTimeUtc -eq $at)
Index 'A', 'C', 'B', 'D'
Check 'new mods: asked about once, in the list''s order' ((Start-Once) -eq 'C,D' -and (Start-Once) -eq '')
Index 'A', 'B', 'C', 'D' '2.0'; Check 'an update to a known mod isn''t new' ((Start-Once) -eq '')
Index 'a', 'B', 'C', 'D'; Check 'an id in other letter case isn''t new' ((Start-Once) -eq '')
Index 'A'; $gone = Start-Once; Index 'A', 'B', 'C', 'D'; Check 'removed and returned: not new' ($gone -eq '' -and (Start-Once) -eq '')
Index @(); Check 'an empty list changes nothing' ((Start-Once) -eq '' -and (Seen) -eq 'A,B,C,D')
Put "$Root\list\mods.json" '<html>'; $threw = $false; try { Start-Once } catch { $threw = $true }
Check 'an unreadable list: no answer, the record as it was' ($threw -and (Seen) -eq 'A,B,C,D')
$many = 1..10 | ForEach-Object { "N$_" }; Index (@('A') + $many)
$fresh = $OM::TakeNew((Load), $OM::ReadIndex([Threading.CancellationToken]::None)); $text = $OM::NewText($fresh)
Check 'ten new mods: eight named, the rest counted' ($text -match 'N8 Name by tester' -and $text -notmatch 'N9 Name' -and $text -match 'and 2 more')

Index 'A', 'B', 'C'
foreach ($bad in '', ',,,', "A,$([char]0)$([char]1)$([char]0xFFFD)", '<<garbage>>') {
    Put $ini "OfficialSeen=$bad`r`nExtraArgs=-keep`r`n"
    $first = Start-Once; $later = Start-Once
    Check "damaged record '$($bad -replace '[^ -~]', '?')': nothing asked, a good record again" ($first -eq '' -and $later -eq '' -and ((Seen) -split ',').Count -eq 3 -and (Load).ExtraArgs -eq '-keep')
}
[IO.File]::WriteAllBytes($ini, [byte[]](0..255)); Check 'a launcher.ini of random bytes: nothing asked' ((Start-Once) -eq '' -and (Start-Once) -eq '')
Put $ini "OfficialSeen=A`r`n"; Set-ItemProperty $ini IsReadOnly $true
$s = Load; $none = @($OM::TakeNew($s, $OM::ReadIndex([Threading.CancellationToken]::None))).Count
Check 'a record that can''t be saved: not asked, so not asked at every start' ($none -eq 0 -and $s.OfficialSeen -eq 'A')
Set-ItemProperty $ini IsReadOnly $false
Check '  and asked once it can' ((Start-Once) -eq 'B,C')

# The window.
$w = "$Root\UCU"
Put "$w\.btu6-install.tsv" 'x'; Put "$w\Managed\Assembly-CSharp.dll" 'x'; Put "$w\BattleTech_Data\resources.assets" '"PortVersion":"3.1.10","BuildNumber":"2B"'
Add-Type -OutputAssembly "$w\BattleTech.exe" -OutputType WindowsApplication -TypeDefinition 'using System; using System.IO; public static class Game { public static void Main() { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "started.txt"), "x"); } }'
Copy-Item $exe "$w\BattleTech UCU Launcher.exe"
. (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
$exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\window-new-official.ps1`" -Root `"$Root`" -Install `"$w`" -Log `"$Root\window.log`"" 300
Get-Content "$Root\window.log"
Check "the window legs (exit $exit)" ($exit -eq 0)
if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
