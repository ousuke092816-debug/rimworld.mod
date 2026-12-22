param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-397b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17Incident_SkymarkObservatorySignal.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\397b-Verification.md'
$text = [IO.File]::ReadAllText($source)
$code = [regex]::Replace($text, '(?m)//[^\r\n]*|/\*[\s\S]*?\*/', '')
$checks = New-Object 'System.Collections.Generic.List[string]'
$failed = $false
function Check([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:failed = $true }
    $status = if ($ok) { 'PASS' } else { 'FAIL' }
    $script:checks.Add(('- {0}: {1} — {2}' -f $status, $name, $detail))
}
Check 'System.Xml.Linq / Anomaly' ($code -notmatch 'System\.Xml\.Linq|Anomaly') 'Target source, comments excluded.'
Check 'Forbidden syntax screening' ($code -notmatch '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b') 'Target source; C# 5 compiler is authoritative for syntax.'
$scribe = [regex]::Matches($code, 'Scribe_\w+\.\w+\s*\([^;]*?,\s*"([^"]+)"')
$duplicates = @($scribe | ForEach-Object { $_.Groups[1].Value } | Group-Object | Where-Object { $_.Count -gt 1 })
Check 'Scribe literal keys' ($duplicates.Count -eq 0) ("{0} calls matched; {1} duplicate keys" -f $scribe.Count,$duplicates.Count)
Check 'Null guards' ($code -match 'parms\s*!=\s*null' -and $code -match 'parms\s*==\s*null' -and $code -match 'def\s*==\s*null' -and $code -match 'campaign\s*!=\s*null' -and $code -match 'Find\.LetterStack\s*==\s*null') 'Source patterns for incident parameters, def, campaign and letter stack.'
$dlcCalls = @([regex]::Matches($code, 'ModsConfig\.(\w+)') | ForEach-Object { $_.Groups[1].Value })
Check 'DLC API screening' (@($dlcCalls | Where-Object { $_ -notin @('RoyaltyActive','IdeologyActive','BiotechActive','OdysseyActive') }).Count -eq 0) ("Only availability flags matched: " + ($dlcCalls -join ', '))
$han = [regex]::Matches($text, '[\u4e00-\u9fff]') | ForEach-Object { $_.Value } | Sort-Object -Unique
 $checks.Add(('- REVIEW: CJK inventory — manual language review required; unique Han characters: ' + ($han -join '')))
$bad = @()
foreach ($pair in @(@('Core','Inheritance.World','Inheritance.Colony'), @('World','Inheritance.Colony'), @('Colony','Inheritance.World'))) {
    $dll = Join-Path $OutputDir ('Inheritance.' + $pair[0] + '.dll')
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
    foreach ($ref in $assembly.GetReferencedAssemblies()) {
        if ($pair[1..($pair.Count-1)] -contains $ref.Name) { $bad += ($pair[0] + ' -> ' + $ref.Name) }
    }
}
Check 'DLL dependency direction' ($bad.Count -eq 0) ("{0} forbidden assembly references" -f $bad.Count)
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$buildScript = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
$block = [regex]::Match($buildScript, '(?s)\$referenceNames\s*=\s*@\((.*?)\)').Groups[1].Value
$refs = @([regex]::Matches($block, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
$probe = Join-Path $root 'work\codex-sprint-20261218-wave9\397b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.World;
public static class ContractProbe {
    public static string Check(IEnumerable<string> packs) {
        OdysseyOrbitalRelaySurveyModel model = RimWorld17Incident_SkymarkObservatorySignal.CreateSurvey(packs);
        return RimWorld17Incident_SkymarkObservatorySignal.SurveyMethod(packs) + model.SurveyMethod;
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + (Join-Path $OutputDir '397b-contract-probe.dll')),('/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')),('/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll'))) + $refs + @($probe)
$diag = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' @args 2>&1 | ForEach-Object { $_.ToString() })
Check 'Compiled DLL public contract' ($LASTEXITCODE -eq 0 -and $diag.Count -eq 0 -and $refs.Count -eq 30) ('C# 5 consumer binds class, CreateSurvey, SurveyMethod and model property against built DLL; diagnostics: ' + ($diag -join ' | '))
$lines = @('# Batch 397b verification', '', ('Source SHA256: ' + (Get-FileHash $source -Algorithm SHA256).Hash), ('World DLL SHA256: ' + (Get-FileHash (Join-Path $OutputDir 'Inheritance.World.dll') -Algorithm SHA256).Hash), '') + $checks.ToArray() + @('', 'Scope: source checks are pattern screening, not full semantic proofs. CJK inventory is not an exhaustive simplified-Chinese detector. Scribe matching only covers literal keys in this file. DLC screening does not prove 0-DLC execution or inspect all transitive APIs. Null guards are not exhaustive.', '', 'The contract probe is compiled, not executed. The dedicated product build uses /langversion:5; Build-1.7.ps1 does not set /warnaserror+, so the separate observed zero-diagnostic result is required. Runtime loading, incident registration/firing, actual 0-DLC operation, unsupported DLC rejection, save compatibility, and Tier 1 acceptance remain unverified. Usage limits tool unavailable; no usage estimate.')
[IO.File]::WriteAllLines($report, $lines, (New-Object Text.UTF8Encoding($false)))
$checks | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
