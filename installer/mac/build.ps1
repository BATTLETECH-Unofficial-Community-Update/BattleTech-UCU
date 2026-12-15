# Publishes the macOS command-line tool: one self-contained single file per CPU, into <Out>\osx-arm64 and <Out>\osx-x64. The SDK
# ad-hoc signs a macOS host it builds, on any OS. Builds are deterministic (UcuMac.csproj): the same commit gives the same bytes.
# Needs the pinned SDK (global.json here) and, for each CPU, two NuGet packages of the SDK's own runtime version (10.0.15 for SDK
# 10.0.404): Microsoft.NETCore.App.Runtime.<rid> and Microsoft.NETCore.App.Host.<rid> (the apphost and singlefilehost), and once
# Microsoft.NET.ILLink.Tasks (single-file publishing; a clean package cache needs it), plus the launcher window's Avalonia
# 11.3.23 packages and their dependencies (UcuMac.csproj). With -Feed they
# come from a folder of .nupkg files, offline; without it NuGet's configured sources are used. Single-threaded, no build servers.
#   -Out <folder>   where the two folders go (not under tools/release-gate)     -Feed <folder>   a local package folder
#   -Unity7         builds Apple Silicon only (osx-arm64) with UCU_UNITY7, copying ucu as ucu-macos-arm64-u7
param([Parameter(Mandatory)][string]$Out, [string]$Feed, [switch]$Unity7)
$ErrorActionPreference = 'Stop'
$env:AVALONIA_TELEMETRY_OPTOUT = '1'   # the launcher window's Avalonia reports builds otherwise (UcuMac.csproj also leaves that task out)
$here = $PSScriptRoot
$Out = [IO.Path]::GetFullPath($Out); if ($Feed) { $Feed = [IO.Path]::GetFullPath($Feed) }
Push-Location $here   # dotnet finds global.json (the pinned SDK) from the current folder, not from the project
try {
$rids = if ($Unity7) { @('osx-arm64') } else { @('osx-arm64', 'osx-x64') }
foreach ($rid in $rids) {
    # Forward slashes: the macOS runner runs this script too (.github/workflows/mac-app.yml).
    $a = @('publish', "$here/UcuMac.csproj", '-c', 'Release', '-r', $rid, '--self-contained', '-p:PublishSingleFile=true',
        '-p:DisableTransitiveFrameworkReferenceDownloads=true', "-p:BaseIntermediateOutputPath=$Out/obj-$rid/", '-o', "$Out/$rid", '-m:1', '-nodeReuse:false', '-nologo', '-v', 'q')
    if ($Unity7) { $a += '-p:UcuUnity7=true' }
    if ($Feed) { $a += @('--source', $Feed) }
    & dotnet @a
    if ($LASTEXITCODE -ne 0) { throw "publish failed for $rid" }
    if ($Unity7) { Copy-Item "$Out/$rid/ucu" "$Out/$rid/ucu-macos-arm64-u7" -Force }
    Get-ChildItem "$Out/$rid" | ForEach-Object { "$rid $($_.Name) $($_.Length)" }
}
} finally { Pop-Location }
