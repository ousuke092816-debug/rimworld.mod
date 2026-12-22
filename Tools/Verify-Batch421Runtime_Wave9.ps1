$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$outDir = Join-Path $root 'work\codex-sprint-20261218-wave9'
$report = Join-Path $outDir '421b-Verification.md'
$buildDir = Join-Path $root 'work\build-codex-w9\b-421b'
$target = Join-Path $root 'Source\World\RimWorld17BorderSkirmishRuntimeBridge.cs'
New-Item -ItemType Directory -Force -Path $outDir,$buildDir | Out-Null
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 421b verification')
$lines.Add(('UTC: ' + [DateTime]::UtcNow.ToString('o')))
$lines.Add(('Source SHA256: ' + (Get-FileHash $target -Algorithm SHA256).Hash))
$lines.Add('## Dedicated build')
$build = Join-Path $root 'Build\Build-1.7.ps1'
$output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $buildDir 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
if ($code -ne 0 -and ($output -match '(?i)sharing violation|being used by another process|used by another process')) {
    Start-Sleep -Seconds 3
    $output += 'Retry after sharing violation:'
    $output += @(& powershell -NoProfile -ExecutionPolicy Bypass -File $build -WithWorld -WithColony -OutputDir $buildDir 2>&1 | ForEach-Object { $_.ToString() })
    $code = $LASTEXITCODE
}
$lines.Add(('Exit: {0}; diagnostics containing warning/error: {1}' -f $code, @($output | Where-Object { $_ -match '(?i)\b(warning|error)\s+CS\d+' }).Count))
$lines.Add('```text')
foreach ($line in $output) { $lines.Add($line) }
$lines.Add('```')
$text = [IO.File]::ReadAllText($target)
$lines.Add('## Target source checks')
foreach ($item in @(@('System.Xml.Linq','System\.Xml\.Linq'), @('Anomaly','(?i)anomaly'), @('DLC runtime API candidates','\b(ModsConfig|DLCDef|RoyaltyUtility|IdeologyUtility|BiotechUtility|OdysseyUtility)\b'), @('post-C#5 syntax candidates','\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b'))) {
    $n = [regex]::Matches($text, $item[1]).Count
    $lines.Add(('- {0}: {1} matches (text scan).' -f $item[0], $n))
}
$keys = @([regex]::Matches($text, 'Scribe_\w+\.Look\s*\([^\r\n]*?,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$dupes = @($keys | Group-Object | Where-Object Count -gt 1)
$lines.Add(('- Scribe literal keys in target: {0}; duplicate keys within target: {1}.' -f ($keys -join ', '), $dupes.Count))
foreach ($key in $keys) {
    $hits = @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -Recurse | Select-String -SimpleMatch ('"' + $key + '"'))
    $lines.Add(('- Literal key {0}: {1} source line(s) across Source.' -f $key, $hits.Count))
}
$lines.Add(('- Null guard markers: Find.World={0}; model arguments={1}; unconfigured state={2}.' -f ($text -match 'Find\.World == null'), ($text -match 'conflict == null' -and $text -match 'economic == null'), ($text -match 'skirmish == null \|\| economy == null')))
$lines.Add('- Simplified Chinese: target contains no CJK characters: ' + (-not [regex]::IsMatch($text, '[\u3400-\u9fff]')) + '. This is not a linguistic audit of other files.')
$lines.Add('## Compile-time DLL contract probe')
$lines.Add('Assembly references (reflection-only metadata):')
$directionViolations = 0
foreach ($name in @('Core','World','Colony')) {
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $buildDir ('Inheritance.' + $name + '.dll')))
    $names = @($assembly.GetReferencedAssemblies() | ForEach-Object { $_.Name })
    $forbidden = switch ($name) { 'Core' { @('Inheritance.World','Inheritance.Colony') } 'World' { @('Inheritance.Colony') } 'Colony' { @('Inheritance.World') } }
    $bad = @($names | Where-Object { $forbidden -contains $_ })
    $directionViolations += $bad.Count
    $lines.Add(('- {0}: {1}; forbidden references: {2}' -f $name, ($names -join ', '), $bad.Count))
}
$probe = Join-Path $outDir '421b-contract-probe.cs'
@'
using Inheritance.World;
public static class ContractProbe {
    public static void Check(RimWorld17BorderSkirmishRuntimeBridge b, InterFactionBorderSkirmishResolverModel s, SphereEconomicInflationAndTaxModel e) {
        b.SetSnapshots("", ""); b.AdvanceRound(); b.ExposeData();
        RimWorld17BorderSkirmishRuntimeBridge.ValidatePair(s, e);
        SphereEconomicInflationAndTaxModel x = RimWorld17BorderSkirmishRuntimeBridge.Synchronize(s, s, e);
        if (x == null || b.Skirmish == null || b.Economy == null || RimWorld17BorderSkirmishRuntimeBridge.Current == null) return;
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$buildText = [IO.File]::ReadAllText($build)
$section = [regex]::Match($buildText, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
$refs = @([regex]::Matches($section, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
$refs += '/reference:' + (Join-Path $buildDir 'Inheritance.World.dll')
$refs += '/reference:' + (Join-Path $buildDir 'Inheritance.Core.dll')
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + (Join-Path $outDir '421b-contract-probe.dll'))) + $refs + @($probe)
$diag = @(& $compiler @args 2>&1 | ForEach-Object { $_.ToString() })
$probeCode = $LASTEXITCODE
$lines.Add(('- Exit {0}; diagnostics {1}. Probe compiles against built World DLL and resolves public type, methods, properties and model parameter/return types.' -f $probeCode, $diag.Count))
foreach ($d in $diag) { $lines.Add(('- ' + $d)) }
$lines.Add('## Limits')
$lines.Add('- The product build uses /langversion:5, but does not set /warnaserror+; zero emitted compiler warnings were observed. The probe uses /warnaserror+.')
$lines.Add('- Source scans are bounded heuristics, not proof of all syntax, DLC guards, null paths, Scribe scopes or language. Assembly reference checks cover direct DLL dependencies. Model internals and transitive calls require separate review.')
$lines.Add('- No game execution, 0-DLC runtime, save/load, 1.7.5037 compatibility, or independent Tier 1 review was performed. No runtime PASS is claimed.')
$lines.Add('- get_usage_limits tool unavailable; start/end observations missing.')
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ('Report: ' + $report)
if ($code -ne 0 -or $probeCode -ne 0 -or $directionViolations -ne 0) { exit 1 }
