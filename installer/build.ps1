# Builds ReleasePack.exe, ReleasePackMac.exe, BattleTechUCUSetup.exe and ReleaseManager.exe into tools/release-gate/bin (ignored).
# Targets the .NET Framework and WinForms that ship with Windows, so the installer needs no runtime. Roslyn comes from the .NET SDK.
#   -Deploy <folder>   also copies the four exes there. Run them from that folder: on this workstation an exe in tools/ can't write.
# Reproducible: one pinned SDK (its Roslyn), -deterministic, no debug info and paths mapped, so the same commit builds the
# same bytes here and in the public repository's CI (ci/installer.yml), whose attestation the Release Manager checks.
param([string]$Deploy)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$sdkVersion = '10.0.405'   # keep equal to dotnet-version in ci/installer.yml
$sdk = (& dotnet --list-sdks | Where-Object { $_ -like "$sdkVersion *" } | Select-Object -First 1) -replace '^(\S+) \[(.*)\]$', '$2\$1'
if (-not $sdk) { throw ".NET SDK $sdkVersion is needed (dotnet --list-sdks): install that exact version." }
$csc = Join-Path $sdk 'Roslyn\bincore\csc.dll'
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$bin = Join-Path $here 'bin'
$src = Join-Path $here 'src'
# The launcher carries the mod-pack link script (Launcher.RunLink), so a replaced launcher brings its fixes to existing
# installs. Here it is tools/mod-link; publish-source.ps1 puts it at mod-link/ beside installer/ in the public repository.
$linkScript = Join-Path (Split-Path $here) 'mod-link\link-mods.ps1'
# Under Wine or Proton the launcher runs the Linux script instead (WineLink.cs).
$linuxLinkScript = Join-Path (Split-Path $here) 'mod-link\link-mods.sh'
New-Item -ItemType Directory -Force $bin | Out-Null
& (Join-Path $here 'localization\generate.ps1')   # src/Texts.g.cs: the player-facing text of localization/en-US.json
$common = @('-nologo', '-noconfig', '-nostdlib+', '-platform:x64', '-optimize+', '-langversion:7.3', '-deterministic+', '-debug-', "-pathmap:$here=installer")
$refs = 'mscorlib', 'System', 'System.Core', 'System.Drawing', 'System.Windows.Forms' | ForEach-Object { "-r:$fx\$_.dll" }

