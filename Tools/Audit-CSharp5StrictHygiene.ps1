param(
    [string]$OutputPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261215-wave3\CSharp5Hygiene_ActionPlan.md')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent

# Mask comments and literals while preserving every character offset and newline.
# Interpolated literal starts are separately returned as prohibited constructs.
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Text;
public static class HygieneMasker {
    public static string Mask(string text, out int[] interpolations) {
        char[] a = text.ToCharArray();
        List<int> found = new List<int>();
        int i = 0;
        while (i < text.Length) {
            int start = i;
            bool literal = false, verbatim = false;
            char quote = '\0';
            if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '/') {
                i += 2; while (i < text.Length && text[i] != '\r' && text[i] != '\n') i++;
            } else if (i + 1 < text.Length && text[i] == '/' && text[i + 1] == '*') {
                i += 2; while (i + 1 < text.Length && !(text[i] == '*' && text[i + 1] == '/')) i++;
                if (i + 1 < text.Length) i += 2; else i = text.Length;
            } else {
                if (i + 2 < text.Length && ((text[i] == '$' && text[i + 1] == '@') || (text[i] == '@' && text[i + 1] == '$')) && text[i + 2] == '"') {
                    found.Add(i); verbatim = true; literal = true; quote = '"'; i += 3;
                } else if (i + 1 < text.Length && text[i] == '$' && text[i + 1] == '"') {
                    found.Add(i); literal = true; quote = '"'; i += 2;
                } else if (i + 1 < text.Length && text[i] == '@' && text[i + 1] == '"') {
                    verbatim = true; literal = true; quote = '"'; i += 2;
                } else if (text[i] == '"' || text[i] == '\'') {
                    quote = text[i]; literal = true; i++;
                } else { i++; continue; }
                if (literal) {
                    while (i < text.Length) {
                        if (verbatim && text[i] == '"' && i + 1 < text.Length && text[i + 1] == '"') { i += 2; continue; }
                        if (!verbatim && text[i] == '\\' && i + 1 < text.Length) { i += 2; continue; }
                        if (text[i++] == quote) break;
                    }
                }
            }
            for (int j = start; j < i; j++) if (a[j] != '\r' && a[j] != '\n') a[j] = ' ';
        }
        interpolations = found.ToArray();
        return new string(a);
    }
}
'@

function Get-Scan([string]$text) {
    $interpolations = $null
    $mask = [HygieneMasker]::Mask($text, [ref]$interpolations)
    $items = New-Object 'System.Collections.Generic.List[object]'
    foreach ($offset in $interpolations) { $items.Add([pscustomobject]@{ Kind='interpolated string'; Offset=$offset }) }
    $patterns = [ordered]@{
        'null coalescing (??)' = '\?\?'
        'null conditional (?.)' = '\?\.'
        'nameof' = '(?<![\w@])nameof\s*\('
        'System.Xml.Linq' = '(?<![\w])System\s*\.\s*Xml\s*\.\s*Linq\b'
        'empty catch' = '\bcatch\b\s*(?:\([^)]*\)\s*)?\{\s*\}'
        'out var' = '\bout\s+var\s+@?[A-Za-z_]\w*'
        'arrow candidate' = '=>'
    }
    foreach ($entry in $patterns.GetEnumerator()) {
        foreach ($m in [regex]::Matches($mask, $entry.Value)) {
            $items.Add([pscustomobject]@{ Kind=$entry.Key; Offset=$m.Index })
        }
    }
    return @($items | Sort-Object Offset,Kind)
}

