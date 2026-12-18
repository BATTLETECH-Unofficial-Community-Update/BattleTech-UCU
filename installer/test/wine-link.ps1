# Checks the parts of the launcher's Wine/Proton link (src/WineLink.cs) that need no Wine: the shell script it writes, and
# the reading of that script's log and exit code. Run after build.ps1.   test/wine-link.ps1 [-Exe <setup exe>] [-Runner <file>]
#   -Runner <file>: also writes a runner script for the stand-in folders under /tmp/ucu-wine-link, to run on a Linux box.
param([string]$Exe = (Join-Path (Split-Path $PSScriptRoot) 'bin\BattleTechUCUSetup-u7.exe'), [string]$Runner)
$ErrorActionPreference = 'Stop'
$type = [Reflection.Assembly]::LoadFrom((Resolve-Path -LiteralPath $Exe).ProviderPath).GetType('ReleaseGate.WineLink', $true)
$script:failed = 0; $script:count = 0
function Check($name, $ok) { $script:count++; if (-not $ok) { $script:failed++; Write-Host "FAIL $name" } }
function New-Link($dest, $pack, $copy, $noSaves, $unlink) { [Activator]::CreateInstance($type, [object[]]@([string]$dest, [string]$pack, [bool]$copy, [bool]$noSaves, [bool]$unlink)) }
# Stands in for Wine's path conversion: Z:\a\b is /a/b.  # abs-path-ok: made-up paths
$unix = [Func[string, string]] { param($p) $p.Substring(2).Replace('\', '/') }
function Runner-Of($link) { $link.Runner('Z:\t\link-mods.sh', 'Z:\t\link.log', 'Z:\t\status', $unix) }  # abs-path-ok: made-up paths

$r = Runner-Of (New-Link "Z:\g\Sam's UCU\" 'Z:\s\BATTLE TECH\' $false $false $false)  # abs-path-ok: made-up paths
Check 'LF only' (-not $r.Contains("`r"))
Check 'log redirected' $r.Contains("exec >'/t/link.log' 2>&1 </dev/null")
Check 'quoted paths' $r.Contains("/bin/bash '/t/link-mods.sh' --ucu '/g/Sam'\''s UCU' --bta '/s/BATTLE TECH'`n")
Check 'exit code renamed into place' $r.Contains("echo `$? >'/t/status.part'`nmv '/t/status.part' '/t/status'`n")
$r = Runner-Of (New-Link 'Z:\g\u' '/home/x/BATTLETECH' $true $true $false)  # abs-path-ok: made-up paths
Check 'host path kept' $r.Contains("--bta '/home/x/BATTLETECH' --copy --no-saves`n")
$r = Runner-Of (New-Link 'Z:\g\u' '' $false $false $false)  # abs-path-ok: made-up paths
Check 'no pack searches' $r.Contains("--ucu '/g/u'`n")
$r = Runner-Of (New-Link 'Z:\g\u' 'Z:\s\b' $true $true $true)  # abs-path-ok: made-up paths
Check 'unlink takes no pack' $r.Contains("--ucu '/g/u' --unlink`n")

$dir = Join-Path ([IO.Path]::GetTempPath()) "wine-link-$PID"
New-Item -ItemType Directory -Force $dir | Out-Null
try {
    $log = Join-Path $dir 'link.log'; $status = Join-Path $dir 'status'
    $enc = New-Object Text.UTF8Encoding $false
    # A line cut in the middle of a character, then finished while the log is being followed.
    $all = $enc.GetBytes("first`nMods of J$([char]0xE9)r$([char]0xF4)me`nTo go back to vanilla: bash /tmp/x`n")
    $cut = [Array]::IndexOf($all, [byte]0xC3) + 1
    [IO.File]::WriteAllBytes($log, [byte[]]$all[0..($cut - 1)])
    $script:got = New-Object Collections.Generic.List[string]
    $take = [Action[string]] {
        param($line)
        $script:got.Add($line)
        if ($script:got.Count -eq 1) {
            $f = [IO.File]::Open($log, 'Append', 'Write', 'ReadWrite')
            $f.Write($all, $cut, $all.Length - $cut); $f.Close()
            [IO.File]::WriteAllText($status, "3`n")
        }
    }
    $link = New-Link 'Z:\g\u' '' $false $false $false  # abs-path-ok: made-up paths
    $code = $link.Follow($log, $status, $take, [TimeSpan]::FromSeconds(5))
    Check 'exit code' ($code -eq 3)
    Check 'all lines' ($script:got.Count -eq 3)
    Check 'split character' ($script:got[1] -eq "Mods of J$([char]0xE9)r$([char]0xF4)me")
    Check 'terminal advice replaced' ($script:got[2] -eq 'To go back to vanilla: use Unlink on the Mods tab.')
    Remove-Item $log, $status
    $script:got = New-Object Collections.Generic.List[string]
    $code = $link.Follow($log, $status, [Action[string]] { param($line) $script:got.Add($line) }, [TimeSpan]::FromMilliseconds(300))
    Check 'no start is an error' ($code -eq 1 -and $script:got[0].StartsWith('ERROR: '))
} finally { Remove-Item -LiteralPath $dir -Recurse -Force }

if ($Runner) {
    $map = [Func[string, string]] { param($p) '/tmp/ucu-wine-link/' + $p.Substring(3).Replace('\', '/') }
    $link = New-Link 'Z:\UCU install' "Z:\Sam's BTA" $false $false $false  # abs-path-ok: made-up paths
    [IO.File]::WriteAllText($Runner, $link.Runner('Z:\link-mods.sh', 'Z:\link.log', 'Z:\status', $map), (New-Object Text.UTF8Encoding $false))  # abs-path-ok: made-up paths
}
"$($script:count - $script:failed)/$($script:count) passed"
if ($script:failed) { exit 1 }
