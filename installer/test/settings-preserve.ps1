# Updating UCU must keep a player's edits to data/debug/settings.json, merge new shipped defaults when the shipped file
# changes, report user edits cleanly in Verify, and restore the clean shipped file on --repair.
param(
    [Parameter(Mandatory)][string]$Root,
    [string]$Retail,
    [string]$Bin
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\..\UcuPaths.ps1')
if (-not $Retail) { $Retail = Get-UcuPath retail_install -Required }
if (-not $Bin) { $Bin = Join-Path $UcuRepo 'tools\release-gate\bin' }
if (Test-Path $Root) { throw "Root exists: $Root" }

New-Item -ItemType Directory -Force "$Root\tools", "$Root\no-steam" | Out-Null
Copy-Item "$Bin\*.exe" "$Root\tools"

function Rand([string]$path, [int]$size, [int]$seed) {
    $r = New-Object System.Random $seed
    $b = New-Object byte[] $size
    $r.NextBytes($b)
    New-Item -ItemType Directory -Force (Split-Path $path) | Out-Null
    [IO.File]::WriteAllBytes($path, $b)
}
function Hash([string]$p) { (Get-FileHash -LiteralPath $p).Hash }
function Damage([string]$p) {
    $t = (Get-Item -LiteralPath $p).LastWriteTimeUtc
    $fs = [IO.File]::Open($p, 'Open', 'ReadWrite')
    try { $fs.Position = 5000; $b = $fs.ReadByte(); $fs.Position = 5000; $fs.WriteByte(($b -bxor 0xFF)) } finally { $fs.Dispose() }
    (Get-Item -LiteralPath $p).LastWriteTimeUtc = $t
}

$settingsRel = 'BattleTech_Data\StreamingAssets\data\debug\settings.json'
$shippedV1 = [IO.File]::ReadAllText((Join-Path $UcuRepo 'Project\Assets\StreamingAssets\data\debug\settings.json'))

$p1 = "$Root\p1"
New-Item -ItemType Directory -Force "$p1\BattleTech_Data\StreamingAssets\data\debug", "$p1\CoreCLR" | Out-Null
Copy-Item "$Retail\BattleTech.exe" $p1
[IO.File]::WriteAllText("$p1\steam_appid.txt", '637090')
Rand "$p1\CoreCLR\coreclr.dll" (100KB) 9
Rand "$p1\BattleTech_Data\a.bin" (2MB) 1
Rand "$p1\BattleTech_Data\b.bin" (3MB) 2
[IO.File]::WriteAllText("$p1\$settingsRel", $shippedV1, (New-Object Text.UTF8Encoding $false))

$p2 = "$Root\p2"
Copy-Item -Recurse $p1 $p2
Rand "$p2\BattleTech_Data\a.bin" (2MB) 11

$p3 = "$Root\p3"
Copy-Item -Recurse $p2 $p3
Rand "$p3\BattleTech_Data\a.bin" (2MB) 12
$v3Obj = $shippedV1 | ConvertFrom-Json
$v3Obj | Add-Member -NotePropertyName 'newUcuFlag' -NotePropertyValue $true
$v3Obj.loggerLevels += [pscustomobject]@{ k = 'NewLogger'; v = 'Log' }
$v3Obj.fileLogAppenders += 'NewAppender'
[IO.File]::WriteAllText("$p3\$settingsRel", ($v3Obj | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding $false))

foreach ($v in 1, 2, 3) {
    & "$Root\tools\ReleasePack.exe" --player "$Root\p$v" --retail $Retail --key "$Root\test-key.txt" --out "$Root\pkg$v" | Out-Null
    if ($LASTEXITCODE -ne 0) { throw "pack $v failed" }
}

$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
$ErrorActionPreference = 'Continue'
function Run([string]$pkg, [string]$dest, [switch]$Repair) {
    Copy-Item "$Root\tools\BattleTechUCUSetup.exe" "$Root\$pkg\setup-under-test.exe" -Force
    $a = @('--retail', $Retail, '--dest', $dest, '--no-mods', '--steam-root', "$Root\no-steam", '--backup-root', "$Root\no-steam")
    if ($Repair) { $a += '--repair' }
    $script:out = (& "$Root\$pkg\setup-under-test.exe" @a 2>&1 | ForEach-Object { "$_" }) -join ' '
    $script:code = $LASTEXITCODE
}
function Verify([string]$dest) {
    $script:out = (& "$Root\tools\BattleTechUCUSetup.exe" --verify $dest 2>&1 | ForEach-Object { "$_" }) -join ' '
    $script:code = $LASTEXITCODE
}

# 1. Fresh install writes exact v1 settings.json.
$d = "$Root\install"
Run 'pkg1' $d
$sPath = Join-Path $d $settingsRel
Check "1. fresh v1 install exits 0 (got $code)" ($code -eq 0)
Check "1. v1 settings.json matches shipped v1" ((Hash $sPath) -eq (Hash "$p1\$settingsRel"))

# 2. User edits settings.json; update to v2 (unchanged shipped settings) preserves edits byte-for-byte.
$uObj = (Get-Content -Raw $sPath) | ConvertFrom-Json
$uObj | Add-Member -NotePropertyName 'testToolsEnabled' -NotePropertyValue $true -Force
($uObj.loggerLevels | Where-Object { $_.k -eq '*' }).v = 'Log'
$uObj.loggerLevels += [pscustomobject]@{ k = 'MyMod'; v = 'Debug' }
[IO.File]::WriteAllText($sPath, ($uObj | ConvertTo-Json -Depth 10), (New-Object Text.UTF8Encoding $false))
$editedSha = Hash $sPath

Run 'pkg2' $d
Check "2. update to v2 exits 0 (got $code)" ($code -eq 0)
Check "2. v2 updated a.bin" ((Hash "$d\BattleTech_Data\a.bin") -eq (Hash "$p2\BattleTech_Data\a.bin"))
Check "2. v2 preserved edited settings.json byte-for-byte" ((Hash $sPath) -eq $editedSha)

# 3. Verify passes with user-edit note and does not mark settings.json stale; damaged b.bin still fails Verify.
Verify $d
$recBefore = Get-Content "$d\.btu6-install.tsv" | Where-Object { $_ -like "*settings.json*" }
Check "3. verify on edited install exits 0 and notes settings.json (got $code)" ($code -eq 0 -and $out -match 'settings\.json' -and $recBefore -notmatch "`t-`t")
Damage "$d\BattleTech_Data\b.bin"
Verify $d
$recAfter = Get-Content "$d\.btu6-install.tsv" | Where-Object { $_ -like "*settings.json*" }
Check "3. verify with damaged b.bin exits 4 naming b.bin without staling settings.json (got $code)" ($code -eq 4 -and $out -match 'b\.bin' -and $recAfter -notmatch "`t-`t")
Run 'pkg2' $d
Check "3. update after verify restores b.bin while still preserving settings.json" ($code -eq 0 -and (Hash "$d\BattleTech_Data\b.bin") -eq (Hash "$p2\BattleTech_Data\b.bin") -and (Hash $sPath) -eq $editedSha)

# 4. Update to v3 (shipped settings changed) merges user edits with new shipped defaults.
Run 'pkg3' $d
$mergedRaw = Get-Content -Raw $sPath
$merged = $mergedRaw | ConvertFrom-Json
$starLevel = ($merged.loggerLevels | Where-Object { $_.k -eq '*' }).v
$myModLevel = ($merged.loggerLevels | Where-Object { $_.k -eq 'MyMod' }).v
$newLoggerLevel = ($merged.loggerLevels | Where-Object { $_.k -eq 'NewLogger' }).v
Check "4. update to v3 exits 0 and logs merge (got $code)" ($code -eq 0 -and $out -match 'Merged your edits')
Check "4. merged JSON is multi-line and valid" (($mergedRaw -split "`n").Count -gt 10)
Check "4. merged keeps user keys and adds v3 defaults" ($merged.testToolsEnabled -eq $true -and $starLevel -eq 'Log' -and $myModLevel -eq 'Debug' -and $merged.newUcuFlag -eq $true -and $newLoggerLevel -eq 'Log' -and ($merged.fileLogAppenders -contains 'ModLoader') -and ($merged.fileLogAppenders -contains 'NewAppender'))

# 5. Repeat update to v3 is idempotent.
$mergedSha = Hash $sPath
Run 'pkg3' $d
Check "5. repeat v3 update keeps merged settings.json untouched" ($code -eq 0 -and (Hash $sPath) -eq $mergedSha)

# 6. Unparseable hand-edited settings.json is kept untouched when shipped settings.json changes.
$dBad = "$Root\install-bad"
Run 'pkg1' $dBad
$badPath = Join-Path $dBad $settingsRel
[IO.File]::WriteAllText($badPath, "// user comment`n" + $shippedV1.TrimEnd() + "`n", (New-Object Text.UTF8Encoding $false))
$badSha = Hash $badPath
Run 'pkg3' $dBad
Check "6. unparseable settings.json kept untouched on v3 update (got $code)" ($code -eq 0 -and (Hash $badPath) -eq $badSha -and $out -match 'could not be merged')

# 7. Deleting settings.json and updating restores shipped settings.json.
Remove-Item $sPath
Run 'pkg3' $d
Check "7. deleting settings.json and updating restores v3 file" ($code -eq 0 -and (Hash $sPath) -eq (Hash "$p3\$settingsRel"))

# 8. --repair restores clean shipped settings.json and Verify reports clean afterwards.
$dRepair = "$Root\install-repair"
Run 'pkg1' $dRepair
$repSettings = Join-Path $dRepair $settingsRel
[IO.File]::WriteAllText($repSettings, '{"testToolsEnabled": true}', (New-Object Text.UTF8Encoding $false))
Run 'pkg3' $dRepair -Repair
Check "8. --repair restores shipped v3 settings.json (got $code)" ($code -eq 0 -and (Hash $repSettings) -eq (Hash "$p3\$settingsRel"))
Verify $dRepair
Check "8. verify after --repair is clean without user-edit note (got $code)" ($code -eq 0 -and $out -notmatch 'user edits')

# 9. Control: unedited install updated v1 -> v3 gets exact v3 shipped settings.json.
$dCtrl = "$Root\install-ctrl"
Run 'pkg1' $dCtrl
Run 'pkg3' $dCtrl
Check "9. control unedited v1 -> v3 gets exact v3 settings.json" ($code -eq 0 -and (Hash (Join-Path $dCtrl $settingsRel)) -eq (Hash "$p3\$settingsRel"))

if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
