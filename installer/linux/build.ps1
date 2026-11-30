# Publishes the Linux command-line tool: one self-contained linux-x64 single file, <Out>\linux-x64\ucu (and its Avalonia
# companions, as mac/build.ps1 leaves them). The sibling of mac/build.ps1: UcuLinux.csproj compiles the same sources with UCU_LINUX
# also defined (docs/keyserver-design.md, "Linux"). Builds are deterministic: the same commit gives the same bytes.
# Needs the pinned SDK (global.json here) and the runtime and host packs of its runtime version (10.0.15 for SDK 10.0.404):
# Microsoft.NETCore.App.Runtime.linux-x64 and Microsoft.NETCore.App.Host.linux-x64, once Microsoft.NET.ILLink.Tasks, and the
# launcher window's Avalonia 11.3.23 packages. With -Feed they come from a folder of .nupkg files, offline.
#   -Out <folder>   where linux-x64 goes (not under tools/release-gate)     -Feed <folder>   a local package folder
param([Parameter(Mandatory)][string]$Out, [string]$Feed)
$ErrorActionPreference = 'Stop'
$env:AVALONIA_TELEMETRY_OPTOUT = '1'   # the launcher window's Avalonia reports builds otherwise (UcuLinux.csproj also leaves that task out)
$here = $PSScriptRoot
$Out = [IO.Path]::GetFullPath($Out); if ($Feed) { $Feed = [IO.Path]::GetFullPath($Feed) }
Push-Location $here   # dotnet finds global.json (the pinned SDK) from the current folder, not from the project
try {
foreach ($rid in 'linux-x64') {
    $a = @('publish', "$here\UcuLinux.csproj", '-c', 'Release', '-r', $rid, '--self-contained', '-p:PublishSingleFile=true',
        '-p:DisableTransitiveFrameworkReferenceDownloads=true', "-p:BaseIntermediateOutputPath=$Out\obj-$rid\", '-o', "$Out\$rid", '-m:1', '-nodeReuse:false', '-nologo', '-v', 'q')
    if ($Feed) { $a += @('--source', $Feed) }
    & dotnet @a
    if ($LASTEXITCODE -ne 0) { throw "publish failed for $rid" }
    Get-ChildItem "$Out\$rid" | ForEach-Object { "$rid $($_.Name) $($_.Length)" }
}
} finally { Pop-Location }
