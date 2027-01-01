# The launcher window's side of replacing the original BATTLETECH (src/ReplaceWindow.cs), on a hidden desktop: window-replace.ps1 drives
# it. -Kit is the -Root of a finished replace.ps1 run, for its packages and synthetic originals. The build under test keeps its
# settings under -Root, reads no release online, and writes a file instead of opening Steam.
param([Parameter(Mandatory)][string]$Root, [Parameter(Mandatory)][string]$Kit)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root); $Kit = [IO.Path]::GetFullPath($Kit)
$gate = Split-Path $PSScriptRoot
New-Item -ItemType Directory -Force "$Root\src", "$Root\profile", "$Root\none", "$Root\i", "$Root\mod-link" | Out-Null
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"
Copy-Item (Join-Path (Split-Path $gate) 'mod-link\link-mods.ps1'), (Join-Path (Split-Path $gate) 'mod-link\link-mods.sh') "$Root\mod-link\"
[IO.File]::WriteAllText("$Root\steam.cmd", "@echo opened> `"$Root\steam-opened.txt`"`r`n")
function Swap([string]$file, [string]$old, [string]$new) {
    $f = "$Root\src\src\$file"; $t = [IO.File]::ReadAllText($f)
    if (-not $t.Contains($old)) { throw "$old wasn't found in $file" }
    [IO.File]::WriteAllText($f, $t.Replace($old, $new))
}
foreach ($s in 'Launcher.cs', 'Unlock.cs', 'ReplacedFolder.cs') { Swap $s 'Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)' "@`"$Root\profile`"" }
Swap 'Launcher.cs' '"steam://validate/637090"' "@`"$Root\steam.cmd`""
$f = "$Root\src\src\Remote.cs"; [IO.File]::WriteAllText($f, ([IO.File]::ReadAllText($f) -replace 'DefaultSource = "[^"]+"', 'DefaultSource = "http://127.0.0.1:9/none.json"'))
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }
Copy-Item -Recurse "$Kit\p2" "$Root\pkg"; Remove-Item "$Root\pkg\s.exe" -ErrorAction SilentlyContinue
Copy-Item "$Root\src\bin\BattleTechUCUSetup-u7.exe" "$Root\pkg\setup.exe"
. (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
$exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\window-replace.ps1`" -Root `"$Root`" -Original `"$Kit\orig\steam`" -Player `"$Kit\v2`" -Log `"$Root\window.log`"" 240
Get-Content "$Root\window.log"
if ($exit) { "FAILED (exit $exit)"; exit 1 } else { 'ALL OK'; exit 0 }
