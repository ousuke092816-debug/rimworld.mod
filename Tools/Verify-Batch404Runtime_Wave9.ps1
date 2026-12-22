param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-404b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\404b-Verification.md'
$bridge = Join-Path $root 'Source\World\RimWorld17LiraPacingRuntimeBridge.cs'
$model = Join-Path $root 'Source\World\LiraNarrativeTensionPacingModel.cs'
$b = [IO.File]::ReadAllText($bridge)
$m = [IO.File]::ReadAllText($model)
$results = New-Object 'System.Collections.Generic.List[string]'
$failures = 0
function Check($name, [bool]$ok, $detail) {
    if ($ok) { $script:results.Add("- PASS: $name - $detail") } else { $script:results.Add("- FAIL: $name - $detail"); $script:failures++ }
}
$combined = $b + "`n" + $m
Check 'XML LINQ' ($combined -notmatch 'System\.Xml\.Linq') 'bridge and model source'
Check 'Anomaly references' ($combined -notmatch '(?i)anomaly') 'bridge and model source; unsupported DLC rejected by model allowlist'
Check 'DLC allowlist' ($m -match 'dlc != "Royalty" && dlc != "Ideology" && dlc != "Biotech" && dlc != "Odyssey"\) throw new ArgumentException') 'source inspection, including rejection of unsupported inputs'
Check 'XML reader security' ($m -match 'DtdProcessing\s*=\s*DtdProcessing\.Prohibit' -and $m -match 'XmlResolver\s*=\s*null') 'model source'
Check 'C# forbidden forms' ($combined -notmatch '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b') 'bridge and model; compiler also checks language version'
Check 'Simplified Chinese screening' ($combined -notmatch '[\u4e00-\u9fff]') 'no CJK ideographs in bridge or model; not a repository-wide language audit'
Check 'DLC API screening' ($b -notmatch '\b(ModsConfig|DLCDef|RoyaltyUtility|IdeologyUtility|BiotechUtility|OdysseyUtility)\b') 'bridge has no detected DLC API references; static screening only'
Check 'Null guards' ($b -match 'model == null' -and $b -match 'initial == null' -and $b -match 'Find\.World == null' -and $b -match 'Find\.TickManager == null' -and $b -match 'state == null') 'source inspection; no native execution'
$key = 'INH_LiraPace_State'
$occurrences = @(Get-ChildItem (Join-Path $root 'Source') -Filter '*.cs' -Recurse | Select-String -SimpleMatch ('"' + $key + '"'))
Check 'Scribe key uniqueness' ($occurrences.Count -eq 1) ("$key occurs " + $occurrences.Count + ' time(s) in Source/*.cs; other keys not audited')
$dirs = @{ Core = 'Inheritance\.(World|Colony)'; Colony = 'Inheritance\.World'; World = 'Inheritance\.Colony' }
foreach ($dir in $dirs.Keys) {
    $hits = @(Get-ChildItem (Join-Path $root ('Source\' + $dir)) -Filter '*.cs' -Recurse | Select-String -CaseSensitive -Pattern ('^\s*using\s+(static\s+)?' + $dirs[$dir] + '(\.|\s*;)'))
    Check ("Dependency direction $dir") ($hits.Count -eq 0) ("forbidden using directives: " + $hits.Count + '; separate DLL compilation enforces static assembly references; reflection strings excluded')
}
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$build = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
$names = [regex]::Matches(($build -split '\$referenceNames = @\(')[1].Split(')')[0], "'([^']+\.dll)'") | ForEach-Object { $_.Groups[1].Value }
$refs = @($names | ForEach-Object { '/reference:' + (Join-Path $game $_) })
$probe = Join-Path $root 'work\codex-sprint-20261218-wave9\404b-contract.cs'
@'
using Inheritance.World;
public static class Contract404 {
    public static void Verify(RimWorld17LiraPacingRuntimeBridge bridge, LiraNarrativeTensionPacingModel state) {
        LiraNarrativeTensionPacingModel a = RimWorld17LiraPacingRuntimeBridge.CalculateAtDay(state, 0);
        a = RimWorld17LiraPacingRuntimeBridge.CreateState("x", 0, 0, 0, 0, 0, new string[0]);
        int day = RimWorld17LiraPacingRuntimeBridge.DayFromTicks(0);
        bridge.Initialize(a); bridge.RecordTrial(); bridge.WorldComponentTick(); bridge.ExposeData();
        a = bridge.State; bridge = RimWorld17LiraPacingRuntimeBridge.Current;
        if (day == -1 && bridge == null && a == null) throw new System.Exception();
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$probeDll = Join-Path $root 'work\codex-sprint-20261218-wave9\404b-contract.dll'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + $probeDll)) + $refs + @(('/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')), ('/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')), $probe)
$old = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
$diag = @(& $csc @args 2>&1 | ForEach-Object { $_.ToString() }); $code = $LASTEXITCODE; $ErrorActionPreference = $old
Check 'DLL public contract and model linkage' ($code -eq 0 -and $diag.Count -eq 0) ("C# 5 warning-as-error consumer compile exit=$code; diagnostics=" + ($diag -join ' '))
$results.Add('')
$results.Add('Limits: static screening is not a proof of all DLC APIs, null paths, Chinese language, or Scribe collisions across serialization scopes. No RimWorld launch, 0-DLC runtime, save migration, or 1.7.5037 execution was performed. DLL build uses /langversion:5 and emitted zero diagnostics; /warnaserror+ applies to the consumer probe, not the unchanged build script. Usage limits tool unavailable; observations missing.')
$results.Add('')
$results.Add(('Failures: ' + $failures))
@('# Batch 404b verification', '', 'Scope: Batch 404a bridge and directly connected pure model, plus source dependency screening.', '', ($results -join "`r`n")) | Set-Content -LiteralPath $report -Encoding UTF8
Get-Content -LiteralPath $report
if ($failures -gt 0) { exit 1 }
