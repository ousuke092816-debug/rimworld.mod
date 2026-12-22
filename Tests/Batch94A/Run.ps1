$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$out = Join-Path $root 'work\batch94a-tests'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$files = @(
    'Source\Core\RationSupplyDeliveryModel.cs', 'Source\Core\RationSupplyDeliveryJournal.cs',
    'Source\Core\RationSupplyDeliveryXmlCodec.cs', 'Source\Core\SpentWitnessRetirementModel.cs',
    'Source\Core\SpentWitnessRetirementEngine.cs', 'Source\Core\SpentWitnessRetirementXmlCodec.cs',
    'Source\Colony\DelegatedLifeSimulationModel.cs', 'Source\Colony\DelegatedLifeXmlCodec.cs',
    'Source\Colony\SupplyTransferConflictPredicate.cs', 'Source\Colony\DelegatedSupplyAndLifeCoordinator.cs',
    'Source\Colony\DelegatedHealthAndTreatmentModel.cs', 'Source\Colony\DelegatedRescueHandoverModel.cs',
    'Source\Colony\DelegatedRescueHandoverEngine.cs', 'Source\Colony\BeginnerTutorialProgressModel.cs',
    'Source\Colony\ThirtyMinutePlaythroughContract.cs', 'Tests\PureTests\FakeSupplyDeliveryPorts.cs',
    'Tests\Batch94A\PlaythroughTests.cs'
) | ForEach-Object { Join-Path $root $_ }
$dll = Join-Path $out 'Batch94A.dll'
& 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe' /nologo /target:library /langversion:5 /warnaserror+ /r:System.Core.dll /r:System.Xml.dll /out:$dll $files
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$assembly = [Reflection.Assembly]::LoadFile($dll)
exit $assembly.GetType('PlaythroughTests').GetMethod('Main').Invoke($null, @())
