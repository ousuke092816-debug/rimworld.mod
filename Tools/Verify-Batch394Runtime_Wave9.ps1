param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261218-wave9'
$out = Join-Path $root 'work\build-codex-w9\b-394b'
$report = Join-Path $work '394b-Verification.md'
$source = Join-Path $root 'Source\World\RimWorld17Incident_ForgeMasterworkTrial.cs'
$model = Join-Path $root 'Source\World\CulturalQuestEconomyModel.cs'
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Path $work,$out -Force | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$failed = $false
function Record($name, $pass, $detail) {
    if (-not $pass) { $script:failed = $true }
    $status = if ($pass) { 'PASS' } else { 'FAIL' }
    $script:lines.Add("- **$status** ${name}: $detail")
}
$lines.Add('# Batch 394b verification')
$lines.Add('')
$lines.Add('Scope: incident source and its pure model unless otherwise stated. Static pattern checks are not exhaustive semantic analysis.')
$s = [IO.File]::ReadAllText($source)
$m = [IO.File]::ReadAllText($model)
$forbidden = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:System\.)?ValueTuple\b'
Record 'C# post-5 syntax patterns' (-not [regex]::IsMatch($s,$forbidden)) 'Target source; tuple syntax is also constrained by the C# 5 compiler.'
Record 'System.Xml.Linq' (-not [regex]::IsMatch($s,'System\.Xml\.Linq')) 'Target source: 0 matches.'
Record 'Anomaly API references' (-not [regex]::IsMatch($s,'Anomaly','IgnoreCase')) 'Target source: 0 matches; rejection tested via source whitelist only.'
Record 'Chinese characters' (-not [regex]::IsMatch($s,'[\u4e00-\u9fff]')) 'Target source has no CJK ideographs; this is not a project-wide language audit.'
$scribe = [regex]::Matches($s,'\bScribe_\w+\s*\.\s*\w+\s*\(').Count
Record 'Scribe keys' ($scribe -eq 0) "Target source has $scribe Scribe calls; duplicate keys are therefore absent in this class."
$dlc = [regex]::Matches($s,'\b(?:ModsConfig|Royalty|Ideology|Biotech|Odyssey)\s*\.').Count
Record 'DLC API static scan' ($dlc -eq 0) "$dlc direct known DLC API patterns; transitive calls and live Base execution not verified."
Record 'Null guards' ($s.Contains('parms == null') -and $s.Contains('map == null') -and $s.Contains('material == null') -and $s.Contains('bonus == null') -and $s.Contains('pawn != null')) 'Representative guards present; FreeColonistsSpawned, ThingMaker result, and external APIs are not proven non-null.'
Record 'XML reader settings' ($m.Contains('DtdProcessing.Prohibit') -and $m.Contains('settings.XmlResolver = null')) 'Pure model source settings checked.'
$violations = @()
foreach ($rule in @(@('Core','Inheritance\.(World|Colony)'),@('World','Inheritance\.Colony'),@('Colony','Inheritance\.World'))) {
    $files = Get-ChildItem (Join-Path $root ('Source\' + $rule[0])) -Filter '*.cs' -File
    foreach ($file in $files) { if (Select-String -LiteralPath $file.FullName -Pattern $rule[1] -Quiet) { $violations += $file.FullName } }
}
$lines.Add(('- INFO source text scan: {0} files mention a forbidden namespace; includes strings and comments, so not classified as violations.' -f $violations.Count))
$harness = Join-Path $work '394b-PureModelProbe.cs'
@'
using System;
using Inheritance.World;
class Probe {
    static int Main() {
        CulturalEconomyQuest q = CulturalQuestEconomyModel.Find("INH_Quest_Forge");
        if (q == null || q.Id != "INH_Quest_Forge" || q.RequiredItem != "Steel" || q.BonusItem != "ComponentIndustrial") return 1;
        try { CulturalQuestEconomyModel.Find("Anomaly"); return 2; } catch (ArgumentException) { }
        Console.WriteLine(q.Id + " " + q.RequiredItem + " " + q.RequiredCount + " " + q.BonusItem + " " + q.BonusCount);
        return 0;
    }
}
'@ | Set-Content -LiteralPath $harness -Encoding UTF8
$exe = Join-Path $work '394b-PureModelProbe.exe'
$prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
$diag = @(& $compiler /nologo /langversion:5 /warnaserror+ /reference:System.Xml.dll ("/out:" + $exe) $model $harness 2>&1 | ForEach-Object { $_.ToString() }); $rc = $LASTEXITCODE
$ErrorActionPreference = $prev
$probe = @(); $prc = -1
if ($rc -eq 0) {
    try {
        $probeAssembly = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe))
        $prc = [int]$probeAssembly.EntryPoint.Invoke($null, $null)
        $probe = @('Probe executed in the PowerShell CLR.')
    } catch { $probe = @($_.ToString()) }
}
Record 'Pure model lookup and rejection' ($rc -eq 0 -and $prc -eq 0) ("compile=$rc run=$prc; " + (($diag + $probe) -join ' '))
$buildScript = Join-Path $root 'Build\Build-1.7.ps1'
$prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
$build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() }); $rc = $LASTEXITCODE
if ($rc -ne 0 -and (($build -join ' ') -match 'being used by another process|sharing violation|used by another process')) { Start-Sleep -Seconds 3; $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() }); $rc = $LASTEXITCODE }
$ErrorActionPreference = $prev
$build | Set-Content -LiteralPath (Join-Path $work '394b-build.log') -Encoding UTF8
Record 'Dedicated three DLL C# 5 build' ($rc -eq 0 -and (($build -join "`n") -notmatch '(?i)\b(?:warning|error)\s+CS\d+')) ("exit=$rc; diagnostics inspected; full output: 394b-build.log. Build script does not use /warnaserror+; zero compiler warnings observed is equivalent for this run.")
if ($rc -eq 0) {
    $dll = Join-Path $out 'Inheritance.World.dll'
    foreach ($assemblyRule in @(@('Core',@('Inheritance.World','Inheritance.Colony')),@('World',@('Inheritance.Colony')),@('Colony',@('Inheritance.World')))) {
        $assemblyPath = Join-Path $out ('Inheritance.' + $assemblyRule[0] + '.dll')
        $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($assemblyPath)
        $refs = @($assembly.GetReferencedAssemblies() | ForEach-Object Name)
        $bad = @($refs | Where-Object { $assemblyRule[1] -contains $_ })
        Record ($assemblyRule[0] + ' assembly dependency direction') ($bad.Count -eq 0) ('Forbidden assembly references: ' + $bad.Count + '; references: ' + ($refs -join ', '))
    }
    $bytes = [IO.File]::ReadAllBytes($dll)
    $ascii = [Text.Encoding]::ASCII.GetString($bytes)
    $names = @('RimWorld17Incident_ForgeMasterworkTrial','TrialDefinition','StackSize','ValidateDlc','CulturalQuestEconomyModel')
    $missing = @($names | Where-Object { -not $ascii.Contains($_) })
    Record 'DLL metadata name presence (limited)' ($missing.Count -eq 0) ('Binary name strings present; public visibility and method ownership are not established by this check. Missing: ' + ($missing -join ', '))
}
$lines.Add('')
$lines.Add('Not established: method ownership/public visibility in the compiled assembly, full IL call-target inspection, actual RimWorld incident execution, live 0-DLC operation, save compatibility, and 1.7.5037 compatibility. ReflectionOnly type loading is incompatible with the installed .NET 10 game core on Windows PowerShell. No formal runtime PASS is claimed.')
$lines.Add('Usage limits: get_usage_limits tool unavailable; no usage observation was inferred.')
$lines | Set-Content -LiteralPath $report -Encoding UTF8
$lines | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
exit 2 # Incomplete runtime and metadata verification, not a full PASS.
