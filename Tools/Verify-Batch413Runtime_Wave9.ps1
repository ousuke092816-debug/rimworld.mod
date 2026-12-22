param([string]$Root = 'C:\Inheritance')
$ErrorActionPreference = 'Stop'
$out = Join-Path $Root 'work\codex-sprint-20261218-wave9'
$dllDir = Join-Path $Root 'work\build-codex-w9\b-413b'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$tracker = Get-Content (Join-Path $Root 'Source\Colony\RimWorld17MapComp_HospitalityDistrictTracker.cs') -Raw
$model = Get-Content (Join-Path $Root 'Source\Colony\HospitalityDistrictVisitorLedgerModel.cs') -Raw
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 413b verification')
$lines.Add('')
$failed = $false
function Check([string]$name, [bool]$ok, [string]$detail) {
    if (-not $ok) { $script:failed = $true }
    $state = if ($ok) { 'PASS' } else { 'FAIL' }
    $script:lines.Add(('- {0}: {1} - {2}' -f $name, $state, $detail))
}
$patterns = @('System\.Xml\.Linq', '\$"', '\?\.', '\?\?', '\bnameof\s*\(', '=>', '\bout\s+var\b')
foreach ($p in $patterns) { Check "Target pattern $p" (-not [regex]::IsMatch($tracker, $p)) 'tracker source scan' }
Check 'Anomaly references' (-not [regex]::IsMatch($tracker, 'Anomaly', 'IgnoreCase')) 'tracker source scan; model allows only four named DLCs'
Check 'CJK characters' (-not [regex]::IsMatch($tracker, '[\u3400-\u9fff]')) 'tracker contains no CJK characters; not a general simplified-Chinese detector'
$keys = @([regex]::Matches($tracker, 'Scribe_\w+\.Look\s*\([^;]*?"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
Check 'Scribe literal keys' ($keys.Count -eq 1 -and (@($keys | Select-Object -Unique).Count -eq $keys.Count)) ($keys -join ', ')
Check 'Null guards' ($tracker.Contains('map == null') -and $tracker.Contains('pawn != null') -and $tracker.Contains('pawns == null') -and $tracker.Contains('pawn.needs != null')) 'static checks; not exhaustive runtime proof'
Check 'XML reader settings' ($model.Contains('DtdProcessing.Prohibit') -and $model.Contains('XmlResolver = null')) 'model source scan'
foreach ($pair in @(@('Core','Inheritance.World|Inheritance.Colony'),@('Colony','Inheritance.World'),@('World','Inheritance.Colony'))) {
    $a = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $dllDir ('Inheritance.' + $pair[0] + '.dll')))
    $bad = @($a.GetReferencedAssemblies() | Where-Object { $_.Name -match ('^(' + $pair[1] + ')$') })
    Check ("DLL direction " + $pair[0]) ($bad.Count -eq 0) ('forbidden assembly references: ' + $bad.Count)
}
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$build = Get-Content (Join-Path $Root 'Build\Build-1.7.ps1') -Raw
$refsBlock = [regex]::Match($build, '(?s)\$referenceNames = @\((.*?)\)').Groups[1].Value
$refs = @([regex]::Matches($refsBlock, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) })
$probe = Join-Path $out '413b-contract.cs'
@'
using System.Collections.Generic;
using Inheritance.Colony;
using Verse;
public static class Contract413b {
  public static void Check(RimWorld17MapComp_HospitalityDistrictTracker t, Pawn p) {
    HospitalityDistrictVisitorLedgerModel x = RimWorld17MapComp_HospitalityDistrictTracker.CreateLedger(0, new string[0], new HospitalityDistrictVisitor[0]);
    int n = RimWorld17MapComp_HospitalityDistrictTracker.CalculateSatisfaction(0, 0, 0);
    bool b = t.RecordGift(p, "gift");
    x = t.Ledger; t.ExposeData(); t.MapComponentTick();
    if (x == null || n == -1 || b) { return; }
  }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + (Join-Path $out '413b-contract.dll'))) + $refs + @(('/reference:' + (Join-Path $dllDir 'Inheritance.Colony.dll')), ('/reference:' + (Join-Path $dllDir 'Inheritance.Core.dll')), $probe)
$diagnostics = @(& $compiler @args 2>&1 | ForEach-Object { $_.ToString() })
Check 'Compiled DLL public contract' ($LASTEXITCODE -eq 0 -and $diagnostics.Count -eq 0) ('C# 5 /warnaserror+ probe; diagnostics: ' + ($diagnostics -join ' | '))
$lines.Add('')
$lines.Add('Scope: static target checks and compiled contract only. No game launch, save/reload, full DLC API audit, full simplified-Chinese audit, or 1.7.5037 compatibility execution. Scribe uniqueness is within this component. Model connection is compile-time, not runtime execution.')
$lines.Add('The dedicated product build is performed separately by the operator; Build-1.7.ps1 uses /langversion:5 but does not enable /warnaserror+. Its emitted diagnostics must be inspected.')
$lines | Set-Content -LiteralPath (Join-Path $out '413b-Verification.md') -Encoding UTF8
$lines | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
