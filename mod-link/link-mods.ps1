<#
.SYNOPSIS
  Lets a BattleTech Advanced (BTA) pack, or any ModTek v4 pack, run on a BattleTech UCU install.

.DESCRIPTION
  By default links the pack's Mods folder (and Mods_sfx and Music) from the user's BTA install into the UCU install:
  each folder in BTA's Mods becomes a directory junction in UCU's Mods, which takes seconds and no disk space (BTA is
  about 19 GiB), and a BTA update reaches UCU without a re-run. With -Copy it copies them instead (about 20 GiB), so
  the two installs share nothing. A re-run in the other mode switches an install over, both ways.
  Either way it adds the three loader files UCU needs: Doorstop 4.6.0's winhttp.dll, BattleTechPortBootstrap.dll and
  doorstop_config.ini. The script itself only reads the BTA install. Nothing else in the UCU install changes, and the
  UCU installer leaves these files alone on update. Run it again after the pack updates: it re-syncs Mods. -Unlink puts
  the install back to vanilla.

  With junctions, ModTek's cache (Mods\.modtek) and the bootstrap's (Mods\.port) are real folders on the UCU side, as
  in copy mode: the two installs build different Assembly-CSharp, so they must not share them. A real folder in UCU's
  Mods with the same name as a BTA mod is treated as a local override and kept, so a mod can be given UCU-specific
  settings by replacing its junction with a copy. Loose files in Mods are copied. Saves are copied in both modes.

  With junctions the two installs share every linked mod folder, and mods write into their own folders while the game
  runs: logs, Settings.last.json, ModTek's config.last.json and each mod's modstate.json (whether it is on). So UCU
  writes into the BTA install, and a mod turned off in one game's mod list is off in the other. Use a local override
  for a mod that must differ, or -Copy for an install that shares nothing.

  Junctions need both installs on NTFS drives in this PC. They need no administrator rights. Where that fails, the
  script stops before writing anything and points at -Copy ("Link mods (copy).cmd").
  Junction mode was contributed by gkirkpatrick (BATTLETECH-Unofficial-Community-Update/BattleTech-UCU issue 6).

  With no parameters it finds both installs in the Steam libraries and asks about anything it can't find.
  Drag the BTA folder onto "Link mods.cmd" to name it.

.PARAMETER Bta       The BTA install (the folder holding Mods\ModTek), or a pack's Mods folder itself (the folder holding
                     ModTek), such as BATTLETECH\Mods_HyadesRim beside retail's own Mods. A renamed Mods folder brings its
                     mods only: Mods_sfx, Music and saves beside it belong to whichever pack the install's own Mods
                     holds. Choosing that own Mods is the same as choosing the install.
.PARAMETER Ucu       The BattleTech UCU install (the folder holding BattleTech.exe and .btu6-install.tsv).
.PARAMETER Skip      Names of mods in Mods\ to leave out.
.PARAMETER NoSaves   Don't copy BTASaves and ModSaves (a career started in BTA). By default they are copied, and a re-run only
                     replaces a save that BTA has changed since: a save made in UCU after the first copy is kept.
.PARAMETER Copy      Copy Mods, Mods_sfx and Music instead of linking them with directory junctions.
.PARAMETER Junction  Link with junctions. This is the default; the switch is still accepted from early 2.1.3-2B drafts.
.PARAMETER Unlink    Remove what this script added. Saves are kept. Junctions are removed as links: what they point to,
                     the BTA install, is never touched.
.PARAMETER PackName  Display name of the mod pack for messages (defaults to BTA).
.PARAMETER NoPaint   Don't run Mech Painter after the link: the launcher does that itself, and only when the pack needs it.
.PARAMETER PaintTool Run this in place of the install's MechPainterPrep.exe, with the same arguments (UCU's test harness).
#>
[CmdletBinding()]
param(
    [Parameter(Position = 0)][string]$Bta,
    [string]$Ucu,
    [string[]]$Skip = @(),
    [switch]$NoSaves,
    [switch]$Copy,
    [switch]$Junction,
    [switch]$Unlink,
    [string]$PackName,
    [switch]$NoPaint,
    [string]$PaintTool
)
$ErrorActionPreference = 'Stop'
if ($Copy -and $Junction) { Write-Host "`nERROR: -Copy and -Junction are opposites; pass one." -ForegroundColor Red; exit 1 }
$label = if ($PackName) { $PackName } else { 'BTA' }
# Junctions are the default; everything below reads $Junction.
$Junction = [switch](-not $Copy)
$LoaderFiles = 'winhttp.dll', 'BattleTechPortBootstrap.dll', 'doorstop_config.ini'
$CopyDirs = 'Mods', 'Mods_sfx', 'Music'
# BTA's NewSaveFolder mod keeps saves in the folder named by its mod.json Path: BTASaves in BTAU, BTALightSaves in BTA Light.
$SaveDirs = 'BTASaves', 'BTALightSaves', 'ModSaves'
$CacheDirs = '.modtek', '.port'
# The installer's official mods (release-gate src/OfficialMods.cs; Sam, 2026-12-03, decision D-20261203-1): one folder of
# Mods that is UCU's, never the pack's, kept on a link, -Copy and -Unlink. A Mods\ModTek holding $UcuModTekMarker is the copy
# the installer added because there was no other ModTek: the pack's own ModTek replaces it, never the other way round.
$OfficialDir = 'UCU Official Mods'
$UcuModTekMarker = 'UCU-INSTALLED-MODTEK.txt'
$ForkMarker = 'UCU-MODTEK-FORK.txt'
$Marker = '.mod-link.json'
# The marker's name before the rename (2026-12-09): moved to $Marker when the script starts.
$LegacyMarker = '.bta-link.json'
# The installer's index of every Mods folder it can place (release-gate Installer.PlacedModsIndex), one name a line. Those
# folders are UCU's, like $OfficialDir. A folder holding $BundledMarker (the installer's Mech Painter copies) counts too, for
# an install the index predates.
$PlacedIndex = '.ucu-placed-mods.txt'
$BundledMarker = '.ucu-bundled'
# Doorstop v4.6.0 x64/winhttp.dll. ModTek's own copy crashes every D3D12 start (tools/mod-bootstrap/README.md).
$WinhttpSha256 = '0F39399EBA05DEA9419781187AE2A6B0555AFCDF1859F1319B6213BE7729013B'

