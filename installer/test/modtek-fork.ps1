# Tests shipping UCU's ModTek fork release (tools/mod-bootstrap: modtek-fork.json, check-modtek-fork.ps1, stage-modsupport.ps1 -CoreClr):
# the check passes on a folder that is the newest release plus its marker, and fails on a changed file, a missing marker, a missing file and a marker
# that names another zip; a zip that is not the release asset GitHub records is refused by the check and by the stager before it writes anything; the installer's ApplyMods (Unity 7 build) puts a ModSupport\ModTek that passes
# the check into Mods\ModTek, over a stock ModTek folder and over a link to a pack's own ModTek (which stays untouched).
# Usage: modtek-fork.ps1 -Setup <BattleTechUCUSetup-u7.exe> [-Zip <the newest release's ModTek-Unity7.zip>] [-Other <another zip>]
# Without -Zip the newest release's asset is downloaded (needs the network). Prints PASS/FAIL per case and "MODTEK FORK TESTS PASS" or "... FAIL" last.
param([Parameter(Mandatory)][string]$Setup, [string]$Zip, [string]$Other)
$ErrorActionPreference = 'Stop'
$boot = Join-Path $PSScriptRoot '..\..\mod-bootstrap'
. (Join-Path $boot 'modtek-fork.ps1')
$work = Join-Path ([IO.Path]::GetTempPath()) ('modtek-fork-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory $work | Out-Null
$fails = 0
function Case($name, [bool]$ok, $detail) { if ($ok) { "PASS $name" } else { "FAIL $name :: $detail"; $script:fails++ } }
function Check([string]$dir) {
    $ErrorActionPreference = 'Continue'
    $out = & powershell -NoProfile -File (Join-Path $boot 'check-modtek-fork.ps1') -ModTek $dir -Zip $script:Zip 2>&1 | ForEach-Object { "$_" } | Out-String
    @{ Code = $LASTEXITCODE; Out = $out }
}
try {
    $rel = Get-ModTekForkZip $Zip; $Zip = $rel.Zip
    $x = Join-Path $work 'zip'; Expand-Archive -LiteralPath $Zip -DestinationPath $x
    $good = Join-Path $work 'good'; Copy-Item (Join-Path $x 'Mods\ModTek') $good -Recurse
    [IO.File]::WriteAllText((Join-Path $good $ModTekForkMarker), (Get-ModTekForkMarker $rel))
    $r = Check $good
    Case 'release folder plus marker passes' ($r.Code -eq 0 -and $r.Out -match 'MODTEK FORK OK') $r.Out
    Add-Content -LiteralPath (Join-Path $good 'lib\ModTek.dll') 'x'
    $r = Check $good
    Case 'a changed file fails and is named' ($r.Code -eq 1 -and $r.Out -match 'differs\s+lib.ModTek\.dll') $r.Out
    Copy-Item (Join-Path $x 'Mods\ModTek\lib\ModTek.dll') (Join-Path $good 'lib\ModTek.dll') -Force
    Remove-Item (Join-Path $good 'LICENSE')
    $r = Check $good
    Case 'a missing file (LICENSE) fails' ($r.Code -eq 1 -and $r.Out -match 'missing\s+LICENSE') $r.Out
    Copy-Item (Join-Path $x 'Mods\ModTek\LICENSE') $good
    [IO.File]::WriteAllText((Join-Path $good $ModTekForkMarker), (Get-ModTekForkMarker $rel).Replace($rel.Sha256, ('0' * 64)))
    $r = Check $good
    Case 'a marker naming another zip fails' ($r.Code -eq 1 -and $r.Out -match 'stale\s+UCU-MODTEK-FORK') $r.Out
    Remove-Item (Join-Path $good $ModTekForkMarker)
    $r = Check $good
    Case 'a missing marker fails' ($r.Code -eq 1 -and $r.Out -match 'missing\s+UCU-MODTEK-FORK') $r.Out
    if ($Other) {
        $ErrorActionPreference = 'Continue'
        $o = & powershell -NoProfile -File (Join-Path $boot 'check-modtek-fork.ps1') -ModTek $good -Zip $Other 2>&1 | Out-String; $c = $LASTEXITCODE
        $dest = Join-Path $work 'dest'
        $s = & powershell -NoProfile -File (Join-Path $boot 'stage-modsupport.ps1') -Dest $dest -CoreClr -ModTekZip $Other 2>&1 | Out-String; $sc = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        Case 'a zip that is not the release asset is refused by the check' ($c -ne 0 -and $o -match 'is not the ModTek') $o
        Case 'a zip that is not the release asset is refused by the stager before it writes' ($sc -ne 0 -and $s -match 'is not the ModTek' -and -not (Test-Path $dest)) $s
    }
    # ApplyMods over a stock ModTek folder and over a link to a pack's own ModTek
    $asm = [Reflection.Assembly]::LoadFrom((Resolve-Path $Setup).Path); $inst = $asm.GetType('ReleaseGate.Installer')
    [IO.File]::WriteAllText((Join-Path $good $ModTekForkMarker), (Get-ModTekForkMarker $rel))
    foreach ($case in 'stock', 'link') {
        $g = Join-Path $work "install-$case"; New-Item -ItemType Directory (Join-Path $g 'Mods') | Out-Null
        New-Item -ItemType Directory (Join-Path $g 'ModSupport') | Out-Null
        Copy-Item $good (Join-Path $g 'ModSupport\ModTek') -Recurse
        [IO.File]::WriteAllText((Join-Path $g 'ModSupport\winhttp.dll'), 'loader'); [IO.File]::WriteAllText((Join-Path $g 'ModSupport\battlehinge_config.ini'), "target_assembly=Mods\ModTek\lib\UcuCoreClrBootstrap.dll`r`n")
        $own = Join-Path $work "pack-$case"; New-Item -ItemType Directory (Join-Path $own 'lib') | Out-Null
        [IO.File]::WriteAllText((Join-Path $own 'lib\ModTek.dll'), 'a pack ModTek 4'); [IO.File]::WriteAllText((Join-Path $own 'lib\stale.dll'), 'stale')
        if ($case -eq 'stock') { Copy-Item $own (Join-Path $g 'Mods\ModTek') -Recurse } else { New-Item -ItemType Junction -Path (Join-Path $g 'Mods\ModTek') -Target $own | Out-Null }
        $msg = $inst.GetMethod('ApplyMods').Invoke($null, [object[]]@([string]$g, [bool]$true))
        $r = Check (Join-Path $g 'Mods\ModTek')
        Case "ApplyMods over a $case ModTek installs the release" ($r.Code -eq 0 -and $msg -match 'universal ModTek') "$msg $($r.Out)"
        if ($case -eq 'stock') { Case 'ApplyMods removes the old ModTek files left in lib' (-not (Test-Path (Join-Path $g 'Mods\ModTek\lib\stale.dll'))) 'lib\stale.dll is still there' }
        if ($case -eq 'link') { Case 'ApplyMods leaves the pack own ModTek untouched' ((Get-Content (Join-Path $own 'lib\ModTek.dll') -Raw) -eq 'a pack ModTek 4' -and -not ((Get-Item (Join-Path $g 'Mods\ModTek')).Attributes -band 'ReparsePoint')) '' }
    }
}
finally { Get-ChildItem $work -Recurse -Force -Attributes ReparsePoint -ErrorAction SilentlyContinue | ForEach-Object { $_.Delete() }; Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue }
if ($fails) { "MODTEK FORK TESTS FAIL ($fails)"; exit 1 } else { 'MODTEK FORK TESTS PASS' }
