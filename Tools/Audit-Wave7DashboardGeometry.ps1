$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work/codex-sprint-20261218-wave7/314a-DashboardGeometryAudit.md'
$files = @('Source/World/RimWorld17WorldDashboardWindow.cs','Source/Colony/RimWorld17DelegatedDashboardWindow.cs')
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Wave 7 Batch 314a: Dashboard geometry audit')
$out.Add('')
$out.Add('Static source audit; initial outer window widths 920/900. Runtime inRect width and UI scale are not assumed. A listed expression is not necessarily a button. No game execution was performed.')
$out.Add('')
foreach ($file in $files) {
    $path = Join-Path $root $file
    $src = [IO.File]::ReadAllText($path)
    $out.Add("## $file")
    $out.Add(('SHA-256: ' + (Get-FileHash -Algorithm SHA256 $path).Hash))
    $matches = [regex]::Matches($src, 'new\s+Rect\s*\(')
    $out.Add("Rect expressions: $($matches.Count)")
    foreach ($m in $matches) {
        $depth = 1; $end = $m.Index + $m.Length
        while ($end -lt $src.Length -and $depth -gt 0) {
            if ($src[$end] -eq '(') { $depth++ }
            elseif ($src[$end] -eq ')') { $depth-- }
            $end++
        }
        if ($depth -ne 0) { throw "Unbalanced Rect in $file" }
        $line = ([regex]::Matches($src.Substring(0,$m.Index), "`n")).Count + 1
        $expr = ($src.Substring($m.Index, $end-$m.Index) -replace '\s+', ' ')
        $out.Add(('- L{0}: `{1}`' -f $line,$expr))
    }
    $out.Add('')
}
$out.Add('## Geometry findings')
$out.Add('The following source-specific arithmetic was manually reviewed for the recorded hashes; it is not recomputed automatically on future runs. Re-review after any source change.')
$out.Add('- World swarm fixed button rows: calculate each horizontal interval and compare within each row; their rightmost edge is 889 relative to area.x. Adjacent fixed buttons do not overlap. If inRect.width is below 889, these rows overflow the content area, even though 889 is below the outer window width 920.')
$src = [IO.File]::ReadAllText((Join-Path $root $files[0]))
$rows = @{}
foreach ($m in [regex]::Matches($src, 'ButtonText\(new Rect\(area\.x(?: \+ (\d+)f)?, area\.y(?: \+ (\d+)f)?, (\d+)f, (\d+)f\)')) {
    $x = if ($m.Groups[1].Success) {[int]$m.Groups[1].Value} else {0}
    $y = if ($m.Groups[2].Success) {[int]$m.Groups[2].Value} else {0}
    $w = [int]$m.Groups[3].Value; $h = [int]$m.Groups[4].Value
    if (!$rows.ContainsKey($y)) { $rows[$y] = @() }
    $rows[$y] += [pscustomobject]@{X=$x; Y=$y; W=$w; H=$h; Line=([regex]::Matches($src.Substring(0,$m.Index),"`n")).Count+1}
}
$all = @($rows.Values | ForEach-Object { $_ })
for ($i=0; $i -lt $all.Count; $i++) {
    for ($j=$i+1; $j -lt $all.Count; $j++) {
        $a=$all[$i]; $b=$all[$j]
        if ($a.X -lt ($b.X+$b.W) -and $b.X -lt ($a.X+$a.W) -and $a.Y -lt ($b.Y+$b.H) -and $b.Y -lt ($a.Y+$a.H)) { $out.Add("- OVERLAP fixed World buttons L$($a.Line), L$($b.Line)") }
    }
}
$out.Add("- Fixed World area button expressions checked: $($all.Count). This subset excludes variable expressions and conditional context.")
$out.Add('- World nations: row buttons end at x=652; header buttons have minima x=220 and 426 and end at least at x=624. Cities action row ends at x=802. These exceed scroll content when its actual width is smaller. Scroll content width is max(1, area.width - 20).')
$out.Add('- Colony service row ends at x=825. Logistics row ends at max(812, width); when width < 812 it overflows. The planner button ends at x=390. These are content coordinates, not outer window coordinates.')
$out.Add('- Nations estimated height is 64 + 155 per row; maximum y increment is 142 per non-null row, plus at most 60 for fault header. Cities estimated height is 40 + 204 per row; maximum row increment is 146. Empty labels fit the fixed allowances. This checks the stated source formulas only.')
$out.Add('- DrawLines uses Text.CalcHeight for both measurement and drawing; runtime font, localization, clipping, screen bounds, conditional execution and actual inRect/window margin require in-game verification. Variable-expression pairs and cross-region overlaps are not exhaustively proven by this script; no all-clear is claimed.')
$out.Add('- Usage-limit tool unavailable in this session; start/end observations missing.')
[IO.Directory]::CreateDirectory((Split-Path $report)) | Out-Null
[IO.File]::WriteAllLines($report, $out, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "Report: $report; fixed World buttons: $($all.Count)"
