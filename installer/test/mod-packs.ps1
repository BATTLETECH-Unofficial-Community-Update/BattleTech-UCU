# The launcher's mod packs on Windows (src/ModPacks.cs with the real link-mods.ps1; docs/mod-packs.md): the list, adopting an already
# linked pack, an installer's registration, switching, setting a pack up once, a moved folder, a switch that stopped, copies and removal.
# Stand-in install, made-up packs, and stand-ins for Mech Painter (it counts its runs) and the game, all under -Root; the launcher under
# test is built with its settings there too, so the user's own launcher.ini, installs and packs are neither read nor written.
#   test/mod-packs.ps1 -Root <new folder on an NTFS drive> [-Only core|window]
# The window part (window-packs.ps1) runs on a hidden desktop; its pictures go to <Root>\shots. The two parts can run side by side.
param([Parameter(Mandatory)][string]$Root, [ValidateSet('', 'core', 'window')][string]$Only = '')
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root)
$gate = Split-Path $PSScriptRoot; $link = Join-Path (Split-Path $gate) 'mod-link'
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++; $script:out | Select-Object -Last 6 | ForEach-Object { "       $_" } } }
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName($path)) | Out-Null; [IO.File]::WriteAllText($path, $text) }
function IsLink([string]$p) { $i = Get-Item -LiteralPath $p -Force -ErrorAction SilentlyContinue; [bool]($i -and ($i.Attributes -band 'ReparsePoint')) }
function Tree([string]$d) { (Get-ChildItem -LiteralPath $d -Recurse -File -Force | Sort-Object FullName | ForEach-Object { $_.FullName.Substring($d.Length) + ' ' + $_.LastWriteTimeUtc.Ticks + ' ' + (Get-FileHash -LiteralPath $_.FullName).Hash }) -join "`n" }

