param()
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$resolutions = @(@(1280,720), @(1600,900), @(1920,1080))
$count = 0
$failures = 0
$seen = @{}
$pattern = 'public\s+(?:sealed\s+)?class\s+(RimWorld17\w*Window)\s*:\s*Window\b'
foreach ($file in Get-ChildItem (Join-Path $root 'Source') -Filter 'RimWorld17*.cs' -Recurse) {
    $text = [IO.File]::ReadAllText($file.FullName)
    foreach ($class in [regex]::Matches($text, $pattern)) {
        $name = $class.Groups[1].Value
        if ($seen.ContainsKey($name)) { throw "Duplicate window: $name" }
        $seen[$name] = $true
        $open = $text.IndexOf('{', $class.Index + $class.Length)
        if ($open -lt 0) { throw "Missing class body: $name" }
        # Fail closed if the class shape cannot be parsed; current window bodies
        # use balanced braces, including those inside strings and comments.
        $depth = 1
        $end = $open + 1
        while ($end -lt $text.Length -and $depth -gt 0) {
            if ($text[$end] -eq '{') { $depth++ }
            if ($text[$end] -eq '}') { $depth-- }
            $end++
        }
        if ($depth -ne 0) { throw "Unbalanced class body: $name" }
        $body = $text.Substring($open, $end - $open)
        $size = [regex]::Matches($body, 'override\s+Vector2\s+InitialSize\s*\{\s*get\s*\{\s*return\s+new\s+Vector2\s*\(\s*([^,]+)\s*,\s*([^\)]+)\s*\)\s*;\s*\}\s*\}')
        if ($size.Count -ne 1) { throw "Unsupported or missing InitialSize: $name" }
        $dimensions = @()
        foreach ($arg in @($size[0].Groups[1].Value.Trim(), $size[0].Groups[2].Value.Trim())) {
            $value = $arg
            if ($arg -match '^[A-Za-z_]\w*$') {
                $const = [regex]::Matches($body, ('\bconst\s+float\s+' + [regex]::Escape($arg) + '\s*=\s*([0-9]+(?:\.[0-9]+)?)[fF]?\s*;'))
                if ($const.Count -ne 1) { throw "Unsupported dimension $arg in $name" }
                $value = $const[0].Groups[1].Value
            }
            if ($value -notmatch '^([0-9]+(?:\.[0-9]+)?)[fF]?$') { throw "Unsupported dimension $value in $name" }
            $dimensions += [double]::Parse($Matches[1], [Globalization.CultureInfo]::InvariantCulture)
        }
        if ($dimensions[0] -le 0 -or $dimensions[1] -le 0) { throw "Nonpositive size: $name" }
        $count++
        foreach ($resolution in $resolutions) {
            $fits = $dimensions[0] -le $resolution[0] -and $dimensions[1] -le $resolution[1]
            if (-not $fits) { $failures++ }
            $status = if ($fits) { 'FIT' } else { 'OVERFLOW' }
            Write-Output ("{0} {1}x{2} @ {3}x{4}: {5}" -f $name,$dimensions[0],$dimensions[1],$resolution[0],$resolution[1],$status)
        }
    }
}
if ($count -eq 0) { throw 'No matching windows found' }
Write-Output ("TOTAL windows={0} checks={1} overflow={2}; static InitialSize, UI scale 1" -f $count,($count * $resolutions.Count),$failures)
if ($failures -gt 0) { exit 1 }
