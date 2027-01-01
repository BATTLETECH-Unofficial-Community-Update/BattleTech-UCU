# The Windows launcher's question about a newer release (Launcher.TakeRelease, LauncherTabs.cs AskUpdate): asked once per release, Not now,
# Update now, an install that is current, the check turned off, and the official-mods question after it.
#   test/ask-update.ps1 -Root <new folder>
# The release feed, a stand-in install and the launcher's settings are all under -Root, so the user's own are neither read nor written. The
# window runs on a hidden desktop (this script again, with -Window); its pictures go to <Root>\shots. Linux: ask-update.sh.
param([Parameter(Mandatory)][string]$Root, [int]$Port = 18768, [switch]$Window)
$ErrorActionPreference = 'Stop'
$Root = [IO.Path]::GetFullPath($Root)
$w = "$Root\UCU"; $ini = "$Root\profile\BattleTechUCU-U7\launcher.ini"; $log = "$Root\window.log"
$fail = 0

if ($Window) {
    function Say([string]$s) { Add-Content -LiteralPath $log $s }
    function Check([string]$what, [bool]$ok) { if ($ok) { Say "ok   $what" } else { Say "FAIL $what"; $script:fail++ } }
    trap { Say "FAIL stopped: $($_.Exception.Message) at $($_.InvocationInfo.ScriptLineNumber)"; if ($script:wp) { Stop-Process -Id $script:wp -Force -ErrorAction SilentlyContinue }; exit 2 }
    . (Join-Path $PSScriptRoot 'win.ps1')
    function Release([string]$tag) { [IO.File]::WriteAllText("$Root\feed\release.json", "{`"tag_name`":`"$tag`",`"assets`":[]}") }
    function Settings([string]$text) { [IO.File]::WriteAllText($ini, "Install=$w`r`n$text") }
    function Asked { ([regex]::Match([IO.File]::ReadAllText($ini), 'ReleaseAsked=([^\r\n]*)')).Groups[1].Value }
    function Top([string]$like) { [Win]::Tops($wp) | Where-Object { [Win]::Visible($_) -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
    function Kids($h) { [Win]::Children($h) | Where-Object { [Win]::Visible($_) } }
    function Texts($h) { (Kids $h | ForEach-Object { [Win]::Text($_) }) -join "`n" }
    function Button([string]$like, $h) { Kids $h | Where-Object { [Win]::Class($_) -like '*BUTTON*' -and [Win]::Text($_) -like $like } | Select-Object -First 1 }
    function Open([string]$home1) {
        $script:wp = [Win]::Start("$w\BattleTech UCU Launcher.exe", "--no-detect --official-mods-source `"$Root\list`"", $w)
        if (-not (WaitFor { $script:top = Top '*(UCU) Launcher*'; $script:top -and (Texts $script:top) -match $home1 } 40)) { throw "Home never showed: $home1" }
    }
    function Quit { Stop-Process -Id $wp -Force; $null = WaitFor { -not (Get-Process -Id $wp -ErrorAction SilentlyContinue) } 10 }
    function Ask { Top 'UCU update' }
    function Silent { -not (WaitFor { Ask } 5) }

    Release 'v3.2.2-3B'; Settings "OfficialSeen=A`r`n"; Open 'v3\.2\.2-3B is available'
    Check 'a newer release: asked, with both versions' ((WaitFor { $script:q = Ask; $script:q } 15) -and (Texts $q) -match 'UCU 3\.2\.2-3B is available\. You have 3\.2\.0-3B\.')
    Start-Sleep -Milliseconds 500; [Win]::Shot($q, "$Root\shots\question.png")
    Check 'the release is recorded, and the official mods wait for the answer' ((Asked) -eq '3.2.2-3B' -and -not (Top 'New official mods'))
    Check 'Play works while it is open' ([Win]::IsWindowEnabled($top) -and [Win]::IsWindowEnabled((Button 'Play' $top)))
    [Win]::Click((Button 'Not now' $q))
    Check 'Not now: it closes, then the new official mod is asked about' ((WaitFor { -not (Ask) } 5) -and (WaitFor { Top 'New official mods' } 10))
    Check 'Home still offers the update' ([bool](Button 'Update now' $top)); Quit
    Open 'v3\.2\.2-3B is available'; Check 'the next start: not asked again' (Silent); Quit

    Release 'v3.2.3-3B'; Open 'v3\.2\.3-3B is available'
    Check 'the next release: asked' ((WaitFor { $script:q = Ask; $script:q } 15) -and (Asked) -eq '3.2.3-3B')
    [Win]::Click((Button 'Update now' $q))
    Check 'Update now: the question closes and the update starts' ((WaitFor { -not (Ask) } 5) -and (WaitFor { (Texts $top) -match 'Updating UCU' } 10)); Quit

    Release 'v3.2.4-3B'; Open 'v3\.2\.4-3B is available'; $null = WaitFor { Ask } 15
    [Win]::Click((Button 'Update now' $top))
    Check "Home's Update now: answers the question too" ((WaitFor { -not (Ask) } 5) -and (WaitFor { (Texts $top) -match 'Updating UCU' } 10)); Quit

    Release 'v3.2.0-3B'; Settings "OfficialSeen=A,B`r`n"; Open "you're up to date"; Check 'a current install: not asked, nothing recorded' ((Silent) -and (Asked) -eq ''); Quit
    Release 'v3.2.2-3B'; Settings "OfficialSeen=A,B`r`nCheckOnStart=0`r`n"; Open 'Not checked yet'; Check 'the check on opening turned off: not asked' ((Silent) -and (Asked) -eq ''); Quit
    Settings "OfficialSeen=A,B`r`n"; Set-ItemProperty $ini IsReadOnly $true
    Open 'v3\.2\.2-3B is available'; Check 'a record that can''t be saved: not asked, so not asked at every start' (Silent); Quit
    Set-ItemProperty $ini IsReadOnly $false
    exit [int]($fail -gt 0)
}

if (Test-Path $Root) { throw "Root exists: $Root" }
$gate = Split-Path $PSScriptRoot; $link = Join-Path (Split-Path $gate) 'mod-link'
New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link", "$Root\feed", "$Root\list", "$Root\shots", (Split-Path $ini), "$w\Managed", "$w\BattleTech_Data" | Out-Null
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"; Copy-Item "$link\link-mods.ps1", "$link\link-mods.sh" "$Root\mod-link\"
function Swap([string]$file, [string]$pattern, [string]$with) {
    $t = [IO.File]::ReadAllText("$Root\src\src\$file"); $n = $t -replace $pattern, $with
    if ($n -eq $t) { throw "$pattern wasn't found in $file" }
    [IO.File]::WriteAllText("$Root\src\src\$file", $n)
}
foreach ($s in 'Launcher.cs', 'Unlock.cs') { Swap $s 'Environment\.GetFolderPath\(Environment\.SpecialFolder\.ApplicationData\)' "@`"$Root\profile`"" }
Swap 'Remote.cs' 'DefaultSource = "[^"]+"' "DefaultSource = `"http://127.0.0.1:$Port/release.json`""
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }

foreach ($f in 'BattleTech.exe', '.btu6-install.tsv', 'Managed\Assembly-CSharp.dll') { [IO.File]::WriteAllText("$w\$f", 'x') }
[IO.File]::WriteAllText("$w\BattleTech_Data\resources.assets", '"PortVersion":"3.2.0","BuildNumber":"3B"')
Copy-Item "$Root\src\bin\BattleTechUCUSetup.exe" "$w\BattleTech UCU Launcher.exe"
[IO.File]::WriteAllText("$Root\list\m.zip", 'x')
$mods = @('A', 'B' | ForEach-Object { @{ id = $_; name = "$_ Name"; description = "About $_."; author = 'tester'; version = '1.0'; asset = 'm.zip'; sha256 = '0' * 64; folder = "Mod$_" } })
[IO.File]::WriteAllText("$Root\list\mods.json", (ConvertTo-Json @{ schema = 1; mods = $mods } -Depth 4))

. (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
$py = (& py -3 -c 'import sys; print(sys.executable)').Trim()
$srv = Start-Process $py -ArgumentList '-m', 'http.server', $Port, '--bind', '127.0.0.1', '--directory', "`"$Root\feed`"" -PassThru -WindowStyle Hidden -RedirectStandardError "$Root\srv.log"
try { $exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -Root `"$Root`" -Window" 400 }
finally { Stop-Process -Id $srv.Id -Force -ErrorAction SilentlyContinue }
Get-Content $log
if ($exit -ne 0) { "FAILED (exit $exit)"; exit 1 } else { 'ALL OK'; exit 0 }