# The build under test, with its settings under -Root and no network.
New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link", "$Root\profile" | Out-Null
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"; Copy-Item "$link\link-mods.ps1", "$link\link-mods.sh" "$Root\mod-link\"
foreach ($s in 'Launcher.cs', 'Unlock.cs') {
    $f = "$Root\src\src\$s"; $t = [IO.File]::ReadAllText($f)
    $n = $t.Replace('Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData)', "@`"$Root\profile`"")
    if ($n -eq $t) { throw "the settings folder wasn't found in $s" }
    [IO.File]::WriteAllText($f, $n)
}
$f = "$Root\src\src\Remote.cs"; $t = [IO.File]::ReadAllText($f); $n = $t -replace 'DefaultSource = "[^"]+"', 'DefaultSource = "http://127.0.0.1:9/none.json"'
if ($n -eq $t) { throw 'DefaultSource not found' }
[IO.File]::WriteAllText($f, $n)
# Packs signed with a key of the test's own, in place of the project's.
$signer = New-Object Security.Cryptography.RSACng 2048
$f = "$Root\src\src\PackSignature.cs"; $t = [IO.File]::ReadAllText($f); $n = $t -replace 'const string Key = "[^"]+"', ('const string Key = "' + $signer.ToXmlString($false) + '"')
if ($n -eq $t) { throw 'the built-in key was not found' }
[IO.File]::WriteAllText($f, $n)
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }
$exe = "$Root\src\bin\BattleTechUCUSetup.exe"

# Stand-ins: Mech Painter writes its map (the mods it saw) and counts its runs; the game leaves a file that says it started.
$painter = @'
using System; using System.IO; using System.Linq;
public static class Painter { public static int Main(string[] a) {
    Func<string, string> arg = n => a[Array.IndexOf(a, n) + 1];
    Console.WriteLine("##ucu|paint|1|2|atlas");
    File.AppendAllText(Path.Combine(arg("--game"), "paint-runs.txt"), "x");
    string stop = Path.Combine(arg("--game"), "paint-fails.txt");
    if (File.Exists(stop)) return 3;
    if (File.Exists(Path.Combine(arg("--game"), "paint-slow.txt"))) System.Threading.Thread.Sleep(20000);
    Directory.CreateDirectory(Path.GetDirectoryName(arg("--output")));
    File.WriteAllText(arg("--output"), string.Join(",", Directory.GetDirectories(arg("--mods")).Select(Path.GetFileName).Where(n => !n.StartsWith(".")).OrderBy(n => n, StringComparer.Ordinal)));
    return 0;
} }
'@
$game = 'using System; using System.IO; public static class Game { public static void Main(string[] a) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "started.txt"), string.Join(" ", a)); } }'
Add-Type -OutputAssembly "$Root\MechPainterPrep.exe" -OutputType ConsoleApplication -TypeDefinition $painter
Add-Type -OutputAssembly "$Root\BattleTech.exe" -OutputType WindowsApplication -TypeDefinition $game

function New-Install([string]$d) {
    Put "$d\.btu6-install.tsv" 'x'; Put "$d\Managed\Assembly-CSharp.dll" 'x'; Put "$d\BattleTech_Data\resources.assets" '"PortVersion":"3.1.8","BuildNumber":"2B"'; Copy-Item "$Root\BattleTech.exe" $d
    Put "$d\BattleTech_Data\StreamingAssets\data\chassis\chassisdef_x.json" '{}'
    $s = "$d\ModSupport"
    Put "$s\winhttp.dll" 'loader'; Put "$s\battlehinge_config.ini" 'cfg'; Put "$s\BattleTechPortBootstrap.dll" 'x'
    Put "$s\ModTek\lib\ModTek.Preloader.dll" 'ours'; Put "$s\ModTek\UCU-MODTEK-FORK.txt" 'fork'; Put "$s\ModTek\Injectors\ModTekInjector.dll" 'ours'
    Put "$s\MechPainterPrep\catalog.json.gz" 'catalog 1'; Copy-Item "$Root\MechPainterPrep.exe" "$s\MechPainterPrep\"
    Put "$s\MechPainterPrep\MechPaintProof\MechPaintProof.dll" 'p'; Put "$s\MechPainterPrep\MechPaintProof\mod.json" '{}'; Put "$s\MechPainterPrep\MechPaintProof\.ucu-bundled" 'x'
    Put "$s\MechPainterPrep\Packs\MechPaint-x\mod.json" '{}'
    # What mod support places, and an official mod.
    Copy-Item "$s\ModTek" "$d\Mods\ModTek" -Recurse; Put "$d\Mods\UCU Official Mods\Off\mod.json" '{}'
}
$ucu = "$Root\UCU"; $mods = "$ucu\Mods"; $map = "$ucu\MechPainter\target-map.json"
New-Install $ucu
# Alpha: an install in the shape of BTA's. Beta: describes itself and has no ModTek. Gamma: an accented letter, played as a copy. Many: large enough to be stopped.
$alpha = "$Root\packs\Alpha"; $beta = "$Root\packs\Beta"; $gamma = "$Root\packs\Gamm$([char]0xE1)"; $many = "$Root\packs\Many"
foreach ($p in $alpha, $gamma, $many) { Put "$p\Mods\ModTek\lib\ModTek.Preloader.dll" 'packs' }
Put "$alpha\Mods\ModTek\Injectors\AlphaInj.dll" 'i'; Put "$alpha\Mods\ModA\mod.json" '{}'; Put "$alpha\Mods\Shared\mod.json" '{"a":1}'; Put "$alpha\Mods\alpha.xml" 'cfg'; Put "$alpha\Music\m.ogg" 'm'
Put "$alpha\BTASaves\one.sav" 'one'; Put "$alpha\BTASaves\two.sav" 'two'
Put "$beta\ucu-pack.json" '{ "schema": 1, "id": "beta", "name": "Beta Pack", "version": "1.4.0", "minUcu": "3.1.8-1B" }'
Put "$beta\Mods\ModB\mod.json" '{}'; Put "$beta\Mods\Shared\mod.json" '{"b":1}'
Put "$gamma\Mods\ModC\mod.json" '{}'; Put "$gamma\Mods\ModC\data\big.bin" ('c' * 100000)
foreach ($i in 1..1200) { $null = [IO.Directory]::CreateDirectory("$many\Mods\M$i") }
# Delta: signed (docs/mod-packs.md, "Signed packs").
$delta = "$Root\packs\Delta"
Put "$delta\ucu-pack.json" '{ "schema": 1, "id": "delta", "name": "Signed Pack" }'; Put "$delta\Mods\ModD\mod.json" '{}'
$list = "$((Get-FileHash "$delta\Mods\ModD\mod.json").Hash.ToLowerInvariant())  Mods/ModD/mod.json`n"
$sig = $signer.SignData([Text.Encoding]::UTF8.GetBytes($list), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
[IO.File]::WriteAllText("$delta\ucu-pack.sig", "ucu-pack-signature 1`n$([Convert]::ToBase64String($sig))`n$list")
$signer.Dispose()

if ($Only -ne 'core') {
    . (Join-Path $PSScriptRoot 'hidden-desktop.ps1')
    $w = "$Root\UCU window"; New-Install $w; Copy-Item $exe "$w\BattleTech UCU Launcher.exe"
    New-Item -ItemType Directory -Force "$Root\profile\BattleTechUCU-U7" | Out-Null
    $exit = Invoke-HiddenDesktop "powershell -NoProfile -ExecutionPolicy Bypass -File `"$PSScriptRoot\window-packs.ps1`" -Root `"$Root`" -Install `"$w`" -Alpha `"$alpha`" -Beta `"$beta`" -Signed `"$delta`" -Log `"$Root\window.log`"" 420
    Get-Content "$Root\window.log"
    Check "the window legs (exit $exit)" ($exit -eq 0)
    Remove-Item "$Root\profile\*" -Recurse -Force
    if ($Only) { if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 } }
}

# The launcher's own code, called as the window calls it. Compiled, because Mech Painter's and the script's lines arrive on other threads.
$dll = "$Root\src\bin\BattleTechUCUSetup.dll"; Copy-Item $exe $dll    # Add-Type takes a .dll only
$null = [Reflection.Assembly]::LoadFrom($dll)
Add-Type -ReferencedAssemblies $dll -TypeDefinition @'
using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Threading; using ReleaseGate;
public static class Drive {
    public static List<string> Lines = new List<string>();
    public static bool? BroughtSaves;
    public static Action<Process> OnLink;
    static void Take(string l) { lock (Lines) Lines.Add(l); }
    public static int Switch(LauncherSettings s, string dest, ModPack p, bool saves) {
        lock (Lines) Lines.Clear();
        BroughtSaves = null;
        return ModPacks.Switch(s, dest, p, saves, (x, withSaves, line) => { BroughtSaves = withSaves; return ModPacks.Tool(Launcher.LinkCommand(dest, x, withSaves), line, CancellationToken.None); }, Take, CancellationToken.None);
    }
    /// <summary>Mech Painter as an update leaves it behind.</summary>
    public static Process Background(string dest) {
        Process p = Process.Start(Installer.PaintPrepCommand(dest));
        typeof(Installer).GetField("Painting", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).SetValue(null, p);
        return p;
    }
    /// <summary>The same with the script's process ended as soon as it has linked some mods.</summary>
    public static int Stopped(LauncherSettings s, string dest, ModPack p, string until) {
        lock (Lines) Lines.Clear();
        return ModPacks.Switch(s, dest, p, false, (x, withSaves, line) => {
            ProcessStartInfo psi = Launcher.LinkCommand(dest, x, withSaves);
            psi.CreateNoWindow = true;
            using (Process r = Process.Start(psi)) { while (!r.HasExited && !Directory.Exists(until)) Thread.Sleep(1); if (!r.HasExited) r.Kill(); r.WaitForExit(); return r.ExitCode; }
        }, Take, CancellationToken.None);
    }
}
'@
$MP = [ReleaseGate.ModPacks]
function Load { [ReleaseGate.LauncherSettings]::Load() }
function Pack($s, [string]$id) { $MP::Find($s, $id) }
function Go($pack, [bool]$saves = $false) { $script:code = [Drive]::Switch($s, $ucu, $pack, $saves); $script:out = @([Drive]::Lines); $script:code }
function Runs { if (Test-Path "$ucu\paint-runs.txt") { (Get-Item "$ucu\paint-runs.txt").Length } else { 0 } }
function Marker { Get-Content -LiteralPath "$ucu\.mod-link.json" -Raw -Encoding UTF8 | ConvertFrom-Json }
# What of the packs is in the install: pack mods and side folders, by name.
function Mods { (@(Get-ChildItem -LiteralPath $mods -Force | Where-Object { $_.Name -notin 'ModTek', 'UCU Official Mods', 'MechPaintProof', 'MechPaint-x', '.port' } | ForEach-Object { $_.Name }) + @('Music', 'Mods_sfx' | Where-Object { Test-Path "$ucu\$_" }) | Sort-Object) -join ',' }
function OwnKept { (Test-Path "$mods\UCU Official Mods\Off\mod.json") -and -not (IsLink "$mods\ModTek") -and ([IO.File]::ReadAllText("$mods\ModTek\lib\ModTek.Preloader.dll") -eq 'ours') -and (Test-Path "$mods\ModTek\Injectors\ModTekInjector.dll") }
$base = @{}; foreach ($p in $alpha, $beta, $gamma) { $base[$p] = Tree $p }
function PacksSame([string]$after) { Check "the packs are unchanged after $after" (-not ($alpha, $beta, $gamma | Where-Object { (Test-Path -LiteralPath $_) -and (Tree $_) -ne $base[$_] })) }

# 0. INCOMPLETE. A download folder: ModTek and mods, without the ones an installer adds. A mod that is off needs nothing.
$short = "$Root\packs\Short"; Put "$short\Mods\ModTek\lib\ModTek.Preloader.dll" 'packs'
Put "$short\Mods\Core\mod.json" '{ "Name": "Core", "DependsOn": ["ModTek", "CAB-Misc", "CAB-3025", "core units"] }'
Put "$short\Mods\Units\nested\mod.json" '{ "Name": "Core Units", "DependsOn": ["cab-misc"] }'
Put "$short\Mods\Off\mod.json" '{ "Name": "Off", "Enabled": false, "DependsOn": ["Nothing"] }'
$game = "$Root\Original Game"
Put "$game\Mods\ModTek\lib\ModTek.Preloader.dll" 'loader'
Put "$game\BattleTech.exe" 'game'; Put "$game\BattleTech_Data\test" 'data'
Check 'picker: loader alone warns' ($MP::SourceWarning($game) -like '*No installed mods*')
Put "$game\Mods\Group\Example\mod.json" '{"Name":"Example"}'
Check 'picker: original game and Mods are accepted without warnings' (-not $MP::SourceProblem($ucu,$game) -and -not $MP::SourceWarning($game) -and -not $MP::SourceWarning("$game\Mods"))
Check 'picker: missing loader gives directions' ($MP::SourceProblem($ucu,"$game\Mods\Group") -like '*retail install*')
Check 'picker: cannot link destination to itself' ($MP::SourceProblem($game,"$game\Mods") -like "*UCU's own*" -and $MP::SourceProblem($game,$game) -like "*UCU's own*")
Check 'picker: pack metadata permits standalone installs' (-not $MP::SourceWarning($beta))
Check 'picker: nonstandard source identifies the resolved folder' ($MP::SourceWarning($alpha).Contains("$alpha\Mods"))
Check 'picker: incomplete pack explains missing dependencies' ($MP::SourceWarning($short) -like '*CAB-Misc*')
$said = $MP::Incomplete($short)
Check "incomplete: names each missing mod once ($said)" ($said -match "need 2 mods it doesn't have \(CAB-3025, CAB-Misc\)")
Check 'incomplete: a whole pack, and a folder with no pack, say nothing' (-not $MP::Incomplete($alpha) -and -not $MP::Incomplete("$Root\packs\NotYet"))
Put "$short\Mods\CAB\mod.json" '{ "Name": "CAB-Misc" }'; Put "$short\Mods\CAB2\mod.json" '{ "Name": "CAB-3025" }'
Check 'incomplete: nothing to say once they are there' (-not $MP::Incomplete($short))

# 1. ADOPT. Linked by the script of the release before this one: on the list the first time, chosen, and nothing to do.
$old = "$Root\old-link-mods.ps1"; [IO.File]::WriteAllText($old, ((& git -C $gate show 455f885e8c:tools/mod-link/link-mods.ps1 2>$null) -join "`r`n"))
$script:out = & powershell -NoProfile -ExecutionPolicy Bypass -File $old -Bta $alpha -Ucu $ucu; if ($LASTEXITCODE -ne 0) { $script:out; throw 'the first link failed' }
$r0 = Runs
$s = Load; $s.Install = $ucu
$m0 = [IO.File]::ReadAllText("$ucu\.mod-link.json"); $problem = $MP::Sync($s, $ucu)
$a = $MP::Linked($s, $ucu)
Check "adopt: the linked pack is on the list and chosen ($($a.Id), $($a.Name))" (-not $problem -and $s.Packs.Count -eq 1 -and $a.Folder -eq $alpha -and $s.PackSelected -eq $a.Id -and -not $a.Copy)
Check 'adopt: Play has nothing to do first, and the link record is as it was' (-not $MP::NeedsSwitch($s, $ucu, $a) -and $m0 -eq [IO.File]::ReadAllText("$ucu\.mod-link.json"))
$s = Load
Check 'adopt: saved, and not adopted twice' ($s.Packs.Count -eq 1 -and -not $MP::Sync($s, $ucu) -and $s.Packs.Count -eq 1)
$a = Pack $s $a.Id

# 2. An installer's registration.
$inbox = "$Root\profile\BattleTechUCU-U7\add-packs"
$reg = '{ "schema": 1, "path": "' + $beta.Replace('\', '\\') + '", "select": true }'
Put "$inbox\beta.json" $reg; Put "$inbox\junk.json" 'not json'; Put "$inbox\later.json" ('{ "schema": 1, "path": "' + "$Root\packs\NotYet".Replace('\', '\\') + '" }')
$null = $MP::Sync($s, $ucu); $b = Pack $s 'beta'
Check "register: listed under its own name and chosen; the file is gone, unreadable and early ones stay ($($b.Name))" ($b.Name -eq 'Beta Pack' -and $s.PackSelected -eq 'beta' -and -not (Test-Path "$inbox\beta.json") -and (Test-Path "$inbox\junk.json") -and (Test-Path "$inbox\later.json"))
$text = $MP::ConfirmText($b)
Check 'register: the player has to agree first, and is told the name and the folder' ($b.Unconfirmed -and $text -match 'Beta Pack' -and $text.Contains($beta) -and (Pack (Load) 'beta').Unconfirmed -and -not $a.Unconfirmed)
$b.Name = "My`n`n$([char]0x202E)Beta"; Check 'register: a name can''t break the question''s lines' ($MP::ConfirmText($b).Contains("`nMy Beta`n"))
Put "$inbox\net.json" '{ "schema": 1, "path": "\\\\localhost\\c$\\x", "select": true }'; Put "$inbox\net2.json" ('{ "schema": 1, "path": "//localhost/' + $alpha.Replace(':', '$').Replace('\', '/') + '", "select": true }')
$null = $MP::Sync($s, $ucu); Check 'register: a network path is not taken' ($s.Packs.Count -eq 2 -and $s.PackSelected -eq 'beta' -and (Test-Path "$inbox\net2.json"))
Remove-Item "$inbox\net.json", "$inbox\net2.json"
$b.Name = 'My Beta'; $null = $s.Save(); Put "$inbox\beta.json" $reg; $null = $MP::Sync($s, $ucu)
Check 'register again: no second entry, and the player''s name stays' ($s.Packs.Count -eq 2 -and $b.Name -eq 'My Beta' -and $b.Unconfirmed)
$null = $MP::Add($s, $beta, $false); Check 'register: adding the folder by hand is agreeing' (-not $b.Unconfirmed)
Put "$inbox\beta.json" $reg; $null = $MP::Sync($s, $ucu); Check 'register: an updater that writes the file again doesn''t make the launcher ask again' (-not $b.Unconfirmed)
Check 'register: nothing is linked by it, and Play knows' ($MP::NeedsSwitch($s, $ucu, $b) -and (Mods) -match 'ModA')

# 3. SWITCH, and the setup is kept: ModTek's cache, a folder of the player's own, and the saves as the player left them.
Put "$mods\.modtek\cache.bin" 'alpha cache'; Put "$mods\.port\bta-combat-saves.off" ''
[IO.Directory]::Delete("$mods\ModA", $false); Put "$mods\ModA\mod.json" '{"mine":1}'
Remove-Item "$ucu\BTASaves\two.sav"; Put "$ucu\BTASaves\one.sav" 'played on'
$runs = Runs
Check "switch to Beta: exit 0 ($(Go $b))" ($code -eq 0)
Check "switch: only Beta's mods are there ($(Mods))" ((Mods) -eq 'ModB,Shared' -and (IsLink "$mods\ModB") -and (Test-Path "$mods\Shared\mod.json") -and [IO.File]::ReadAllText("$mods\Shared\mod.json") -match 'b')
Check 'switch: UCU''s own folders stay, Alpha''s injector is out' ((OwnKept) -and -not (Test-Path "$mods\ModTek\Injectors\AlphaInj.dll"))
Check 'switch: the record names Beta and is whole' ((Marker).source -eq $beta -and -not (Marker).incomplete -and -not $MP::NeedsSwitch($s, $ucu, $b))
Check 'switch: the first setup painted once, and brings saves' ((Runs) -eq $runs + 1 -and [Drive]::BroughtSaves -and [IO.File]::ReadAllText($map) -match 'ModB')
$null = Go $a; $runs = Runs
Check "back to Alpha: its mods, loose file, music and injector ($(Mods))" ($code -eq 0 -and (Mods) -eq '.modtek,alpha.xml,ModA,Music,Shared' -and (Test-Path "$mods\ModTek\Injectors\AlphaInj.dll"))
Check 'back: the player''s own folder and ModTek''s cache came back' (-not (IsLink "$mods\ModA") -and [IO.File]::ReadAllText("$mods\ModA\mod.json") -match 'mine' -and [IO.File]::ReadAllText("$mods\.modtek\cache.bin") -eq 'alpha cache')
Check 'back: the saves are as the player left them' ([IO.File]::ReadAllText("$ucu\BTASaves\one.sav") -eq 'played on' -and -not (Test-Path "$ucu\BTASaves\two.sav") -and -not [Drive]::BroughtSaves)
Check 'back: the in-mission saves choice stays' (Test-Path "$mods\.port\bta-combat-saves.off")
PacksSame 'the first switches'

# 4. SETUP ONCE: no painting on later switches, and again only when something it reads changed.
$null = Go $b; $null = Go $a; $null = Go $b
Check "setup once: three more switches, no painting ($(Runs) runs)" ($code -eq 0 -and (Runs) -eq $runs -and [IO.File]::ReadAllText($map) -match 'ModB')
Put "$beta\Mods\ModB\ModB.log" 'log'; Put "$beta\Mods\ModB\Settings.last.json" 'x'; $null = Go $a; $null = Go $b
Check 'setup once: a mod''s log and last settings change nothing' ((Runs) -eq $runs)
Remove-Item "$beta\Mods\ModB\ModB.log", "$beta\Mods\ModB\Settings.last.json"
$null = Go $a; Put "$beta\Mods\ModB2\mod.json" '{}'; $base[$beta] = Tree $beta; $null = Go $b
Check "a pack update is followed and painted ($(Mods))" ((Mods) -eq 'ModB,ModB2,Shared' -and (Runs) -eq $runs + 1)
Put "$ucu\ModSupport\MechPainterPrep\catalog.json.gz" 'catalog 2, larger'; $null = Go $a; $null = Go $b
Check 'a UCU update with another catalog paints each pack once more' ((Runs) -eq $runs + 3)
Put "$ucu\ucu-manifest-u7.tsv" 'other'; Put "$ucu\BattleTech_Data\resources.assets" '"PortVersion":"3.1.9","BuildNumber":"1B"'; $null = Go $a; $null = Go $b
Check 'a UCU update that changes nothing the tool reads doesn''t' ((Runs) -eq $runs + 3)
Put "$ucu\ModSupport\MechPainterPrep\catalog.json.gz" 'catalog 3, larger still'; Put "$ucu\paint-fails.txt" ''; $null = Go $a
Check 'a painter that fails doesn''t fail the switch' ($code -eq 0 -and -not $MP::NeedsSwitch($s, $ucu, $a))
Remove-Item "$ucu\paint-fails.txt"; $runs = Runs; $null = Go $b; $null = Go $a
Check 'and it is tried again at the next switch' ((Runs) -eq $runs + 2)
$runs = Runs; Put "$ucu\paint-slow.txt" ''; $left = [Drive]::Background($ucu); while ((Runs) -eq $runs) { Start-Sleep -Milliseconds 50 }
Remove-Item "$ucu\paint-slow.txt"; $null = Go $b
Check 'a painter an update left running is ended, not left to write its map onto the next pack' ($code -eq 0 -and $left.HasExited -and [IO.File]::ReadAllText($map) -match 'ModB')
$null = Go $a
Check 'and the pack it was for gets a new map' ((Runs) -eq $runs + 2 -and [IO.File]::ReadAllText($map) -match 'ModA')

# 5. NONE: UCU as it is, and back.
$runs = Runs
Check "none: exit 0, only UCU's own folders ($(Go $null); $(Mods))" ($code -eq 0 -and (Mods) -eq '' -and (OwnKept) -and -not (Test-Path "$ucu\.mod-link.json") -and (Test-Path "$ucu\winhttp.dll"))
Put "$mods\.modtek\cache.bin" 'own cache'; $null = Go $a
Check 'none to Alpha: Alpha''s cache, not the unmodded one' ([IO.File]::ReadAllText("$mods\.modtek\cache.bin") -eq 'alpha cache')
$null = Go $null
Check "none again: UCU's own cache, painted once ($((Runs) - $runs))" ([IO.File]::ReadAllText("$mods\.modtek\cache.bin") -eq 'own cache' -and (Runs) -eq $runs + 1)
Put "$mods\Stranger\mod.json" '{}'; $null = Go $a
Check 'none: a mod the player put in Mods by hand stops a link before anything moves' ($code -eq 1 -and ($out -join ' ') -match 'Stranger' -and (Test-Path "$mods\Stranger") -and [IO.File]::ReadAllText("$mods\.modtek\cache.bin") -eq 'own cache' -and -not (Test-Path "$ucu\.mod-link.json"))
Remove-Item "$mods\Stranger" -Recurse; $null = Go $a

# 6. MOVED FOLDER.
Move-Item -LiteralPath $beta "$Root\packs\Beta moved"
Check "moved: the list says so ($($MP::Status($s, $ucu, $b)))" ($MP::Status($s, $ucu, $b) -eq 'Folder not found')
$null = Go $b
Check 'moved: a switch to it is refused and Alpha stays whole' ($code -eq 1 -and $MP::Linked($s, $ucu) -eq $a -and -not $MP::NeedsSwitch($s, $ucu, $a) -and (Mods) -eq '.modtek,alpha.xml,ModA,Music,Shared')
$runs = Runs
Check 'moved: pointed at the new folder, refused at another pack''s' ($MP::Move($s, $b, $alpha) -match 'Alpha' -and $MP::Move($s, $b, "$Root\packs") -match 'No modpack' -and -not $MP::Move($s, $b, "$Root\packs\Beta moved"))
$null = Go $b
Check 'moved: linked from there with nothing set up again' ($code -eq 0 -and (Marker).source -eq "$Root\packs\Beta moved" -and (Test-Path "$mods\ModB\mod.json") -and (Runs) -eq $runs -and -not [Drive]::BroughtSaves)
Move-Item -LiteralPath "$Root\packs\Beta moved" $beta
Put "$inbox\beta.json" $reg; $null = $MP::Sync($s, $ucu)
Check 'moved while linked: its installer registers the new folder, the entry follows, Play asks and relinks' ($s.Packs.Count -eq 2 -and $b.Unconfirmed -and $b.Folder -eq $beta -and $MP::NeedsSwitch($s, $ucu, $b))
$null = Go $b
Check 'moved while linked: relinked' ($code -eq 0 -and (Marker).source -eq $beta -and (Test-Path "$mods\ModB\mod.json") -and (Mods) -eq 'ModB,ModB2,Shared')

# 6b. UPDATED: a pack that names a new version is linked again by Play. This one lies inside the UCU folder and has no ModTek.
$inside = "$ucu\Unofficial Pack"
Put "$inside\ucu-pack.json" '{ "schema": 1, "id": "inside", "version": "1.0" }'; Put "$inside\Mods\In1\mod.json" '{}'
$in = $MP::Add($s, $inside, $false); $null = Go $in
Check "inside: a pack in the UCU folder links ($(Mods))" ($code -eq 0 -and (Mods) -eq 'In1' -and -not $MP::NeedsSwitch($s, $ucu, $in))
Put "$inside\Mods\In2\mod.json" '{}'; Remove-Item "$inside\Mods\In1" -Recurse; Put "$inside\ucu-pack.json" '{ "schema": 1, "id": "inside", "version": "1.1" }'
$needs = $MP::NeedsSwitch($s, $ucu, $in); $null = Go $in
Check "updated: Play links it again, new mods in and removed ones out ($(Mods))" ($needs -and $code -eq 0 -and (Mods) -eq 'In2' -and -not $MP::NeedsSwitch($s, $ucu, $in))
Remove-Item $inside -Recurse; $needs = $MP::NeedsSwitch($s, $ucu, $in); $null = Go $in
Check 'uninstalled while linked: Play stops and says the folder is gone' ($needs -and $code -eq 1 -and ($out -join ' ') -match "isn't in")
$null = Go $null
Check "and no mod pack clears its links, UCU's own cache back ($(Mods))" ($code -eq 0 -and (Mods) -eq '.modtek' -and (OwnKept))
$MP::Remove($s, $ucu, $in); $null = Go $a

# 7. STOPPED SWITCH. The script is ended while it links Many; then a rename is stopped by an open file, going out and coming back.
$d = $MP::Add($s, $many, $false); $null = $s.Save()
$code = [Drive]::Stopped($s, $ucu, $d, "$mods\M150"); $script:out = @([Drive]::Lines)
$n = @(Get-ChildItem $mods -Directory | Where-Object { $_.Name -match '^M\d+$' }).Count
Check "stopped: the script ended with $n of 1200 mods linked (exit $code)" ($code -ne 0 -and $n -gt 0 -and $n -lt 1200)
Check "stopped: the record says incomplete, and every choice needs a switch ($($MP::Status($s, $ucu, $d)))" ((Marker).incomplete -and $MP::NeedsSwitch($s, $ucu, $d) -and $MP::NeedsSwitch($s, $ucu, $null) -and $MP::NeedsSwitch($s, $ucu, $b))
$s2 = Load; $null = $MP::Sync($s2, $ucu); Check 'stopped: the list has no second entry for it' ($s2.Packs.Count -eq 3)
$null = Go $b
Check "stopped, then another pack: Beta alone ($(Mods))" ($code -eq 0 -and (Mods) -eq 'ModB,ModB2,Shared' -and -not (Marker).incomplete)
$null = Go $d; $n = @(Get-ChildItem $mods -Directory | Where-Object { $_.Name -match '^M\d+$' }).Count
Check "stopped, then finished: all $n mods" ($code -eq 0 -and $n -eq 1200 -and -not (Marker).incomplete)
$code = [Drive]::Stopped($s, $ucu, $b, "$mods\ModB"); $null = Go $null
Check "stopped, then none: UCU alone ($(Mods))" ($code -eq 0 -and (Mods) -eq '.modtek' -and (OwnKept) -and -not (Test-Path "$ucu\.mod-link.json"))
$null = Go $a
$h = [IO.File]::Open("$mods\ModA\mod.json", 'Open', 'Read', 'None'); $null = Go $b
Check 'a rename out that fails: an error, the record still Alpha''s and incomplete' ($code -eq 1 -and ($out -join ' ') -match 'ERROR' -and (Marker).incomplete -and $MP::Linked($s, $ucu) -eq $a)
$h.Close(); $null = Go $b
Check "  and the switch goes through once the file is free ($(Mods))" ($code -eq 0 -and (Mods) -eq 'ModB,ModB2,Shared')
$h = [IO.File]::Open("$ucu\.ucu-packs\$($a.Id)\Mods\ModA\mod.json", 'Open', 'Read', 'None'); $null = Go $a
Check 'a rename back that fails: an error and incomplete' ($code -eq 1 -and (Marker).incomplete -and $MP::NeedsSwitch($s, $ucu, $a))
$null = Go $null; $mid = Mods
$h.Close(); $null = Go $a
Check "  and Alpha is whole once the file is free, the player's own folder too ($(Mods))" ($code -eq 0 -and $mid -eq '.modtek' -and (Mods) -eq '.modtek,alpha.xml,ModA,Music,Shared' -and [IO.File]::ReadAllText("$mods\ModA\mod.json") -match 'mine')
Check '  and its saves are still as the player left them' ([IO.File]::ReadAllText("$ucu\BTASaves\one.sav") -eq 'played on' -and -not (Test-Path "$ucu\BTASaves\two.sav"))
PacksSame 'the stopped switches'

# 8. COPY: copied once, moved in and out after that; link and copy change over.
$c = $MP::Add($s, $gamma, $false); $c.Copy = $true; $null = $s.Save(); $null = Go $c
Check "copy: a real folder, the record's path with its accent ($((Marker).source))" ($code -eq 0 -and -not (IsLink "$mods\ModC") -and (Marker).source -eq $gamma -and $MP::Linked($s, $ucu) -eq $c -and -not $MP::NeedsSwitch($s, $ucu, $c))
Put "$mods\ModC\keep-me.txt" 'x'; $made = [IO.File]::GetCreationTimeUtc("$mods\ModC\data\big.bin"); $null = Go $b; $null = Go $c
Check 'copy: not copied again on the way back' ($code -eq 0 -and $made -eq [IO.File]::GetCreationTimeUtc("$mods\ModC\data\big.bin"))
$c.Copy = $false
Check 'copy to link: Play knows, and links it' ($MP::NeedsSwitch($s, $ucu, $c) -and (Go $c) -eq 0 -and (IsLink "$mods\ModC"))
PacksSame 'the copies'

# 9. A pack for a newer UCU, and removal.
$null = Go $b; Put "$alpha\ucu-pack.json" '{ "schema": 1, "minUcu": "3.2.0" }'; $null = Go $a
Check "too old: refused with the version, Beta stays ($($out -match 'ERROR'))" ($code -eq 1 -and ($out -join ' ') -match '3\.2\.0' -and $MP::Linked($s, $ucu) -eq $b -and -not (Marker).incomplete)
Remove-Item "$alpha\ucu-pack.json"
Check "remove: the folder that is the player's own is named ($($MP::OwnFolders($s, $ucu, $a)))" (($MP::OwnFolders($s, $ucu, $a) -join ',') -eq 'ModA')
$threw = $false; try { $MP::Remove($s, $ucu, $b) } catch { $threw = $true }
$MP::Remove($s, $ucu, $a)
Check 'remove: not the linked one; the other leaves the list and the install, never its own folder' ($threw -and -not $MP::At($s, $alpha) -and $s.Packs.Count -eq 3 -and -not (Test-Path "$ucu\.ucu-packs\alpha") -and (Mods) -eq 'ModB,ModB2,Shared')
PacksSame 'everything'

# 10. REPLACED: UCU, linked to the original's mods, has moved into the original's folder. Those went to "Original mods", so each link names itself
# until Play links again (public issue 222).
$orig = "$Root\packs\Orig"; $side = "$Root\Side"; $kept = "$orig\Original mods"
Put "$orig\Mods\ModTek\lib\ModTek.Preloader.dll" 'packs'; Put "$orig\Mods\ModO\mod.json" '{ "Name": "ModO", "Settings": { "a": 1 } }'
New-Install $side; Put "$side\Mods\UCU Official Mods\Off\mod.json" '{ "Name": "Off", "Settings": { "b": 1 } }'
$o = $MP::Add($s, $orig, $false); $code = [Drive]::Switch($s, $side, $o, $false); $script:out = @([Drive]::Lines)
Check 'replaced: linked beside the original first' ($code -eq 0 -and (IsLink "$side\Mods\ModO"))
$null = New-Item -ItemType Directory $kept; [IO.Directory]::Move("$orig\Mods", "$kept\Mods")
foreach ($e in [IO.Directory]::GetFileSystemEntries($side)) { [IO.Directory]::Move($e, (Join-Path $orig (Split-Path $e -Leaf))) }
[ReleaseGate.ReplaceInstall]::Follow($s, $orig, $null)
$threw = ''; try { [void][IO.Directory]::GetFiles("$orig\Mods\ModO") } catch { $threw = $_.Exception.InnerException.Message }
Check "replaced: the link leads nowhere ($threw)" ((IsLink "$orig\Mods\ModO") -and $threw)
function Listed { try { ([ModOptions.Core.ModOptionsDiscovery]::ScanMods("$orig\Mods", $null, $null, $null) | ForEach-Object { $_.ModId }) -join ',' } catch { "threw: $($_.Exception.InnerException.Message)" } }
$l = Listed; Check "replaced: Mod Options lists the other mods ($l)" ($l -eq 'Off')
Check 'replaced: Play has to link first' ($o.Folder -eq $kept -and $MP::NeedsSwitch($s, $orig, $o))
$code = [Drive]::Switch($s, $orig, $o, $false); $script:out = @([Drive]::Lines); $l = Listed
Check "replaced: then the pack's mods are there ($l)" ($code -eq 0 -and $l -eq 'ModO,Off' -and -not $MP::NeedsSwitch($s, $orig, $o) -and (Test-Path "$kept\Mods\ModO\mod.json"))

# 11. FOUND: an older launcher left a second pack as "Mods 2" in "Original mods". Search finds it in an install that is in no Steam library, and it links.
Put "$kept\Mods 2\ModTek\lib\ModTek.Preloader.dll" 'packs'; Put "$kept\Mods 2\BT_Extended\mod.json" '{ "Name": "BT_Extended", "Settings": { "c": 1 } }'; Put "$kept\Notes\a.txt" 'x'
$found = @($MP::Search($orig) | Where-Object { $_ -like "$Root\*" }); Check "found: both packs, and nothing else ($($found -join ', '))" (($found -join '|') -eq "$kept|$kept\Mods 2")
$two = $MP::Add($s, "$kept\Mods 2", $false); $code = [Drive]::Switch($s, $orig, $two, $false); $script:out = @([Drive]::Lines); $l = Listed
Check "found: it has the pack's name and links ($($two.Name); $l)" ($two.Name -eq 'BEX:T' -and $code -eq 0 -and $l -eq 'BT_Extended,Off' -and (Test-Path "$kept\Mods\ModO\mod.json"))

if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
