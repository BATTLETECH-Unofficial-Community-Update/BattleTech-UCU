# The Windows launcher left open while a release is published (public issue 206), driven in its window: a launcher that already read a
# release finds and installs the next one, and Update now works while the install folder is still being read.
#   test/release-while-open.ps1 -Root <new folder> [-Gate <another commit's tools\release-gate, as a control>]
# Feed, install and launcher settings are all under -Root. The window runs on a hidden desktop (this script again, with -Window).
# Harness step: the launcher under test waits 3 s in its BATTLETECH check and 4 s in its folder read, as a slow disk would.
param([Parameter(Mandatory)][string]$Root, [string]$Retail, [string]$Gate, [int]$Port = 18769, [switch]$Window)
$ErrorActionPreference = 'Stop'
$Root = [IO.Path]::GetFullPath($Root)
$inst = "$Root\inst"; $log = "$Root\window.log"; $url = "http://127.0.0.1:$Port/release.json"; $fail = 0
$quiet = "--steam-root `"$Root\no-steam`" --backup-root `"$Root\no-steam`""

# By command line: the Python that Start-Process returns may only be a stub, whose child does the serving.
function Unserve {
    Get-CimInstance Win32_Process -Filter "Name like 'py%'" | Where-Object { $_.CommandLine -like '*srv.py*' -and $_.CommandLine -like "*--port $Port *" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
}

if ($Window) {
    function Say([string]$s) { Add-Content -LiteralPath $log $s }
    function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
    trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; exit 2 }
    . (Join-Path $PSScriptRoot 'win.ps1')
    $py = (& py -3 -c 'import sys; print(sys.executable)').Trim()
    function Serve([int]$v, [string]$tag) {
        Unserve
        $null = Start-Process $py -ArgumentList "`"$PSScriptRoot\srv.py`"", '--dir', "`"$Root\serve$v`"", '--log', "`"$Root\srv.log`"", '--port', $Port, '--tag', $tag -WindowStyle Hidden
        Start-Sleep 2
    }
    function Kids { [Win]::Tops($wp) | ForEach-Object { [Win]::Children($_) } | Where-Object { [Win]::Visible($_) } }
    function Texts { (Kids | ForEach-Object { [Win]::Text($_) }) -join "`n" }
    function Button([string]$text) { Kids | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -eq $text -and [Win]::IsWindowEnabled($_) } | Select-Object -First 1 }
    function Press([string]$text) { if (-not (WaitFor { $script:b = Button $text; $script:b } 30)) { throw "no button '$text' in: $(Texts)" }; [Win]::Click($b) }
    function Open { $script:wp = [Win]::Start("$Root\src\bin\BattleTechUCUSetup.exe", "--remote $url --official-mods-source `"$Root\list`" $quiet", $Root) }
    function Quit { Stop-Process -Id $wp -Force; $null = WaitFor { -not (Get-Process -Id $wp -ErrorAction SilentlyContinue) } 10 }
    function Same2 { (Get-FileHash "$inst\BattleTech_Data\a.bin").Hash -eq (Get-FileHash "$Root\p2\BattleTech_Data\a.bin").Hash }

    Serve 1 'v3.2.0-3B'; Open
    if (-not (WaitFor { Button 'Next' } 40)) { throw "step 1 never finished (running: $([bool](Get-Process -Id $wp -ErrorAction SilentlyContinue))): $(Texts)" }
    Start-Sleep 6
    Press 'Cancel'
    Check 'Home: up to date with the release it opened on' (WaitFor { (Texts) -match "Release v3\.2\.0-3B: you're up to date" } 20)
    Serve 2 'v3.2.2-3B'
    Press 'Check for updates'
    $found = WaitFor { (Texts) -match 'Release v3\.2\.2-3B is available' } 20
    Check 'a release published while it is open: Check for updates finds it' $found
    if ($found) {
        Press 'Update now'
        Check 'Update now installs it' ((WaitFor { (Texts) -match 'UCU is updated to v3\.2\.2-3B' } 90) -and (Same2))
    }
    [Win]::Shot(([Win]::Tops($wp) | Where-Object { [Win]::Text($_) -like '*(UCU) Launcher*' } | Select-Object -First 1), "$Root\stale.png"); Quit

    Copy-Item "$Root\inst1\*" $inst -Recurse -Force
    if (Same2) { throw 'the old install was not put back' }
    Open
    if (-not (WaitFor { Button 'Next' } 40)) { throw "step 1 never finished (running: $([bool](Get-Process -Id $wp -ErrorAction SilentlyContinue))): $(Texts)" }
    Start-Sleep 1       # the folder read has begun
    Press 'Cancel'; Press 'Update now'
    Check 'Update now while the folder is still being read: it installs' ((WaitFor { (Texts) -match 'UCU is updated to v3\.2\.2-3B' } 90) -and (Same2))
    [Win]::Shot(([Win]::Tops($wp) | Where-Object { [Win]::Text($_) -like '*(UCU) Launcher*' } | Select-Object -First 1), "$Root\busy.png"); Say ("window: " + ((Texts) -replace "`r?`n", ' | ')); Quit
    exit [int]($fail -gt 0)
}

. (Join-Path $PSScriptRoot '..\..\UcuPaths.ps1')
if (-not $Retail) { $Retail = Get-UcuPath retail_install -Required }
if (-not $Gate) { $Gate = Split-Path $PSScriptRoot }
if (Test-Path $Root) { throw "Root exists: $Root" }
& (Join-Path $PSScriptRoot 'make.ps1') -Root $Root -Retail $Retail | Out-Null
[Reflection.Assembly]::LoadFrom("$Root\tools\BattleTechUCUSetup.exe") | Out-Null
$null = [ReleaseGate.Volumes]::WriteParts("$Root\pkg1", "$Root\serve1", 'test1', 16MB, $null, [Threading.CancellationToken]::None)
Copy-Item "$Root\pkg1\package-u7.vault" "$Root\serve1"
Remove-Item "$Root\serve2\BattleTechUCUSetup.exe"      # no newer launcher to offer: launcher-update.ps1 covers that
$link = Join-Path (Split-Path $PSScriptRoot | Split-Path) 'mod-link'
New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link", "$Root\list", "$Root\no-steam", "$Root\profile\BattleTechUCU-U7" | Out-Null
Copy-Item "$Gate\src" "$Root\src" -Recurse; Copy-Item "$Gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$Gate\build.ps1" "$Root\src"; Copy-Item "$link\link-mods.ps1", "$link\link-mods.sh" "$Root\mod-link\"
[IO.File]::WriteAllText("$Root\list\mods.json", '{"schema":1,"mods":[]}')
function Swap([string]$file, [string]$old, [string]$new) {
    $t = [IO.File]::ReadAllText("$Root\src\src\$file"); $n = $t.Replace($old, $new)
    if ($n -eq $t) { throw "$old wasn't found in $file" }
    [IO.File]::WriteAllText("$Root\src\src\$file", $n)
}
foreach ($s in 'Launcher.cs', 'Unlock.cs') { Swap $s 'Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)' "@`"$Root\profile`"" }
Swap 'SetupForm.cs' 'Task.Run(() => Installer.Check(typed))' 'Task.Run(() => { Thread.Sleep(3000); return Installer.Check(typed); })'
Swap 'SetupForm.cs' 'string p = Installer.CheckDest(typed' 'Thread.Sleep(4000); string p = Installer.CheckDest(typed'
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }
Copy-Item "$Root\src\bin\BattleTechUCUSetup.exe" "$Root\pkg1\setup.exe"
& "$Root\pkg1\setup.exe" --retail $Retail --dest $inst --no-mods --steam-root "$Root\no-steam" --backup-root "$Root\no-steam" 2>&1 | Out-Null
if (-not (Test-Path "$inst\.btu6-install.tsv")) { throw 'install failed' }
[IO.File]::WriteAllText("$inst\BattleTech_Data\resources.assets", '"PortVersion":"3.2.0","BuildNumber":"3B"')
Copy-Item $inst "$Root\inst1" -Recurse
[IO.File]::WriteAllText("$Root\profile\BattleTechUCU-U7\launcher.ini", "Install=$inst`r`nRetailFolder=$Retail`r`n")

. (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
try { $exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Root `"$Root`" -Retail `"$Retail`" -Port $Port -Window" 300 }
finally { Unserve }
Get-Content $log
if ($exit -ne 0) { "FAILED (exit $exit)"; exit 1 } else { 'ALL OK'; exit 0 }
