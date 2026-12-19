# Tests ReleasePublish.exe (src/PublishCli.cs) against github-standin.py: check, verify (equal, then one asset changed),
# publish (refused while the data release lacks package.vault, then both releases public), prune (dry run, keep window,
# keep < 3 refused, a draft never touched) and the stand-in guard.
# Touches no live repository and no server but 127.0.0.1. Usage: publish-cli.ps1 -Exe <ReleasePublish.exe> [-Port 18766] [-WorkRoot <folder>]
# Prints one PASS/FAIL line per case and "PUBLISH CLI TESTS PASS" or "... FAIL" last.
param([Parameter(Mandatory)][string]$Exe, [int]$Port = 18766, [string]$WorkRoot)
$ErrorActionPreference = 'Stop'
$root = if ($WorkRoot) { [IO.Path]::GetFullPath($WorkRoot) } else { [IO.Path]::GetTempPath() }
$work = Join-Path $root ('publish-cli-test-' + [guid]::NewGuid().ToString('N'))
$assets = Join-Path $work 'assets'
New-Item -ItemType Directory -Force $assets | Out-Null
$token = Join-Path $work 'token.txt'; [IO.File]::WriteAllText($token, 'test-token-not-real')
$rng = New-Object Random 7
foreach ($n in 'BattleTechUCU-T-data-01.zip', 'BattleTechUCU-T-data-02.zip', 'BattleTechUCUSetup.exe', 'ucu-manifest.tsv', 'verify.ps1', 'package.vault', 'package-u7.vault') {
    $b = New-Object byte[] (1000 + $rng.Next(5000)); $rng.NextBytes($b); [IO.File]::WriteAllBytes((Join-Path $assets $n), $b)
}
$srv = Start-Process -FilePath py -ArgumentList '-3.12', '-I', (Join-Path $PSScriptRoot 'github-standin.py'), '--port', $Port -PassThru -WindowStyle Hidden
$api = "http://127.0.0.1:$Port"
$h = @{ Authorization = 'Bearer test' }
$fails = 0
function Case($name, [bool]$ok, $detail) { if ($ok) { "PASS $name" } else { "FAIL $name :: $detail"; $script:fails++ } }
function Run([string[]]$a) {
    # PowerShell 5.1 turns a native command's stderr into a terminating error under Stop; the exit code is what counts.
    $ErrorActionPreference = 'Continue'
    $out = & $Exe @a 2>&1 | ForEach-Object { "$_" } | Out-String
    return @{ Code = $LASTEXITCODE; Out = $out }
}
try {
    for ($i = 0; $i -lt 50; $i++) { try { Invoke-RestMethod "$api/repos/T/main" -Headers $h | Out-Null; break } catch { Start-Sleep -Milliseconds 200 } }
    # Seed what an upload leaves: drafts in both repositories, data with every asset, main with the installer, manifest, verify.ps1.
    function Seed($repo, $tag, [string[]]$names, [bool]$pre = $false) {
        $r = Invoke-RestMethod "$api/repos/$repo/releases" -Method Post -Headers $h -ContentType 'application/json' -Body (@{ tag_name = $tag; name = $tag; body = 'b'; draft = $true; prerelease = $pre } | ConvertTo-Json)
        $up = $r.upload_url -replace '\{.*\}$', ''
        foreach ($n in $names) { Invoke-RestMethod "$up`?name=$n" -Method Post -Headers $h -ContentType 'application/octet-stream' -InFile (Join-Path $assets $n) | Out-Null }
    }
    $all = 'BattleTechUCU-T-data-01.zip', 'BattleTechUCU-T-data-02.zip', 'BattleTechUCUSetup.exe', 'ucu-manifest.tsv', 'verify.ps1', 'package.vault'
    $main = 'BattleTechUCUSetup.exe', 'ucu-manifest.tsv', 'verify.ps1'
    Seed 'T/data' 'vT' $all; Seed 'T/main' 'vT' $main
    Seed 'T/data' 'vNoVault' ($all | Where-Object { $_ -ne 'package.vault' }); Seed 'T/main' 'vNoVault' $main
    Seed 'T/data' 'vU7' ('BattleTechUCU-T-data-01.zip', 'package-u7.vault') $true; Seed 'T/main' 'vU7' $main $true; Remove-Item (Join-Path $assets 'package-u7.vault')
    $env:BTUCU_GITHUB_API = "$api/repos/"
    $common = @('--repo', 'T/main', '--data-repo', 'T/data', '--token', $token)

    $r = Run (@('check') + $common + @('--tag', 'vT'))
    Case 'check sees both drafts' ($r.Code -eq 0 -and $r.Out -match 'T/main is reachable; the token can write releases\. Release vT exists \(draft\), 3 files' -and $r.Out -match 'T/data .* Release vT exists \(draft\), 6 files') $r.Out
    $r = Run (@('verify', '--assets', $assets) + $common + @('--tag', 'vT'))
    Case 'verify equal' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 9 assets') $r.Out
    Invoke-RestMethod "$api/_corrupt?repo=T/data&tag=vT&name=BattleTechUCU-T-data-02.zip" -Method Post -Headers $h | Out-Null
    $r = Run (@('verify', '--assets', $assets) + $common + @('--tag', 'vT'))
    Case 'verify catches a changed asset' ($r.Code -eq 1 -and $r.Out -match 'DIFFERS BattleTechUCU-T-data-02\.zip' -and $r.Out -match '1 assets differ') $r.Out
    $r = Run (@('verify', '--assets', $assets) + $common + @('--tag', 'vNoVault'))
    Case 'verify catches a missing asset' ($r.Code -eq 1 -and $r.Out -match 'MISSING package\.vault') $r.Out
    $r = Run (@('publish') + $common + @('--tag', 'vU7'))
    $d = (Invoke-RestMethod "$api/repos/T/data/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'vU7' }
    Case 'publish refuses a Unity 7 release it cannot check for developer-only' ($r.Code -eq 1 -and $r.Out -match "can't be checked for developer-only" -and $d.draft) $r.Out
    $r = Run (@('publish', '--public') + $common + @('--tag', 'vU7'))
    $d = (Invoke-RestMethod "$api/repos/T/data/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'vU7' }
    Case 'publish --public publishes a Unity 7 release to everyone' ($r.Code -eq 0 -and $r.Out -match 'Release vU7 is public' -and -not $d.draft) $r.Out
    $r = Run (@('publish') + $common + @('--tag', 'vNoVault'))
    Case 'publish refuses a data release without package.vault' ($r.Code -eq 1 -and $r.Out -match 'has no package\.vault') $r.Out
    $r = Run (@('publish') + $common + @('--tag', 'vT'))
    $d = (Invoke-RestMethod "$api/repos/T/data/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'vT' }
    $m = (Invoke-RestMethod "$api/repos/T/main/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'vT' }
    Case 'publish makes both public' ($r.Code -eq 0 -and $r.Out -match 'Release vT is public' -and -not $d.draft -and -not $m.draft) $r.Out
    # Prune: 8 published releases in T/prune, each with two data parts, package.vault and the manifest; plus a draft with parts.
    function SeedPublished($repo, $tag, [string[]]$names, [string]$assetRoot = $assets) {
        $r = Invoke-RestMethod "$api/repos/$repo/releases" -Method Post -Headers $h -ContentType 'application/json' -Body (@{ tag_name = $tag; name = $tag; body = 'b'; draft = $false; prerelease = $false } | ConvertTo-Json)
        $up = $r.upload_url -replace '\{.*\}$', ''
        foreach ($n in $names) { Invoke-RestMethod "$up`?name=$n" -Method Post -Headers $h -ContentType 'application/octet-stream' -InFile (Join-Path $assetRoot $n) | Out-Null }
    }
    foreach ($i in 1..8) { SeedPublished 'T/prune' ("p{0:D2}" -f $i) $all }
    Seed 'T/prune' 'pDraft' $all
    $pc = @('--data-repo', 'T/prune', '--token', $token)
    $r = Run (@('prune') + $pc + @('--dry-run'))
    $rel = Invoke-RestMethod "$api/repos/T/prune/releases?page=1" -Headers $h
    Case 'prune dry run removes nothing' ($r.Code -eq 0 -and $r.Out -match 'Would remove 4 data parts' -and $r.Out -match 'from 2 older releases' -and (($rel | ForEach-Object { $_.assets.Count } | Measure-Object -Sum).Sum -eq 9 * 6)) $r.Out
    $r = Run (@('prune') + $pc + @('--keep', '2'))
    Case 'prune refuses a keep below 3' ($r.Code -eq 1 -and $r.Out -match 'at least 3') $r.Out
    $r = Run (@('prune') + $pc)
    $rel = Invoke-RestMethod "$api/repos/T/prune/releases?page=1" -Headers $h
    $by = @{}; foreach ($x in $rel) { $by[$x.tag_name] = $x }
    $old = 'p01', 'p02' | ForEach-Object { $by[$_] }
    $newer = 'p03', 'p08' | ForEach-Object { $by[$_] }
    Case 'prune strips only the two oldest releases' ($r.Code -eq 0 -and $r.Out -match 'Removed 4 data parts' -and
        -not ($old | Where-Object { ($_.assets | Where-Object { $_.name -match '-data-\d+\.zip$' }) -or $_.assets.Count -ne 4 }) -and
        -not ($newer | Where-Object { $_.assets.Count -ne 6 }) -and $by['pDraft'].assets.Count -eq 6) $r.Out
    Case 'prune keeps vault and manifest and notes the removal' (($old | Where-Object { $_.body -match 'removed by housekeeping' -and ($_.assets.name -contains 'package.vault') -and ($_.assets.name -contains 'ucu-manifest.tsv') }).Count -eq 2 -and $by['p03'].body -eq 'b') ($old | ConvertTo-Json -Depth 4)
    $r = Run (@('prune') + $pc)
    Case 'prune is idempotent' ($r.Code -eq 0 -and $r.Out -match 'Removed 0 data parts') $r.Out
    # publish prunes by itself: a 9th published release pushes p03 out of the window.
    Seed 'T/prune' 'pNew' $all; Seed 'T/prunemain' 'pNew' $main
    $r = Run (@('publish', '--repo', 'T/prunemain', '--data-repo', 'T/prune', '--token', $token, '--tag', 'pNew'))
    $by = @{}; foreach ($x in (Invoke-RestMethod "$api/repos/T/prune/releases?page=1" -Headers $h)) { $by[$x.tag_name] = $x }
    Case 'publish prunes the release that fell out of the window' ($r.Code -eq 0 -and $r.Out -match 'Removed 2 data parts' -and $by['p03'].assets.Count -eq 4 -and $by['p04'].assets.Count -eq 6 -and $by['pNew'].assets.Count -eq 6) $r.Out
    Seed 'T/prune' 'pLast' $all; Seed 'T/prunemain' 'pLast' $main
    $r = Run (@('publish', '--repo', 'T/prunemain', '--data-repo', 'T/prune', '--token', $token, '--tag', 'pLast', '--no-prune'))
    $by = @{}; foreach ($x in (Invoke-RestMethod "$api/repos/T/prune/releases?page=1" -Headers $h)) { $by[$x.tag_name] = $x }
    Case 'publish --no-prune leaves the old parts' ($r.Code -eq 0 -and $r.Out -notmatch 'Removed' -and $by['p04'].assets.Count -eq 6) $r.Out
    # The last 2.x release keeps its parts however old it is (Sam, 2026-12-18); the 2.x release before it doesn't.
    foreach ($t in 'v2.0.1', 'v2.0.2', 'v3.0.1', 'v3.0.2', 'v3.0.3', 'v3.0.4', 'v3.0.5', 'v3.0.6') { SeedPublished 'T/prune2x' $t $all }
    $r = Run @('prune', '--data-repo', 'T/prune2x', '--token', $token)
    $by = @{}; foreach ($x in (Invoke-RestMethod "$api/repos/T/prune2x/releases?page=1" -Headers $h)) { $by[$x.tag_name] = $x }
    Case 'prune never strips the last 2.x release' ($r.Code -eq 0 -and $r.Out -match 'Removed 2 data parts' -and $by['v2.0.2'].assets.Count -eq 6 -and $by['v2.0.1'].assets.Count -eq 4) $r.Out
    # Mac fixture: a structurally valid locked Mac v4 header and synthetic package files, no production data or secrets.
    $macPackage = Join-Path $work 'mac-package'; $macData = Join-Path $macPackage 'data'; $macAssets = Join-Path $work 'mac-assets'
    New-Item -ItemType Directory -Force $macData | Out-Null
    $vaultStream = New-Object IO.MemoryStream; $vaultWriter = New-Object IO.BinaryWriter($vaultStream)
    $vaultWriter.Write([Text.Encoding]::ASCII.GetBytes('BTU6GAM4')); $vaultWriter.Write($true); $vaultWriter.Write((New-Object byte[] 16))
    $vaultWriter.Write('http://127.0.0.1:1'); $vaultWriter.Write('mac-steam'); $vaultWriter.Flush()
    [IO.File]::WriteAllBytes((Join-Path $macPackage 'package-mac.vault'), $vaultStream.ToArray())
    $vaultWriter.Dispose(); $vaultStream.Dispose()
    [IO.File]::WriteAllText((Join-Path $macPackage 'ucu-manifest-mac.tsv'), "# synthetic mac manifest`n")
    [IO.File]::WriteAllBytes((Join-Path $macData 'fixture.pak'), [byte[]](1..64))
    $arm = Join-Path $work 'ucu-arm64'; $intel = Join-Path $work 'ucu-x64'; $master = Join-Path $work 'fixture-master.txt'
    [IO.File]::WriteAllBytes($arm, [byte[]](1..32)); [IO.File]::WriteAllBytes($intel, [byte[]](33..64)); [IO.File]::WriteAllText($master, 'fixture-only')
    $r = Run @('prepare', '--platform', 'mac', '--package', $macPackage, '--assets', $macAssets, '--label', 'macR1', '--ucu-arm64', $arm, '--ucu-x64', $intel)
    Case 'Mac prepare emits Remote-compatible assets' ($r.Code -eq 0 -and $r.Out -match 'all 1 blobs found in 1 parts' -and
        (Test-Path (Join-Path $macAssets 'package-mac.vault')) -and (Test-Path (Join-Path $macAssets 'ucu-manifest-mac.tsv')) -and
        (Test-Path (Join-Path $macAssets 'BattleTechUCU-macR1-data-01.zip')) -and (Test-Path (Join-Path $macAssets 'ucu-macos-arm64')) -and
        (Test-Path (Join-Path $macAssets 'ucu-macos-intel')) -and -not (Test-Path (Join-Path $macAssets 'BattleTechUCUSetup.exe'))) $r.Out

    $org = 'BATTLETECH-Unofficial-Community-Update'; $macRepo = "$org/BattleTech-UCU-mac-data"; $winRepo = "$org/BattleTech-UCU-data"; $publicRepo = "$org/BattleTech-UCU"
    $macDataNames = 'package-mac.vault', 'ucu-manifest-mac.tsv', 'BattleTechUCU-macR1-data-01.zip'
    foreach ($i in 1..6) { SeedPublished $macRepo ("m{0:D2}" -f $i) $macDataNames $macAssets }
    foreach ($i in 1..11) { SeedPublished $winRepo ("w{0:D2}" -f $i) $all }
    SeedPublished $publicRepo 'wLatest' @('BattleTechUCUSetup.exe')
    # One page per version (Sam, 2026-11-29): Mac data under v1-mac in mac-data, the Mac tools and notes on the Windows release v1.
    $macCommon = @('--platform', 'mac', '--repo', $publicRepo, '--token', $token, '--master-secret', $master, '--tag', 'v1-mac', '--name', 'Mac v1', '--label', 'v1')
    $r = Run (@('upload', '--assets', $macAssets) + $macCommon)
    Case 'Mac upload refuses without the Windows release' ($r.Code -eq 1 -and $r.Out -match 'Upload the Windows release first') $r.Out
    $r = Run (@('upload', '--assets', $macAssets) + $macCommon + @('--data-repo', $winRepo))
    Case 'refuses Mac assets aimed at BattleTech-UCU-data' ($r.Code -eq 1 -and $r.Out -match 'Mac assets cannot be sent') $r.Out
    $r = Run (@('upload', '--assets', $assets, '--repo', $publicRepo, '--data-repo', $macRepo, '--token', $token, '--master-secret', $master, '--tag', 'w-bad', '--name', 'Windows', '--label', 'T'))
    Case 'refuses Windows assets aimed at BattleTech-UCU-mac-data' ($r.Code -eq 1 -and $r.Out -match 'Windows assets cannot be sent') $r.Out

    Seed $winRepo 'v1' $all; Seed $publicRepo 'v1' $main
    $r = Run (@('upload', '--assets', $macAssets) + $macCommon)
    $r2 = Run (@('upload', '--assets', $macAssets) + $macCommon)
    $macD = (Invoke-RestMethod "$api/repos/$macRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v1-mac' }
    $macM = (Invoke-RestMethod "$api/repos/$publicRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v1' }
    $pages = @((Invoke-RestMethod "$api/repos/$publicRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -like 'v1*' })
    Case 'Mac upload puts the data in mac-data and the tools on the Windows page' ($r.Code -eq 0 -and $r2.Code -eq 0 -and $macD.assets.Count -eq 3 -and $macM.assets.Count -eq 6 -and
        $macD.assets.name -contains 'package-mac.vault' -and $macM.assets.name -contains 'ucu-macos-arm64' -and $macM.assets.name -contains 'BattleTechUCUSetup.exe' -and $pages.Count -eq 1) ($r.Out + $r2.Out)
    Case 'Mac notes are one section on the Windows page, kept once on re-upload' ($macM.body.StartsWith('b') -and ([regex]::Matches($macM.body, '<!-- macos -->')).Count -eq 1 -and
        $macM.body -match '## macOS' -and $macM.body -match 'Public manifest: ucu-manifest-mac\.tsv') $macM.body
    # One change list for every OS (Sam, 2026-12-03): Mac notes with a list of their own are refused before any upload;
    # the same notes with lists only under the standing headings pass (the control).
    Seed $publicRepo 'v2' $main
    $macNotes = Join-Path $work 'mac-notes.md'
    $v2 = @('--platform', 'mac', '--repo', $publicRepo, '--token', $token, '--master-secret', $master, '--tag', 'v2-mac', '--name', 'Mac v2', '--label', 'v2', '--notes', $macNotes)
    function MacV2 { @((Invoke-RestMethod "$api/repos/$macRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v2-mac' }) }
    Set-Content $macNotes '## macOS', '', 'New in this macOS build:', '- **A fix.** It is fixed.'
    $r = Run (@('upload', '--assets', $macAssets) + $v2)
    Case 'Mac notes with their own change list are refused, nothing uploaded' ($r.Code -eq 1 -and $r.Out -match 'macOS notes carry a change list' -and @(MacV2).Count -eq 0) $r.Out
    $win2 = (Invoke-RestMethod "$api/repos/$publicRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v2' }
    Invoke-RestMethod "$api/repos/$publicRepo/releases/$($win2.id)" -Method Patch -Headers $h -ContentType 'application/json' -Body (@{ tag_name = 'v2'; body = "- **A fix.** It is fixed." } | ConvertTo-Json) | Out-Null
    Set-Content $macNotes '## macOS', '', '### Known issues', '- **A fix.** It is fixed.'
    $r = Run (@('upload', '--assets', $macAssets) + $v2)
    Case 'Mac notes repeating a change of the page are refused under a standing heading too' ($r.Code -eq 1 -and $r.Out -match 'macOS notes carry a change list' -and @(MacV2).Count -eq 0) $r.Out
    Set-Content $macNotes '## macOS', '', '### Install', '1. Open the zip.', '', '### Known issues', '- Sound may differ.'
    $r = Run (@('upload', '--assets', $macAssets) + $v2)
    $r2 = Run (@('upload', '--assets', $macAssets) + $v2)
    Case 'Mac notes with lists only under the standing headings upload, and again over their own section' ($r.Code -eq 0 -and $r2.Code -eq 0 -and @(MacV2).Count -eq 1) ($r.Out + $r2.Out)
    $r = Run (@('verify', '--platform', 'mac', '--assets', $macAssets, '--repo', $publicRepo, '--token', $token, '--tag', 'v1-mac'))
    Case 'Mac verify checks its own files and passes over the Windows ones' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 6 assets') $r.Out
    $r = Run (@('verify', '--assets', $assets, '--repo', $publicRepo, '--data-repo', $winRepo, '--token', $token, '--tag', 'v1'))
    Case 'Windows verify passes over the Mac files' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 9 assets') $r.Out
    Invoke-RestMethod "$api/_corrupt?repo=$macRepo&tag=v1-mac&name=package-mac.vault" -Method Post -Headers $h | Out-Null
    $r = Run (@('verify', '--platform', 'mac', '--assets', $macAssets, '--repo', $publicRepo, '--token', $token, '--tag', 'v1-mac'))
    Case 'Mac verify catches a changed vault' ($r.Code -eq 1 -and $r.Out -match 'DIFFERS package-mac\.vault') $r.Out

    $r = Run (@('publish') + $macCommon)
    Case 'Mac publish waits for the Windows release' ($r.Code -eq 1 -and $r.Out -match "isn't published") $r.Out
    Invoke-RestMethod "$api/repos/$publicRepo/releases/$($macM.id)" -Method Patch -Headers $h -ContentType 'application/json' -Body (@{ draft = $false } | ConvertTo-Json) | Out-Null
    $r = Run (@('publish') + $macCommon)
    $macD = (Invoke-RestMethod "$api/repos/$macRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v1-mac' }
    $macM = (Invoke-RestMethod "$api/repos/$publicRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v1' }
    $macOld = (Invoke-RestMethod "$api/repos/$macRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'm01' }
    $winOld = (Invoke-RestMethod "$api/repos/$winRepo/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'w01' }
    Case 'Mac publish makes the data public and leaves the Windows page as it was' ($r.Code -eq 0 -and -not $macD.draft -and -not $macM.draft -and -not $macM.prerelease -and $macM.assets.Count -eq 6) $r.Out
    Case 'Mac publish prunes only mac-data at keep 6' ($r.Code -eq 0 -and $macOld.assets.Count -eq 2 -and $winOld.assets.Count -eq 6 -and $macD.assets.Count -eq 3) $r.Out

    # Prerelease cap: 6 regular published releases + 4 published prereleases + 1 draft prerelease.
    # Prereleases never count against the 6 regular limit, and older prereleases beyond 2 are deleted.
    # Pre-release fixtures live in their own folder: verify compares the whole $assets folder.
    $preAssets = Join-Path $work 'pre-assets'; New-Item -ItemType Directory -Force $preAssets | Out-Null
    foreach ($n in 'package-u7.vault', 'ucu-manifest-u7.tsv', 'ucu-macos-arm64') { [IO.File]::WriteAllBytes((Join-Path $preAssets $n), [byte[]](1..64)) }
    function SeedPrerelease($repo, $tag, [string[]]$names, [bool]$draft = $false) {
        $r = Invoke-RestMethod "$api/repos/$repo/releases" -Method Post -Headers $h -ContentType 'application/json' -Body (@{ tag_name = $tag; name = $tag; body = 'pre'; draft = $draft; prerelease = $true } | ConvertTo-Json)
        $up = $r.upload_url -replace '\{.*\}$', ''
        foreach ($n in $names) {
            $f = Join-Path $assets $n; if (-not (Test-Path $f)) { $f = Join-Path $preAssets $n }
            Invoke-RestMethod "$up`?name=$n" -Method Post -Headers $h -ContentType 'application/octet-stream' -InFile $f | Out-Null
        }
    }
    foreach ($i in 1..6) { SeedPublished 'T/pre-data' ("r{0:D2}" -f $i) $all }
    # Two older Mac pre-releases (the Mac releases are pre-releases too) must survive the Unity 7 cap.
    $u7all = 'BattleTechUCU-T-data-01.zip', 'BattleTechUCU-T-data-02.zip', 'verify.ps1', 'package-u7.vault'
    $u7main = 'ucu-manifest-u7.tsv', 'verify.ps1'
    foreach ($i in 1..2) { SeedPrerelease 'T/pre-data' ("mac-p{0:D2}" -f $i) $all $false; SeedPrerelease 'T/pre-main' ("mac-p{0:D2}" -f $i) @('ucu-macos-arm64', 'verify.ps1') $false }
    foreach ($i in 1..4) { SeedPrerelease 'T/pre-data' ("u7-p{0:D2}" -f $i) $u7all $false; SeedPrerelease 'T/pre-main' ("u7-p{0:D2}" -f $i) $u7main $false }
    SeedPrerelease 'T/pre-data' 'u7-draft' $u7all $true
    $r = Run @('prune', '--data-repo', 'T/pre-data', '--main-repo', 'T/pre-main', '--token', $token)
    $pdList = Invoke-RestMethod "$api/repos/T/pre-data/releases?page=1" -Headers $h
    $pmList = Invoke-RestMethod "$api/repos/T/pre-main/releases?page=1" -Headers $h
    $pdTags = @($pdList | ForEach-Object { $_.tag_name })
    $pmTags = @($pmList | ForEach-Object { $_.tag_name })
    $regUntouched = @($pdList | Where-Object { $_.tag_name -like 'r*' -and $_.assets.Count -eq 6 }).Count -eq 6
    Case 'prereleases do not count against the 6 regular limit and delete past 2' ($r.Code -eq 0 -and $regUntouched -and
        ($pdTags -contains 'u7-p03') -and ($pdTags -contains 'u7-p04') -and ($pdTags -notcontains 'u7-p01') -and ($pdTags -notcontains 'u7-p02') -and
        ($pdTags -contains 'u7-draft') -and
        ($pmTags -contains 'u7-p03') -and ($pmTags -contains 'u7-p04') -and ($pmTags -notcontains 'u7-p01') -and ($pmTags -notcontains 'u7-p02')) ("code=$($r.Code) reg=$regUntouched pd=[$($pdTags -join ',')] pm=[$($pmTags -join ',')] out=$($r.Out)")
    Case 'the Unity 7 pre-release cap never deletes Mac pre-releases' (
        ($pdTags -contains 'mac-p01') -and ($pdTags -contains 'mac-p02') -and ($pmTags -contains 'mac-p01') -and ($pmTags -contains 'mac-p02')) ("pd=[$($pdTags -join ',')] pm=[$($pmTags -join ',')]")

    # A 2.x management run (--line 2) skips prereleases even when newer and carrying package.vault or package-u7.vault.
    Add-Type -AssemblyName System.Web.Extensions
    $binDir = Split-Path -Parent $Exe
    $asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $binDir 'BattleTechUCUSetup.exe')))
    $linesT = $asm.GetType('ReleaseGate.Lines')
    $linesT.GetMethod('Use').Invoke($null, @(2)) | Out-Null
    $newest = $asm.GetType('ReleaseGate.Remote').GetMethod('Newest', [Reflection.BindingFlags]'NonPublic,Static')
    $ser = New-Object System.Web.Script.Serialization.JavaScriptSerializer
    $feed = '[
        {"tag_name":"v2.3.11-4B","draft":false,"prerelease":false,"published_at":"2026-11-29T00:00:00Z","assets":[{"name":"package.vault"}]},
        {"tag_name":"v3.0.0-1A-u7","draft":false,"prerelease":true,"published_at":"2026-11-30T12:00:00Z","assets":[{"name":"package.vault"}]},
        {"tag_name":"v3.0.0-2A-u7","draft":false,"prerelease":true,"published_at":"2026-11-30T14:00:00Z","assets":[{"name":"package-u7.vault"}]}
    ]'
    $picked = $newest.Invoke($null, @(, $ser.DeserializeObject($feed)))
    Case 'a 2.x management run ignores prereleases with package.vault or package-u7.vault' ($picked -ne $null -and $picked['tag_name'] -eq 'v2.3.11-4B') ($picked | ConvertTo-Json)

    # 3.x launcher (BattleTechUCUSetup-u7.exe; BattleTechUCUSetup.exe is the same 3.x launcher now): picks newest
    # package-u7.vault prerelease, ignores regular 2.x releases, removes DLSS / Mods, defaults to D3D12 split jobs with a D3D11
    # choice, and isolates install/settings paths.
    $u7Asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes((Join-Path $binDir 'BattleTechUCUSetup-u7.exe')))
    $u7Newest = $u7Asm.GetType('ReleaseGate.Remote').GetMethod('Newest', [Reflection.BindingFlags]'NonPublic,Static')
    $u7Picked = $u7Newest.Invoke($null, @(, $ser.DeserializeObject($feed)))
    Case 'U7 launcher Remote.Newest picks newest package-u7.vault prerelease and ignores U6' ($u7Picked -ne $null -and $u7Picked['tag_name'] -eq 'v3.0.0-2A-u7') ($u7Picked | ConvertTo-Json)

    $u7SettingsT = $u7Asm.GetType('ReleaseGate.LauncherSettings')
    $u7LauncherT = $u7Asm.GetType('ReleaseGate.Launcher')
    $u7FormT = $u7Asm.GetType('ReleaseGate.SetupForm')
    $sDef = [Activator]::CreateInstance($u7SettingsT)
    $sDef.Dlss = 'dlaa'; $sDef.AiThinking = 30; $sDef.ExtraArgs = ''
    $argsDef = $u7LauncherT.GetMethod('GameArguments').Invoke($null, @($sDef))
    $s11 = [Activator]::CreateInstance($u7SettingsT)
    $s11.GraphicsApi = 'd3d11'
    $args11 = $u7LauncherT.GetMethod('GameArguments').Invoke($null, @($s11))
    Case 'U7 launcher GameArguments passes -force-d3d11 alone for the DirectX 11 setting' ($args11 -eq '-force-d3d11 -ai-thinking=30 -use-weighted-hit-numbers=false') "d3d11='$args11'"
    $sNj = [Activator]::CreateInstance($u7SettingsT)
    $sNj.GraphicsApi = 'd3d12-nojobs'
    $argsNj = $u7LauncherT.GetMethod('GameArguments').Invoke($null, @($sNj))
    Case 'U7 launcher GameArguments turns graphics jobs off for DirectX 12 without multi-core rendering' ($argsNj -eq '-force-d3d12 -force-gfx-jobs off -ai-thinking=30 -use-weighted-hit-numbers=false') "nojobs='$argsNj'"
    $sVk = [Activator]::CreateInstance($u7SettingsT)
    $sVk.GraphicsApi = 'vulkan'
    $argsVk = $u7LauncherT.GetMethod('GameArguments').Invoke($null, @($sVk))
    Case 'U7 launcher GameArguments passes -force-vulkan alone for the Vulkan setting' ($argsVk -eq '-force-vulkan -ai-thinking=30 -use-weighted-hit-numbers=false') "vulkan='$argsVk'"
    $hasVk = $u7LauncherT.GetMethod('HasVulkan')
    $vkGot = @(foreach ($v in '3.1.1-2B', 'v3.1.2-2B', '3.1.2-2B', '3.2.0-1B', '') { $hasVk.Invoke($null, [object[]]@([string]$v)) }) -join ','
    Case 'Vulkan starts only on 3.1.2 or newer; an unreadable version is not refused' ($vkGot -eq 'False,True,True,True,True') $vkGot
    $sOvr = [Activator]::CreateInstance($u7SettingsT)
    $sOvr.AiThinking = 20; $sOvr.ExtraArgs = '-force-d3d11 -screen-fullscreen 0'
    $argsOvr = $u7LauncherT.GetMethod('GameArguments').Invoke($null, @($sOvr))
    Case 'U7 launcher GameArguments defaults to D3D12 split jobs, drops DLSS, keeps ai-thinking' ($argsDef -eq '-force-d3d12 -force-gfx-jobs split -ai-thinking=30 -use-weighted-hit-numbers=false' -and $argsOvr -eq '-ai-thinking=20 -use-weighted-hit-numbers=false -force-d3d11 -screen-fullscreen 0') "def='$argsDef' ovr='$argsOvr'"

    $u7Cards = $u7Asm.GetType('ReleaseGate.GraphicsCards')
    $flick = 'NVIDIA GeForce RTX 3080', 'NVIDIA GeForce RTX 3060 Laptop GPU', 'NVIDIA GeForce RTX 3070 Ti', 'NVIDIA GeForce RTX 4090', 'NVIDIA GeForce RTX 4060 Ti'
    $fine = 'NVIDIA GeForce RTX 5090', 'NVIDIA GeForce RTX 5070 Laptop GPU', 'NVIDIA GeForce RTX 2080 Ti', 'NVIDIA GeForce GTX 1080', 'Quadro RTX 4000', 'NVIDIA RTX 4000 Ada Generation', 'AMD Radeon RX 7900 XTX', 'Microsoft Basic Render Driver', ''
    $isFlick = $u7Cards.GetMethod('FlickersWithJobs')
    $wrong = @($flick | Where-Object { -not $isFlick.Invoke($null, @([string]$_)) }) + @($fine | Where-Object { $isFlick.Invoke($null, @([string]$_)) })
    Case 'GeForce RTX 30 and 40 cards, and only those, are the ones that flicker with multi-core rendering' ($wrong.Count -eq 0) ($wrong -join ', ')
    $defApi = $u7Cards.GetMethod('DefaultApi', [type[]]@([bool], [string[]]))
    $apiFor = { param($u7, $names) $defApi.Invoke($null, [object[]]@([bool]$u7, [string[]]$names)) }
    $got = @((& $apiFor $true @('Intel(R) UHD Graphics', $flick[1])), (& $apiFor $true @($fine[0])), (& $apiFor $true @()), (& $apiFor $false @($flick[0]))) -join ','
    Case 'The default is without multi-core rendering on 3.x with such a card (also a laptop''s second one), with it elsewhere and on 2.x' ($got -eq 'd3d12-nojobs,d3d12,d3d12,d3d12') $got
    $here = @($u7Cards.GetMethod('Names').Invoke($null, @()))
    Case 'The launcher reads this PC''s graphics cards' ($here.Count -gt 0 -and $here[0].Length -gt 3) ($here -join ', ')
    # Reading saved settings with a stand-in card.
    $namesF = $u7Cards.GetField('_names', [Reflection.BindingFlags]'NonPublic,Static')
    $roundTrip = {
        param([string]$ini, [string]$card, [bool]$u7 = $true)
        $f = Join-Path $work 'api.ini'; [IO.File]::WriteAllText($f, $ini)
        $namesF.SetValue($null, [string[]]@($card))
        $s = $u7SettingsT.GetMethod('Read', [Reflection.BindingFlags]'NonPublic,Static').Invoke($null, [object[]]@([string]$f))
        [void]$u7SettingsT.GetMethod('FollowCard', [Reflection.BindingFlags]'NonPublic,Instance').Invoke($s, [object[]]@($u7))
        $s
    }
    $apiGot = @(
        (& $roundTrip "GraphicsApi=d3d12" $flick[0]).GraphicsApi, (& $roundTrip "GraphicsApi=d3d12`r`nGraphicsApiChosen=1" $flick[0]).GraphicsApi,
        (& $roundTrip "GraphicsApi=d3d11" $flick[0]).GraphicsApi, (& $roundTrip "GraphicsApi=d3d12-nojobs" $fine[0]).GraphicsApi,
        (& $roundTrip "" $flick[0]).GraphicsApi, (& $roundTrip "GraphicsApi=d3d12" $fine[0]).GraphicsApi) -join ','
    $vkSaved = (& $roundTrip "GraphicsApi=vulkan`r`nGraphicsApiChosen=1" $flick[0]).GraphicsApi, (& $roundTrip "GraphicsApi=vulkan`r`nGraphicsApiChosen=1" $fine[0] $false).GraphicsApi -join ','
    $namesF.SetValue($null, $null)
    Case 'Saved settings: Vulkan stays on 3.x and falls back to the default on 2.x' ($vkSaved -eq 'vulkan,d3d12') $vkSaved
    Case 'Saved settings: an unmarked DirectX 12 follows the card, a marked one, DirectX 11 and a saved multi-core off stay' ($apiGot -eq 'd3d12-nojobs,d3d12,d3d11,d3d12-nojobs,d3d12-nojobs,d3d12') $apiGot

    $u7RetailMock = Join-Path $work 'BATTLETECH'
    $u7Dest = $u7FormT.GetMethod('DefaultDest').Invoke($null, [object[]]@([string]$u7RetailMock))
    $u7Folder = $u7SettingsT.GetProperty('Folder').GetValue($null)
    $u7ExeName = $u7LauncherT.GetField('FileName').GetValue($null)
    Case 'U7 launcher isolates DefaultDest, settings folder, and launcher exe name' ($u7Dest -eq (Join-Path $work 'BATTLETECH-UCU-U7') -and $u7Folder.EndsWith('\BattleTechUCU-U7') -and $u7ExeName -eq 'BattleTech UCU Launcher.exe') "dest='$u7Dest' folder='$u7Folder' exe='$u7ExeName'"

    # U7 launcher Mod support installs bundled universal CoreCLR ModTek from ModSupport\ModTek into Mods\ModTek.
    $u7InstT = $u7Asm.GetType('ReleaseGate.Installer')
    $u7ModDir = Join-Path $work 'u7-mod-install'
    New-Item -ItemType Directory -Force (Join-Path $u7ModDir 'ModSupport\ModTek\lib\net10') | Out-Null
    [IO.File]::WriteAllText((Join-Path $u7ModDir 'ModSupport\winhttp.dll'), 'doorstop-stub')
    [IO.File]::WriteAllText((Join-Path $u7ModDir 'ModSupport\battlehinge_config.ini'), "target_assembly=Mods\ModTek\lib\UcuCoreClrBootstrap.dll`r`n")
    [IO.File]::WriteAllText((Join-Path $u7ModDir 'doorstop_config.ini'), 'left by 3.0.0-16A')
    [IO.File]::WriteAllText((Join-Path $u7ModDir 'ModSupport\ModTek\lib\ModTek.Preloader.dll'), 'preloader-stub')
    [IO.File]::WriteAllText((Join-Path $u7ModDir 'ModSupport\ModTek\lib\net10\ModTek.Preloader.Platform.CoreCLR.dll'), 'coreclr-stub')
    $applyOn = $u7InstT.GetMethod('ApplyMods').Invoke($null, [object[]]@([string]$u7ModDir, [bool]$true))
    $u7LoaderOn = (Test-Path (Join-Path $u7ModDir 'winhttp.dll')) -and (Test-Path (Join-Path $u7ModDir 'battlehinge_config.ini')) -and -not (Test-Path (Join-Path $u7ModDir 'doorstop_config.ini'))
    $applyOff = $u7InstT.GetMethod('ApplyMods').Invoke($null, [object[]]@([string]$u7ModDir, [bool]$false))
    Case 'U7 ApplyMods installs universal ModTek from ModSupport\ModTek and toggles loader cleanly' (
        $applyOn -match 'universal ModTek' -and $u7LoaderOn -and $u7LauncherT.GetMethod('CanLink').Invoke($null, [object[]]@([string]$u7ModDir)) -and
        (Test-Path (Join-Path $u7ModDir 'Mods\ModTek\lib\ModTek.Preloader.dll')) -and
        (Test-Path (Join-Path $u7ModDir 'Mods\ModTek\lib\net10\ModTek.Preloader.Platform.CoreCLR.dll')) -and
        $applyOff -eq 'Mod support is off.' -and
        -not (Test-Path (Join-Path $u7ModDir 'winhttp.dll')) -and -not (Test-Path (Join-Path $u7ModDir 'battlehinge_config.ini')) -and
        (Test-Path (Join-Path $u7ModDir '.ucu-mods-off'))) "on='$applyOn' off='$applyOff'"

    # Unity 7 package-u7.vault release guard: upload refuses without --prerelease, publishes with make_latest=false when prerelease.
    $u7Assets = Join-Path $work 'u7-assets'
    New-Item -ItemType Directory -Force $u7Assets | Out-Null
    $u7VaultStream = New-Object IO.MemoryStream; $u7VaultWriter = New-Object IO.BinaryWriter($u7VaultStream)
    $u7VaultWriter.Write([Text.Encoding]::ASCII.GetBytes('BTU6GAR4')); $u7VaultWriter.Write($true); $u7VaultWriter.Write((New-Object byte[] 16))
    $u7VaultWriter.Write('http://127.0.0.1:1'); $u7VaultWriter.Flush()
    [IO.File]::WriteAllBytes((Join-Path $u7Assets 'package-u7.vault'), $u7VaultStream.ToArray())
    $u7VaultWriter.Dispose(); $u7VaultStream.Dispose()
    [IO.File]::WriteAllText((Join-Path $u7Assets 'ucu-manifest-u7.tsv'), "# synthetic u7 manifest`n")
    Copy-Item (Join-Path $binDir 'BattleTechUCUSetup-u7.exe') (Join-Path $u7Assets 'BattleTechUCUSetup.exe')
    Copy-Item (Join-Path $binDir 'BattleTechUCUSetup-u7.exe') $u7Assets
    Copy-Item (Join-Path $assets 'verify.ps1') (Join-Path $u7Assets 'verify.ps1')
    Copy-Item (Join-Path $assets 'BattleTechUCU-T-data-01.zip') (Join-Path $u7Assets 'BattleTechUCU-u7-data-01.zip')
    $r = Run @('upload', '--assets', $u7Assets, '--repo', 'T/u7main', '--data-repo', 'T/u7data', '--token', $token, '--master-secret', $master, '--tag', 'v3.0.0-u7', '--name', 'U7', '--label', 'u7')
    Case 'U7 upload refuses package-u7.vault without --prerelease' ($r.Code -eq 1 -and $r.Out -match 'must be uploaded with --prerelease') $r.Out

    # Publish a seeded U7 prerelease (package-u7.vault only, no package.vault) and confirm it publishes with make_latest=false.
    function SeedU7($repo, $tag, [string[]]$names) {
        $r = Invoke-RestMethod "$api/repos/$repo/releases" -Method Post -Headers $h -ContentType 'application/json' -Body (@{ tag_name = $tag; name = $tag; body = 'u7'; draft = $true; prerelease = $true; make_latest = 'false' } | ConvertTo-Json)
        $up = $r.upload_url -replace '\{.*\}$', ''
        foreach ($n in $names) { Invoke-RestMethod "$up`?name=$n" -Method Post -Headers $h -ContentType 'application/octet-stream' -InFile (Join-Path $u7Assets $n) | Out-Null }
    }
    SeedU7 'T/u7data' 'v3.0.0-u7' @('BattleTechUCU-u7-data-01.zip', 'BattleTechUCUSetup.exe', 'BattleTechUCUSetup-u7.exe', 'ucu-manifest-u7.tsv', 'verify.ps1', 'package-u7.vault')
    SeedU7 'T/u7main' 'v3.0.0-u7' @('BattleTechUCUSetup.exe', 'ucu-manifest-u7.tsv', 'verify.ps1')
    $r = Run @('verify', '--assets', $u7Assets, '--repo', 'T/u7main', '--data-repo', 'T/u7data', '--token', $token, '--tag', 'v3.0.0-u7')
    Case 'U7 verify checks package-u7.vault, and the -u7 copy in the data release only' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 9 assets') $r.Out
    $r = Run @('publish', '--public', '--repo', 'T/u7main', '--data-repo', 'T/u7data', '--token', $token, '--tag', 'v3.0.0-u7')
    $u7d = (Invoke-RestMethod "$api/repos/T/u7data/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7' }
    $u7m = (Invoke-RestMethod "$api/repos/T/u7main/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7' }
    Case 'U7 publish accepts package-u7.vault prerelease and keeps make_latest=false' ($r.Code -eq 0 -and -not $u7d.draft -and -not $u7m.draft -and $u7d.prerelease -and $u7m.prerelease -and $u7m.make_latest -eq 'false' -and -not ($u7d.assets.name -contains 'package.vault')) $r.Out

    # Unity 7 macOS (ARM64-only, package-mac-u7.vault, prerelease + dev-only guard, shares Windows v3.0.0-u7 page).
    $macU7Pkg = Join-Path $work 'mac-u7-package'; $macU7Data = Join-Path $macU7Pkg 'data'; $macU7Assets = Join-Path $work 'mac-u7-assets'
    New-Item -ItemType Directory -Force $macU7Data | Out-Null
    $mv7s = New-Object IO.MemoryStream; $mv7w = New-Object IO.BinaryWriter($mv7s)
    $mv7w.Write([Text.Encoding]::ASCII.GetBytes('BTU6GAM4')); $mv7w.Write($true); $mv7w.Write((New-Object byte[] 16))
    $mv7w.Write('http://127.0.0.1:1'); $mv7w.Write('mac-steam'); $mv7w.Flush()
    [IO.File]::WriteAllBytes((Join-Path $macU7Pkg 'package-mac-u7.vault'), $mv7s.ToArray())
    $mv7w.Dispose(); $mv7s.Dispose()
    [IO.File]::WriteAllText((Join-Path $macU7Pkg 'ucu-manifest-mac-u7.tsv'), "# synthetic mac u7 manifest`n")
    [IO.File]::WriteAllBytes((Join-Path $macU7Data 'fixture.pak'), [byte[]](1..64))
    $r = Run @('prepare', '--platform', 'mac', '--package', $macU7Pkg, '--assets', $macU7Assets, '--label', 'macU7R1', '--ucu-arm64', $arm)
    Case 'Mac U7 prepare emits ARM64-only assets without --ucu-x64' ($r.Code -eq 0 -and $r.Out -match 'all 1 blobs found in 1 parts' -and
        (Test-Path (Join-Path $macU7Assets 'package-mac-u7.vault')) -and (Test-Path (Join-Path $macU7Assets 'ucu-manifest-mac-u7.tsv')) -and
        (Test-Path (Join-Path $macU7Assets 'ucu-macos-arm64-u7')) -and -not (Test-Path (Join-Path $macU7Assets 'ucu-macos-intel'))) $r.Out
    $macU7Common = @('--platform', 'mac', '--repo', 'T/u7main', '--data-repo', 'T/u7macdata', '--token', $token, '--master-secret', $master, '--tag', 'v3.0.0-u7-mac', '--name', 'Mac U7', '--label', '3.0.0-u7')
    $r = Run (@('upload', '--assets', $macU7Assets) + $macU7Common)
    Case 'Mac U7 upload refuses package-mac-u7.vault without --prerelease' ($r.Code -eq 1 -and $r.Out -match 'must be uploaded with --prerelease') $r.Out
    $r = Run (@('upload', '--assets', $macU7Assets, '--prerelease') + $macU7Common)
    $mu7d = (Invoke-RestMethod "$api/repos/T/u7macdata/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7-mac' }
    $mu7m = (Invoke-RestMethod "$api/repos/T/u7main/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7' }
    Case 'Mac U7 upload puts package-mac-u7.vault in mac-data and ucu-macos-arm64-u7 on Windows U7 page' ($r.Code -eq 0 -and $mu7d.prerelease -and
        ($mu7d.assets.name -contains 'package-mac-u7.vault') -and ($mu7m.assets.name -contains 'ucu-macos-arm64-u7') -and
        ($mu7m.assets.name -contains 'ucu-manifest-mac-u7.tsv') -and ($mu7m.assets.name -contains 'BattleTechUCUSetup.exe')) $r.Out
    $r = Run @('verify', '--platform', 'mac', '--assets', $macU7Assets, '--repo', 'T/u7main', '--data-repo', 'T/u7macdata', '--token', $token, '--tag', 'v3.0.0-u7-mac')
    Case 'Mac U7 verify checks its own files and skips Windows U7 assets' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 5 assets') $r.Out
    $r = Run @('verify', '--assets', $u7Assets, '--repo', 'T/u7main', '--data-repo', 'T/u7data', '--token', $token, '--tag', 'v3.0.0-u7')
    Case 'Windows U7 verify skips Mac U7 assets on shared page' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 9 assets') $r.Out
    $r = Run @('publish', '--platform', 'mac', '--repo', 'T/u7main', '--data-repo', 'T/u7macdata', '--token', $token, '--tag', 'v3.0.0-u7-mac')
    Case 'Mac U7 publish refuses without dev-only check or --public' ($r.Code -eq 1 -and $r.Out -match "can't be checked for developer-only") $r.Out
    $r = Run @('publish', '--public', '--platform', 'mac', '--repo', 'T/u7main', '--data-repo', 'T/u7macdata', '--token', $token, '--tag', 'v3.0.0-u7-mac')
    $mu7d = (Invoke-RestMethod "$api/repos/T/u7macdata/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7-mac' }
    Case 'Mac U7 publish --public publishes Mac U7 data prerelease' ($r.Code -eq 0 -and -not $mu7d.draft -and $mu7d.prerelease) $r.Out

    # Linux (Unity 7 only: package-linux.vault in linux-data, ucu-linux-x64 and its own section on the same page as Windows and Mac).
    $linPkg = Join-Path $work 'linux-package'; $linAssets = Join-Path $work 'linux-assets'
    New-Item -ItemType Directory -Force (Join-Path $linPkg 'data') | Out-Null
    function LinuxVault($platform) {
        $s = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter($s)
        $w.Write([Text.Encoding]::ASCII.GetBytes('BTU6GAM4')); $w.Write($true); $w.Write((New-Object byte[] 16))
        $w.Write('http://127.0.0.1:1'); $w.Write($platform); $w.Flush()
        [IO.File]::WriteAllBytes((Join-Path $linPkg 'package-linux.vault'), $s.ToArray()); $w.Dispose()
    }
    [IO.File]::WriteAllText((Join-Path $linPkg 'ucu-manifest-linux.tsv'), "# synthetic linux manifest`n")
    [IO.File]::WriteAllBytes((Join-Path $linPkg 'data\fixture.pak'), [byte[]](1..64))
    $linTool = Join-Path $work 'ucu-linux'; [IO.File]::WriteAllBytes($linTool, [byte[]](65..96))
    $prep = @('prepare', '--platform', 'linux', '--package', $linPkg, '--assets', $linAssets, '--label', 'linR1', '--ucu-x64', $linTool)
    LinuxVault 'mac-steam'
    $r = Run $prep
    Case 'Linux prepare refuses a macOS vault and writes nothing' ($r.Code -eq 1 -and $r.Out -match 'not a Linux package' -and -not (Test-Path $linAssets)) $r.Out
    LinuxVault 'linux-steam'
    $r = Run $prep
    Case 'Linux prepare emits its tool, manifest, vault and data parts' ($r.Code -eq 0 -and $r.Out -match 'Prepared Linux assets: 4 files' -and
        ((Get-ChildItem $linAssets -Name | Sort-Object) -join ',') -eq 'BattleTechUCU-linR1-data-01.zip,package-linux.vault,ucu-linux-x64,ucu-manifest-linux.tsv') $r.Out
    $linNotes = Join-Path $work 'linux-notes.md'
    $linCommon = @('--platform', 'linux', '--repo', 'T/u7main', '--token', $token, '--master-secret', $master, '--tag', 'v3.0.0-u7-linux', '--name', 'Linux U7', '--label', '3.0.0-u7')
    $linUp = @('upload', '--assets', $linAssets, '--data-repo', 'T/u7lindata', '--notes', $linNotes) + $linCommon
    # The Mac section's own install steps are not the page's change list, so the same step may stand in the Linux section.
    $page = (Invoke-RestMethod "$api/repos/T/u7main/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7' }
    $pageBody = "- **A fix.** It is fixed.`n`n" + ($page.body -replace '<!-- /macos -->', "### Install`n1. Open the zip.`n<!-- /macos -->")
    Invoke-RestMethod "$api/repos/T/u7main/releases/$($page.id)" -Method Patch -Headers $h -ContentType 'application/json' -Body (@{ body = $pageBody } | ConvertTo-Json) | Out-Null
    Set-Content $linNotes '## Linux', '', '### Install', '1. Open the zip.', '', '### Known issues', '- Sound may differ.'
    $r = Run $linUp
    Case 'Linux upload refuses package-linux.vault without --prerelease' ($r.Code -eq 1 -and $r.Out -match 'must be uploaded with --prerelease') $r.Out
    foreach ($bad in 'BattleTech-UCU-data', 'BattleTech-UCU-mac-data') {
        $r = Run (@('upload', '--assets', $linAssets, '--data-repo', "$org/$bad", '--prerelease') + $linCommon)
        Case "refuses Linux assets aimed at $bad" ($r.Code -eq 1 -and $r.Out -match "Linux assets cannot be sent to $bad\.") $r.Out
    }
    $r = Run @('upload', '--platform', 'mac', '--assets', $macU7Assets, '--repo', 'T/u7main', '--data-repo', "$org/BattleTech-UCU-linux-data", '--token', $token, '--master-secret', $master, '--tag', 'x-mac', '--name', 'x', '--label', 'x', '--prerelease')
    Case 'refuses Mac assets aimed at BattleTech-UCU-linux-data' ($r.Code -eq 1 -and $r.Out -match 'Mac assets cannot be sent to BattleTech-UCU-linux-data') $r.Out
    Set-Content $linNotes '## Linux', '', '### Known issues', '- **A fix.** It is fixed.'
    $r = Run ($linUp + '--prerelease')
    Case 'Linux notes repeating a change of the page are refused' ($r.Code -eq 1 -and $r.Out -match 'Linux notes carry a change list') $r.Out
    Set-Content $linNotes '## Linux', '', '### Install', '1. Open the zip.', '', '### Known issues', '- Sound may differ.'
    $r = Run ($linUp + '--prerelease'); $r2 = Run ($linUp + '--prerelease')
    $ld = (Invoke-RestMethod "$api/repos/T/u7lindata/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7-linux' }
    $lm = @((Invoke-RestMethod "$api/repos/T/u7main/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -like 'v3.0.0-u7*' })
    Case 'Linux upload puts the data in linux-data and the tool and manifest on the same page' ($r.Code -eq 0 -and $r2.Code -eq 0 -and $ld.prerelease -and $ld.draft -and $lm.Count -eq 1 -and
        (($ld.assets.name | Sort-Object) -join ',') -eq 'BattleTechUCU-linR1-data-01.zip,package-linux.vault,ucu-manifest-linux.tsv' -and
        ($lm[0].assets.name -contains 'ucu-linux-x64') -and ($lm[0].assets.name -contains 'ucu-manifest-linux.tsv') -and -not ($lm[0].assets.name -contains 'package-linux.vault')) ($r.Out + $r2.Out)
    Case 'the page keeps one section per platform and its own notes' (([regex]::Matches($lm[0].body, '<!-- linux -->')).Count -eq 1 -and ([regex]::Matches($lm[0].body, '<!-- /linux -->')).Count -eq 1 -and
        ([regex]::Matches($lm[0].body, '<!-- macos -->')).Count -eq 1 -and $lm[0].body.StartsWith('- **A fix.**') -and $lm[0].body -match 'ucu-manifest-mac-u7\.tsv' -and $lm[0].body -match 'ucu-manifest-linux\.tsv') $lm[0].body
    $linVerify = @('verify', '--platform', 'linux', '--assets', $linAssets, '--repo', 'T/u7main', '--data-repo', 'T/u7lindata', '--token', $token, '--tag', 'v3.0.0-u7-linux')
    $r = Run $linVerify
    Case 'Linux verify checks its own files only' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 5 assets') $r.Out
    $r = Run @('verify', '--platform', 'mac', '--assets', $macU7Assets, '--repo', 'T/u7main', '--data-repo', 'T/u7macdata', '--token', $token, '--tag', 'v3.0.0-u7-mac')
    $r2 = Run @('verify', '--assets', $u7Assets, '--repo', 'T/u7main', '--data-repo', 'T/u7data', '--token', $token, '--tag', 'v3.0.0-u7')
    Case 'Mac and Windows verify pass over the Linux files' ($r.Code -eq 0 -and $r.Out -match 'VERIFY OK: 5 assets' -and $r2.Code -eq 0 -and $r2.Out -match 'VERIFY OK: 9 assets') ($r.Out + $r2.Out)
    $linPublish = @('publish', '--platform', 'linux', '--repo', 'T/u7main', '--data-repo', 'T/u7lindata', '--token', $token, '--tag', 'v3.0.0-u7-linux')
    $r = Run $linPublish
    $ld = (Invoke-RestMethod "$api/repos/T/u7lindata/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7-linux' }
    Case 'Linux publish refuses without dev-only check or --public' ($r.Code -eq 1 -and $r.Out -match "can't be checked for developer-only" -and $ld.draft) $r.Out
    $r = Run ($linPublish + '--public')
    $ld = (Invoke-RestMethod "$api/repos/T/u7lindata/releases?page=1" -Headers $h) | Where-Object { $_.tag_name -eq 'v3.0.0-u7-linux' }
    Case 'Linux publish --public publishes the data pre-release' ($r.Code -eq 0 -and -not $ld.draft -and $ld.prerelease) $r.Out
    Invoke-RestMethod "$api/_corrupt?repo=T/u7main&tag=v3.0.0-u7&name=ucu-linux-x64" -Method Post -Headers $h | Out-Null
    $r = Run $linVerify
    Case 'Linux verify catches a changed tool on the page' ($r.Code -eq 1 -and $r.Out -match 'DIFFERS ucu-linux-x64') $r.Out

    # Signing.Problem (GitHubReleases.cs), the upload's signature check: off with no publisher; with one, only a valid,
    # timestamped file of that publisher passes. dotnet.exe stands in for a signed installer.
    $signing = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($Exe)).GetType('ReleaseGate.Signing')
    $problem = $signing.GetMethod('Problem')
    # Publisher is the SHA-256 of the name.
    function Problem($file, $publisher) {
        $hash = if ($publisher) { -join ([Security.Cryptography.SHA256]::Create().ComputeHash([Text.Encoding]::UTF8.GetBytes($publisher)) | ForEach-Object { $_.ToString('x2') }) } else { '' }
        $problem.Invoke($null, [object[]]@([string]$file, $hash))
    }
    $setup = Join-Path $binDir 'BattleTechUCUSetup.exe'
    $signed = Join-Path $work "signed it's & `$(1).exe"
    Copy-Item (Get-Command dotnet.exe).Source $signed
    $cn = (Get-AuthenticodeSignature -LiteralPath $signed).SignerCertificate.GetNameInfo('SimpleName', $false)
    Case 'uploads require a publisher''s signature' ($signing.GetField('Publisher').GetRawConstantValue() -match '^[0-9a-f]{64}$') ($signing.GetField('Publisher').GetRawConstantValue())
    Case 'no publisher: an unsigned installer passes' ($null -eq (Problem $setup '')) (Problem $setup '')
    Case 'signing on refuses an unsigned installer' ((Problem $setup $cn) -eq 'its signature is NotSigned') (Problem $setup $cn)
    Case 'signing on accepts the expected publisher' ($null -eq (Problem $signed $cn)) (Problem $signed $cn)
    Case 'signing on refuses another publisher' ((Problem $signed 'Someone Else') -match '^it is signed by') (Problem $signed 'Someone Else')
    $b = [IO.File]::ReadAllBytes($signed); $b[4096] = $b[4096] -bxor 1; [IO.File]::WriteAllBytes($signed, $b)
    Case 'signing on refuses a signed file changed afterwards' ((Problem $signed $cn) -eq 'its signature is HashMismatch') (Problem $signed $cn)

    $env:BTUCU_GITHUB_API = 'https://example.invalid/repos/'
    $r = Run (@('check') + $common + @('--tag', 'vT'))
    Case 'refuses a non-local API override' ($r.Code -eq 1 -and $r.Out -match 'must be a local stand-in') $r.Out
}
finally {
    Remove-Item Env:\BTUCU_GITHUB_API -ErrorAction SilentlyContinue
    # py.exe starts python.exe as a child: stop every stand-in on this port.
    Get-CimInstance Win32_Process -Filter "Name='python.exe' OR Name='py.exe'" | Where-Object { $_.CommandLine -match "github-standin\.py.*--port $Port" } |
        ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
}
if ($fails) { "PUBLISH CLI TESTS FAIL ($fails)" } else { 'PUBLISH CLI TESTS PASS' }
