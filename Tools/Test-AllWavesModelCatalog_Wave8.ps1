[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$catalog = Join-Path $root 'work\codex-sprint-20261218-wave8\378a-AllWavesModelCatalogAndWiring.md'
$report = Join-Path $root 'work\codex-sprint-20261218-wave8\378b-Verification.md'
$files = @(Get-ChildItem (Join-Path $root 'Source\Core'),(Join-Path $root 'Source\World'),(Join-Path $root 'Source\Colony') -Filter '*.cs' -Recurse -File)
$sources = @($files | Where-Object { $_.Name -notlike 'RimWorld17*.cs' })
$controllers = @($files | Where-Object { $_.Name -like 'RimWorld17*.cs' })
$text = [IO.File]::ReadAllText($catalog)
$rows = @([regex]::Matches($text, '(?m)^\| `(?<path>Source/(?:Core|World|Colony)/[^`]+\.cs)` \| (?<rest>.+) \|\s*$'))
$paths = @($rows | ForEach-Object { $_.Groups['path'].Value })
$expected = @($sources | ForEach-Object { $_.FullName.Substring($root.Length + 1).Replace('\','/') })
function Compare-Paths($wanted, $actual) {
    $missing = @($wanted | Where-Object { $actual -cnotcontains $_ })
    $extra = @($actual | Where-Object { $wanted -cnotcontains $_ })
    $repeated = @($actual | Group-Object | Where-Object { $_.Count -gt 1 })
    return [pscustomobject]@{ Missing=$missing; Extra=$extra; Repeated=$repeated }
}
$diff = Compare-Paths $expected $paths
$probe = Compare-Paths @('a','b') @('a','a','c')
$probeOk = $probe.Missing.Count -eq 1 -and $probe.Extra.Count -eq 1 -and $probe.Repeated.Count -eq 1
$declarations = @(
    foreach ($f in $sources) {
        $body = [IO.File]::ReadAllText($f.FullName)
        foreach ($m in [regex]::Matches($body, '(?m)^\s*(?:public|internal)\s+(?:(?:sealed|static|abstract|partial)\s+)*class\s+([A-Za-z_]\w*)')) {
            [pscustomobject]@{ Name=$m.Groups[1].Value; Path=$f.FullName.Substring($root.Length + 1).Replace('\','/') }
        }
    }
)
$duplicates = @($declarations | Group-Object Name | Where-Object { $_.Count -gt 1 })
$orphan = @($rows | Where-Object { $_.Groups['rest'].Value -match '\| 検出なし \|' } | ForEach-Object { $_.Groups['path'].Value })
$header = [regex]::Match($text, 'C# (\d+) 件、RimWorld17 接続側 (\d+) 件、その他 (\d+) 件')
$headerOk = $header.Success -and [int]$header.Groups[1].Value -eq $files.Count -and [int]$header.Groups[2].Value -eq $controllers.Count -and [int]$header.Groups[3].Value -eq $sources.Count
$ok = $headerOk -and $diff.Missing.Count -eq 0 -and $diff.Extra.Count -eq 0 -and $diff.Repeated.Count -eq 0 -and $duplicates.Count -eq 0 -and $probeOk
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 378b: Catalog verification')
$lines.Add('')
$lines.Add(('Result: {0}' -f $(if ($ok) { 'PASS' } else { 'FAIL' })))
$lines.Add(('Source files: {0}; controllers: {1}; other files: {2}; catalog rows: {3}; header matches: {4}.' -f $files.Count,$controllers.Count,$sources.Count,$rows.Count,$headerOk))
$lines.Add(('Missing source paths: {0}; extra paths: {1}; repeated paths: {2}; comparison negative-control: {3}.' -f $diff.Missing.Count,$diff.Extra.Count,$diff.Repeated.Count,$probeOk))
$lines.Add(('Repeated public/internal class names: {0} (declarations: {1}).' -f $duplicates.Count,$declarations.Count))
$lines.Add(('No controller type-name match: {0} files. This is a textual indicator, not proof of an orphan or missing wiring.' -f $orphan.Count))
$lines.Add('Scope: current Source/Core, Source/World and Source/Colony; all non-RimWorld17 C# files, not a verified inventory of pure models or Wave membership. Class detection follows the generator declaration regex; nested classes, comments, partial types and namespaces can affect results. This does not validate runtime wiring or save compatibility.')
foreach ($p in $diff.Missing) { $lines.Add(('- Missing: {0}' -f $p)) }
foreach ($p in $diff.Extra) { $lines.Add(('- Extra: {0}' -f $p)) }
foreach ($g in $diff.Repeated) { $lines.Add(('- Repeated path: {0} ({1})' -f $g.Name,$g.Count)) }
foreach ($g in $duplicates) { $lines.Add(('- Repeated class: {0}: {1}' -f $g.Name,(($g.Group | ForEach-Object { $_.Path }) -join ', '))) }
$lines.Add('')
$lines.Add('## Files without a controller type-name match')
foreach ($p in $orphan) { $lines.Add(('- {0}' -f $p)) }
[IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding($true)))
Write-Host ('Report: {0}; result={1}; missing={2}; duplicate classes={3}; unmatched={4}' -f $report,$ok,$diff.Missing.Count,$duplicates.Count,$orphan.Count)
if (-not $ok) { exit 1 }
