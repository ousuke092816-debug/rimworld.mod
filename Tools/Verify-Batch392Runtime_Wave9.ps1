param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-392b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17Incident_StarmoundVigil.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\392b-Verification.md'
New-Item -ItemType Directory -Force -Path (Split-Path $report) | Out-Null
$lines = New-Object System.Collections.Generic.List[string]
$fail = $false
function Record([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:fail = $true }
    $status = if ($ok) { 'PASS' } else { 'FAIL' }
    $script:lines.Add(('- {0}: {1} — {2}' -f $status, $name, $detail))
}
$text = [IO.File]::ReadAllText($source)
$lines.Add('# Batch 392b verification')
$lines.Add('')
$lines.Add(('Target source SHA256: ' + (Get-FileHash $source -Algorithm SHA256).Hash))
$lines.Add('')
$forbidden = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bValueTuple\b'
Record 'forbidden syntax scan' (-not [regex]::IsMatch($text, $forbidden)) 'Target file; C# 5 compiler also checks language syntax.'
Record 'System.Xml.Linq' (-not $text.Contains('System.Xml.Linq')) 'Target file text.'
Record 'Anomaly references' (-not [regex]::IsMatch($text, 'Anomaly', 'IgnoreCase')) 'Target file text; model input rejection is a separate contract.'
Record 'non-ASCII text' (-not [regex]::IsMatch($text, '[^\x00-\x7F]')) 'Target file is ASCII; therefore contains no Chinese characters.'
$scribe = [regex]::Matches($text, 'Scribe_\w+\s*\.\s*\w+\s*\(').Count
Record 'Scribe calls' ($scribe -eq 0) ('Target file calls: ' + $scribe + '; no keys to duplicate locally.')
$dlc = [regex]::Matches($text, '(?i)ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly').Count
Record 'DLC API lexical scan' ($dlc -eq 0) ('Target file matching tokens: ' + $dlc + '; not a full semantic DLC audit.')
$guards = @('parms == null','map == null','map.listerThings == null','thing != null','thing.def != null','pawn != null','pawn.needs != null','Find.FactionManager == null','Find.ResearchManager != null','Find.LetterStack != null')
$missing = @($guards | Where-Object { -not $text.Contains($_) })
Record 'null guard anchors' ($missing.Count -eq 0) ('Missing anchors: ' + ($missing -join ', ') + '; presence does not prove all paths safe.')
$buildScript = Join-Path $root 'Build\Build-1.7.ps1'
$buildText = [IO.File]::ReadAllText($buildScript)
Record 'build dependency configuration' ($buildText.Contains("'/langversion:5'") -and $buildText.Contains('@(''/reference:'' + $coreDll)') -and $buildText.Contains("Invoke-CscBuild 'Core' `$coreDll @()")) 'Inspect build script for C# 5 and Core-only World/Colony references; Core has no extra project references.'
$old = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
$output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $OutputDir 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
if ($code -ne 0 -and ($output -join "`n") -match '(?i)being used by another process|sharing violation') {
    Start-Sleep -Seconds 3
    $output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $OutputDir 2>&1 | ForEach-Object { $_.ToString() })
    $code = $LASTEXITCODE
}
$ErrorActionPreference = $old
$diagnostics = @($output | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' })
Record 'dedicated build' ($code -eq 0 -and $diagnostics.Count -eq 0) ('exit=' + $code + '; C# warning/error diagnostics=' + $diagnostics.Count + '; zero diagnostics is equivalent to warnings-as-errors for this run.')
$dll = Join-Path $OutputDir 'Inheritance.World.dll'
if ($code -eq 0 -and (Test-Path $dll)) {
    $bytes = [IO.File]::ReadAllBytes($dll)
    $metadata = [Text.Encoding]::UTF8.GetString($bytes)
    foreach ($name in @('RimWorld17Incident_StarmoundVigil','IsVigilHour','CalculateEffect','CalculateResearchWork','InterCulturalFestivalEntry','InterCulturalFestivalDiplomacyRippleModel')) {
        Record ('DLL metadata string ' + $name) ($metadata.Contains($name)) 'String presence only; visibility and ownership not established by this check.'
    }
    $lines.Add(('World DLL SHA256: ' + (Get-FileHash $dll -Algorithm SHA256).Hash))
} else { Record 'DLL inspection' $false 'Build failed or output missing.' }
$lines.Add('')
$lines.Add('## Build output')
$lines.Add('```text')
foreach ($line in $output) { $lines.Add($line) }
$lines.Add('```')
$lines.Add('')
$lines.Add('## Limits')
$lines.Add('Static scans are limited to the target file and do not prove semantic dependency direction, universal null safety, Anomaly input rejection, or 0-DLC execution. No game launch, save/load, 1.7.5037 build, reflection-based API visibility inspection, or Tier 1 review was performed. Build compiler resolves source references, but string presence alone does not prove a particular IL call.')
$lines | Set-Content -LiteralPath $report -Encoding UTF8
Get-Content -LiteralPath $report -Encoding UTF8
if ($fail) { exit 1 }
