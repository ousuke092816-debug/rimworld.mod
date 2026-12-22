param([string]$OutputDir = 'C:\Inheritance\work\build-codex-w9\b-384b')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'Source\World\RimWorld17RefugeeAndAsylumCenterController.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\384b-Verification.md'
$text = [IO.File]::ReadAllText($source)
$results = New-Object 'System.Collections.Generic.List[string]'
$script:failed = 0
function Check([string]$name, [bool]$ok, [string]$detail) {
    $status = if ($ok) { 'PASS' } else { $script:failed++; 'FAIL' }
    $results.Add(('- {0}: {1} — {2}' -f $status, $name, $detail))
}
$syntax = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\bValueTuple\s*<|\b(?:public|private|protected|internal)\s+\(\s*\w+\s+\w+\s*,'
$code = [regex]::Replace($text, '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''', ' ')
Check 'Forbidden syntax scan' (-not [regex]::IsMatch($code, $syntax) -and -not [regex]::IsMatch($text, '\$@?"')) 'lexical patterns; C# 5 build also checked separately'
Check 'System.Xml.Linq' (-not $code.Contains('System.Xml.Linq')) 'target source'
Check 'Anomaly references' (-not [regex]::IsMatch($code, '(?i)\b(?:ModsConfig\.Anomaly|Anomaly\.)')) 'rejection strings allowed; no DLC API reference'
$simplified = '[这为与从个们来国发时会说对开关应还进过现无实见长后东车风门书体汉语难帮护输]'
$hits = @([regex]::Matches($text, $simplified) | ForEach-Object { $_.Value } | Sort-Object -Unique)
Check 'Simplified character screening' ($hits.Count -eq 0) ('limited character set; hits: ' + ($hits -join ','))
$keys = @([regex]::Matches($text, 'Scribe_\w+\.Look\s*\(\s*ref\s+\w+\s*,\s*"([^"]+)"') | ForEach-Object { $_.Groups[1].Value })
$calls = @([regex]::Matches($text, 'Scribe_\w+\.Look\s*\(')).Count
Check 'Scribe prefix and literal keys' ($calls -eq 12 -and $keys.Count -eq $calls -and @($keys | Where-Object { -not $_.StartsWith('INH_Refugee_') }).Count -eq 0 -and @($keys | Select-Object -Unique).Count -eq $keys.Count) ("$calls calls; $($keys.Count) extracted")
$collisions = New-Object 'System.Collections.Generic.List[string]'
Get-ChildItem (Join-Path $root 'Source') -Filter 'RimWorld17*.cs' -Recurse -File | Where-Object { $_.FullName -ne $source } | ForEach-Object {
    $other = [IO.File]::ReadAllText($_.FullName)
    foreach ($key in $keys) { if ($other.Contains('"' + $key + '"')) { $collisions.Add($_.FullName + ': ' + $key) } }
}
Check 'Scribe collisions' ($collisions.Count -eq 0) ("$($collisions.Count) matches " + ($collisions -join '; '))
Check 'Window dimensions' ([regex]::IsMatch($code, 'new\s+Vector2\s*\(\s*1060f\s*,\s*680f\s*\)')) '1060 x 680'
$beg = @([regex]::Matches($code, 'Widgets\.BeginScrollView\s*\(')).Count
$end = @([regex]::Matches($code, 'Widgets\.EndScrollView\s*\(')).Count
Check 'Scroll cleanup' ($beg -eq 1 -and $end -eq 1 -and [regex]::IsMatch($code, '(?s)finally\s*\{\s*Widgets\.EndScrollView\s*\(')) "begin=$beg end=$end, finally"
Check 'GUI cleanup' ([regex]::IsMatch($code, '(?s)finally\s*\{\s*GUI\.color\s*=\s*Color\.white\s*;\s*Text\.Font\s*=\s*GameFont\.Small\s*;')) 'finally resets color and font'
Check 'AllPawnsDead misuse' (-not $code.Contains('AllPawnsDead')) 'not used in target source'
foreach ($name in @('Core','World','Colony')) {
    $dll = Join-Path $OutputDir ("Inheritance.$name.dll")
    $asm = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
    $refs = @($asm.GetReferencedAssemblies() | ForEach-Object { $_.Name })
    $forbidden = switch ($name) { 'Core' { @('Inheritance.World','Inheritance.Colony') } 'World' { @('Inheritance.Colony') } 'Colony' { @('Inheritance.World') } }
    $bad = @($refs | Where-Object { $forbidden -contains $_ })
    Check "$name DLL dependencies" ($bad.Count -eq 0) ('forbidden references: ' + ($bad -join ', '))
}
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$probe = Join-Path $OutputDir '384b-api-probe.cs'
$probeDll = Join-Path $OutputDir '384b-api-probe.dll'
@'
using Inheritance.World;
using RimWorld.Planet;
using Verse;
public static class ApiProbe {
 public static void Check(RefugeeConvoyRecord r, RimWorld17RefugeeAndAsylumCenterController c, RimWorld17RefugeeAndAsylumCenterWindow w, World world) {
  IExposable x = r; WorldComponent y = c; Window z = w;
  r.ExposeData(); c.ExposeData(); c.ReceiveTestConvoy(); c.Resolve(r, 0);
  int a = RimWorld17RefugeeAndAsylumCenterController.Population(1,2,3);
  int b = RimWorld17RefugeeAndAsylumCenterController.AddSaturated(1,2);
  RimWorld17RefugeeAndAsylumCenterController.ValidateDlc("Royalty");
  var current = RimWorld17RefugeeAndAsylumCenterController.Current;
  var convoys = c.Convoys; var history = c.History; int n = c.Rescued + c.Rerouted + c.Returned;
  var size = w.InitialSize; w.DoWindowContents(new UnityEngine.Rect());
  new RimWorld17RefugeeAndAsylumCenterController(world); new RimWorld17RefugeeAndAsylumCenterWindow(); new RefugeeConvoyRecord();
 }
}
'@ | Set-Content -LiteralPath $probe -Encoding UTF8
$buildText = [IO.File]::ReadAllText((Join-Path $root 'Build\Build-1.7.ps1'))
$referenceBlock = [regex]::Match($buildText, '(?s)\$referenceNames\s*=\s*@\((.*?)\)').Groups[1].Value
$refs = @([regex]::Matches($referenceBlock, "'([^']+\.dll)'") | ForEach-Object { '/reference:' + (Join-Path $game $_.Groups[1].Value) }) + @(('/reference:' + (Join-Path $OutputDir 'Inheritance.Core.dll')), ('/reference:' + (Join-Path $OutputDir 'Inheritance.World.dll')))
$prev = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
$diag = @(& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /noconfig /nostdlib+ /target:library /langversion:5 /warnaserror+ ("/out:$probeDll") @refs $probe 2>&1 | ForEach-Object { $_.ToString() })
$exitCode = $LASTEXITCODE; $ErrorActionPreference = $prev
Check 'DLL public API type-symbol probe' ($exitCode -eq 0 -and $diag.Count -eq 0) ("compiler exit=$exitCode; " + ($diag -join ' | '))
$helperMatches = @([regex]::Matches($text, 'public static (?:int|void) (?:Population|AddSaturated|ValidateDlc)\([^\r\n]+'))
if ($helperMatches.Count -eq 3) {
    $helperSource = 'using System; public static class Batch384PureProbe { ' + (($helperMatches | ForEach-Object { $_.Value }) -join "`n") + ' }'
    Add-Type -TypeDefinition $helperSource
    $pureOk = [Batch384PureProbe]::Population(5,2,1) -eq 8 -and [Batch384PureProbe]::Population(-2,3,0) -eq 3 -and [Batch384PureProbe]::Population([int]::MaxValue,1,0) -eq [int]::MaxValue -and [Batch384PureProbe]::AddSaturated(-1,3) -eq 3 -and [Batch384PureProbe]::AddSaturated([int]::MaxValue,1) -eq [int]::MaxValue
    $rejected = 0
    foreach ($inputDlc in @('Anomaly','anomaly','Ludeon.RimWorld.Anomaly')) { try { [Batch384PureProbe]::ValidateDlc($inputDlc) } catch { if ($_.Exception.InnerException -is [ArgumentException]) { $rejected++ } } }
    foreach ($inputDlc in @('Royalty','Ideology','Biotech','Odyssey','')) { try { [Batch384PureProbe]::ValidateDlc($inputDlc) } catch { $pureOk = $false } }
    Check 'Pure helper boundaries and DLC rejection' ($pureOk -and $rejected -eq 3) "extracted source methods; anomaly rejections=$rejected/3"
} else { Check 'Pure helper extraction' $false "found $($helperMatches.Count)/3" }
$lines = @('# Batch 384b verification', '', ('UTC: ' + [DateTime]::UtcNow.ToString('u')), '', 'Scope: target source and dedicated built DLLs. Static screening is not proof of game behavior or exhaustive simplified-Chinese detection.', '') + $results + @('', 'Build: Build/Build-1.7.ps1 -WithWorld -WithColony; output directory work/build-codex-w9/b-384b; RimWorld 1.7.5041 rev1065; 0 warnings, 0 errors.', 'Helper behavior was executed from extracted source in the PowerShell host, not from the game DLL. Save/load and actual game UI were not exercised.', 'Usage observation: get_usage_limits tool unavailable.', '', ("Failures: $script:failed"))
[IO.File]::WriteAllLines($report, [string[]]$lines, (New-Object Text.UTF8Encoding($false)))
$results | ForEach-Object { Write-Output $_ }
Write-Output "Report: $report"
if ($script:failed -gt 0) { exit 1 }
