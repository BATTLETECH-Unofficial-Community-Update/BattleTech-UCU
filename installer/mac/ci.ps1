# Starts the "Mac setup app" workflow with as little Actions time as it can (Actions minutes are limited and a Mac's cost
# the most: Sam, 2026-12-03). The ucu tools are compiled here, from a clean export of a commit that is on origin's main;
# GitHub only signs, notarizes and staples them (.github/workflows/mac-app.yml).
#   ci.ps1 -Out <new folder outside the repository> [-Commit <rev>] [-TokenFile <org token>] [-Unity7] [-NoDispatch]
# -Unity7 builds and signs the Unity 7 tool only (Apple silicon). The two unsigned tools go to a pre-release mac-input-<commit> of the private repository; earlier ones are deleted first.
# -NoDispatch stops after the upload. Needs build.ps1's SDK.
param([Parameter(Mandatory)][string]$Out, [string]$Commit = 'HEAD', [string]$TokenFile, [switch]$Unity7, [switch]$NoDispatch)
$ErrorActionPreference = 'Stop'
$repo = (& git -C $PSScriptRoot rev-parse --show-toplevel).Trim()
$private = 'BATTLETECH-Unofficial-Community-Update/BTUCU-Internal'
if (-not $TokenFile) { $TokenFile = Join-Path (Split-Path $repo) 'secrets\btucu-mgmt-token.txt' }
$Out = [IO.Path]::GetFullPath($Out)
if (Test-Path $Out) { throw "$Out exists: give a new folder." }
$sha = "$(& git -C $repo rev-parse --verify "$Commit^{commit}")".Trim()
if ($LASTEXITCODE -ne 0) { throw "No such commit: $Commit" }
& git -C $repo fetch -q origin main
& git -C $repo merge-base --is-ancestor $sha origin/main
if ($LASTEXITCODE -ne 0) { throw "$sha isn't on origin's main: push it first, the runner checks it out." }

New-Item -ItemType Directory "$Out\src", "$Out\assets" | Out-Null
& git -C $repo archive --format=zip -o "$Out\src.zip" $sha tools/release-gate
if ($LASTEXITCODE -ne 0) { throw 'git archive failed.' }
Expand-Archive "$Out\src.zip" "$Out\src"
& "$Out\src\tools\release-gate\mac\build.ps1" -Out "$Out\build" -Unity7:$Unity7
$assets = @(foreach ($rid in $(if ($Unity7) { 'osx-arm64' } else { 'osx-arm64', 'osx-x64' })) { Copy-Item "$Out\build\$rid\ucu" "$Out\assets\ucu-$rid"; "$Out\assets\ucu-$rid" })
$assets | ForEach-Object { "$((Get-FileHash $_ -Algorithm SHA256).Hash.ToLower())  $(Split-Path -Leaf $_)" }

# GitHub's REST API with the org token, never the gh CLI (Sam, 2026-12-23).
$head = @{ Authorization = "Bearer $((Get-Content -Raw $TokenFile).Trim())"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'api-client' }
$api = "https://api.github.com/repos/$private"
$tag = "mac-input-$($sha.Substring(0, 10))"
$old = @((Invoke-RestMethod "$api/releases?per_page=100" -Headers $head) | Where-Object { $_.tag_name -like 'mac-input-*' })
foreach ($r in $old) {
    $null = Invoke-RestMethod "$api/releases/$($r.id)" -Method Delete -Headers $head
    $null = Invoke-RestMethod "$api/git/refs/tags/$($r.tag_name)" -Method Delete -Headers $head
}
$body = @{ tag_name = $tag; target_commitish = $sha; name = $tag; prerelease = $true; make_latest = 'false'
    body = 'Unsigned ucu tools for the Mac setup app workflow (mac/ci.ps1). Deleted by the next run of it.' } | ConvertTo-Json
$release = Invoke-RestMethod "$api/releases" -Method Post -Headers $head -Body $body -ContentType 'application/json'
foreach ($a in $assets) {
    $up = ($release.upload_url -replace '\{.*$') + '?name=' + (Split-Path -Leaf $a)
    $null = Invoke-RestMethod $up -Method Post -Headers $head -InFile $a -ContentType 'application/octet-stream' -TimeoutSec 1800
}
if ($NoDispatch) { "Uploaded $tag; not dispatched." }
else {
    $body = @{ ref = 'main'; inputs = @{ commit = $sha; tools_release = $tag; unity7 = "$Unity7".ToLower() } } | ConvertTo-Json
    $null = Invoke-RestMethod "$api/actions/workflows/mac-app.yml/dispatches" -Method Post -Headers $head -Body $body -ContentType 'application/json'
    "Dispatched Mac setup app for $sha."
}
