$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$html = [IO.File]::ReadAllText((Join-Path $root 'Tools/UiPreview/index.html'))
$section = [regex]::Match($html, '(?s)const SCREENS\s*=\s*\[(.*?)\];')
if (-not $section.Success) { throw 'SCREENS definition not found' }
$entries = [regex]::Matches($section.Groups[1].Value, "\{\s*id:\s*'([^']+)'[^}]*?file:\s*'([^']+)'[^}]*?size:\s*'([^']+)'\s*\}")
if ($entries.Count -lt 15) { throw "Expected at least 15 screens, found $($entries.Count)" }
$failed = 0
for ($i=0; $i -lt 15; $i++) {
    $entry = $entries[$i]; $id = $entry.Groups[1].Value; $size = $entry.Groups[3].Value
    $paths = @($entry.Groups[2].Value -split ' / ')
    $firstDir = Split-Path $paths[0] -Parent
    foreach ($part in $paths) {
        $rel = $part
        if ($part -notmatch '/') { $rel = "$firstDir/RimWorld17$part" }
        $path = Join-Path $root $rel
        if (-not (Test-Path -LiteralPath $path)) { Write-Host "FAIL $id missing $rel"; $failed++; continue }
        $source = [IO.File]::ReadAllText($path)
        $classes = [regex]::Matches($source, 'class\s+(RimWorld17\w+)\s*:\s*Window\b')
        if ($classes.Count -ne 1) { Write-Host "FAIL $id $rel window class count=$($classes.Count)"; $failed++; continue }
        $tail = $source.Substring($classes[0].Index)
        $m = [regex]::Match($tail, '(?s)InitialSize\s*\{.{0,250}?return\s+new\s+Vector2\(\s*(\d+)f?\s*,\s*(\d+)f?\s*\)')
        if (-not $m.Success) {
            $resolved = [regex]::Replace($tail, '(?s)InitialSize\s*\{.{0,250}?return\s+new\s+Vector2\(\s*(\w+)\s*,\s*(\w+)\s*\)', { param($v) $a=[regex]::Match($tail, ('const\s+float\s+' + [regex]::Escape($v.Groups[1].Value) + '\s*=\s*(\d+)f?')); $b=[regex]::Match($tail, ('const\s+float\s+' + [regex]::Escape($v.Groups[2].Value) + '\s*=\s*(\d+)f?')); if ($a.Success -and $b.Success) { 'InitialSize { return new Vector2(' + $a.Groups[1].Value + ', ' + $b.Groups[1].Value + ')' } else { $v.Value } });
            $m = [regex]::Match($resolved, '(?s)InitialSize\s*\{.{0,250}?return\s+new\s+Vector2\(\s*(\d+)f?\s*,\s*(\d+)f?\s*\)')
        }
        if (-not $m.Success) { Write-Host "FAIL $id $($classes[0].Groups[1].Value) InitialSize not recognized"; $failed++; continue }
        $actual = "$($m.Groups[1].Value) x $($m.Groups[2].Value)"
        $expected = $size -replace '\s*[×x]\s*', ' x '
        if ($actual -eq $expected) { Write-Host "PASS $id $($classes[0].Groups[1].Value) $actual" }
        else { Write-Host "FAIL $id $($classes[0].Groups[1].Value) preview=$expected source=$actual"; $failed++ }
    }
}
Write-Host "RESULT screens=15 failures=$failed; tab structure is not checked by this test"
if ($failed -gt 0) { exit 1 }