& dotnet $csc @common -target:exe "-resource:$src\gog-accept.tsv,gog-accept.tsv" "-resource:$src\player-signing.tsv,player-signing.tsv" "-out:$bin\ReleasePack.exe" -define:PACK @refs "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\RetailRanges.cs" "$src\Signing.cs" "$src\Pack.cs" "$src\ReplacePack.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for ReleasePack' }
# ReleasePackMac.exe: the same packer with UCU_MAC, so it also packs a macOS player (the Release Manager's Mac package tab runs it;
# mac/build-pack.ps1 builds the same thing as ReleasePack.exe for a shell).
& dotnet $csc @common -target:exe "-resource:$src\gog-accept.tsv,gog-accept.tsv" "-resource:$src\player-signing.tsv,player-signing.tsv" "-out:$bin\ReleasePackMac.exe" '-define:PACK;UCU_MAC' @refs "-r:$fx\System.Xml.dll" "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\RetailRanges.cs" "$src\Signing.cs" "$src\Pack.cs" "$src\ReplacePack.cs" "$src\MacLayout.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for ReleasePackMac' }
& dotnet $csc @common -target:winexe "-win32manifest:$src\app.manifest" "-win32icon:$src\ucu.ico" "-resource:$src\banner.jpg,banner.jpg" "-resource:$linkScript,link-mods.ps1" "-resource:$linuxLinkScript,link-mods.sh" "-out:$bin\BattleTechUCUSetup.exe" -define:SETUP @refs "-r:$fx\System.Web.Extensions.dll" "-r:$fx\System.Security.dll" "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\Volumes.cs" "$src\Remote.cs" "$src\Unlock.cs" "$src\SteamTicket.cs" "$src\Lines.cs" "$src\ReplacedFolder.cs" "$src\Installer.cs" "$src\SaveBackup.cs" "$src\PlayerVersion.cs" "$src\Launcher.cs" "$src\PathPicker.cs" "$src\SetupForm.cs" "$src\InstallWizard.cs" "$src\UcuButton.cs" "$src\ModPacks.cs" "$src\PackSignature.cs" "$src\LinkProgress.cs" "$src\LinkForm.cs" "$src\WineLink.cs" "$src\LauncherTabs.cs" "$src\PackTab.cs" "$src\PackUpdater.cs" "$src\PackUpdateRow.cs" "$src\LineSwitch.cs" "$src\Uninstall.cs" "$src\ReplaceInstall.cs" "$src\ReplacePacks.cs" "$src\ReplaceWindow.cs" "$src\ReplaceCommand.cs" "$src\ModOptionsCore.cs" "$src\ModStates.cs" "$src\ModLogging.cs" "$src\ModLogLevels.cs" "$src\ModOptionsTab.cs" "$src\BugReport.cs" "$src\OfficialMods.cs" "$src\OfficialModsForm.cs" "-r:$fx\System.IO.Compression.dll" "$src\Setup.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for BattleTechUCUSetup' }
& dotnet $csc @common -target:winexe "-win32manifest:$src\app.manifest" "-win32icon:$src\ucu.ico" "-resource:$src\banner.jpg,banner.jpg" "-resource:$linkScript,link-mods.ps1" "-resource:$linuxLinkScript,link-mods.sh" "-out:$bin\BattleTechUCUSetup-u7.exe" '-define:SETUP;UCU_UNITY7' @refs "-r:$fx\System.Web.Extensions.dll" "-r:$fx\System.Security.dll" "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\Volumes.cs" "$src\Remote.cs" "$src\Unlock.cs" "$src\SteamTicket.cs" "$src\Lines.cs" "$src\ReplacedFolder.cs" "$src\Installer.cs" "$src\SaveBackup.cs" "$src\PlayerVersion.cs" "$src\Launcher.cs" "$src\PathPicker.cs" "$src\SetupForm.cs" "$src\InstallWizard.cs" "$src\UcuButton.cs" "$src\ModPacks.cs" "$src\PackSignature.cs" "$src\LinkProgress.cs" "$src\LinkForm.cs" "$src\WineLink.cs" "$src\LauncherTabs.cs" "$src\PackTab.cs" "$src\PackUpdater.cs" "$src\PackUpdateRow.cs" "$src\LineSwitch.cs" "$src\Uninstall.cs" "$src\ReplaceInstall.cs" "$src\ReplacePacks.cs" "$src\ReplaceWindow.cs" "$src\ReplaceCommand.cs" "$src\ModOptionsCore.cs" "$src\ModStates.cs" "$src\ModLogging.cs" "$src\ModLogLevels.cs" "$src\ModOptionsTab.cs" "$src\BugReport.cs" "$src\OfficialMods.cs" "$src\OfficialModsForm.cs" "-r:$fx\System.IO.Compression.dll" "$src\Setup.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for BattleTechUCUSetup-u7' }
& dotnet $csc @common -target:winexe "-win32manifest:$src\app.manifest" '-main:ReleaseGate.ManagerProgram' "-resource:$src\gog-accept.tsv,gog-accept.tsv" "-resource:$src\player-signing.tsv,player-signing.tsv" "-out:$bin\ReleaseManager.exe" -define:MANAGER,PUBLISH_CLI @refs "-r:$fx\System.Web.Extensions.dll" "-r:$fx\System.Security.dll" "-r:$fx\System.IO.Compression.dll" "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\RetailRanges.cs" "$src\Signing.cs" "$src\Pack.cs" "$src\ReplacePack.cs" "$src\Volumes.cs" "$src\Remote.cs" "$src\Unlock.cs" "$src\SteamTicket.cs" "$src\Lines.cs" "$src\ReplacedFolder.cs" "$src\Installer.cs" "$src\GitHubReleases.cs" "$src\PlayerVersion.cs" "$src\ReleaseManager.cs" "$src\ManagedReferencePackage.cs" "$src\PathPicker.cs" "$src\BuildTab.cs" "$src\MacTabs.cs" "$src\PublishCli.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for ReleaseManager' }
# ReleasePublish.exe: the manager's GitHub steps from a command line (src/PublishCli.cs). Not deployed by -Deploy;
# it takes the installer and verify.ps1 as arguments.
& dotnet $csc @common -target:exe '-main:ReleaseGate.PublishCli' "-resource:$src\gog-accept.tsv,gog-accept.tsv" "-resource:$src\player-signing.tsv,player-signing.tsv" "-out:$bin\ReleasePublish.exe" -define:MANAGER,PUBLISH_CLI @refs "-r:$fx\System.Web.Extensions.dll" "-r:$fx\System.Security.dll" "-r:$fx\System.IO.Compression.dll" "$src\AssemblyInfo.cs" "$src\Texts.g.cs" "$src\GateCore.cs" "$src\ReplaceSection.cs" "$src\PublicManifest.cs" "$src\RetailRanges.cs" "$src\Signing.cs" "$src\Pack.cs" "$src\ReplacePack.cs" "$src\Volumes.cs" "$src\Remote.cs" "$src\Unlock.cs" "$src\SteamTicket.cs" "$src\Lines.cs" "$src\ReplacedFolder.cs" "$src\Installer.cs" "$src\GitHubReleases.cs" "$src\PlayerVersion.cs" "$src\ReleaseManager.cs" "$src\ManagedReferencePackage.cs" "$src\PathPicker.cs" "$src\BuildTab.cs" "$src\MacTabs.cs" "$src\PublishCli.cs"
if ($LASTEXITCODE -ne 0) { throw 'csc failed for ReleasePublish' }
Get-ChildItem $bin -Filter *.exe | ForEach-Object { "$($_.Name) $($_.Length)" }
if ($Deploy) {
    New-Item -ItemType Directory -Force $Deploy | Out-Null
    Copy-Item "$bin\ReleasePack.exe", "$bin\ReleasePackMac.exe", "$bin\BattleTechUCUSetup.exe", "$bin\BattleTechUCUSetup-u7.exe", "$bin\ReleaseManager.exe", "$here\verify.ps1" $Deploy -Force
    # The unlock server's files (keyserver/README.md). wrangler can't run under tools/ here, so it runs from this copy, which
    # keeps its own wrangler.toml: that one holds the database id.
    $ks = Join-Path $Deploy 'keyserver'
    New-Item -ItemType Directory -Force (Join-Path $ks 'src') | Out-Null
    Copy-Item "$here\keyserver\src\worker.js" (Join-Path $ks 'src') -Force
    Copy-Item "$here\keyserver\schema.sql", "$here\keyserver\admin.ps1", "$here\keyserver\dev-token.ps1", "$here\keyserver\package.json", "$here\keyserver\package-lock.json", "$here\keyserver\README.md", "$here\keyserver\.gitignore" $ks -Force
    if (Test-Path (Join-Path $ks 'wrangler.toml')) { "kept $ks\wrangler.toml" } else { Copy-Item "$here\keyserver\wrangler.toml" $ks }
    "deployed to $Deploy"
}