# Regression examples: ignore comments/literals and preserve separate operators.
$fixture = 'class X { string s = "?? =>"; // catch {}' + "`n" + 'int F(int? n) { try {} catch (Exception) { /* comment */ } return n ?? 0; } int P => 1; }'
$test = @(Get-Scan $fixture)
if (@($test | Where-Object Kind -eq 'empty catch').Count -ne 1 -or @($test | Where-Object Kind -eq 'null coalescing (??)').Count -ne 1 -or @($test | Where-Object Kind -eq 'arrow candidate').Count -ne 1) { throw 'Scanner self-test failed.' }
$fixture2 = 'class Y { int?[] a; void F() { var x = a?.Length; var s = $"hello"; try {} catch { Log(); } } }'
$test2 = @(Get-Scan $fixture2)
if (@($test2 | Where-Object Kind -eq 'null conditional (?.)').Count -ne 1 -or @($test2 | Where-Object Kind -eq 'interpolated string').Count -ne 1 -or @($test2 | Where-Object Kind -eq 'empty catch').Count -ne 0) { throw 'Scanner self-test 2 failed.' }

$paths = @('Source\Core','Source\World','Source\Colony')
$files = @(foreach ($dir in $paths) { Get-ChildItem -LiteralPath (Join-Path $root $dir) -Filter '*.cs' -File -Recurse }) | Sort-Object FullName
if ($files.Count -eq 0) { throw 'No source files found.' }
$records = New-Object 'System.Collections.Generic.List[object]'
$manifest = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in $files) {
    $before = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $text = [IO.File]::ReadAllText($file.FullName)
    $after = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    if ($before -ne $after) { throw "Source changed while reading: $($file.FullName)" }
    $rel = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    $category = if ($file.Name -like 'RimWorld17*.cs') { 'RimWorld17 adapter' }
        elseif ($text -match '(?m)^\s*using\s+(?:static\s+)?(?:Verse|RimWorld|UnityEngine)(?:\.|\s*;)' -or $text -match '\b(?:Verse|RimWorld|UnityEngine)\.') { 'other native dependency candidate' }
        else { 'pure model candidate' }
    $manifest.Add([pscustomobject]@{ Path=$rel; Category=$category; Hash=$before })
    $lines = [regex]::Split($text, '\r\n|\n|\r')
    foreach ($finding in (Get-Scan $text)) {
        $line = 1 + [regex]::Matches($text.Substring(0, $finding.Offset), '\r\n|\n|\r').Count
        $sourceLine = $lines[$line - 1].Trim().Replace('|','\|').Replace('`','\`')
        if ($sourceLine.Length -gt 240) { $sourceLine = $sourceLine.Substring(0,240) + ' …' }
        $records.Add([pscustomobject]@{ Category=$category; Kind=$finding.Kind; Path=$rel; Line=$line; Excerpt=$sourceLine })
    }
}
foreach ($entry in $manifest) {
    $current = (Get-FileHash -LiteralPath (Join-Path $root $entry.Path) -Algorithm SHA256).Hash
    if ($current -ne $entry.Hash) { throw "Source changed during audit: $($entry.Path)" }
}
$finalFiles = @(foreach ($dir in $paths) { Get-ChildItem -LiteralPath (Join-Path $root $dir) -Filter '*.cs' -File -Recurse }) | Sort-Object FullName
if (($files.FullName -join "`n") -ne ($finalFiles.FullName -join "`n")) { throw 'Source file list changed during audit.' }
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# C# 5 strict hygiene: Tier 1 action plan')
$out.Add('')
$out.Add(('Audit time (UTC): {0:yyyy-MM-dd HH:mm:ss}  ' -f [DateTime]::UtcNow))
$out.Add(('Scope: Source/Core, Source/World, Source/Colony recursively; {0} files. SHA-256 manifest follows.' -f $files.Count))
$out.Add('Inputs are read only. RimWorld17*.cs files are classified as existing adapters. Other files with apparent Verse/RimWorld/UnityEngine references are marked native-dependency candidates; the rest are pure-model candidates. Text-based classification is provisional and needs dependency review, including indirect references.')
$out.Add('Lexical scan covers inactive preprocessor branches too. Comments and ordinary strings/chars are masked. Interpolated strings are reported at their start; interpolation contents are masked, so nested expressions require manual inspection. This is not a C# parser or a semantic analysis. The null-conditional indexer ?[ is not scanned: lexical detection confuses it with nullable array types; rely on parser/compiler review.')
$out.Add('`=>` entries are ALL arrow candidates, including legal C# 5 lambdas: Tier 1 must distinguish expression-bodied members before treating any as a violation. `??` is legal C# 5 but prohibited by the requested stricter project rule. `out var` is also inventoried. Tuple syntax requires manual/AST review and is not certified by this scanner.')
$out.Add('')
$out.Add('## Counts by category and finding')
$out.Add('')
$out.Add('| Category | Finding | Occurrences |')
$out.Add('|---|---|---:|')
foreach ($group in ($records | Group-Object Category,Kind | Sort-Object Name)) { $first=$group.Group[0]; $out.Add(('| {0} | {1} | {2} |' -f $first.Category,$first.Kind,$group.Count)) }
$out.Add('')
$out.Add('Unlisted categories have zero lexical matches. Counts are occurrences, so a single source line may appear multiple times.')
$out.Add('')
$out.Add('## Tier 1 proposed sequence')
$out.Add('')
$out.Add('1. Review every entry against its source and preprocessor context. Separate lambda arrows from expression-bodied members; independently review tuple syntax, interpolation bodies and dependency-based file classification. Do not infer zero findings for syntax not covered by this lexical scan.')
$out.Add('2. Pure-model candidates: replace prohibited constructs with equivalent C# 5 control flow; evaluate null-coalescing left operands only once and preserve lazy right-side evaluation. Replace LINQ-to-XML with System.Xml while preserving the XML contract; use XmlReaderSettings with DtdProcessing.Prohibit and XmlResolver = null. Review empty catches individually to preserve intentional recovery, reporting and rethrow behavior.')
$out.Add('3. Existing adapters: Tier 1 owns edits and sequencing. Review native integration, save/load, exception handling and user-visible behavior before changes; preserve all established evidence and compatibility procedures.')
$out.Add('4. Run focused behavior and XML/DTD tests, the required three-target C# 5 build, independent source/field review, and applicable native/save verification. A successful build does not establish compliance with the stricter ?? or empty-catch rules. Final acceptance remains Tier 1.')
$out.Add('')
$out.Add('## Prioritization by file (excluding arrows)')
$out.Add('')
$out.Add('| Category | File | Finding | Occurrences |')
$out.Add('|---|---|---|---:|')
foreach ($group in ($records | Where-Object Kind -ne 'arrow candidate' | Group-Object Category,Path,Kind | Sort-Object Count -Descending)) {
    $first = $group.Group[0]
    $out.Add(('| {0} | {1} | {2} | {3} |' -f $first.Category,$first.Path,$first.Kind,$group.Count))
}
$out.Add('')
$out.Add('## Complete findings (arrow entries are candidates, not automatic violations)')
foreach ($category in @('RimWorld17 adapter','other native dependency candidate','pure model candidate')) {
    $out.Add('')
    $out.Add(('### {0}' -f $category))
    $out.Add('')
    $out.Add('| Finding | File | Line | Source excerpt |')
    $out.Add('|---|---|---:|---|')
    foreach ($r in ($records | Where-Object Category -eq $category | Sort-Object Path,Line,Kind)) { $out.Add(('| {0} | {1} | {2} | `{3}` |' -f $r.Kind,$r.Path,$r.Line,$r.Excerpt)) }
}
$out.Add('')
$out.Add('## Source inventory and hashes')
$out.Add('')
$out.Add('| File | Filename classification | SHA-256 |')
$out.Add('|---|---|---|')
foreach ($m in $manifest) { $out.Add(('| {0} | {1} | {2} |' -f $m.Path,$m.Category,$m.Hash)) }
$parent = Split-Path $OutputPath -Parent
New-Item -ItemType Directory -Path $parent -Force | Out-Null
[IO.File]::WriteAllLines($OutputPath, $out, (New-Object Text.UTF8Encoding($false)))
Write-Output ("Scanned {0} files; {1} findings including arrow candidates; wrote {2}" -f $files.Count,$records.Count,$OutputPath)
