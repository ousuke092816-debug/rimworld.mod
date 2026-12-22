param([string[]]$Dlc = @())
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
foreach ($d in $Dlc) { if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $d) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261216-wave5\PureModelIntegrationReadiness.md'
$run = Join-Path $root ('work\wave5-237b-pure-audit-' + [guid]::NewGuid().ToString('N'))
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'Compiler missing' }
New-Item -ItemType Directory -Path $run | Out-Null
function Rel([string]$s) { $s.Substring($root.Length + 1).Replace('\','/') }
function Quote([string]$s) { '`' + $s.Replace('|','\|') + '`' }
function ListText($x) { $a = @($x | Sort-Object -Unique); if ($a.Count -eq 0) { return '—' }; return (($a | ForEach-Object { Quote ([string]$_) }) -join ', ') }
function Clean([string]$s) {
    $pat = '//[^\r\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
    return [regex]::Replace($s, $pat, { param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
}
$sourceFiles = @(@(foreach ($part in @('Core','World','Colony')) { Get-ChildItem -LiteralPath (Join-Path $root ('Source\' + $part)) -Filter '*.cs' -File -Recurse }) | Sort-Object FullName)
$testFiles = @(Get-ChildItem -LiteralPath (Join-Path $root 'Tests') -Filter '*.cs' -File -Recurse | Sort-Object FullName)
$files = @(); $typeIndex = @{}; $decls = @{}; $hashes = @{}
foreach ($file in $sourceFiles) {
    $path = Rel $file.FullName
    $hashes[$file.FullName] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $s = Clean ([IO.File]::ReadAllText($file.FullName))
    $nsMatch = [regex]::Match($s, '\bnamespace\s+([\w.]+)')
    $ns = if ($nsMatch.Success) { $nsMatch.Groups[1].Value } else { '<global>' }
    $types = @(); $depth = 0; $parents = New-Object System.Collections.ArrayList; $pending = $null
    foreach ($m in [regex]::Matches($s, '\b(class|struct|interface|enum)\s+([A-Za-z_]\w*)|[{};]')) {
        if (-not $m.Groups[2].Success) {
            if ($m.Value -eq '{') { $depth++; if ($null -ne $pending) { [void]$parents.Add([pscustomobject]@{ Name=$pending; Depth=$depth }); $pending = $null } }
            elseif ($m.Value -eq '}') { while ($parents.Count -gt 0 -and $parents[$parents.Count - 1].Depth -eq $depth) { $parents.RemoveAt($parents.Count - 1) }; $depth--; $pending = $null }
            elseif ($m.Value -eq ';') { $pending = $null }
            continue
        }
        $name = $m.Groups[2].Value; $line = 1 + ([regex]::Matches($s.Substring(0,$m.Index), "`n")).Count
        $parentNames = @($parents | ForEach-Object { $_.Name })
        $key = (@($ns) + $parentNames + @($name)) -join '.'
        $pending = $name
        $types += [pscustomobject]@{ Name=$name; Full=$key; Line=$line }
        if (-not $typeIndex.ContainsKey($name)) { $typeIndex[$name] = New-Object System.Collections.ArrayList }
        [void]$typeIndex[$name].Add($path)
        if (-not $decls.ContainsKey($key)) { $decls[$key] = New-Object System.Collections.ArrayList }
        [void]$decls[$key].Add(($path + ':' + $line))
    }
    $ids = @{}; foreach ($m in [regex]::Matches($s, '\b[A-Za-z_]\w*\b')) { $ids[$m.Value] = $true }
    $native = $s -match '(?m)\busing\s+(?:[\w]+\s*=\s*)?(?:Verse|RimWorld|UnityEngine|HarmonyLib)\b|\b(?:Verse|RimWorld|UnityEngine|HarmonyLib)\s*\.'
    $files += [pscustomobject]@{ Path=$path; Full=$file.FullName; Types=$types; Ids=$ids; Native=$native; Deps=@(); Tests=@() }
}
# A partial type cannot be detached from another part that needs game APIs.
$nativeTypes = @{}
foreach ($f in $files) { if ($f.Native) { foreach ($t in $f.Types) { $nativeTypes[$t.Full] = $true } } }
foreach ($f in $files) {
    if (-not $f.Native) {
        $s = Clean ([IO.File]::ReadAllText($f.Full))
        foreach ($t in $f.Types) {
            if ($nativeTypes.ContainsKey($t.Full) -and $s -match ('\bpartial\s+(?:class|struct|interface)\s+' + [regex]::Escape($t.Name) + '\b')) { $f.Native = $true }
        }
    }
}
$testsByName = @{}
foreach ($file in $testFiles) {
    $hashes[$file.FullName] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $s = Clean ([IO.File]::ReadAllText($file.FullName)); $ids = @{}
    foreach ($m in [regex]::Matches($s, '\b[A-Za-z_]\w*\b')) { if ($typeIndex.ContainsKey($m.Value)) { $ids[$m.Value] = $true } }
    foreach ($name in $ids.Keys) {
        if (-not $testsByName.ContainsKey($name)) { $testsByName[$name] = New-Object System.Collections.ArrayList }
        [void]$testsByName[$name].Add((Rel $file.FullName))
    }
}
foreach ($f in $files) {
    $deps = @{}; $tests = @{}
    foreach ($id in $f.Ids.Keys) { if ($typeIndex.ContainsKey($id)) { foreach ($p in $typeIndex[$id]) { if ($p -cne $f.Path) { $deps[$p] = $true } } } }
    foreach ($t in $f.Types) { if ($testsByName.ContainsKey($t.Name)) { foreach ($p in $testsByName[$t.Name]) { $tests[$p] = $true } } }
    $f.Deps = @($deps.Keys | Sort-Object); $f.Tests = @($tests.Keys | Sort-Object)
}
$byPath = @{}; foreach ($f in $files) { $byPath[$f.Path] = $f }
$visited = @{}; $finish = New-Object System.Collections.ArrayList
function Visit([string]$p) { if ($visited.ContainsKey($p)) { return }; $visited[$p] = $true; foreach ($d in $byPath[$p].Deps) { Visit $d }; [void]$finish.Add($p) }
foreach ($f in $files) { Visit $f.Path }
$reverse = @{}; foreach ($f in $files) { $reverse[$f.Path] = New-Object System.Collections.ArrayList }
foreach ($f in $files) { foreach ($d in $f.Deps) { [void]$reverse[$d].Add($f.Path) } }
$seen = @{}
function ReverseVisit([string]$p, [System.Collections.ArrayList]$c) { if ($seen.ContainsKey($p)) { return }; $seen[$p] = $true; [void]$c.Add($p); foreach ($d in $reverse[$p]) { ReverseVisit $d $c } }
$components = New-Object System.Collections.ArrayList
for ($i = $finish.Count - 1; $i -ge 0; $i--) { if (-not $seen.ContainsKey($finish[$i])) { $c = New-Object System.Collections.ArrayList; ReverseVisit $finish[$i] $c; if ($c.Count -gt 1) { [void]$components.Add($c) } } }
$pure = @($files | Where-Object { -not $_.Native })
$runner = Join-Path $root 'Build\Run-PureTests.ps1'
$hashes[$runner] = (Get-FileHash -LiteralPath $runner -Algorithm SHA256).Hash
$existing = @{}; $runnerText = [IO.File]::ReadAllText($runner)
# Refuse to silently audit an altered runner whose source list cannot be parsed.
$tokens = $null; $parseErrors = $null
$ast = [System.Management.Automation.Language.Parser]::ParseFile($runner, [ref]$tokens, [ref]$parseErrors)
if ($parseErrors.Count -ne 0) { throw 'Runner has PowerShell parse errors.' }
$assignments = @($ast.FindAll({ param($n) $n -is [System.Management.Automation.Language.AssignmentStatementAst] -and $n.Left.Extent.Text -eq '$models' }, $true))
if ($assignments.Count -eq 0) { throw 'Runner model list not found.' }
foreach ($assignment in $assignments) {
    if ($assignment.Operator.ToString() -notin @('Equals','PlusEquals')) { throw 'Unsupported runner model assignment.' }
    $rhs = $assignment.Right.Extent.Text
    $pathMatches = [regex]::Matches($rhs, "'(?<path>Source\\(?:Core|World|Colony)\\[^']+?\.cs)'")
    $remainder = [regex]::Replace($rhs, "'Source\\(?:Core|World|Colony)\\[^']+?\.cs'", '')
    if ($pathMatches.Count -eq 0 -or $remainder -notmatch '^\s*(?:@\(\s*,?\s*\)|\s*)$' -and $remainder -notmatch '^\s*@\([\s,]*\)\s*$') { throw "Unsupported runner model expression: $rhs" }
    foreach ($m in $pathMatches) { $p = $m.Groups['path'].Value.Replace('\','/'); if ($existing.ContainsKey($p)) { throw "Duplicate runner source: $p" }; $existing[$p] = $true }
}
$compile = @{}; foreach ($f in $pure) { $compile[$f.Path] = $f.Full }; foreach ($p in $existing.Keys) { $full = Join-Path $root $p; if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { throw "Missing runner source: $p" }; $compile[$p] = $full }
$argsCsc = @('/nologo','/langversion:5','/warnaserror+','/optimize+','/target:exe','/main:Inheritance.PureTests.Program',('/out:' + (Join-Path $run 'candidate.exe')),'/reference:System.dll','/reference:System.Core.dll','/reference:System.Xml.dll') + @($compile.GetEnumerator() | Sort-Object Key | ForEach-Object Value) + @($testFiles | Where-Object { $_.Directory.FullName -eq (Join-Path $root 'Tests\PureTests') } | ForEach-Object FullName)
$old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
try { $diag = @(& $compiler @argsCsc 2>&1 | ForEach-Object { $_.ToString() }); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
[IO.File]::WriteAllLines((Join-Path $run 'compiler.log'), [string[]]$diag, (New-Object Text.UTF8Encoding($false)))
foreach ($p in $hashes.Keys) { if ((Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash -cne $hashes[$p]) { throw "Input changed: $p" } }
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Pure model integration readiness — Batch 237b'); $lines.Add('')
$lines.Add(('Generated UTC: {0}' -f [DateTime]::UtcNow.ToString('u')))
$lines.Add(('Source files: {0}; screened native/partial files: {1}; candidates: {2}; test files searched: {3}; distinct compiler source files: {4}.' -f $files.Count, ($files.Count - $pure.Count), $pure.Count, $testFiles.Count, $compile.Count))
$lines.Add(('Unified candidate compile: exit {0}, {1} diagnostic lines; log: `{2}/compiler.log`.' -f $code, $diag.Count, (Rel $run)))
$missing = @($pure | Where-Object { -not $existing.ContainsKey($_.Path) } | Sort-Object Path)
$lines.Add(('Runner sources: {0}; unlisted candidates: {1}; direct Tests/PureTests source files: {2}.' -f $existing.Count, $missing.Count, @($testFiles | Where-Object { $_.Directory.FullName -eq (Join-Path $root 'Tests\PureTests') }).Count))
$lines.Add(''); $lines.Add('## Unlisted candidate sources')
foreach ($f in $missing) { $lines.Add(('- `{0}`' -f $f.Path)) }
$lines.Add(''); $lines.Add('## Compiler diagnostics')
if ($diag.Count -eq 0) { $lines.Add('No diagnostics.') } else { $lines.Add('```text'); foreach ($line in $diag) { $lines.Add($line) }; $lines.Add('```') }
$lines.Add(''); $lines.Add('## Method and limits')
$lines.Add('All current C# files in Source/Core, Source/World and Source/Colony are listed, including RimWorld17; this is a current superset of Waves 1–4, not historical wave attribution. Candidate means no lexical Verse/RimWorld/UnityEngine/HarmonyLib using or qualified reference and no partial type shared with a native-matching file; it does not prove purity or guarantee detection of every pure file. The compiler receives every candidate, all existing runner sources, and direct Tests/PureTests files using the runner references, C# 5 and /warnaserror+. No tests are executed. Input hashes were checked again after compilation. DLC parameters outside Royalty, Ideology, Biotech, Odyssey are rejected.')
$lines.Add('The declaration index records class/struct/interface/enum names and containing types with the first namespace in a file. Partial types, generic arity, delegates, aliases and conditional compilation require semantic review. Dependencies and tests are identifier matches after stripping strings/comments, not proven calls or coverage. Edges can be false or missing; a missing test match does not prove no test. Strongly connected groups are lexical review candidates; mutual references inside one assembly need not be errors. No gameplay, save compatibility or Tier 1 acceptance is implied.')
$lines.Add(''); $lines.Add('## Repeated namespace and short type name candidates')
$collisions = @($decls.Keys | Where-Object { $decls[$_].Count -gt 1 } | Sort-Object)
if ($collisions.Count -eq 0) { $lines.Add('No repeated names detected by this lexical rule.') }
foreach ($name in $collisions) { $lines.Add(('- {0}: {1}' -f (Quote $name), (ListText $decls[$name]))) }
$lines.Add(''); $lines.Add(('## Lexical dependency cycles: {0} strongly connected groups' -f $components.Count))
foreach ($c in $components) { $lines.Add(('- {0}' -f (ListText $c))) }
$lines.Add(''); $lines.Add('## Complete source inventory')
foreach ($f in $files) {
    $kind = if ($f.Native) { 'native reference' } else { 'candidate' }; $has = if ($existing.ContainsKey($f.Path)) { 'yes' } else { 'no' }
    $lines.Add(''); $lines.Add(('### {0}' -f $f.Path))
    $lines.Add(('- Screening: {0}; current runner: {1}; SHA-256: `{2}`' -f $kind, $has, $hashes[$f.Full]))
    $lines.Add(('- Type declarations (line): {0}' -f (ListText @($f.Types | ForEach-Object { $_.Full + ':' + $_.Line }))))
    $lines.Add(('- Possible source dependencies: {0}' -f (ListText $f.Deps)))
    $lines.Add(('- Test identifier matches: {0}' -f (ListText $f.Tests)))
}
$matchedTests = @{}; foreach ($f in $files) { foreach ($p in $f.Tests) { $matchedTests[$p] = $true } }
$unmatchedTests = @(foreach ($f in $testFiles) { $p = Rel $f.FullName; if (-not $matchedTests.ContainsKey($p)) { $p } })
$lines.Add(''); $lines.Add(('## Test C# files without a lexical type match: {0}' -f $unmatchedTests.Count))
foreach ($p in $unmatchedTests) { $lines.Add(('- {0}' -f (Quote $p))) }
$lines.Add(''); $lines.Add('## Next integration step')
$lines.Add('Review candidate purity, declarations and dependency closure semantically, resolve actual collisions, and build the exact proposed source and test set. Map independent test entry points separately and execute the tests; preserve pre-existing failures. The lexical index alone cannot establish collision-free or acyclic integration.')
[IO.File]::WriteAllLines($report, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
Write-Output "Inventory: $report"
Write-Output "Compile exit: $code; diagnostics: $($diag.Count); repeated name candidates: $($collisions.Count); lexical cycle groups: $($components.Count)"
if ($code -ne 0) { exit 1 }
