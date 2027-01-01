# Builds the macOS-capable ReleasePack.exe into -Out: the Windows packer with UCU_MAC defined, so it also packs a macOS player
# (vault BTU6GAM4, package-mac.vault). Same pinned SDK and flags as ../build.ps1, so the same commit builds the same bytes. The
# ordinary ReleasePack.exe, BattleTechUCUSetup.exe and the other tools are built by ../build.ps1 with no macOS code in them.
# With -Linux it is the Linux packer instead (UCU_LINUX too: package-linux.vault), which packs nothing else.
#   -Out <folder>   where ReleasePack.exe goes (not under tools/release-gate: build.ps1's bin is the Windows tools')
param([Parameter(Mandatory)][string]$Out, [switch]$Linux)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$sdkVersion = '10.0.405'   # keep equal to build.ps1
$sdk = (& dotnet --list-sdks | Where-Object { $_ -like "$sdkVersion *" } | Select-Object -First 1) -replace '^(\S+) \[(.*)\]$', '$2\$1'
if (-not $sdk) { throw ".NET SDK $sdkVersion is needed (dotnet --list-sdks): install that exact version." }
$csc = Join-Path $sdk 'Roslyn\bincore\csc.dll'
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$src = Join-Path $root 'src'
New-Item -ItemType Directory -Force $Out | Out-Null
& (Join-Path $root 'localization\generate.ps1')   # src/Texts.g.cs, as in ../build.ps1
$define = if ($Linux) { '-define:PACK;UCU_MAC;UCU_LINUX' } else { '-define:PACK;UCU_MAC' }
$common = @('-nologo', '-noconfig', '-nostdlib+', '-platform:x64', '-optimize+', '-langversion:7.3', '-deterministic+', '-debug-', "-pathmap:$root=installer")
$refs = 'mscorlib', 'System', 'System.Core', 'System.Drawing', 'System.Windows.Forms', 'System.Xml' | ForEach-Object { "-r:$fx\$_.dll" }
& dotnet $csc @common -target:exe "-resource:$src\gog-accept.tsv,gog-accept.tsv" "-resource:$src\player-signing.tsv,player-signing.tsv" "-out:$Out\ReleasePack.exe" $define @refs "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\RetailRanges.cs" "$src\Signing.cs" "$src\Pack.cs" "$src\ReplacePack.cs" "$src\MacLayout.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for ReleasePack (macOS/Linux)' }
Get-ChildItem $Out -Filter ReleasePack.exe | ForEach-Object { "$($_.Name) $($_.Length)" }
