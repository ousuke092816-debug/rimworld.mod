param([string]$Root = 'C:\Inheritance')
$ErrorActionPreference = 'Stop'
$work = Join-Path $Root 'work\codex-sprint-20261218-wave9'
$out = Join-Path $Root 'work\build-codex-w9\b-398b'
$src = Join-Path $Root 'Source\World\RimWorld17SwarmEightUnitSpawnerAdapter.cs'
$model = Join-Path $Root 'Source\World\ReductionSwarmInvasionDoctrineModel.cs'
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$results = New-Object System.Collections.Generic.List[string]
$failed = $false
function Record([string]$label, [bool]$pass, [string]$detail) {
    if ($pass) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed = $true }
    $script:results.Add(('- {0}: **{1}** — {2}' -f $label, $state, $detail))
}
$s = [IO.File]::ReadAllText($src)
$m = [IO.File]::ReadAllText($model)
$forbidden = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b'
Record 'Forbidden C# constructs' (-not [regex]::IsMatch($s, $forbidden)) 'Adapter lexical scan; compiler checks C# 5 syntax.'
Record 'System.Xml.Linq' (-not [regex]::IsMatch($s, 'System\s*\.\s*Xml\s*\.\s*Linq')) '0 references in adapter.'
Record 'Anomaly' ($s -match 'IndexOf\("anomaly"' -and $m -match 'pack != "Royalty".*pack != "Odyssey"') 'Adapter rejects identifiers containing anomaly; model allowlists four DLCs. Rejection text is intentionally present.'
Record 'CJK characters' (-not [regex]::IsMatch($s, '[\u3400-\u9FFF]')) 'No CJK characters in adapter; no language classification inferred for other files.'
Record 'DLL dependency direction' (-not [regex]::IsMatch($s, 'Inheritance\s*\.\s*Colony')) 'Adapter has no Colony reference; build supplies only Core to World.'
Record 'Scribe' (-not [regex]::IsMatch($s, '\bScribe(?:_|\.)')) 'No Scribe calls or keys in stateless adapter.'
Record 'DLC API scan' (-not [regex]::IsMatch($s, '\b(ModsConfig|DLC|Royalty|Ideology|Biotech|Odyssey)\b')) 'No named DLC API calls in adapter; static inspection only.'
Record 'Null guards' ($s -match 'doctrine == null' -and $s -match 'map == null \|\| faction == null' -and $s -match 'kind == null' -and $s -match 'pawn == null' -and $m -match 'if \(unit == null\)' -and $m -match 'if \(id == null\)') 'Doctrine, map, faction, kind and generated pawn guards; model validates unit and ID.'
$probe = Join-Path $work '398b-contract-probe.cs'
@'
using System.Collections.Generic;
using Inheritance.World;
using RimWorld;
using Verse;
public static class ContractProbe {
    public static void Check(ReductionSwarmInvasionDoctrineModel d, Map m, Faction f) {
        List<string> p = RimWorld17SwarmEightUnitSpawnerAdapter.Plan(d);
        string n = RimWorld17SwarmEightUnitSpawnerAdapter.PreferredKindName("test");
        PawnKindDef k = RimWorld17SwarmEightUnitSpawnerAdapter.ResolveKind(n);
        List<Pawn> spawned = RimWorld17SwarmEightUnitSpawnerAdapter.Spawn(m, f, d);
        if (p == null || k == null || spawned == null) return;
    }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$refs = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','Assembly-CSharp.dll','UnityStubs.dll') | ForEach-Object { '/reference:' + (Join-Path $game $_) }
$refs += '/reference:' + (Join-Path $out 'Inheritance.Core.dll')
$refs += '/reference:' + (Join-Path $out 'Inheritance.World.dll')
$args = @('/nologo','/noconfig','/nostdlib+','/target:library','/langversion:5','/warnaserror+',('/out:' + (Join-Path $work '398b-contract-probe.dll'))) + $refs + @($probe)
$previous = $ErrorActionPreference
$ErrorActionPreference = 'Continue'
$diag = @(& $csc @args 2>&1 | ForEach-Object { $_.ToString() })
$code = $LASTEXITCODE
$ErrorActionPreference = $previous
Record 'Compiled DLL public contract' ($code -eq 0 -and $diag.Count -eq 0) ('C# 5 /warnaserror+ probe binds Plan, PreferredKindName, ResolveKind, Spawn and doctrine model against built World DLL. Diagnostics: ' + ($diag -join ' | '))
$lines = @('# Batch 398b verification', '', 'Scope: adapter and direct doctrine model; static checks and a compile-time binary contract probe. The probe is not executed in RimWorld.', '', ('Adapter SHA256: ' + (Get-FileHash $src -Algorithm SHA256).Hash), ('World DLL SHA256: ' + (Get-FileHash (Join-Path $out 'Inheritance.World.dll') -Algorithm SHA256).Hash), '') + $results.ToArray() + @('', 'Limitations: lexical scans do not prove global dependency, DLC safety, or absence of simplified Chinese across the project. No runtime 0-DLC, live spawning, save/reload, or 1.7.5037 test was performed. This adapter has no demonstrated existing event caller. Build-1.7.ps1 uses /langversion:5 but does not enable /warnaserror+; diagnostic-free output must be checked separately. Usage-limit API unavailable.', '')
$lines | Set-Content -LiteralPath (Join-Path $work '398b-Verification.md') -Encoding UTF8
$results | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
