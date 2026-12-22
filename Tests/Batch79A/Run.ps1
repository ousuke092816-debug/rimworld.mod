$ErrorActionPreference = 'Stop'
$project = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$runner = Get-Content -Raw -LiteralPath (Join-Path $project 'Build\Run-PureTests.ps1')
$start = $runner.IndexOf('$compiler =', [StringComparison]::Ordinal)
$prefix = $runner.Substring($start, $runner.IndexOf('$sources =', [StringComparison]::Ordinal) - $start)
Invoke-Expression $prefix
$root = $project
$models = @($models | Where-Object { $_ -notmatch 'RimWorld17InheritanceRuntimeHost|RimWorld17ColonyMapHost|RimWorld17PurePortAdapters|RimWorld17WorldAdapters|RimWorld17ColonyAlertsBridge|RimWorld17ColonyBootstrapBinder' })
$models += 'Source\World\FinalReleaseReadinessV2Model.cs'
$sources = @($models | ForEach-Object { Join-Path $root $_ }) + (Join-Path $PSScriptRoot 'Batch79ATests.cs')
$output = Join-Path $root 'work\batch79a-tests'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$exe = Join-Path $output 'Batch79ATests.exe'
& $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll $sources
if ($LASTEXITCODE -ne 0) { throw 'Batch 79A test compilation failed.' }
$assembly = [Reflection.Assembly]::LoadFrom($exe)
if ([int]$assembly.EntryPoint.Invoke($null, $null) -ne 0) { throw 'Batch 79A tests failed.' }
