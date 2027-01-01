# Signed mod packs (src/PackSignature.cs; docs/mod-packs.md, "Signed packs"): which packs the launcher links without asking.
# Made-up packs signed with a throwaway key, checked by the code of the built launcher. Nothing outside -Root is written.
#   test/pack-signature.ps1 -Root <new folder on an NTFS drive>
param([Parameter(Mandatory)][string]$Root)
$ErrorActionPreference = 'Stop'
if (Test-Path $Root) { throw "Root exists: $Root" }
$Root = [IO.Path]::GetFullPath($Root)
$gate = Split-Path $PSScriptRoot; $link = Join-Path (Split-Path $gate) 'mod-link'
$fail = 0
function Check([string]$what, [bool]$ok) { if ($ok) { "ok   $what" } else { "FAIL $what"; $script:fail++ } }
function Put([string]$path, [string]$text) { New-Item -ItemType Directory -Force ([IO.Path]::GetDirectoryName($path)) | Out-Null; [IO.File]::WriteAllText($path, $text) }

New-Item -ItemType Directory -Force "$Root\src", "$Root\mod-link" | Out-Null
Copy-Item "$gate\src" "$Root\src" -Recurse; Copy-Item "$gate\localization" "$Root\src\localization" -Recurse; Copy-Item "$gate\build.ps1" "$Root\src"; Copy-Item "$link\link-mods.ps1", "$link\link-mods.sh" "$Root\mod-link\"
$built = & powershell -NoProfile -ExecutionPolicy Bypass -File "$Root\src\build.ps1"
if ($LASTEXITCODE -ne 0) { $built; throw 'build failed' }
$asm = [Reflection.Assembly]::LoadFile("$Root\src\bin\BattleTechUCUSetup.exe")
$all = [Reflection.BindingFlags]'Static,Instance,Public,NonPublic'
$covers = $asm.GetType('ReleaseGate.PackSignature').GetMethod('Covers', $all)

