param([string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld')
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261219-wave10'
$run = Join-Path $out ('476b-test-' + [guid]::NewGuid().ToString('N'))
$report = Join-Path $out '476b-Verification.md'
$audit = Join-Path $PSScriptRoot 'Audit-ApiCompat175041V3_Wave10.ps1'
$cases = @(
 @{ Name='base-existing'; Source='public class Probe { public Verse.Pawn Value; }'; Expected=0; Pattern=''; Dlc=@() },
 @{ Name='four-dlc-existing'; Source='public class Probe { public Verse.Pawn Value; }'; Expected=0; Pattern=''; Dlc=@('Royalty','Ideology','Biotech','Odyssey') },
 @{ Name='missing-type'; Source='public class Probe { public Verse.InheritanceMissingType476b Value; }'; Expected=1; Pattern='InheritanceMissingType476b'; Dlc=@() },
 @{ Name='missing-member'; Source='public class Probe { public void Test(Verse.Pawn p) { p.InheritanceMissingMember476b(); } }'; Expected=1; Pattern='InheritanceMissingMember476b'; Dlc=@() },
 @{ Name='anomaly-rejected'; Source='public class Probe { public Verse.Pawn Value; }'; Expected=1; Pattern='Unsupported DLC: Anomaly'; Dlc=@('Anomaly') }
)
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 476b API compatibility verification')
$lines.Add('')
$lines.Add(('Auditor SHA-256: `{0}`' -f (Get-FileHash -LiteralPath $audit -Algorithm SHA256).Hash))
$lines.Add(('Game assembly SHA-256: `{0}`' -f (Get-FileHash -LiteralPath (Join-Path $GamePath 'Assembly-CSharp.dll') -Algorithm SHA256).Hash))
$lines.Add(('Artifacts: `{0}`' -f $run))
$failed = $false
foreach ($case in $cases) {
 $dir = Join-Path $run $case.Name
 foreach ($sub in @('Tools','Source\Core','Source\World','Source\Colony')) { New-Item -ItemType Directory -Path (Join-Path $dir $sub) -Force | Out-Null }
 Copy-Item -LiteralPath $audit -Destination (Join-Path $dir 'Tools\Audit-ApiCompat175041V3_Wave10.ps1')
 [IO.File]::WriteAllText((Join-Path $dir 'Source\Core\Probe.cs'),$case.Source)
 [IO.File]::WriteAllText((Join-Path $dir 'Source\World\Probe.cs'),'public class WorldProbe { public Verse.Pawn Value; }')
 [IO.File]::WriteAllText((Join-Path $dir 'Source\Colony\Probe.cs'),'public class ColonyProbe { public Verse.Pawn Value; }')
 $runner = Join-Path $dir 'runner.ps1'
 $dlcArgs = ($case.Dlc | ForEach-Object { "'" + $_ + "'" }) -join ','
 $invoke = '& (Join-Path $PSScriptRoot ''Tools\Audit-ApiCompat175041V3_Wave10.ps1'') -GamePath $args[0]'
 if ($dlcArgs) { $invoke += ' -Dlc @(' + $dlcArgs + ')' }
 $invoke += "`nexit `$LASTEXITCODE"
 [IO.File]::WriteAllText($runner,$invoke)
 $stdout = Join-Path $dir 'stdout.txt'; $stderr = Join-Path $dir 'stderr.txt'
 $process = Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"' + $runner + '"'),('"' + $GamePath + '"')) -RedirectStandardOutput $stdout -RedirectStandardError $stderr -Wait -PassThru -WindowStyle Hidden
 $text = (Get-Content -LiteralPath $stdout -Raw) + (Get-Content -LiteralPath $stderr -Raw)
 $auditReport = Join-Path $dir 'work\codex-sprint-20261219-wave10\476a-ApiCompat175041V3Report.md'
 if (Test-Path -LiteralPath $auditReport) { $text += Get-Content -LiteralPath $auditReport -Raw }
 $ok = ($process.ExitCode -eq $case.Expected) -and (!$case.Pattern -or $text.Contains($case.Pattern))
 if (!$ok) { $failed = $true }
 $lines.Add(('- {0}: {1}; exit {2}, expected {3}; expected diagnostic `{4}`' -f $case.Name,$(if ($ok) {'PASS'} else {'FAIL'}),$process.ExitCode,$case.Expected,$case.Pattern))
}
$lines.Add('')
$lines.Add('Scope: these fixtures check discrimination for the listed static C# references only, not every API, reflection, runtime behavior, or DLC combinations.')
$lines.Add(('Result: {0}' -f $(if ($failed) {'FAIL'} else {'PASS'})))
[IO.File]::WriteAllLines($report,$lines,(New-Object Text.UTF8Encoding($false)))
Write-Output ($lines -join "`n")
if ($failed) { exit 1 }
exit 0
