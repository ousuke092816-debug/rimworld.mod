param([string[]]$Dlc = @())
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
foreach ($d in $Dlc) { if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $d) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$inventory = Join-Path $root 'work\codex-sprint-20261216-wave6\278a-AllPureModelsInventory.md'
$report = Join-Path $root 'work\codex-sprint-20261216-wave6\278b-PureModelsComplianceReport.md'
$run = Join-Path $root ('work\wave6-278b-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
$inventoryText = [IO.File]::ReadAllText($inventory)
$entries = [regex]::Matches($inventoryText, '(?m)^### (Source/[^\r\n]+\.cs)\r?\n- Screening: candidate;[^\r\n]*SHA-256: `([A-F0-9]+)`')
if ($entries.Count -eq 0) { throw 'No inventory candidates found' }
$paths = @(); $findings = New-Object 'System.Collections.Generic.List[string]'; $hashes = @{}; $stale = New-Object 'System.Collections.Generic.List[string]'; $xmlReview = New-Object 'System.Collections.Generic.List[string]'
foreach ($e in $entries) {
    $rel = $e.Groups[1].Value; $path = Join-Path $root $rel
    $hashes[$path] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    if ($hashes[$path] -cne $e.Groups[2].Value) { $stale.Add($rel) }
    $paths += $path
    $text = [IO.File]::ReadAllText($path)
    $clean = [regex]::Replace($text, '//[^\r\n]*|/\*[\s\S]*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''', { param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
    if ($clean -match '\bXmlReaderSettings\b') { $xmlReview.Add(('- `{0}`: Prohibit assignment={1}; resolver null assignment={2}' -f $rel, [bool]($clean -match '\bDtdProcessing\s*=\s*(?:System\.Xml\.)?DtdProcessing\.Prohibit\b'), [bool]($clean -match '\bXmlResolver\s*=\s*null\b'))) }
    $patterns = @{'Linq'='\bSystem\s*\.\s*Xml\s*\.\s*Linq\b'; 'XmlReaderSettings'='\b(?:new\s+)?XmlReaderSettings\b'; 'XML entry point'='\b(?:XmlReader\s*\.\s*Create|XmlDocument|XmlTextReader|XPathDocument|XmlSerializer)\b'; 'Excluded DLC reference'='\bAnomaly\b'; 'Expression arrow'='=>'; 'Null coalescing (requested prohibition)'='\?\?'}
    foreach ($kind in $patterns.Keys) { foreach ($m in [regex]::Matches($clean,$patterns[$kind])) { $line = 1 + [regex]::Matches($clean.Substring(0,$m.Index), "`n").Count; $findings.Add(('- {0}: `{1}:{2}`' -f $kind,$rel,$line)) } }
}
$runner = [IO.File]::ReadAllText((Join-Path $root 'Build\Run-PureTests.ps1'))
$all = @{}; foreach ($p in $paths) { $all[$p] = $true }
foreach ($m in [regex]::Matches($runner, "Source\\(?:Core|World|Colony)\\[^']+?\.cs")) { $p = Join-Path $root $m.Value; if (-not (Test-Path -LiteralPath $p)) { throw "Missing source $p" }; $all[$p] = $true }
$tests = @(Get-ChildItem (Join-Path $root 'Tests\PureTests') -Filter '*.cs' -File | ForEach-Object FullName)
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$argsCsc = @('/nologo','/langversion:5','/warnaserror+','/target:exe','/main:Inheritance.PureTests.Program',('/out:' + (Join-Path $run 'audit.exe')),'/reference:System.dll','/reference:System.Core.dll','/reference:System.Xml.dll') + @($all.Keys | Sort-Object) + $tests
$old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
try { $diag = @(& $compiler @argsCsc 2>&1 | ForEach-Object { $_.ToString() }); $code = $LASTEXITCODE } finally { $ErrorActionPreference = $old }
[IO.File]::WriteAllLines((Join-Path $run 'compiler.log'), [string[]]$diag, (New-Object Text.UTF8Encoding($false)))
foreach ($p in $paths) { if ((Get-FileHash -LiteralPath $p -Algorithm SHA256).Hash -cne $hashes[$p]) { throw 'Source changed during audit' } }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 1–6 pure model compliance — Batch 278b')
$lines.Add('')
$lines.Add(('UTC: {0}; inventory candidates: {1}; compiler sources: {2}; compiler exit: {3}; diagnostic lines: {4}.' -f [DateTime]::UtcNow.ToString('u'),$entries.Count,$all.Count,$code,$diag.Count))
$lines.Add(('Compiler log: `{0}/compiler.log`.' -f $run.Substring($root.Length+1).Replace('\','/')))
$lines.Add(('Linq lexical matches: {0}; arrow tokens (including legal lambdas): {1}; ?? tokens: {2}; excluded DLC identifiers: {3}; XML settings files: {4}.' -f @($findings | Where-Object { $_ -like '- Linq:*' }).Count, @($findings | Where-Object { $_ -like '- Expression arrow:*' }).Count, @($findings | Where-Object { $_ -like '- Null coalescing*' }).Count, @($findings | Where-Object { $_ -like '- Excluded DLC*' }).Count, $xmlReview.Count))
$lines.Add('C# 5 /warnaserror+ compilation includes runner sources and PureTests. Compiler acceptance does not enforce the additional arrow and ?? bans. No tests are executed.')
$lines.Add(('Candidates are taken from Batch 278a; {0} have changed since that inventory: {1}. Its lexical screening may omit or include files, including sources added later. Scan strips ordinary comments and literals; aliases, preprocessor branches, alternate XML APIs, dynamic behavior, and spelling variations can evade it. Findings are review candidates, not proven violations. XML settings locations must be inspected individually; presence alone does not prove both settings or their use. DTD rejection and excluded DLC rejection at runtime are not established by this scan.' -f $stale.Count, ($stale -join ', ')))
$lines.Add('')
$lines.Add('## XML settings file-level presence (not per-instance proof)')
foreach ($x in ($xmlReview | Sort-Object)) { $lines.Add($x) }
$lines.Add('')
$lines.Add(('## Lexical findings ({0})' -f $findings.Count))
if ($findings.Count -eq 0) { $lines.Add('None under the listed rules.') } else { foreach ($f in ($findings | Sort-Object)) { $lines.Add($f) } }
$lines.Add('')
$lines.Add('No native gameplay, save compatibility, or Tier 1 acceptance is asserted.')
[IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding($false)))
Write-Output "Report: $report; candidates=$($entries.Count); compile=$code; diagnostics=$($diag.Count); findings=$($findings.Count)"
if ($code -ne 0) { exit 1 }
