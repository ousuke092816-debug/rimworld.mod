param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261219-wave10'
$out = Join-Path $root 'work\build-codex-w10\b-480a'
$report = Join-Path $work '480a-Verify394_395_399Report.md'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 480a verification')
$lines.Add('')
$lines.Add('Scope: three World sources. Lexical checks ignore comments and literals; compilation checks actual semantic dependencies. This is not a runtime or DLC integration test.')
$failed = $false
function Record([string]$name,[bool]$pass,[string]$detail) {
    if (-not $pass) { $script:failed = $true }
    $status = if ($pass) { 'PASS' } else { 'FAIL' }
    $script:lines.Add(('- {0}: {1}: {2}' -f $status,$name,$detail))
}
# Match tokens in order; replace trivia and ordinary literals with spaces while retaining newlines.
$token = '(?s)//[^\r\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
function Mask([string]$text) {
    return [regex]::Replace($text,$token,[System.Text.RegularExpressions.MatchEvaluator]{ param($m) [regex]::Replace($m.Value,'[^\r\n]',' ') })
}
$fixtures = @('// ?? => Inheritance.Colony', 'var s = "?? => Inheritance.Colony";', 'var s = @"a "" => Inheritance.Colony";')
$fixturePass = $true
foreach ($fixture in $fixtures) { if ((Mask $fixture) -match '\?\?|=>|Inheritance\.Colony') { $fixturePass = $false } }
if ((Mask 'var x = a ?? b;') -notmatch '\?\?') { $fixturePass = $false }
Record 'Lexer regression' $fixturePass 'Comments, ordinary/verbatim strings masked; actual operator preserved.'
$files = @('RimWorld17Incident_ForgeMasterworkTrial.cs','RimWorld17Incident_WhitecrownCouncilEnvoy.cs','RimWorld17SwarmDoctrineWaveCoordinator.cs')
foreach ($name in $files) {
    $path = Join-Path $root ('Source\World\' + $name)
    $source = [IO.File]::ReadAllText($path)
    $code = Mask $source
    $bad = [regex]::Matches($code,'\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:System\s*\.\s*)?ValueTuple\b|\bSystem\s*\.\s*Xml\s*\.\s*Linq\b|\bInheritance\s*\.\s*Colony\b|\bAnomaly\b')
    # Dollar before a masked literal remains visible; C# compiler handles other syntax.
    $interpolation = $code -match '\$\s+'
    Record $name ($bad.Count -eq 0 -and -not $interpolation) ('SHA256=' + (Get-FileHash $path -Algorithm SHA256).Hash + '; forbidden code matches=' + $bad.Count + '; interpolation=' + $interpolation)
}
$buildScript = Join-Path $root 'Build\Build-1.7.ps1'
$prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
try {
    $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() }); $rc = $LASTEXITCODE
    if ($rc -ne 0 -and (($build -join ' ') -match 'being used by another process|sharing violation|used by another process')) {
        Start-Sleep -Seconds 3
        $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() }); $rc = $LASTEXITCODE
    }
} finally { $ErrorActionPreference = $prev }
$build | Set-Content -LiteralPath (Join-Path $work '480a-build.log') -Encoding UTF8
$warnings = [regex]::Matches(($build -join "`n"),'(?i)\bwarning\s+CS\d+').Count
Record 'Dedicated 3-DLL build' ($rc -eq 0 -and $warnings -eq 0) ("exit=$rc; warning diagnostics=$warnings; see 480a-build.log. Build script uses C# 5; it does not pass /warnaserror+.")
if ($rc -eq 0) {
    foreach ($rule in @(@('Core','Inheritance.World','Inheritance.Colony'),@('World','Inheritance.Colony'),@('Colony','Inheritance.World'))) {
        $dll = Join-Path $out ('Inheritance.' + $rule[0] + '.dll')
        $asm = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
        $refs = @($asm.GetReferencedAssemblies() | ForEach-Object Name)
        $badRefs = @($refs | Where-Object { $rule[1..($rule.Count-1)] -contains $_ })
        Record ($rule[0] + ' assembly dependencies') ($badRefs.Count -eq 0) ('Forbidden references: ' + ($badRefs -join ', '))
    }
} else { $lines.Add('- NOT VERIFIED: compiled assembly dependency directions, because the build did not complete.') }
$lines.Add('')
$lines.Add('Limitations: token checks are targeted, not a complete C# parser; C# 5 compilation is the syntax authority. No live game, 0-DLC runtime, Anomaly input rejection, XML reader behavior, or save compatibility was tested. Build may be affected by concurrent source edits. Usage limits tool unavailable; no usage values inferred.')
$lines | Set-Content -LiteralPath $report -Encoding UTF8
$lines | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
