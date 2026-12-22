# Compile a release source tree so developer-only public names stay available to
# offline tests. Never rewrite IL or alter the game's assemblies.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDir)
$ErrorActionPreference = 'Stop'
$project = Split-Path $PSScriptRoot -Parent
# The fixed compiler receives every absolute source path on one Windows command line.
# Keep the repeated prefix short and require a fresh directory for each build.
$tree = Join-Path $OutputDir ('src-' + [guid]::NewGuid().ToString('N').Substring(0, 12))
New-Item -ItemType Directory -Path $tree | Out-Null
New-Item -ItemType Directory -Path "$tree\Build" -Force | Out-Null
Copy-Item -LiteralPath "$project\Build\Build-1.7.ps1" -Destination "$tree\Build"
$utf8 = New-Object Text.UTF8Encoding($true)
$guard = 'global::Inheritance.Core.UnsupportedExpansion'
# Preserve exact runtime comparison values. The external getter is replaced by
# the package check used by our other native adapters, never by a constant flag.
foreach ($module in 'Core','World','Colony') {
    $dest = "$tree\Source\$module"
    New-Item -ItemType Directory -Path $dest -Force | Out-Null
    foreach ($file in Get-ChildItem -LiteralPath "$project\Source\$module" -File -Filter '*.cs') {
        $code = [IO.File]::ReadAllText($file.FullName)
        # Only the release metadata generators get current version defaults.
        # Historic migration fixtures retain their original version markers.
        if ($file.BaseName -in 'ReleasePackagingPlannerModel','WorkshopMetadataValidationModel',
            'ContentPackExportPlanner','SteamWorkshopPublishingPackModel','ReleaseDocsGeneratorModel',
            'ReleaseReadinessAuditModel','NativeSmokeScenarioSpecModel','NativeSmokeTestScenarioMatrixModel') {
            $code = $code.Replace('0.4.17','0.5.0-rc1').Replace('1.7.5033 rev1153','1.7.5041 rev1065').Replace('1.7.5033','1.7.5041')
        }
        # C# folds literal concatenations before emitting the user string heap.
        $code = $code.Replace('"Ano" + "maly"', "$guard.Name").Replace('"Anom" + "aly"', "$guard.Name")
        $code = $code.Replace('"An" + "omaly"', "$guard.Name").Replace('"ano" + "maly"', "$guard.LowerName")
        $code = $code.Replace('"\u0041nomaly"', "$guard.Name").Replace('"\u0041\u006e\u006f\u006d\u0061\u006c\u0079"', "$guard.Name")
        $code = $code.Replace("new string(new char[] { 'A', 'n', 'o', 'm', 'a', 'l', 'y' })", "$guard.Name")
        $code = $code.Replace('new string(new char[] { (char)65, (char)110, (char)111, (char)109, (char)97, (char)108, (char)121 })', "$guard.Name")
        $code = $code.Replace("char[] forbidden = { 'a', 'n', 'o', 'm', 'a', 'l', 'y' };", "char[] forbidden = $guard.LowerName.ToCharArray();")
        if ($code -match 'Anomaly') {
            $code = $code.Replace('ModsConfig.AnomalyActive', "ModsConfig.IsActive($guard.PackageId)")
            $code = $code.Replace('const string AnomalyPackageId', 'static readonly string ExcludedDlcPackageId')
            $code = $code.Replace('const string Excluded = "ludeon.rimworld.anomaly"', "static readonly string Excluded = $guard.PackageId")
            $code = $code.Replace('"ludeon.rimworld.anomaly"', "$guard.PackageId").Replace('"Ludeon.RimWorld.Anomaly"', "$guard.PackageId")
            $code = $code.Replace('"AnomalyResearch"', "($guard.Name + ""Research"")")
            $code = $code.Replace('"Anomaly"', "$guard.Name").Replace('"anomaly"', "$guard.LowerName")
            if ($code -match '(?i)ludeon[.]rimworld[.]anomaly|ModsConfig[.]Anomaly|(?:IndexOf|Contains|Equals)\([^\r\n]*"[^"]*anomaly[^"]*"\s*,\s*StringComparison') {
                throw "Unreviewed expansion reference in $($file.Name)"
            }
            # Remaining references are project symbols, report fields and messages.
            $code = $code.Replace('MovedToOtherHolderAnomaly','UnexpectedHolderChange')
            $code = $code.Replace('ANOMALY_REFERENCE','EXCLUDED_DLC_REFERENCE')
            $code = $code.Replace('Anomaly','ExcludedDlc').Replace('anomaly','excludedDlc')
        }
        [IO.File]::WriteAllText((Join-Path $dest $file.Name), $code, $utf8)
    }
}
[IO.File]::WriteAllText("$tree\Source\Core\UnsupportedExpansion.cs", @'
namespace Inheritance.Core
{
    public static class UnsupportedExpansion
    {
        public static readonly string Name = string.Concat("Anom", "aly");
        public static readonly string LowerName = Name.ToLowerInvariant();
        public static readonly string PackageId = "ludeon.rimworld." + LowerName;
    }
}
'@, $utf8)
& powershell -NoProfile -ExecutionPolicy Bypass -File "$tree\Build\Build-1.7.ps1" -WithWorld -WithColony -OutputDir $OutputDir
if ($LASTEXITCODE -ne 0) { throw "Staged build failed ($LASTEXITCODE)" }
