$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\395b-Verification.md'
$buildDir = Join-Path $root 'work\build-codex-w9\b-395b'
$source = Join-Path $root 'Source\World\RimWorld17Incident_WhitecrownCouncilEnvoy.cs'
$model = Join-Path $root 'Source\World\DiplomaticMediation15PairModel.cs'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 395b verification')
$lines.Add('')
$lines.Add('Scope: target runtime source and the connected mediation model; static checks are not a game execution or a proof of all possible inputs.')
$failed = $false
function Record([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:failed = $true }
    $status = if ($ok) { 'PASS' } else { 'FAIL' }
    $script:lines.Add(('- {0}: {1} - {2}' -f $status, $name, $detail))
}
try {
    $s = [IO.File]::ReadAllText($source)
    $m = [IO.File]::ReadAllText($model)
    $text = $s + "`n" + $m
    $buildScript = Join-Path $root 'Build\Build-1.7.ps1'
    $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $buildDir 2>&1 | ForEach-Object { "$_" })
    $exit = $LASTEXITCODE
    if ($exit -ne 0 -and (($log -join "`n") -match '(?i)being used by another process|sharing violation|used by another process')) {
        Start-Sleep -Seconds 3
        $log = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $buildDir 2>&1 | ForEach-Object { "$_" })
        $exit = $LASTEXITCODE
    }
    $lines.Add('')
    Record 'Dedicated build' ($exit -eq 0 -and (($log -join "`n") -notmatch '(?i)\b(warning|error)\s+(CS\d+|:)')) ('exit=' + $exit + '; compiler diagnostics inspected; ' + (($log | Select-Object -First 1)))
    $bs = [IO.File]::ReadAllText($buildScript)
    Record 'C# 5 build option' ($bs.Contains('/langversion:5')) 'The build uses /langversion:5. It does not enable /warnaserror+; observed compiler warnings were zero.'
    $forbidden = [regex]::Matches($text, '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bValueTuple\b')
    Record 'Forbidden syntax scan' ($forbidden.Count -eq 0) ("matches=" + $forbidden.Count + '; tuple syntax is checked by the C# 5 compiler')
    Record 'System.Xml.Linq / Anomaly in scoped source' ($text -notmatch 'System\.Xml\.Linq|Anomaly') 'Literal scan; unsupported DLC names rejected through model allowlist.'
    Record 'XML reader hardening' ($m -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $m -match 'XmlResolver\s*=\s*null') 'Model reader settings checked.'
    $keys = [regex]::Matches($s, 'Scribe_\w+\.Look\s*\([^;]*?"([^"\r\n]+)"') | ForEach-Object { $_.Groups[1].Value }
    $dup = @($keys | Group-Object | Where-Object Count -gt 1)
    Record 'Scribe keys within target source' ($keys.Count -eq 1 -and $dup.Count -eq 0) ("keys=" + $keys.Count + '; duplicate groups=' + $dup.Count)
    Record 'Null guard evidence' ($s -match 'parms == null' -and $s -match 'Find.World == null' -and $s -match 'state == null' -and $s -match 'model == null') 'Selected guards present; no exhaustive null-path execution.'
    Record 'DLC API static review' ($s -notmatch 'ModsConfig|Royalty|Ideology|Biotech|Odyssey|Anomaly') 'No named DLC API in target source; base-game runtime has not been executed.'
    Record 'Model connection in source' ($s -match 'DiplomaticMediation15PairModel\.FromXml' -and $s -match 'model\.ToXml' -and $s -match 'current\.Mediate' -and $s -match 'CalculateMediation') 'Constructor, XML and Mediate calls compiled in World build.'
    $dll = Join-Path $buildDir 'Inheritance.World.dll'
    $bytes = [IO.File]::ReadAllBytes($dll)
    $metadata = [Text.Encoding]::UTF8.GetString($bytes)
    foreach ($symbol in @('RimWorld17Incident_WhitecrownCouncilEnvoy','WhitecrownCouncilEnvoyState','CalculateMediation','ReadModel','StoreModel','DiplomaticMediation15PairModel')) {
        Record ('DLL metadata name ' + $symbol) ($metadata.Contains($symbol)) 'Name found in compiled assembly metadata; visibility/signature not independently resolved.'
    }
    $lines.Add('')
    $lines.Add('Not established: full simplified-Chinese language detection, repository-wide dependency direction, exhaustive DLC API and null safety, reflected public signatures, or runtime behavior. IncidentDef registration and treaty-controller integration were already reported absent in 395a. No native game or save/reload test was performed.')
    $lines.Add('Overall: INCOMPLETE. The checks above do not establish every requested contract.')
    $failed = $true
    $lines.Add('Usage limits: get_usage_limits unavailable in this session; start/end observations missing.')
    $lines.Add('')
    $lines.Add('Build output:')
    $lines.Add('```text')
    foreach ($line in $log) { $lines.Add($line) }
    $lines.Add('```')
} catch {
    $failed = $true
    $lines.Add('FAIL: verification exception: ' + $_.Exception.ToString())
}
[IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
[IO.File]::WriteAllLines($out, $lines.ToArray(), (New-Object Text.UTF8Encoding($false)))
Write-Output "Report: $out"
if ($failed) { exit 1 }
