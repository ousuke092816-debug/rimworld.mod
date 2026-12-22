param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-420b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$reportDir = Join-Path $root 'work\codex-sprint-20261218-wave9'
New-Item -ItemType Directory -Force -Path $reportDir, $OutputDir | Out-Null
$report = Join-Path $reportDir '420b-Verification.md'
$bridgePath = Join-Path $root 'Source\World\RimWorld17EmergencyAirDropRuntimeBridge.cs'
$modelPath = Join-Path $root 'Source\World\EmergencyReliefAirDropPlannerModel.cs'
$bridge = [IO.File]::ReadAllText($bridgePath)
$model = [IO.File]::ReadAllText($modelPath)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = $false
function Check([string]$name, [bool]$ok, [string]$detail) {
    if ($ok) { $status = 'PASS' } else { $status = 'FAIL'; $script:failed = $true }
    $script:results.Add("- ${status}: $name — $detail")
}
try {
    $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $OutputDir 2>&1 | ForEach-Object { $_.ToString() })
    $buildCode = $LASTEXITCODE
    if ($buildCode -ne 0 -and (($build -join "`n") -match '(?i)being used by another process|sharing violation')) {
        Start-Sleep -Seconds 3
        $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'Build\Build-1.7.ps1') -WithWorld -WithColony -OutputDir $OutputDir 2>&1 | ForEach-Object { $_.ToString() })
        $buildCode = $LASTEXITCODE
    }
    Check 'Dedicated build' ($buildCode -eq 0 -and (($build -join "`n") -notmatch '(?i)\b(warning|error)\s+CS\d+')) ('exit=' + $buildCode + '; C# 5; compiler diagnostics checked')
    $combined = $bridge + "`n" + $model
    Check 'System.Xml.Linq' ($combined -notmatch 'System\.Xml\.Linq') 'bridge and model: 0 textual references'
    Check 'Simplified Chinese' ($combined -notmatch '[^\x00-\x7F]') 'bridge and model contain only ASCII characters'
    Check 'XML reader hardening' ($model -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $model -match '\.XmlResolver\s*=\s*null') 'model reader settings'
    Check 'Anomaly rejection' ($bridge -match 'ludeon\.rimworld\.anomaly' -and $bridge -match 'Anomaly content is unsupported' -and $model -match 'd != "Royalty" && d != "Ideology" && d != "Biotech" && d != "Odyssey"') 'cargo package rejected; DLC list restricted to four names'
    $keys = @([regex]::Matches($bridge, 'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
    Check 'Scribe keys' ($keys.Count -eq 2 -and @($keys | Select-Object -Unique).Count -eq 2) ('bridge literals: ' + ($keys -join ', '))
    Check 'Null guards and batching' ($bridge -match 'destination == null' -and $bridge -match 'cargoDef == null' -and $bridge -match 'value == null' -and $bridge -match 'drop == null' -and $bridge -match 'Math\.Min\(remaining, 500\)' -and $bridge -match 'dispatched == null' -and $bridge -match 'snapshot == null') 'specific source guards found'
    Check 'DLC-specific calls' ($bridge -notmatch '\b(ModsConfig|Royalty|Ideology|Biotech|Odyssey)\b') 'no named DLC APIs in bridge; not a transitive runtime proof'
    $cs = @'
using System.Collections.Generic;
using Inheritance.World;
using Verse;
public static class Contract420 {
    public static void Verify(RimWorld17EmergencyAirDropRuntimeBridge b, EmergencyReliefAirDropPlannerModel m, EmergencyReliefAirDropPlannerModel.Drop d, Map map, ThingDef def) {
        RimWorld17EmergencyAirDropRuntimeBridge current = RimWorld17EmergencyAirDropRuntimeBridge.Current;
        b.SetModel(m); m = b.GetModel();
        m = RimWorld17EmergencyAirDropRuntimeBridge.CreateModel(new string[0], new EmergencyReliefAirDropPlannerModel.Drop[] { d });
        m = RimWorld17EmergencyAirDropRuntimeBridge.ValidateSnapshot(m.ToXml());
        decimal n = RimWorld17EmergencyAirDropRuntimeBridge.ExpectedDelivered(d);
        int size = RimWorld17EmergencyAirDropRuntimeBridge.NextBatchSize(501);
        bool sent = b.Dispatch("id", "city", map, def, size);
        if (current == b && sent && n == -1m) b.ExposeData();
    }
}
'@
    $consumer = Join-Path $reportDir '420b-contract.cs'
    [IO.File]::WriteAllText($consumer, $cs, (New-Object Text.UTF8Encoding($false)))
    $game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
    $refs = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','Assembly-CSharp.dll','UnityStubs.dll','netstandard.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')
    $refs += '/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')
    $compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $diag = @(& $compiler /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ('/out:' + (Join-Path $reportDir '420b-contract.dll')) $refs $consumer 2>&1 | ForEach-Object { $_.ToString() })
    Check 'DLL public contract and model linkage' ($LASTEXITCODE -eq 0 -and $diag.Count -eq 0) ('consumer compilation exit=' + $LASTEXITCODE + '; ' + ($diag -join ' '))
    $lines = @('# Batch 420b verification', '', 'Scope: bridge and pure model unless otherwise stated.', '') + $results.ToArray() + @('', '## Build output', '', '```text') + $build + @('```', '', '## Limits', '', '- Source-pattern checks are not a complete C# semantic analysis. The Anomaly strings above are rejection guards, not DLC API references.', '- Simplified Chinese cannot be reliably detected by a character blacklist; no linguistic certification is claimed.', '- Scribe uniqueness is scoped to the two literal keys in this bridge, not all save objects.', '- No RimWorld runtime, actual zero-DLC launch, save/reload, or 1.7.5037 execution was performed.', '- Build dependency direction is enforced by the separate compiler reference sets; the checks do not prove the absence of reflection-based dependencies.', '- Usage limits tool unavailable; no usage observation was fabricated.')
    [IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding($false)))
    $results | ForEach-Object { Write-Output $_ }
    if ($failed) { exit 1 }
} catch {
    [IO.File]::WriteAllText($report, "# Batch 420b verification`n`nFAIL: $($_.Exception.Message)`n", (New-Object Text.UTF8Encoding($false)))
    throw
}
