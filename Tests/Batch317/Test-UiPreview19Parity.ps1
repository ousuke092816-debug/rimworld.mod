[CmdletBinding()]
param([string]$Root)

$ErrorActionPreference = 'Stop'
if (-not $Root) { $Root = Join-Path $PSScriptRoot '../..' }
$Root = (Resolve-Path -LiteralPath $Root).Path
$html = [IO.File]::ReadAllText((Join-Path $Root 'Tools/UiPreview/index.html'))
$catalog = [regex]::Match($html, '(?s)const SCREENS\s*=\s*\[(.*?)\];')
if (-not $catalog.Success) { throw 'SCREENS catalog missing' }
$entries = [regex]::Matches($catalog.Groups[1].Value, "(?s)\{\s*id:\s*'([^']+)'[^{}]*?file:\s*'([^']+)'[^{}]*?size:\s*'([^']+)'\s*\}")
$failures = New-Object 'System.Collections.Generic.List[string]'
if ($entries.Count -ne 19) { $failures.Add("Expected 19 catalog entries, found $($entries.Count)") }
$ids = @{}
$sources = Get-ChildItem (Join-Path $Root 'Source') -Recurse -Filter 'RimWorld17*.cs' -File
$launchers = foreach ($source in $sources) { [IO.File]::ReadAllText($source.FullName) }
$launcherText = $launchers -join "`n"
foreach ($entry in $entries) {
    $id = $entry.Groups[1].Value
    if ($ids.ContainsKey($id)) { $failures.Add("${id}: duplicate ID") }
    $ids[$id] = $true
    if ($html -notmatch ("case\s+'" + [regex]::Escape($id) + "'\s*:\s*html\s*\+=\s*\w+\(\)")) { $failures.Add("${id}: renderer dispatch missing") }
    $size = [regex]::Match($entry.Groups[3].Value, '^\s*(\d+)\s*' + [char]0x00d7 + '\s*(\d+)\s*$')
    if (-not $size.Success) { $failures.Add("${id}: invalid preview size"); continue }
    $paths = $entry.Groups[2].Value -split '\s+/\s+'
    foreach ($path in $paths) {
        if ($path -notmatch '/') { $path = 'Source/World/RimWorld17' + $path }
        $full = Join-Path $Root $path
        if (-not (Test-Path -LiteralPath $full -PathType Leaf)) { $failures.Add("${id}: missing source $path"); continue }
        $cs = [IO.File]::ReadAllText($full)
        $class = [regex]::Match($cs, 'class\s+(RimWorld17\w+Window)\s*:\s*Window\b')
        if (-not $class.Success) { $failures.Add("${id}: window class missing in $path"); continue }
        $window = $cs.Substring($class.Index)
        $actual = [regex]::Match($window, '(?s)InitialSize\s*\{\s*get\s*\{\s*return\s+new\s+Vector2\(\s*(\d+)f?\s*,\s*(\d+)f?\s*\)')
        if (-not $actual.Success -and $window -match 'new\s+Vector2\(WindowWidth,\s*WindowHeight\)') {
            $w = [regex]::Match($window, 'const\s+float\s+WindowWidth\s*=\s*(\d+)f')
            $h = [regex]::Match($window, 'const\s+float\s+WindowHeight\s*=\s*(\d+)f')
            if ($w.Success -and $h.Success) { $actual = [regex]::Match(($w.Groups[1].Value + ',' + $h.Groups[1].Value), '(\d+),(\d+)') }
        }
        if (-not $actual.Success) { $failures.Add("${id}: cannot determine InitialSize in $path") }
        elseif ($actual.Groups[1].Value -ne $size.Groups[1].Value -or $actual.Groups[2].Value -ne $size.Groups[2].Value) { $failures.Add("${id}: preview $($entry.Groups[3].Value), $($class.Groups[1].Value) $($actual.Groups[1].Value) x $($actual.Groups[2].Value)") }
        if ($id -notin @('world_hub','delegated_hub')) {
            $name = [regex]::Escape($class.Groups[1].Value)
            if ($launcherText -notmatch ('(?s)Widgets\.ButtonText\s*\(.{0,1000}?Find\.WindowStack\.Add\s*\(\s*new\s+' + $name + '\s*\(')) { $failures.Add("${id}: button-to-window launch not found for $($class.Groups[1].Value)") }
            if ($html -notmatch 'selectScreen\(''\$\{s\.id\}''\)') { $failures.Add("${id}: catalog navigation button template missing") }
        }
    }
    Write-Output "CHECKED $id"
}
if ($failures.Count) { $failures | ForEach-Object { Write-Output "FAIL $_" }; Write-Output "FAILURES $($failures.Count)"; exit 1 }
Write-Output 'PASS 19 catalog entries: static source, size and launch checks'
