param([string]$OutputPath = (Join-Path $PSScriptRoot '..\work\codex-terra-wave12\537a-GlobalCodebaseInventory.md'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$files = @(foreach ($layer in 'Core','World','Colony') { Get-ChildItem -LiteralPath (Join-Path $root "Source\$layer") -Filter '*.cs' -Recurse -File | Sort-Object FullName })
if ($files.Count -eq 0) { throw 'No source files found.' }
$decls = New-Object 'System.Collections.Generic.List[object]'
$tokens = @{}
$coalescing = New-Object 'System.Collections.Generic.List[string]'
$hashes = @{}
foreach ($f in $files) {
    $hashes[$f.FullName] = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
    $s = [IO.File]::ReadAllText($f.FullName)
    # Preserve line breaks while masking comments, strings and character literals.
    $clean = [regex]::Replace($s, '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''', { param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
    foreach ($hit in [regex]::Matches($clean, '\?\?')) { $ln = 1 + ([regex]::Matches($clean.Substring(0,$hit.Index), "`n")).Count; $coalescing.Add(($f.FullName.Substring($root.Length+1).Replace('\','/') + ':' + $ln)) }
    foreach ($m in [regex]::Matches($clean, '\b[A-Za-z_][A-Za-z_0-9]*\b')) { $t=$m.Value; if (!$tokens.ContainsKey($t)) { $tokens[$t]=0 }; $tokens[$t]++ }
    $ns = [regex]::Match($clean, '\bnamespace\s+([\w.]+)').Groups[1].Value
    $layer = $f.FullName.Substring((Join-Path $root 'Source').Length + 1).Split([IO.Path]::DirectorySeparatorChar)[0]
    foreach ($m in [regex]::Matches($clean, '(?m)\b(?:(partial)\s+)?class\s+([A-Za-z_]\w*)')) {
        $line = 1 + ([regex]::Matches($clean.Substring(0,$m.Index), "`n")).Count
        $decls.Add([pscustomobject]@{ Layer=$layer; Namespace=$ns; Name=$m.Groups[2].Value; Partial=$m.Groups[1].Success; Path=$f.FullName.Substring($root.Length+1).Replace('\','/'); Line=$line })
    }
}
$changed = @($files | Where-Object { (Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256).Hash -ne $hashes[$_.FullName] })
if ($changed.Count) { throw 'Source changed during inventory; rerun.' }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Global codebase inventory - 537a')
$lines.Add('')
$lines.Add(('UTC: {0}; files: {1}' -f [DateTime]::UtcNow.ToString('o'),$files.Count))
$lines.Add('')
$lines.Add('This is a lexical inventory, not a semantic reachability or compiler verification. The three source layers were read only. Source hashes were checked before and after scanning; concurrent changes outside those checks cannot be excluded.')
$lines.Add('')
$lines.Add('| Layer | Files | Class declarations |')
$lines.Add('|---|---:|---:|')
foreach ($layer in 'Core','World','Colony') { $n=@($files | Where-Object { $_.FullName.StartsWith((Join-Path $root "Source\$layer") + '\',[StringComparison]::OrdinalIgnoreCase) }).Count; $c=@($decls | Where-Object Layer -eq $layer).Count; $lines.Add("| $layer | $n | $c |") }
$lines.Add('')
$lines.Add('## Duplicate-name and partial review candidates')
$lines.Add('Grouping uses layer, first namespace in file and simple name. Nesting, generic arity, multiple namespaces and conditional compilation are not resolved. All-partial groups are candidates, not proof of a valid partial type; mixed groups require review.')
$groups = @($decls | Group-Object Layer,Namespace,Name | Where-Object Count -gt 1 | Sort-Object Name)
if (!$groups.Count) { $lines.Add('No repeated names detected by this heuristic.') }
foreach ($g in $groups) { $kind=if (@($g.Group | Where-Object { !$_.Partial }).Count -eq 0) { 'all partial - verify identity' } else { 'mixed or non-partial - review' }; $lines.Add(('- {0}: {1}; {2}' -f $g.Name,$kind,(($g.Group | ForEach-Object { $_.Path + ':' + $_.Line }) -join ', '))) }
$lines.Add('')
$lines.Add('## Unused class candidates')
$lines.Add('Names appearing once in masked C# source are candidates only. Reflection, XML, external assemblies, inheritance hooks and serialized names can use these classes; do not remove without semantic and runtime review. Same-name collisions can hide candidates.')
$candidates=@($decls | Where-Object { $tokens[$_.Name] -eq 1 } | Sort-Object Layer,Name)
$lines.Add(('Candidates: {0}' -f $candidates.Count))
foreach ($d in $candidates) { $lines.Add(('- {0}.{1} - {2}:{3}' -f $d.Namespace,$d.Name,$d.Path,$d.Line)) }
$lines.Add('')
$lines.Add('## C# 5 verification')
$lines.Add(('Requested prohibition of null coalescing: {0} lexical occurrences; locations follow.' -f $coalescing.Count))
foreach ($location in $coalescing) { $lines.Add('- ' + $location) }
$lines.Add('Not established by this lexical inventory. Lambda expressions are valid C# 5, while expression-bodied members are not; a compiler or syntax tree is required to distinguish them reliably. The requested restrictions include operators supported by C# 5 and require a separate syntax-aware check. No zero-violation claim is made.')
$lines.Add('')
$lines.Add('## Source SHA-256')
foreach ($f in $files) { $lines.Add(('- `{0}` {1}' -f $f.FullName.Substring($root.Length+1).Replace('\','/'),$hashes[$f.FullName])) }
$dir=Split-Path $OutputPath -Parent
[IO.Directory]::CreateDirectory($dir) | Out-Null
[IO.File]::WriteAllLines([IO.Path]::GetFullPath($OutputPath),$lines,(New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Inventory written: {0}; files={1}; declarations={2}; candidates={3}" -f $OutputPath,$files.Count,$decls.Count,$candidates.Count)