$rsa = New-Object Security.Cryptography.RSACng 2048
$other = New-Object Security.Cryptography.RSACng 2048
$public = $rsa.ToXmlString($false)
function Sha([string]$f) { (Get-FileHash -LiteralPath $f).Hash.ToLowerInvariant() }
function Blob([string]$f) {
    $b = [IO.File]::ReadAllBytes($f)
    [BitConverter]::ToString([Security.Cryptography.SHA1]::Create().ComputeHash([byte[]]([Text.Encoding]::ASCII.GetBytes("blob $($b.Length)`0") + $b))).Replace('-', '').ToLowerInvariant()
}
function Sign([string]$pack, [string[]]$lines, $key = $rsa) {
    $text = ($lines -join "`n") + "`n"
    $s = $key.SignData([Text.Encoding]::UTF8.GetBytes($text), [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    [IO.File]::WriteAllText("$pack\ucu-pack.sig", "ucu-pack-signature 1`n$([Convert]::ToBase64String($s))`n$text")
}

# A fresh signed pack for every case
$script:n = 0
function New-Signed {
    $p = "$Root\packs\$($script:n++)"
    Put "$p\ucu-pack.json" '{ "schema": 1, "id": "p", "updater": "up.exe" }'
    Put "$p\up.exe" 'MZ updater'
    Put "$p\Mods\ModA\mod.json" '{ "Name": "ModA" }'; Put "$p\Mods\ModA\ModA.dll" 'MZ a'; Put "$p\Mods\ModA\data\x.json" '{}'
    Put "$p\Mods\ModB\mod.json" '{ "Name": "ModB" }'
    Put "$p\Mods\ModTek\Injectors\Inj.dll" 'MZ i'
    Put "$p\Mods\CAB\repo\CabMod\mod.json" '{ "Name": "CabMod" }'
    $signed = 'up.exe', 'Mods/ModA/mod.json', 'Mods/ModA/ModA.dll', 'Mods/ModB/mod.json', 'Mods/ModTek/Injectors/Inj.dll' | ForEach-Object { "$(Sha "$p\$($_ -replace '/', '\')")  $_" }
    Sign $p (@($signed) + "$(Blob "$p\Mods\CAB\repo\CabMod\mod.json")  Mods/CAB/repo/CabMod/mod.json")
    $p
}
function Covers([string]$pack, [string]$key = $public) { [bool]$covers.Invoke($null, [object[]]@($pack, $key)) }
function Case([string]$what, [bool]$expected, [scriptblock]$change) { $p = New-Signed; & $change $p; Check $what ((Covers $p) -eq $expected) }

Case 'a signed pack is covered' $true { }
Case 'so is one with a mod left out' $true { param($p) Remove-Item "$p\Mods\ModB" -Recurse }
Case 'and one whose data and settings differ' $true { param($p) Put "$p\Mods\ModA\data\x.json" '{ "changed": 1 }'; Put "$p\Mods\ModA\Settings.last.json" '{}'; Put "$p\Mods\ModA\log.txt" 'x' }
Case "ModTek's cache isn't looked at, as it isn't linked" $true { param($p) Put "$p\Mods\.modtek\cache.dll" 'MZ cache'; Put "$p\Mods\ModTek\lib\ModTek.dll" 'MZ theirs' }
$p = New-Signed; $log = [IO.File]::Open("$p\Mods\ModA\mod.log", 'Create', 'Write', 'Read'); Check 'a log a running game holds open changes nothing' (Covers $p); $log.Dispose()
Case 'another mod is not' $false { param($p) Put "$p\Mods\Extra\mod.json" '{ "Name": "Extra", "DLL": "../ModA/data/x.json" }' }
Case 'a changed mod.json is not' $false { param($p) Put "$p\Mods\ModA\mod.json" '{ "Name": "ModA", "DLL": "../../elsewhere.dll" }' }
Case 'a changed program is not' $false { param($p) Put "$p\Mods\ModA\ModA.dll" 'MZ b' }
Case 'a program under another name is not' $false { param($p) Put "$p\Mods\ModA\data\sound.bin" 'MZ hidden' }
Case 'nor an ELF file under one' $false { param($p) [IO.File]::WriteAllBytes("$p\Mods\ModA\data\y.dat", [byte[]](0x7F, 0x45, 0x4C, 0x46, 1)) }
Case 'a loose program in Mods is not' $false { param($p) Put "$p\Mods\loose.dll" 'MZ loose' }
Case 'a program in Music is not' $false { param($p) Put "$p\Music\m.ogg" 'MZ music' }
Case 'another injector config is not' $false { param($p) Put "$p\Mods\ModTek\Injectors\ModTekSimpleInjector.x.xml" '<x/>' }
Case 'a changed updater is not' $false { param($p) Put "$p\up.exe" 'MZ other' }
Case 'another updater is not' $false { param($p) Put "$p\evil.exe" 'MZ evil'; Put "$p\ucu-pack.json" '{ "schema": 1, "id": "p", "updater": "evil.exe" }' }
Case 'a changed file of the CAB is not' $false { param($p) Put "$p\Mods\CAB\repo\CabMod\mod.json" '{ "Name": "CabMod", "DLL": "x" }' }
Case 'a junction in Mods is not' $false { param($p) New-Item -ItemType Directory -Force "$Root\outside" | Out-Null; cmd /c mklink /J "$p\Mods\ModA\link" "$Root\outside" | Out-Null }
Case 'a pack without a signature is not' $false { param($p) Remove-Item "$p\ucu-pack.sig" }
Case 'a list changed after it was signed is not' $false { param($p) Add-Content "$p\ucu-pack.sig" "$(Sha "$p\Mods\ModA\ModA.dll")  Mods/Extra/x.dll" }
Case 'a damaged signature file is not' $false { param($p) Put "$p\ucu-pack.sig" "ucu-pack-signature 1`nnot base64`nx`n" }
Case 'a signature of the wrong length is not' $false { param($p) $t = [IO.File]::ReadAllText("$p\ucu-pack.sig") -split "`n"; $t[1] = 'AAAA'; [IO.File]::WriteAllText("$p\ucu-pack.sig", ($t -join "`n")) }
$p = New-Signed; Check "another key's signature is not" (-not (Covers $p $other.ToXmlString($false)))
$builtIn = $asm.GetType('ReleaseGate.PackSignature').GetField('Key', $all).GetRawConstantValue()
Check "nor this one's under the built-in key: a pack can't sign itself" (-not (Covers $p $builtIn))

$pack = [Activator]::CreateInstance($asm.GetType('ReleaseGate.ModPack'), $true)
$set = { param($name, $value) $m = $pack.GetType().GetField($name, $all); if ($m) { $m.SetValue($pack, $value) } else { $pack.GetType().GetProperty($name, $all).SetValue($pack, $value) } }
$mustAsk = $asm.GetType('ReleaseGate.ModPacks').GetMethod('MustAsk', $all)
& $set 'Folder' $p; & $set 'Unconfirmed' $true
Check 'an unsigned pack that another program added is asked about' ([bool]$mustAsk.Invoke($null, @($pack)))
& $set 'Unconfirmed' $false
Check 'one the player agreed to is not' (-not [bool]$mustAsk.Invoke($null, @($pack)))

$rsa.Dispose(); $other.Dispose()
cmd /c "for /d %d in (`"$Root\packs\*`") do @if exist `"%d\Mods\ModA\link`" rmdir `"%d\Mods\ModA\link`""
if ($fail) { "FAILED $fail"; exit 1 } else { 'ALL OK'; exit 0 }
