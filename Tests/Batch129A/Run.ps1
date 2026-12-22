$ErrorActionPreference = 'Stop'
$project = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$runner = Get-Content -Raw -LiteralPath (Join-Path $project 'Build\Run-PureTests.ps1')
$start = $runner.IndexOf('$compiler =', [StringComparison]::Ordinal)
$prefix = $runner.Substring($start, $runner.IndexOf('$sources =', [StringComparison]::Ordinal) - $start)
Invoke-Expression $prefix
$models = @($models | Where-Object { $_ -notmatch 'RimWorld17InheritanceRuntimeHost|RimWorld17ColonyMapHost|RimWorld17PurePortAdapters|RimWorld17WorldAdapters|RimWorld17ColonyAlertsBridge|RimWorld17ColonyBootstrapBinder' })
$models += 'Source\World\GrandMasterReleaseAuditV4Model.cs'
$output = Join-Path $project 'work\batch129a-tests'
New-Item -ItemType Directory -Path $output -Force | Out-Null
foreach ($test in @('DefaultTests', 'InputTests', 'PositiveTests')) {
    $sources = @($models | ForEach-Object { Join-Path $project $_ }) + (Join-Path $PSScriptRoot ($test + '.cs'))
    $exe = Join-Path $output ($test + '.exe')
    & $compiler /nologo /langversion:5 /warnaserror+ /optimize+ /target:exe "/out:$exe" /reference:System.dll /reference:System.Core.dll /reference:System.Xml.dll $sources
    if ($LASTEXITCODE -ne 0) { throw "Batch 129A $test compilation failed." }
    $assembly = [Reflection.Assembly]::LoadFrom($exe)
    if ([int]$assembly.EntryPoint.Invoke($null, $null) -ne 0) { throw "Batch 129A $test failed." }
}
