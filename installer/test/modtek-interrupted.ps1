# A ModTek update that stops halfway is finished before the game starts (public issue 212). Holds one injector of an installed
# ModTek open, so that the copy stops after ModTekInjector.dll, and drives Installer.ApplyMods and FinishModTek by reflection.
#   -Setup <BattleTechUCUSetup-u7.exe>   -Old, -New <ModTek folders>   -Root <new scratch folder; its "install" is left updated>
param([Parameter(Mandatory)][string]$Setup, [Parameter(Mandatory)][string]$Old, [Parameter(Mandatory)][string]$New, [Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
$script:failed = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "PASS $what" } else { "FAIL $what"; $script:failed++ } }
if (Test-Path -LiteralPath $Root) { throw "$Root exists: choose a new folder" }
$d = "$Root\install"; $m = "$d\Mods\ModTek"
New-Item -ItemType Directory "$d\ModSupport", "$d\Mods" | Out-Null
Copy-Item -LiteralPath $New "$d\ModSupport\ModTek" -Recurse
Copy-Item -LiteralPath $Old $m -Recurse
[IO.File]::WriteAllText("$m\config.json", '{"mine":1}')
$installer = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Setup).ProviderPath).GetType('ReleaseGate.Installer')
function Call([string]$name, [object[]]$a) { $installer.GetMethod($name, [Reflection.BindingFlags]'Static,Public,NonPublic').Invoke($null, $a) }
function Hash([string]$f) { (Get-FileHash -LiteralPath $f).Hash }
function Differs { @(Get-ChildItem "$d\ModSupport\ModTek" -Recurse -File | Where-Object { $r = $_.FullName.Substring("$d\ModSupport\ModTek\".Length); $r -ne 'config.json' -and (-not (Test-Path "$m\$r") -or (Hash "$m\$r") -ne (Hash $_.FullName)) }).Count }
$pending = "$m\.ucu-modtek-updating"

$hold = [IO.File]::Open("$m\Injectors\ModTekSimpleInjector.dll", 'Open', 'Read', 'Read')
try {
    $said = Call 'ApplyMods' @($d, $true)
    Check "the held file stops the copy ($said)" ("$said" -like "Mod support couldn't be changed*")
    Check 'two versions are mixed: ModTekInjector new, ModTek.dll old' ((Hash "$m\Injectors\ModTekInjector.dll") -eq (Hash "$New\Injectors\ModTekInjector.dll") -and (Hash "$m\lib\ModTek.dll") -eq (Hash "$Old\lib\ModTek.dll"))
    Check 'a file in use is not put down to an antivirus' ("$said" -notlike '*antivirus*')
    Check 'the stopped copy is marked' (Test-Path -LiteralPath $pending)
    if ($installer.GetMethod('FinishModTek')) { Check 'Play is refused while the file is held' ([bool](Call 'FinishModTek' @($d))) } else { Check 'Play checks for a stopped copy' $false }
}
finally { $hold.Dispose() }
if ($installer.GetMethod('FinishModTek')) {
    Check 'Play finishes the copy once the file is free' ($null -eq (Call 'FinishModTek' @($d)))
    Check "every file is the release's ($(Differs) differ), the marker is gone" ((Differs) -eq 0 -and -not (Test-Path -LiteralPath $pending))
    Check "the player's config.json is kept" ([IO.File]::ReadAllText("$m\config.json") -eq '{"mine":1}')
    [IO.File]::WriteAllText("$m\lib\ModTek.dll", 'own')
    $null = Call 'FinishModTek' @($d)
    Check "a player's own ModTek without the marker is left alone" ([IO.File]::ReadAllText("$m\lib\ModTek.dll") -eq 'own')
    Copy-Item -LiteralPath "$New\lib\ModTek.dll" "$m\lib\ModTek.dll" -Force
    # An antivirus that blocks UCU's own copy of a file, stood in for by a deny rule
    $guard = "$d\ModSupport\ModTek\Injectors\ModTekPatchGuardInjector.dll"; $me = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
    icacls $guard /deny "*${me}:(RD)" | Out-Null
    try {
        [IO.File]::WriteAllText($pending, '')
        $said = "$(Call 'FinishModTek' @($d))"
        Check "a blocked file: Play names it and the antivirus ($said)" ($said -like '*ModTekPatchGuardInjector.dll*antivirus*Repair / update*')
        Check 'a blocked file: so does turning mod support on' ("$(Call 'ApplyMods' @($d, $true))" -like "Mod support couldn't be changed*antivirus*")
    } finally { icacls $guard /remove:d "*$me" | Out-Null }
    Check 'unblocked: Play finishes the copy' ($null -eq (Call 'FinishModTek' @($d)) -and (Differs) -eq 0 -and -not (Test-Path -LiteralPath $pending))
}
if ($script:failed) { "$($script:failed) failed"; exit 1 } else { 'all passed' }
