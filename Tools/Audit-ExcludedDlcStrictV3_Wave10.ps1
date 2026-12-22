param([string]$Root = (Split-Path -Parent $PSScriptRoot), [string]$Report = '')
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($Root).TrimEnd('\')
if (!$Report) { $Report = Join-Path $root 'work\codex-sprint-20261219-wave10\473a-ExcludedDlcStrictV3Report.md' }
$files = @()
foreach ($path in @('Docs\Release','Mods','Source')) {
 $dir = Join-Path $root $path
 if (Test-Path -LiteralPath $dir) { $files += @(Get-ChildItem -LiteralPath $dir -File -Recurse | Where-Object { $_.FullName -like "$root\Docs\Release\*" -or $_.FullName -like "$root\Mods\*\About\About.xml" -or ($_.DirectoryName -match '[\\/]Source[\\/][^\\/]+$' -and $_.Name -like 'RimWorld17*.cs') }) }
}
if (!$files.Count) { throw 'No audit inputs found.' }
$known = ' [i](Anomaly not required)[/i]'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 473a excluded DLC audit')
$lines.Add('Read-only scope: Docs/Release, Mods/*/About/About.xml, Source/*/RimWorld17*.cs. Lexical screening only; uncertain cases require review. Counts are lines, not violations. Source files may change during concurrent work; hashes identify observed inputs, not an atomic snapshot.')
$counts = @{guard=0; violation=0; replacement=0; unresolved=0}
foreach ($f in @($files | Sort-Object FullName -Unique)) {
 $rel = $f.FullName.Substring($root.Length + 1)
 $bytes = [IO.File]::ReadAllBytes($f.FullName)
 $sha = [Security.Cryptography.SHA256]::Create()
 try { $hash = ([BitConverter]::ToString($sha.ComputeHash($bytes))).Replace('-','') } finally { $sha.Dispose() }
 $content = [Text.Encoding]::UTF8.GetString($bytes).TrimStart([char]0xFEFF) -split "`r?`n"
 for ($i=0; $i -lt $content.Length; $i++) {
  $s = $content[$i]
  if ($s -notmatch '(?i)anomaly|アノマリー') { continue }
  $kind = 'unresolved'
  $after = ''
  if ($rel -like 'Docs\Release\*' -and $s.Contains($known)) {
   $after = $s.Replace($known, '')
   if ($after -notmatch '(?i)anomaly|アノマリー') { $kind = 'replacement' }
  } elseif ($rel -like 'Source\*.cs' -and $s -match '^\s*if\s*\(\s*[a-zA-Z_]\w*\s*==\s*"Anomaly"\s*\)\s*throw\s+new\s+[\w.]+\s*\([^;]*\);\s*$') { $kind = 'guard' }
  elseif ($rel -like 'Docs\Release\*' -and $s -match '^\s*Anomaly support is enabled\.\s*$') { $kind = 'violation' }
  $counts[$kind]++
  $lines.Add(('### {0}:{1}' -f $rel, ($i+1)))
  $lines.Add(('SHA-256: `{0}`; Disposition: {1}' -f $hash,$kind))
  $lines.Add('```text'); $lines.Add($s); $lines.Add('```')
  if ($kind -eq 'replacement') { $lines.Add('After:'); $lines.Add('```text'); $lines.Add($after); $lines.Add('```') }
 }
}
$lines.Add(('Scanned files: {0}; guard: {1}; violation: {2}; replacement candidate: {3}; unresolved: {4}.' -f $files.Count,$counts.guard,$counts.violation,$counts.replacement,$counts.unresolved))
$lines.Add('Guard recognition is restricted to a simple single-line equality-and-throw form; comments, multi-line conditions and indirect guards remain unresolved. Replacement is a proposal, not an applied patch. No claim of universal classification, absence of violations, or game/save validation is made.')
$lines.Add('Usage limits: get_usage_limits unavailable; start/end observations missing.')
[IO.Directory]::CreateDirectory((Split-Path -Parent ([IO.Path]::GetFullPath($Report)))) | Out-Null
[IO.File]::WriteAllLines($Report,$lines,(New-Object Text.UTF8Encoding($true)))
Write-Output ("AUDIT files={0} guard={1} violation={2} replacement={3} unresolved={4} report={5}" -f $files.Count,$counts.guard,$counts.violation,$counts.replacement,$counts.unresolved,$Report)
