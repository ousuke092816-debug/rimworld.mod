$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$exe = Join-Path $root 'work\batch93a-tests\Batch93ATests.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw 'Run Tests/Batch93A/Run.ps1 first.' }
[Reflection.Assembly]::LoadFrom($exe) | Out-Null
$sourceRoot = Join-Path $root 'work\generated-packs-175033'
if (-not (Test-Path -LiteralPath $sourceRoot -PathType Container)) { throw 'Generated pack inputs not found.' }
$files = @(Get-ChildItem -LiteralPath $sourceRoot -Filter 'Defs.xml' -File -Recurse | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No generated definition files found.' }
$docs = [string[]]@($files | ForEach-Object { [IO.File]::ReadAllText($_.FullName) })
$inventory = [string[]]@([Inheritance.Core.AssetPathFallbackRegistryModel]::CoreFallback)
$registry = [Inheritance.Core.AssetPathFallbackRegistryModel]::Scan($docs, $inventory)
foreach ($doc in $docs) { [void]$registry.Rewrite($doc, $true) }
Write-Output ('Audited {0} generated Defs.xml files, {1} tag/path pairs; inventory contains the Core fallback only. Digest: {2}' -f $files.Count, $registry.Entries.Count, $registry.StateDigest)