function Fail($m) { Write-Host "`nERROR: $m" -ForegroundColor Red; exit 1 }
function Say($m) { Write-Host $m }
# The launcher's link window sets UCU_PROGRESS=1 and reads these lines (tools/release-gate/src/LinkProgress.cs). It has no
# console to answer a question in. MechPainterPrep.exe inherits the variable and reports its own.
$Progress = $env:UCU_PROGRESS -eq '1'
$progressClock = [Diagnostics.Stopwatch]::StartNew()
function Step($stage, $done, $total, $text) {
    if (-not $Progress -or ($done -gt 0 -and $done -lt $total -and $progressClock.ElapsedMilliseconds -lt 100)) { return }
    $progressClock.Restart()
    Write-Host "##ucu|$stage|$done|$total|$text"
}

function Pick-Folder($title) {
    Add-Type -AssemblyName System.Windows.Forms
    $d = New-Object System.Windows.Forms.FolderBrowserDialog
    $d.Description = $title
    if ($d.ShowDialog() -ne 'OK') { Fail 'No folder chosen.' }
    $d.SelectedPath
}

function Steam-Commons {
    $steam = $null
    foreach ($k in 'HKCU:\Software\Valve\Steam', 'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam') {
        $v = Get-ItemProperty $k -ErrorAction SilentlyContinue
        if ($v) { $steam = if ($v.SteamPath) { $v.SteamPath } else { $v.InstallPath }; if ($steam) { break } }
    }
    if (-not $steam) { return @() }
    $libs = @($steam)
    $vdf = Join-Path $steam 'steamapps\libraryfolders.vdf'
    if (Test-Path $vdf) {
        foreach ($m in [regex]::Matches((Get-Content $vdf -Raw), '"path"\s+"([^"]+)"')) { $libs += $m.Groups[1].Value -replace '\\\\', '\' }
    }
    # [IO.Path]::Combine, not Join-Path: libraryfolders.vdf keeps libraries on drives that no longer exist, and Join-Path
    # throws DriveNotFoundException on one, which $ErrorActionPreference = 'Stop' turns into exit 1 (issue 25).
    $libs | ForEach-Object { try { [IO.Path]::Combine($_, 'steamapps\common') } catch { } } | Where-Object { Test-Path $_ } | Select-Object -Unique
}

function Is-Ucu($p) { (Test-Path (Join-Path $p 'BattleTech.exe')) -and (Test-Path (Join-Path $p '.btu6-install.tsv')) }
# The pack's mods folder: $p\Mods for an install, or $p itself when it is a Mods folder; $null when neither holds ModTek v4.
function Pack-Mods($p) {
    foreach ($m in (Join-Path $p 'Mods'), $p) { if (Test-Path -LiteralPath (Join-Path $m 'ModTek\lib\ModTek.Preloader.dll')) { return $m } }
    # A pack that says it is one needs no ModTek (release-gate/docs/mod-packs.md).
    if ((Test-Path -LiteralPath (Join-Path $p 'ucu-pack.json')) -and (Test-Path -LiteralPath (Join-Path $p 'Mods') -PathType Container)) { return (Join-Path $p 'Mods') }
    $null
}
function Is-Bta($p) { [bool](Pack-Mods $p) }

# Decides one folder: the parameter, the single candidate found, one picked from several, or one browsed to.
function Resolve-Folder($given, $found, $what, $test, $hint) {
    if ($given) {
        $p = (Resolve-Path -LiteralPath $given -ErrorAction SilentlyContinue)
        # ProviderPath: .Path of a UNC folder carries a "Microsoft.PowerShell.Core\FileSystem::" prefix.
        if (-not $p -or -not (& $test $p.ProviderPath)) { Fail "$given is not $what. $hint" }
        return $p.ProviderPath
    }
    $found = @($found | Select-Object -Unique)
    if ($found.Count -eq 1) { Say "Found $what at $($found[0])"; return $found[0] }
    if ($Progress) {
        if ($found.Count -gt 1) { Fail "Found more than one folder that could be $what. Choose one in the launcher: $($found -join '; ')" }
        Fail "Couldn't find $what. Choose its folder in the launcher. $hint"
    }
    if ($found.Count -gt 1) {
        for ($i = 0; $i -lt $found.Count; $i++) { Say "  [$($i + 1)] $($found[$i])" }
        $n = Read-Host "Which one is $what? Number, or Enter to browse"
        if ($n -match '^\d+$' -and [int]$n -ge 1 -and [int]$n -le $found.Count) { return $found[[int]$n - 1] }
    }
    $p = Pick-Folder "Choose $what. $hint"
    if (-not (& $test $p)) { Fail "$p is not $what. $hint" }
    $p
}

function Folder-Bytes($p) {
    if (-not (Test-Path $p)) { return 0 }
    $s = (Get-ChildItem -LiteralPath $p -Recurse -File -Force -ErrorAction SilentlyContinue | Measure-Object Length -Sum).Sum
    if ($s) { $s } else { 0 }
}

# One robocopy run. With progress on it lists each file it copies with its size (/BYTES /NC) and the bar follows the bytes in
# $script:copied out of $script:copyTotal, across every copy of a stage. Leaves robocopy's exit code in $LASTEXITCODE.
$script:copyStage = 'mods'; $script:copied = 0; $script:copyTotal = 0
function Copy-Tree($src, $dst, $options) {
    if (-not $Progress) { $null = & robocopy $src $dst @options /XJ /MT:16 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP; return }
    $name = Split-Path $src -Leaf
    & robocopy $src $dst @options /XJ /MT:16 /R:1 /W:1 /NC /BYTES /NDL /NJH /NJS /NP | ForEach-Object {
        if ($_ -match '^\s*(\d+)\s+\S') {
            $script:copied = [Math]::Min($script:copied + [long]$Matches[1], $script:copyTotal)
            Step $script:copyStage $script:copied $script:copyTotal "Copying $name"
        }
    }
}

# robocopy exit codes 0-7 are success, 8 and up are failures. /XJ: never follow a junction, so a copy can't write
# through a link into the BTA install.
function Robo($src, $dst, $extra) {
    Copy-Tree $src $dst (@('/E') + $extra)
    if ($LASTEXITCODE -ge 8) { Fail "Copying $src failed (robocopy exit $LASTEXITCODE)." }
}

function Game-Running($ucu) {
    $exe = (Join-Path $ucu 'BattleTech.exe').ToLowerInvariant()
    Get-Process BattleTech -ErrorAction SilentlyContinue | Where-Object { try { $_.Path.ToLowerInvariant() -eq $exe } catch { $false } }
}

# --- junction helpers ---
# Windows PowerShell 5.1's Remove-Item -Recurse follows a junction and deletes what it points to. Everything here that
# removes a link goes through Remove-Link, which deletes the link only, and anything recursive clears links first.
function Is-Link($p) {
    $i = Get-Item -LiteralPath $p -Force -ErrorAction SilentlyContinue
    $i -and ($i.Attributes -band [IO.FileAttributes]::ReparsePoint)
}
function Remove-Link($p) { [IO.Directory]::Delete($p, $false) }
function Make-Link($link, $target) { $null = New-Item -ItemType Junction -Path $link -Value $target }
function Clear-Links($dir) {
    if (-not (Test-Path -LiteralPath $dir)) { return 0 }
    $n = 0
    foreach ($e in Get-ChildItem -LiteralPath $dir -Force -Directory -ErrorAction SilentlyContinue) {
        if (Is-Link $e.FullName) { Remove-Link $e.FullName; $n++ }
    }
    $n
}
# Removes a Mods_sfx/Music-style folder that may itself be a junction, or a real folder that may hold some.
function Remove-Dir($p) {
    if (-not (Test-Path -LiteralPath $p)) { return }
    if (Is-Link $p) { Remove-Link $p; return }
    $null = Clear-Links $p
    Remove-Item -LiteralPath $p -Recurse -Force
}

# --- find the UCU install ---
$commons = @(Steam-Commons)
$ucuFound = @()
if (-not $Ucu) {
    # Run from an install's ModSupport folder, that install is the one meant; search the Steam libraries otherwise.
    foreach ($d in $PSScriptRoot, (Split-Path $PSScriptRoot -Parent)) { if (Is-Ucu $d) { $ucuFound += $d } }
    if (-not $ucuFound) {
        foreach ($c in $commons) { foreach ($n in 'BATTLETECH-UCU', 'BATTLETECH-Unity6') { $p = Join-Path $c $n; if (Is-Ucu $p) { $ucuFound += $p } } }
    }
}
$Ucu = Resolve-Folder $Ucu $ucuFound 'your BattleTech UCU install' ${function:Is-Ucu} 'It holds BattleTech.exe and .btu6-install.tsv; run the UCU installer first.'
$Ucu = $Ucu.TrimEnd('\')

Step 'check' 0 0 'Checking both installs'
if (Game-Running $Ucu) { Fail 'BattleTech UCU is running. Close it and run this again.' }
$markerPath = Join-Path $Ucu $Marker
$legacyPath = Join-Path $Ucu $LegacyMarker
if (-not (Test-Path $markerPath) -and (Test-Path $legacyPath)) { Move-Item -LiteralPath $legacyPath $markerPath }
$linked = Test-Path $markerPath
# The release's ModSupport folder, and whether this is a Unity 7 CoreCLR install (bundled universal ModTek).
$Payload = Join-Path $Ucu 'ModSupport'
$CoreClr = Test-Path -LiteralPath (Join-Path $Payload 'ModTek\lib\ModTek.Preloader.dll')
# The Mods folders that are UCU's own, never the pack's: kept on a link, -Copy and -Unlink, and never "someone else's".
$ucuOwn = @($OfficialDir, '.modoptions')   # .modoptions: the launcher's and Mod Options' default settings (ModOptionsCore.cs)
if ($CoreClr) { $ucuOwn += 'ModTek' }
$indexPath = Join-Path $Ucu $PlacedIndex
if (Test-Path -LiteralPath $indexPath) { $ucuOwn += @(Get-Content -LiteralPath $indexPath | ForEach-Object { $_.Trim() } | Where-Object { $_ -and $_ -notmatch '[\\/]' }) }
$ucuModsDir = Join-Path $Ucu 'Mods'
if (Test-Path -LiteralPath $ucuModsDir) { $ucuOwn += @(Get-ChildItem -LiteralPath $ucuModsDir -Directory -Force -ErrorAction SilentlyContinue | Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName $BundledMarker) } | ForEach-Object { $_.Name }) }
$ucuOwn = @($ucuOwn | Select-Object -Unique)
# A real folder with a UCU-owned name; a link with that name is the pack's.
function Is-UcuOwn($item) { ($ucuOwn -contains $item.Name) -and -not ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) }
# A copy-mode run leaves real mod folders that a junction run must replace, not keep as local overrides. Markers written
# before junction mode existed have no "junction" field: those were copy runs.
$prevCopy = $false; $prevInjectors = @()
if ($linked) {
    try { $m = Get-Content -LiteralPath $markerPath -Raw -Encoding UTF8 | ConvertFrom-Json; $prevCopy = -not $m.junction; $prevInjectors = @($m.injectors | Where-Object { $_ }) } catch { $prevCopy = $true }
}

