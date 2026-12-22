$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-terra-wave12\531a-All29UiLayoutOverflowAudit.md'
$files = @(Get-ChildItem (Join-Path $root 'Source\Core'),(Join-Path $root 'Source\World'),(Join-Path $root 'Source\Colony') -Recurse -Filter '*.cs' | Sort-Object FullName)
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Wave 12 / 531a: static UI layout audit')
$report.Add('')
$report.Add('Static candidate inventory, not a rendering or font measurement test. 1280x720 divided by UI scale gives logical viewports 1280x720, 1024x576, and 853.33x480. A window larger than a viewport is a risk before engine clamping; actual clamping, margins, scrolling, state, font and translations require runtime verification. Fixed rectangle intersections do not establish simultaneous visibility. Dynamic rectangles are unresolved, not clear. Literal lengths do not establish overflow.')
$report.Add('')
$report.Add('Scope: all directly declared Window subclasses in Source/Core, Source/World, Source/Colony, including both dashboards; the 29 features do not map one-to-one to Window subclasses. Each class is listed independently. Files read as UTF-8. No game started.')
$report.Add('')
$count=0
foreach($file in $files) {
  $lines = [IO.File]::ReadAllLines($file.FullName, [Text.Encoding]::UTF8)
  for($i=0;$i -lt $lines.Length;$i++) {
    if($lines[$i] -notmatch '\bclass\s+(\w+)\s*:\s*Window\b') { continue }
    $name=$Matches[1]; $count++; $start=$i; $end=$lines.Length-1
    for($j=$i+1;$j -lt $lines.Length;$j++) { if($lines[$j] -match '\bclass\s+\w+\s*:\s*Window\b') { $end=$j-1; break } }
    $path=$file.FullName.Substring($root.Length+1).Replace('\','/')
    $report.Add("## $name ($path`:$($start+1))")
    $size='unresolved'; $sizeLine=0
    for($j=$start;$j -le $end;$j++) { if($lines[$j] -match '\bInitialSize\b') { $sizeLine=$j+1; $slice=($lines[$j..([Math]::Min($end,$j+12))] -join ' '); if($slice -match 'new\s+Vector2\s*\(\s*(\d+(?:\.\d+)?)[fF]?\s*,\s*(\d+(?:\.\d+)?)[fF]?\s*\)') { $w=[double]::Parse($Matches[1],[Globalization.CultureInfo]::InvariantCulture); $h=[double]::Parse($Matches[2],[Globalization.CultureInfo]::InvariantCulture); $size="$w x $h" }; break } }
    $report.Add("- InitialSize: $size (line $sizeLine; 0 means no override found).")
    if($size -ne 'unresolved') { foreach($scale in @(1.0,1.25,1.5)) { $vw=1280/$scale; $vh=720/$scale; $risk=if($w -gt $vw -or $h -gt $vh){'P1: exceeds logical viewport'}else{'P3: fits nominal viewport; content unresolved'}; $report.Add(('- {0}x: {1} (viewport {2:N2} x {3:N2}).' -f $scale,$risk,$vw,$vh)) } } else { $report.Add('- P1: size unresolved; inspect inherited or computed size at all three scales.') }
    $buttons=New-Object 'System.Collections.Generic.List[object]'; $dynamic=0
    for($j=$start;$j -le $end;$j++) { if($lines[$j] -notmatch 'Widgets\.ButtonText\s*\(') { continue }; $line=$lines[$j].Trim(); $n=$j+1
      if($line -match 'new\s+Rect\s*\(\s*(-?\d+(?:\.\d+)?)[fF]?\s*,\s*(-?\d+(?:\.\d+)?)[fF]?\s*,\s*(\d+(?:\.\d+)?)[fF]?\s*,\s*(\d+(?:\.\d+)?)[fF]?\s*\)') { $buttons.Add([pscustomobject]@{X=[double]$Matches[1];Y=[double]$Matches[2];W=[double]$Matches[3];H=[double]$Matches[4];Line=$n}) } else { $dynamic++; $report.Add("- P2 unresolved button rectangle: line $n; inspect coordinate expressions, branch and scroll context.") }
      $strings=[regex]::Matches($line,'"([^"\\]|\\.)*"'); foreach($s in $strings) { if($s.Value.Length -ge 22) { $escaped=$s.Value.Replace('|','\|').Replace('`',''); $report.Add("- P2 long literal candidate, line $n ($($s.Value.Length-2) characters): ``$escaped``; compare actual font width and available rectangle.") } }
    }
    $overlaps=0
    for($a=0;$a -lt $buttons.Count;$a++) { for($b=$a+1;$b -lt $buttons.Count;$b++) { $x=$buttons[$a];$y=$buttons[$b]; if($x.X -lt $y.X+$y.W -and $y.X -lt $x.X+$x.W -and $x.Y -lt $y.Y+$y.H -and $y.Y -lt $x.Y+$x.H) { $overlaps++; $report.Add("- P2 fixed rectangle intersection: lines $($x.Line) and $($y.Line); verify same coordinate space and simultaneous visibility.") } } }
    $report.Add("- Fixed button rectangles: $($buttons.Count); unresolved button rectangles: $dynamic; fixed intersection pairs: $overlaps. Other controls, multiline calls and computed text need manual review.")
    $report.Add('')
  }
}
$report.Insert(2,"Window subclasses discovered: $count. Source scan uses line patterns; nested classes, inherited windows and multiline calls may need manual review.")
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $out) | Out-Null
[IO.File]::WriteAllLines($out,$report,(New-Object Text.UTF8Encoding($false)))
Write-Output "Wrote $out; windows=$count; lines=$($report.Count)"
