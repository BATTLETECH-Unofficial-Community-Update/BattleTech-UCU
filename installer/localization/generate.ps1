# Turns en-US.json, the one file with the launchers' player-facing text, into src/Texts.g.cs (ignored by git). Every build runs it first:
# ../build.ps1, ../mac/build-pack.ps1, and the macOS and Linux projects through Texts.targets. It works in Windows PowerShell 5.1 and in pwsh.
#   "replace.confirm": "Replace {folder}?"   becomes   Texts.ReplaceConfirm(folder: x); a text with no {name} becomes a constant.
# {{ and }} are a real { and }. The build stops on a bad or repeated name, a broken placeholder and a text no code uses; a name or
# placeholder the code uses and the file lacks stops the compiler. The same file gives the same bytes on every system.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$json = Join-Path $PSScriptRoot 'en-US.json'
$utf8 = New-Object Text.UTF8Encoding $false, $true
function Stop-At([string]$what) { throw "localization/en-US.json: $what" }

$code = New-Object Text.StringBuilder
# A test's copy of the sources can lack mac; what isn't used can't be told there.
$whole = Test-Path -LiteralPath (Join-Path $root 'mac')
foreach ($dir in @('src') + @(if ($whole) { 'mac' })) {
    foreach ($f in [IO.Directory]::GetFiles((Join-Path $root $dir), '*.cs')) { if (-not $f.EndsWith('.g.cs')) { [void]$code.Append([IO.File]::ReadAllText($f)) } }
}
$used = New-Object 'Collections.Generic.HashSet[string]'
foreach ($m in [regex]::Matches($code.ToString(), '\bTexts\.(\w+)')) { [void]$used.Add($m.Groups[1].Value) }

# One entry a line, so a mistake is reported with its line.
$out = New-Object Text.StringBuilder
[void]$out.Append("// Made by localization/generate.ps1 from localization/en-US.json. Edit that file, not this one.`nnamespace ReleaseGate`n{`n    static class Texts`n    {`n")
$lines = [IO.File]::ReadAllText($json, $utf8).Replace("`r", '').TrimEnd() -split "`n"
if ($lines[0] -ne '{' -or $lines[-1] -ne '}') { Stop-At 'it must start with { and end with }, each on its own line.' }
$entries = @(for ($i = 1; $i -lt $lines.Count - 1; $i++) { if ($lines[$i].Trim()) { [pscustomobject]@{ Line = $i + 1; Text = $lines[$i] } } })
$names = New-Object 'Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
for ($i = 0; $i -lt $entries.Count; $i++) {
    $at = "line $($entries[$i].Line)"
    $m = [regex]::Match($entries[$i].Text, '^\s*"([a-z]\w*(?:\.\w+)+)": ("(?:[^"\\\x00-\x1f]|\\["\\/bfnrt]|\\u[0-9a-fA-F]{4})*")(,?)\s*$')
    if (-not $m.Success) { Stop-At "$at must read   `"area.name`": `"text`",   with \`" for a quote, \\ for a backslash and \n for a new line." }
    $key = $m.Groups[1].Value
    if (($m.Groups[3].Value -eq ',') -ne ($i -lt $entries.Count - 1)) { Stop-At "$at ($key): every line but the last ends with a comma." }
    $name = -join ($key.Split('.') | ForEach-Object { $_.Substring(0, 1).ToUpperInvariant() + $_.Substring(1) })
    if (-not $names.Add($name)) { Stop-At "$at repeats the name $key." }
    if ($whole -and -not $used.Contains($name)) { Stop-At "$at ($key) isn't used: no code says Texts.$name. Was the name changed? Only the text may change." }
    # A JSON string is a C# one too, but for \/.
    $text = [regex]::Replace($m.Groups[2].Value.Substring(1, $m.Groups[2].Value.Length - 2), '\\(.)', { param($e) if ($e.Groups[1].Value -eq '/') { '/' } else { $e.Value } })
    $tokens = New-Object 'Collections.Generic.List[string]'; $parts = New-Object 'Collections.Generic.List[string]'; $lit = ''; $from = 0
    foreach ($t in [regex]::Matches($text, '\{\{|\}\}|\{([a-z]\w*)\}|[{}]')) {
        $lit += $text.Substring($from, $t.Index - $from); $from = $t.Index + $t.Length
        if ($t.Value.Length -eq 1) { Stop-At "$at ($key) has a { or } that isn't part of a placeholder such as {folder}. Write {{ or }} for the character itself." }
        if (-not $t.Groups[1].Success) { $lit += $t.Value.Substring(0, 1); continue }
        if ($lit) { $parts.Add("`"$lit`""); $lit = '' }
        $parts.Add($t.Groups[1].Value)
        if (-not $tokens.Contains($t.Groups[1].Value)) { $tokens.Add($t.Groups[1].Value) }
    }
    $lit += $text.Substring($from)
    if ($lit -or -not $parts.Count) { $parts.Add("`"$lit`"") }
    if (-not $tokens.Count) { [void]$out.Append("        public const string $name = $($parts[0]);`n"); continue }
    if (-not $parts[0].StartsWith('"')) { $parts.Insert(0, '""') }
    $params = ($tokens | Sort-Object { $_ } -Culture '' | ForEach-Object { "object $_" }) -join ', '
    [void]$out.Append("        public static string $name($params) { return $($parts -join ' + '); }`n")
}
[void]$out.Append("    }`n}`n")
$to = Join-Path $root 'src/Texts.g.cs'
$new = $out.ToString()
# Left alone when nothing changed, so an up-to-date build stays up to date.
if (-not (Test-Path -LiteralPath $to) -or [IO.File]::ReadAllText($to) -cne $new) { [IO.File]::WriteAllText($to, $new, (New-Object Text.UTF8Encoding $false)) }