# --- unlink ---
if ($Unlink) {
    if (-not $linked) { Fail "Nothing to remove: $Ucu was not linked by this script." }
    Step 'mods' 0 0 'Removing the pack''s mods'
    if ($CoreClr) {
        $ucuInj = Join-Path $Ucu 'Mods\ModTek\Injectors'
        foreach ($f in $prevInjectors) { Remove-Item -LiteralPath (Join-Path $ucuInj $f) -Force -ErrorAction SilentlyContinue }
    }
    # With a ModSupport folder the installer owns the loader files (its mod support setting); with no Mods they do nothing.
    if (-not (Test-Path (Join-Path $Ucu 'ModSupport'))) {
        foreach ($f in $LoaderFiles) { Remove-Item -LiteralPath (Join-Path $Ucu $f) -Force -ErrorAction SilentlyContinue }
    }
    foreach ($d in $CopyDirs) {
        $p = Join-Path $Ucu $d
        # Mods keeps UCU's own folders (official mods, Mech Painter, and on Unity 7 UCU's ModTek); everything else the link brought goes.
        if ($d -eq 'Mods' -and (Test-Path -LiteralPath $p) -and @(Get-ChildItem -LiteralPath $p -Force | Where-Object { Is-UcuOwn $_ }).Count) {
            Get-ChildItem -LiteralPath $p -Force | Where-Object { -not (Is-UcuOwn $_) } | ForEach-Object { if ($_.PSIsContainer) { Remove-Dir $_.FullName } else { Remove-Item -LiteralPath $_.FullName -Force } }
        } else { Remove-Dir $p }
    }
    Remove-Item -LiteralPath $markerPath -Force
    $hasOff = Test-Path -LiteralPath (Join-Path $Ucu "Mods\$OfficialDir")
    $hasCoreClrModTek = $CoreClr -and (Test-Path -LiteralPath (Join-Path $Ucu 'Mods\ModTek'))
    if ($hasCoreClrModTek -and $hasOff) {
        Say "`nUnlinked. The pack's mods are gone; UCU's ModTek and the official mods in Mods\$OfficialDir were kept. BTASaves and ModSaves, if any, were left in place."
    } elseif ($hasCoreClrModTek) {
        Say "`nUnlinked. The pack's mods are gone; UCU's ModTek in Mods\ModTek was kept. BTASaves and ModSaves, if any, were left in place."
    } elseif ($hasOff) {
        Say "`nUnlinked. The pack's mods are gone; the official mods in Mods\$OfficialDir were kept. They need ModTek: run the installer's Update, or OK in its Official mods window, to add UCU's. BTASaves and ModSaves, if any, were left in place."
    } else {
        Say "`nUnlinked. $Ucu has no mods now. BTASaves and ModSaves, if any, were left in place."
    }
    exit 0
}

