# Packs a release-built Mac player on the machine that built it, so no build is copied between machines (Sam, 2026-12-18).
#   pack-release.ps1 -Version 3.1.2-2B -Previous 3.1.1-2B -Build <workspace>\builds\u7-mac-312-2B -PostChecks <its postchecks.tsv>
#       -ModTek 5.0.18-UCU -Dylib 32C99D10 [-Check]
# Needs in the workspace (the repo's parent): ReleaseManager\mac (ReleasePackMac.exe, ReleasePublish.exe, ucu-macos-arm64-u7 and, beside it for prepare, ucu-setup-macos-arm64-u7.zip),
# ReleaseManager\keys (content-key-mac.txt, master-secret.txt), mac-retail-637093, gog-mac-retail, ReleasePack-mac-u7-<Previous>.
# Writes ReleasePack-mac-u7-<Version> and ReleaseAssets-mac-u7-<Version>, and PACK-DONE.txt in the evidence folder
# (.hermes\reports\release-mac-<Version>). -Check only tests that every input is there. Upload and publish stay separate steps.
param([Parameter(Mandatory)][string]$Version, [Parameter(Mandatory)][string]$Previous, [Parameter(Mandatory)][string]$Build,
    [Parameter(Mandatory)][string]$PostChecks, [Parameter(Mandatory)][string]$ModTek, [Parameter(Mandatory)][string]$Dylib, [switch]$Check)
$ErrorActionPreference = 'Continue'
. (Join-Path $PSScriptRoot '..\..\UcuPaths.ps1')
$w = $UcuWorkspace; $rm = "$w\ReleaseManager"; $bin = "$rm\mac"
$out = "$w\ReleasePack-mac-u7-$Version"; $assets = "$w\ReleaseAssets-mac-u7-$Version"; $prev = "$w\ReleasePack-mac-u7-$Previous"
$e = "$UcuRepo\.hermes\reports\release-mac-$Version"; New-Item -ItemType Directory -Force $e | Out-Null
function Finish($m) { $m | Set-Content "$e\PACK-DONE.txt"; $m; if ($m -like 'STOP*') { exit 1 }; exit 0 }

$editor = Get-UcuPath unity_editor   # <editor folder>\Editor\Unity.exe, or the editor folder itself
$unity = if ($editor -like '*\Editor\Unity.exe') { Split-Path (Split-Path $editor) } else { $editor }
$need = @("$bin\ReleasePackMac.exe", "$bin\ReleasePublish.exe", "$bin\ucu-macos-arm64-u7", "$bin\ucu-setup-macos-arm64-u7.zip", "$rm\keys\content-key-mac.txt",
    "$rm\keys\master-secret.txt", "$w\mac-retail-637093", "$w\gog-mac-retail", $prev, "$unity\Editor", "$Build\BattleTech.app", "$Build\ModSupport", $PostChecks)
$missing = @($need | Where-Object { -not (Test-Path -LiteralPath $_) })
if ($missing.Count) { Finish "STOP missing $($missing -join ', ')" }
if (Select-String -Quiet -LiteralPath $PostChecks -Pattern '^FAIL') { Finish 'STOP the build has a failed post-check' }
if ((Test-Path $out) -or (Test-Path $assets)) { Finish 'STOP output exists' }
$fork = (Get-ChildItem "$Build\ModSupport" -Recurse -Filter UCU-MODTEK-FORK.txt | Get-Content -Raw) -join ' '
if ($fork -notmatch [regex]::Escape($ModTek)) { Finish "STOP ModSupport does not carry ModTek $ModTek" }
$dy = @(Get-ChildItem "$Build\ModSupport" -Recurse -Filter libbattlehinge.dylib | ForEach-Object { (Get-FileHash $_.FullName).Hash.Substring(0, 8) })
if ($dy.Count -lt 1 -or @($dy | Where-Object { $_ -ne $Dylib }).Count) { Finish "STOP loader is $dy, not $Dylib" }
& powershell -NoProfile -ExecutionPolicy Bypass -File "$UcuRepo\tools\mod-bootstrap\check-modtek-fork.ps1" -ModTek "$Build\ModSupport\ModTek" > "$e\fork.txt" 2>&1
if ($LASTEXITCODE) { Finish 'STOP ModTek check failed' }
if ($Check) { 'CHECK OK: every input is here'; exit 0 }

& "$bin\ReleasePackMac.exe" --player $Build --retail "$w\mac-retail-637093" --gog "$w\gog-mac-retail" --mac-key "$rm\keys\content-key-mac.txt" `
    --master-secret "$rm\keys\master-secret.txt" --unlock-url https://btucu-unlock.internetdadco.workers.dev --unity $unity --previous $prev --out $out > "$e\pack.out" 2> "$e\pack.err"
if ($LASTEXITCODE) { Finish "STOP pack exit $LASTEXITCODE" }
$bad = @(Get-ChildItem "$out\ucu-manifest-mac-u7*.tsv" | ForEach-Object { Get-Content $_.FullName } | Where-Object {
        $c = $_ -split "`t"; $c[3] -eq 'retail' -and $c[0] -cmatch '(^|/)(ModSupport|Mods)/' -and $c[0] -notmatch '/Ionic\.Zip\.dll$' })
if ($bad.Count) { $bad | Set-Content "$e\retail-mod-rows.txt"; Finish "STOP $($bad.Count) mod files marked retail" }
& "$bin\ReleasePublish.exe" prepare --platform mac --package $out --assets $assets --label $Version --ucu-arm64 "$bin\ucu-macos-arm64-u7" > "$e\prepare.out" 2>&1
if ($LASTEXITCODE) { Finish "STOP prepare exit $LASTEXITCODE" }
Finish 'PACKED AND PREPARED'
