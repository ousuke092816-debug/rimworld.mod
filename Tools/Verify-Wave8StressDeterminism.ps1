param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$out = Join-Path $root 'work\codex-sprint-20261218-wave8'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$run = Join-Path $out ('380b-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $run | Out-Null
$source = Join-Path $root 'Tests\Batch380\Wave8UltraStressAndFuzzTests.cs'
$original = [IO.File]::ReadAllText($source)
$anchor1 = 'Require(copy.Digest() == economy.Digest(), "Snapshot mismatch");'
$anchor2 = 'int value = rng.Next(1, 1000000);'
foreach ($anchor in @($anchor1, $anchor2)) {
    if (($original.Split(@($anchor), [StringSplitOptions]::None).Length - 1) -ne 1) { throw "Instrumentation anchor missing or ambiguous: $anchor" }
}
$instrumented = $original.Replace($anchor1, $anchor1 + "`n                Console.WriteLine(`"YEAR|`" + year + `"|`" + supply + `"|`" + economy.Digest());")
$instrumented = $instrumented.Replace($anchor2, $anchor2 + "`n                Console.WriteLine(`"FUZZ|`" + i + `"|`" + kind + `"|`" + value);")
$testFile = Join-Path $run 'Instrumented.cs'
[IO.File]::WriteAllText($testFile, $instrumented, (New-Object Text.UTF8Encoding($false)))
$compiler = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
$runtime = 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App\9.0.13'
if (!(Test-Path $runtime)) { throw "Runtime missing: $runtime" }
$exe = Join-Path $run 'stress.dll'
$refNames = @('System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','System.Collections.NonGeneric.dll','System.ObjectModel.dll','System.Console.dll','System.Runtime.Extensions.dll','System.Security.Cryptography.dll','System.Xml.ReaderWriter.dll','System.Private.Xml.dll','System.Xml.XmlDocument.dll','System.IO.dll','System.Text.Encoding.dll')
$refs = @($refNames | ForEach-Object { '/reference:' + (Join-Path $runtime $_) })
$args = @('/nologo','/noconfig','/nostdlib+','/target:exe','/langversion:5','/warnaserror+','/optimize+',('/out:' + $exe)) + $refs + @($testFile, (Join-Path $root 'Source\World\SphereBorderFrictionAndCorridorModel.cs'), (Join-Path $root 'Source\World\SphereEconomicInflationAndTaxModel.cs'))
& $compiler @args
if ($LASTEXITCODE -ne 0) { throw 'Stress test compilation failed' }
[IO.File]::WriteAllText((Join-Path $run 'stress.runtimeconfig.json'), '{"runtimeOptions":{"tfm":"net9.0","framework":{"name":"Microsoft.NETCore.App","version":"9.0.13"}}}')
$results = @()
foreach ($i in 1..2) {
    $stdout = Join-Path $run "run$i.stdout.txt"
    $stderr = Join-Path $run "run$i.stderr.txt"
    $watch = [Diagnostics.Stopwatch]::StartNew()
    $p = Start-Process -FilePath 'dotnet' -ArgumentList @('"' + $exe + '"') -NoNewWindow -PassThru -Wait -RedirectStandardOutput $stdout -RedirectStandardError $stderr
    $watch.Stop()
    $lines = [IO.File]::ReadAllLines($stdout)
    $results += [pscustomobject]@{ Exit = $p.ExitCode; Seconds = $watch.Elapsed.TotalSeconds; Hash = (Get-FileHash $stdout -Algorithm SHA256).Hash; Years = @($lines | Where-Object { $_ -like 'YEAR|*' }).Count; Fuzz = @($lines | Where-Object { $_ -like 'FUZZ|*' }).Count; Summary = ($lines | Select-Object -Last 1) }
}
$ok = $results[0].Exit -eq 0 -and $results[1].Exit -eq 0 -and $results[0].Years -eq 501 -and $results[1].Years -eq 501 -and $results[0].Fuzz -eq 1000 -and $results[1].Fuzz -eq 1000 -and $results[0].Hash -eq $results[1].Hash
$report = @('# Wave 8 Batch 380b verification', '', 'Seed: 380 (fixed in the original test). Two separate dotnet processes; timing includes process startup and trace output.', 'Instrumentation: a generated copy of the test emits each year, supply, economy digest, and each fuzz index, kind and random value. SHA-256 covers the complete stdout bytes, including the original test summary. This observes these traces, not every internal state or all possible executions.', '', '| Run | Exit | Seconds | Years | Fuzz | SHA-256 stdout |', '| --- | ---: | ---: | ---: | ---: | --- |')
foreach ($i in 0..1) { $r = $results[$i]; $report += ('| {0} | {1} | {2:F3} | {3} | {4} | {5} |' -f ($i+1), $r.Exit, $r.Seconds, $r.Years, $r.Fuzz, $r.Hash) }
$report += @('', ('Trace match and successful completion: ' + $ok), ('Each run within 10 seconds: ' + ($results[0].Seconds -le 10 -and $results[1].Seconds -le 10)), ('Test summary: ' + $results[0].Summary), ('Artifacts: ' + $run), ('Original test SHA-256: ' + (Get-FileHash $source -Algorithm SHA256).Hash), 'Compiler: C# 5 /warnaserror+; runtime: .NET 9.0.13.', 'Usage limits: unavailable in this session.', '')
[IO.File]::WriteAllLines((Join-Path $out '380b-Verification.md'), $report, (New-Object Text.UTF8Encoding($false)))
$report | Write-Output
if (!$ok) { throw 'Verification failed; see report and artifacts.' }