# --- find the BTA install ---
$btaFound = @()
if (-not $Bta) {
    foreach ($c in $commons) {
        foreach ($g in Get-ChildItem $c -Directory -ErrorAction SilentlyContinue) {
            if ($g.FullName -eq $Ucu) { continue }
            if (Test-Path (Join-Path $g.FullName 'Mods\ModTek\lib\ModTek.Preloader.dll')) { $btaFound += $g.FullName }
            # A pack kept beside the install's own Mods, such as BATTLETECH\Mods_HyadesRim.
            Get-ChildItem $g.FullName -Directory -Filter 'Mods?*' -ErrorAction SilentlyContinue | Where-Object { Test-Path (Join-Path $_.FullName 'ModTek\lib\ModTek.Preloader.dll') } | ForEach-Object { $btaFound += $_.FullName }
        }
    }
}
$Bta = Resolve-Folder $Bta $btaFound "your $label install" ${function:Is-Bta} 'It holds Mods\ModTek, or is a Mods folder holding ModTek.'
$Bta = $Bta.TrimEnd('\')
if ($Bta -ieq $Ucu) { Fail "The $label and UCU folders are the same folder." }
$btaMods = Pack-Mods $Bta
if ($btaMods -ieq (Join-Path $Ucu 'Mods')) { Fail "$btaMods is UCU's own Mods folder. Choose the pack's folder in its retail install." }
# The install's own Mods chosen directly is that install: the Mods_sfx, Music and saves beside it are the pack's.
if ($btaMods -ieq $Bta -and (Split-Path -Leaf $Bta) -ieq 'Mods') { $Bta = Split-Path -Parent $Bta }
# Any other Mods folder (Mods_HyadesRim) brings its mods only; what is beside it belongs to the pack in the install's own Mods.
$btaRoot = if ($btaMods -ieq $Bta) { $null } else { $Bta }

# --- checks before anything is written ---
# The loader files come from the install's own ModSupport folder when its release carries one (they match that release's
# game), else from the payload folder beside this script (Beta 1 and earlier).
# Unity 7 (CoreCLR): the release's ModSupport bundles UCU's universal ModTek and its loader, BattleHinge (no Doorstop, no
# BattleTechPortBootstrap; 3.0.0-16A and older carry a loader that reads doorstop_config.ini). The pack's Mono ModTek can't run there, so UCU's ModTek stays in Mods\ModTek and the pack's
# own injectors are carried into it (below); the pack's ModTek folder is neither linked nor copied.
if ($CoreClr) {
    $LoaderFiles = 'winhttp.dll', $(if (Test-Path -LiteralPath (Join-Path $Payload 'battlehinge_config.ini')) { 'battlehinge_config.ini' } else { 'doorstop_config.ini' })
    foreach ($f in $LoaderFiles) { if (-not (Test-Path (Join-Path $Payload $f))) { Fail "$Payload has no $f. Run the UCU installer with mod support ticked." } }
} else {
    if (-not (@($LoaderFiles | Where-Object { -not (Test-Path (Join-Path $Payload $_)) }).Count -eq 0)) { $Payload = Join-Path $PSScriptRoot 'payload' }
    foreach ($f in $LoaderFiles) { if (-not (Test-Path (Join-Path $Payload $f))) { Fail "This copy of the tool is incomplete: payload\$f is missing, and $Ucu has no ModSupport folder." } }
    if ((Get-FileHash (Join-Path $Payload 'winhttp.dll') -Algorithm SHA256).Hash -ne $WinhttpSha256) { Fail 'payload\winhttp.dll is not Doorstop 4.6.0. Get a fresh copy of the tool.' }
}
if (-not $linked) {
    # A Mods folder, or a loader file other than ours (the installer places ours when mod support is on), belongs to
    # someone else: don't overwrite it.
    foreach ($n in $CopyDirs) {
        $p = Join-Path $Ucu $n
        # A Mods folder holding only UCU's own .port/.modtek is not someone else's: the launcher's combat-saves marker
        # (Mods\.port\bta-combat-saves.on) creates it before any link run. Nor are the folders the installer places
        # ($ucuOwn: official mods, Mech Painter) and the ModTek it added for them; on Unity 7 its mod support puts UCU's own
        # ModTek there.
        if ((Test-Path $p) -and @(Get-ChildItem -LiteralPath $p -Force -ErrorAction SilentlyContinue | Where-Object { $CacheDirs -notcontains $_.Name -and -not (Is-UcuOwn $_) -and -not ($CoreClr -and $_.Name -eq 'ModTek') -and -not ($_.Name -eq 'ModTek' -and (Test-Path -LiteralPath (Join-Path $_.FullName $UcuModTekMarker))) }).Count -eq 0) { continue }
        if (Test-Path $p) { Fail "$n already exists in $Ucu and this script did not create it. Move it aside and run again." }
    }
    foreach ($f in $LoaderFiles) {
        $p = Join-Path $Ucu $f
        if ((Test-Path $p) -and (Get-FileHash $p -Algorithm SHA256).Hash -ne (Get-FileHash (Join-Path $Payload $f) -Algorithm SHA256).Hash) {
            Fail "$f already exists in $Ucu and is not UCU's mod loader. Move it aside and run again."
        }
    }
}
if ($Junction) {
    # Both ends: the links live on UCU's drive, and a junction can only point at a local NTFS volume. A network share
    # (UNC path or mapped letter) fails here instead of halfway through linking.
    foreach ($side in @(@('UCU', $Ucu), @($label, $Bta))) {
        $root = [IO.Path]::GetPathRoot($side[1])
        $di = $null
        try { $di = New-Object System.IO.DriveInfo $root } catch { }
        $copyHint = 'To copy the mods instead (about 20 GiB), run "Link mods (copy).cmd", or pass -Copy.'
        if (-not $di -or $di.DriveType -ne 'Fixed') { Fail "Linking needs the $($side[0]) install on a drive in this PC; $root is not. $copyHint" }
        if ($di.DriveFormat -ne 'NTFS') { Fail "Linking needs NTFS; $root ($($side[0])) is $($di.DriveFormat). $copyHint" }
    }
    $need = 0
} else {
    Step 'check' 0 0 'Measuring the pack'
    $need = Folder-Bytes $btaMods
    if ($btaRoot) { $need += ($CopyDirs | Where-Object { $_ -ne 'Mods' } | ForEach-Object { Folder-Bytes (Join-Path $btaRoot $_) } | Measure-Object -Sum).Sum }
}
$modBytes = $need
if (-not $NoSaves -and $btaRoot) { $need += ($SaveDirs | ForEach-Object { Folder-Bytes (Join-Path $btaRoot $_) } | Measure-Object -Sum).Sum }
$free = (New-Object System.IO.DriveInfo ([IO.Path]::GetPathRoot($Ucu))).AvailableFreeSpace
if ($free -lt $need * 1.05) { Fail ('Needs {0:N1} GiB free on {1}, has {2:N1} GiB.' -f ($need / 1GB), [IO.Path]::GetPathRoot($Ucu), ($free / 1GB)) }

$verb = if ($Junction) { 'Linking' } else { 'Copying' }
Say ("`n${label}: $Bta`nUCU: $Ucu`n$verb Mods. {0:N1} GiB to copy. This script only reads the $label folder.`n" -f ($need / 1GB))

if (-not $btaRoot) { Say "$Bta is a Mods folder: only its mods are taken, not Mods_sfx, Music or saves beside it.`n" }
$ucuMods = Join-Path $Ucu 'Mods'
# What is linked. Written as incomplete before the first change and whole at the end: a run that stops in between can be run
# again, and the launcher doesn't start the game on it. Until the end a copy run's mods count as copies, so the next run replaces them.
function Write-Marker($incomplete, $injectors, $modtek) {
    $d = [ordered]@{ linkedAt = (Get-Date).ToString('s'); source = $Bta; skipped = @($Skip); saves = (-not $NoSaves) -and [bool]$btaRoot; junction = [bool]$Junction -and -not ($incomplete -and $prevCopy); modtek = $modtek; injectors = @($injectors) }
    if ($incomplete) { $d.incomplete = $true }
    [IO.File]::WriteAllText($markerPath, ($d | ConvertTo-Json))   # UTF-8: a folder's name may hold any letter
}
Write-Marker $true $prevInjectors
foreach ($s in $Skip) {
    $p = Join-Path $ucuMods $s
    if (Is-Link $p) { Remove-Link $p } elseif (Test-Path -LiteralPath $p) { Remove-Dir $p }
}

if ($Junction) {
    # --- link ---
    # Mods is a real folder of junctions, one per BTA mod, so .modtek and .port stay the UCU side's own. A re-run follows
    # the pack: new mods are linked, removed ones unlinked, loose files refreshed. A real folder with a mod's name is a
    # local override and is left alone.
    $null = New-Item -ItemType Directory -Force $ucuMods
    $want = @{}
    $linkedN = 0; $kept = @()
    $entries = @(Get-ChildItem -LiteralPath $btaMods -Force)
    $entryN = 0
    foreach ($e in $entries) {
        Step 'mods' $entryN $entries.Count $e.Name
        $entryN++
        if ($CacheDirs -contains $e.Name -or $Skip -contains $e.Name -or $ucuOwn -contains $e.Name) { continue }
        $want[$e.Name] = $true
        $dst = Join-Path $ucuMods $e.Name
        if ($e.PSIsContainer) {
            if (Is-Link $dst) { Remove-Link $dst }
            elseif ((Test-Path -LiteralPath $dst) -and $prevCopy) { Remove-Dir $dst }
            elseif (Test-Path -LiteralPath (Join-Path $dst $UcuModTekMarker)) { Remove-Dir $dst }   # the installer's ModTek: the pack's wins
            elseif (Test-Path -LiteralPath $dst) { $kept += $e.Name; continue }
            Make-Link $dst $e.FullName; $linkedN++
        } else {
            Copy-Item -LiteralPath $e.FullName -Destination $dst -Force
        }
    }
    # Links to mods the pack no longer has.
    foreach ($e in Get-ChildItem -LiteralPath $ucuMods -Force -Directory) {
        if (-not $want.ContainsKey($e.Name) -and (Is-Link $e.FullName)) { Remove-Link $e.FullName }
    }
    Say "Linked $linkedN mod folders."
    if ($kept) { Say ("Kept as local overrides (real folders): " + ($kept -join ', ')) }
    foreach ($d in 'Mods_sfx', 'Music') {
        $dst = Join-Path $Ucu $d
        # A link left from an earlier run against a pack install points at that install, not this pack.
        if (-not $btaRoot) { if (Is-Link $dst) { Remove-Link $dst }; continue }
        $src = Join-Path $btaRoot $d
        if (-not (Test-Path $src)) { continue }
        if (-not (Is-Link $dst)) { Remove-Dir $dst }
        if (-not (Test-Path -LiteralPath $dst)) { Make-Link $dst $src }
    }
} else {
    # --- copy ---
    # Mods is mirrored so a re-run follows the pack. .modtek (ModTek's cache) and .port (the bootstrap's) are the UCU side's
    # own. Junctions left by a junction run are removed first: /MIR would otherwise replace their contents, which are the
    # BTA install's.
    # /XD also keeps robocopy's /MIR from purging UCU's own folders (official mods, Mech Painter) on the UCU side.
    $copyOwned = if ($CoreClr) { $ucuOwn -ne 'ModTek' } else { $ucuOwn }
    $skipDirs = $CacheDirs + @($copyOwned) + @($Skip | ForEach-Object { Join-Path $btaMods $_ })
    # Keep the top-level ModTek on both sides without excluding nested mod payloads of the same name.
    if ($CoreClr) { $skipDirs += (Join-Path $btaMods 'ModTek'), (Join-Path $ucuMods 'ModTek') }
    if (Test-Path $btaMods) {
        $n = Clear-Links $ucuMods
        if ($n) { Say "Replaced $n linked mod folder(s) from an earlier run with copies." }
        foreach ($d in 'Mods_sfx', 'Music') { $p = Join-Path $Ucu $d; if (Is-Link $p) { Remove-Link $p } }
        Say 'Copying Mods ...'
        $null = New-Item -ItemType Directory -Force $ucuMods
        $script:copyTotal = $modBytes
        Step 'mods' 0 $modBytes 'Copying Mods'
        Copy-Tree $btaMods $ucuMods (@('/MIR', '/XD') + $skipDirs)
        if ($LASTEXITCODE -ge 8) { Fail "Copying Mods failed (robocopy exit $LASTEXITCODE)." }
    }
    foreach ($d in 'Mods_sfx', 'Music') {
        if ($btaRoot -and (Test-Path (Join-Path $btaRoot $d))) { Say "Copying $d ..."; Robo (Join-Path $btaRoot $d) (Join-Path $Ucu $d) @() }
    }
}
$carried = @()
Step 'modtek' 0 0 'Setting up ModTek'
$script:copyStage = 'modtek'; $script:copied = 0; $script:copyTotal = 0
if ($CoreClr) {
    # UCU's ModTek: a link left by an earlier (Unity 6) run points at the pack's Mono ModTek; replace it with the bundled one.
    $ucuModTek = Join-Path $ucuMods 'ModTek'
    if (Is-Link $ucuModTek) { Remove-Link $ucuModTek }
    $payloadModTek = Join-Path $Payload 'ModTek'
    $payloadMarker = Join-Path $payloadModTek $ForkMarker
    $haveMarker = Join-Path $ucuModTek $ForkMarker
    $needModTek = -not (Test-Path -LiteralPath (Join-Path $ucuModTek 'lib\ModTek.Preloader.dll'))
    if (-not $needModTek -and (Test-Path -LiteralPath $payloadMarker)) {
        $needModTek = (-not (Test-Path -LiteralPath $haveMarker)) -or
            ((Get-FileHash $payloadMarker -Algorithm SHA256).Hash -ne (Get-FileHash $haveMarker -Algorithm SHA256).Hash)
    }
    if ($needModTek) {
        Say 'Installing UCU''s ModTek ...'
        $roboExtra = @('/IS') + $(if (Test-Path -LiteralPath (Join-Path $ucuModTek 'config.json')) { @('/XF', 'config.json') } else { @() })
        Robo $payloadModTek $ucuModTek $roboExtra
        # Remove stale files left in lib\ (e.g. stock ModTek 4.x DLLs) that UCU's ModTek fork does not carry.
        $ucuLib = Join-Path $ucuModTek 'lib'
        $payloadLib = Join-Path $payloadModTek 'lib'
        if ((Test-Path -LiteralPath $ucuLib) -and (Test-Path -LiteralPath $payloadLib)) {
            $libRoot = (Resolve-Path -LiteralPath $ucuLib).ProviderPath.TrimEnd('\') + '\'
            foreach ($f in @(Get-ChildItem -LiteralPath $ucuLib -Recurse -File -Force)) {
                $rel = $f.FullName.Substring($libRoot.Length)
                if (-not (Test-Path -LiteralPath (Join-Path $payloadLib $rel))) { Remove-Item -LiteralPath $f.FullName -Force }
            }
        }
    }
    # The pack's injectors (its ModTek\Injectors) are what add fields such as CustomComponents' ccCustoms; ModTek runs only
    # the ones in its own Injectors folder. ModTek's own two stay UCU's; DisabledInjectors in UCU's mod policy belong to
    # mods the policy turns off. A re-run removes the ones it carried last time first, so a pack update is followed.
    $ucuInj = Join-Path $ucuModTek 'Injectors'
    $packInj = Join-Path $btaMods 'ModTek\Injectors'
    $ownInj = 'ModTekInjector.dll', 'ModTekSimpleInjector.dll', 'ModTekSimpleInjector.Example.xml'
    $policy = @((Join-Path $ucuModTek 'ucu-mod-policy.json'), (Join-Path $Payload 'ModTek\ucu-mod-policy.json')) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
    $disabledInj = @(if ($policy) { (Get-Content -LiteralPath $policy -Raw | ConvertFrom-Json).DisabledInjectors })
    foreach ($f in $prevInjectors) { Remove-Item -LiteralPath (Join-Path $ucuInj $f) -Force -ErrorAction SilentlyContinue }
    if (Test-Path -LiteralPath $packInj) {
        $null = New-Item -ItemType Directory -Force $ucuInj
        $carried = @(Get-ChildItem -LiteralPath $packInj -File | Where-Object { $ownInj -notcontains $_.Name -and $disabledInj -notcontains $_.Name } | ForEach-Object { $_.Name })
        Write-Marker $true $carried   # before the first is copied, so a run that stops here leaves none that nothing names
        foreach ($f in $carried) { Copy-Item -LiteralPath (Join-Path $packInj $f) -Destination (Join-Path $ucuInj $f) -Force }
    }
    Say ("Carried {0} injector file(s) from the pack's ModTek into UCU's: {1}" -f $carried.Count, ($carried -join ', '))
    if ($disabledInj) { Say ("Left out (their mods are off in UCU's mod policy): " + ($disabledInj -join ', ')) }
}
if (-not $NoSaves -and $btaRoot) {
    $script:copyStage = 'saves'; $script:copied = 0; $script:copyTotal = $need - $modBytes
    Step 'saves' 0 $script:copyTotal 'Copying saves'
    # /XO: a file newer in UCU than in BTA is a save made since the last run, so it is never replaced.
    foreach ($d in $SaveDirs) { if (Test-Path (Join-Path $btaRoot $d)) { Say "Copying $d ..."; Robo (Join-Path $btaRoot $d) (Join-Path $Ucu $d) @('/XO') } }
}
foreach ($f in $LoaderFiles) { Copy-Item -LiteralPath (Join-Path $Payload $f) -Destination (Join-Path $Ucu $f) -Force }
# The installer's "mod support off" marker would remove the loader again on the next update; linking means on.
Remove-Item -LiteralPath (Join-Path $Ucu '.ucu-mods-off') -Force -ErrorAction SilentlyContinue

# --- check what was written ---
$bad = @()
foreach ($f in $LoaderFiles) {
    if ((Get-FileHash (Join-Path $Payload $f) -Algorithm SHA256).Hash -ne (Get-FileHash (Join-Path $Ucu $f) -Algorithm SHA256).Hash) { $bad += $f }
}
if (-not (Is-Bta $Ucu)) { $bad += 'Mods\ModTek\lib\ModTek.Preloader.dll' }
if ($bad) { Fail ('These did not arrive intact: ' + ($bad -join ', ')) }

# modtek: ModTek.dll's file version, so the launcher can tell a pack update from the link it made (null on CoreCLR, where UCU's ModTek runs).
$modtekDll = Join-Path $Ucu 'Mods\ModTek\lib\ModTek.dll'
$modtek = if (-not $CoreClr -and (Test-Path -LiteralPath $modtekDll)) { (Get-Item -LiteralPath $modtekDll).VersionInfo.FileVersion } else { $null }
Write-Marker $false $carried $modtek

# Link completed successfully. Use the active Mods directory, before ModTek rebuilds its cache.
$paintSupport = Join-Path $Ucu 'ModSupport\MechPainterPrep'
$paintExe = Join-Path $paintSupport 'MechPainterPrep.exe'
if (-not $PaintTool) { $PaintTool = $paintExe }
if (Test-Path -LiteralPath $paintExe -PathType Leaf) {
    $paintOutput = Join-Path $Ucu 'MechPainter\target-map.json'
    if (-not $NoPaint) {
        Say 'Preparing mech paint mappings for the linked modpack ...'
        Step 'paint' 0 0 'Starting Mech Painter'
    }
    try {
        $paintLoader = Join-Path $paintSupport 'MechPaintProof'
        $activeLoader = Join-Path $ucuMods 'MechPaintProof'
        if (Test-Path -LiteralPath (Join-Path $paintLoader 'MechPaintProof.dll')) {
            if (-not (Test-Path -LiteralPath $activeLoader)) {
                Copy-Item -LiteralPath $paintLoader -Destination $activeLoader -Recurse
            } elseif (-not (Is-Link $activeLoader) -and (Test-Path -LiteralPath (Join-Path $activeLoader '.ucu-bundled'))) {
                foreach ($file in 'MechPaintProof.dll','mod.json','.ucu-bundled') {
                    Copy-Item -LiteralPath (Join-Path $paintLoader $file) -Destination $activeLoader -Force
                }
            }
        }
        $paintPacks = Join-Path $paintSupport 'Packs'
        if (Test-Path -LiteralPath $paintPacks) {
            foreach ($pack in Get-ChildItem -LiteralPath $paintPacks -Directory) {
                $activePack = Join-Path $ucuMods $pack.Name
                if (-not (Test-Path -LiteralPath $activePack)) {
                    Copy-Item -LiteralPath $pack.FullName -Destination $activePack -Recurse
                    [IO.File]::WriteAllText((Join-Path $activePack '.ucu-bundled'), 'Maintained by the UCU installer.')
                }
            }
        }
        if (-not $NoPaint) {
            & $PaintTool --game $Ucu --mods $ucuMods --after-link --catalog (Join-Path $paintSupport 'catalog.json.gz') --output $paintOutput
            if ($LASTEXITCODE -ne 0) { Say "Mech Painter Prep exited with $LASTEXITCODE. The modpack link succeeded." }
        }
    } catch {
        Say "Mech Painter Prep failed: $_. The modpack link succeeded."
    }
}

if (-not $NoPaint) { Step 'done' 1 1 'Done' }
Say "`nDone. Start BattleTech UCU as usual. The first start builds ModTek's cache and is slow; later starts are quicker."
if ($CoreClr) { Say "If the game opens without mods, read UcuCoreClrBootstrap.log and Mods\.modtek\ModTekPreloader.log in $Ucu ." }
else { Say "If the game opens without mods, read BattleTechPortBootstrap.log in $Ucu : a good run ends with 'done|retargeted=5'." }
if ($Junction) {
    Say "Mods are linked: $label updates reach UCU without a re-run, but run this again when the pack adds or removes a mod."
    Say "Both games now share the linked mod folders: mod logs and settings, and which mods are on, are the same in both."
    if ($linked -and $prevCopy) { Say "The copied mods from an earlier run were replaced with links." }
    Say 'To keep the two games apart, run "Link mods (copy).cmd" instead: it copies the mods (about 20 GiB).'
} else {
    Say "Run this again after the pack updates."
}
Say "To go back to vanilla: Link mods.cmd -Unlink"
# robocopy leaves $LASTEXITCODE at 1 ("files copied") on success; without this a caller reads the copy as failed.
exit 0

