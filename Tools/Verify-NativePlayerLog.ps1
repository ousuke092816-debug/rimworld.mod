[CmdletBinding()]
param(
    [string]$LogPath = "",
    [string]$ScenarioName = "ManualSmoke",
    [string]$ReportOut = ""
)

$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($LogPath)) {
    $defaultLog = Join-Path $env:USERPROFILE "AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Player.log"
    if (Test-Path -LiteralPath $defaultLog) { $LogPath = $defaultLog }
}

if ([string]::IsNullOrWhiteSpace($LogPath) -or -not (Test-Path -LiteralPath $LogPath)) {
    Write-Output "VERDICT=NOT_EXECUTED reason=Player.log not found (pass -LogPath <path>)"
    exit 2
}

$lines = Get-Content -LiteralPath $LogPath -Encoding UTF8 -ErrorAction Stop
$sha256 = (Get-FileHash -LiteralPath $LogPath -Algorithm SHA256).Hash.ToLowerInvariant()

$errorPatterns = @(
    @{ Code = "NATIVE_ERROR";       Regex = '^(?:\d\d:\d\d:\d\d\s+)?ERROR\s|\[INH-SMOKE\]\s+FAIL\b' }
    @{ Code = "XML_ERROR";          Regex = 'XML error:|DirectXmlToObject|XML format error' },
    @{ Code = "CROSS_REF_ERROR";    Regex = 'Could not resolve cross-reference' },
    @{ Code = "CONFIG_ERROR";       Regex = 'Config error in ' },
    @{ Code = "TYPE_LOAD_ERROR";    Regex = 'TypeLoadException|MissingMethodException|MissingFieldException|Could not find type ' },
    @{ Code = "NULL_REF_ERROR";     Regex = 'NullReferenceException' },
    @{ Code = "TICK_EXCEPTION";     Regex = 'Exception ticking|Root level exception in Update|Exception in WorldComponentTick' },
    @{ Code = "PATCH_ERROR";        Regex = 'PatchOperation.*failed|Error in PatchOperation' },
    @{ Code = "INHERITANCE_ERROR";  Regex = '\[Inheritance.*\].*(Error|Exception|failed|faulted|InvalidOperationException)' }
)

$findings = New-Object System.Collections.Generic.List[object]
$hasInheritanceLoad = $false
$rimWorldVersion = "unknown"

for ($i = 0; $i -lt $lines.Count; $i++) {
    $line = $lines[$i]
    if ($rimWorldVersion -eq "unknown" -and $line -match 'RimWorld\s+1\.\d+\.\d+[^\r\n]*') {
        $rimWorldVersion = $Matches[0].Trim()
    }
    if ($line -match '\[Inheritance\] Core ') {
        $hasInheritanceLoad = $true
    }
    foreach ($pat in $errorPatterns) {
        if ($line -match $pat.Regex) {
            $findings.Add([pscustomobject]@{
                LineNumber = ($i + 1)
                Code       = $pat.Code
                Text       = if ($line.Length -gt 240) { $line.Substring(0, 240) + "..." } else { $line }
            })
            break
        }
    }
}

$verdict = if (-not $hasInheritanceLoad) {
    "FAIL_MOD_NOT_LOADED"
} elseif ($findings.Count -gt 0) {
    "FAIL_RED_ERRORS"
} else {
    "PASS_CLEAN_LOG"
}

$summary = [pscustomobject]@{
    CheckedAtUtc       = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    ScenarioName       = $ScenarioName
    LogPath            = $LogPath
    LogSha256          = $sha256
    TotalLines         = $lines.Count
    RimWorldVersion    = $rimWorldVersion
    InheritanceLoaded  = $hasInheritanceLoad
    RedErrorCount      = $findings.Count
    Verdict            = $verdict
    Findings           = $findings
}

if (-not [string]::IsNullOrWhiteSpace($ReportOut)) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ReportOut) | Out-Null
    $summary | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ReportOut -Encoding UTF8
}

Write-Output ("VERDICT={0} version=""{1}"" loaded={2} errors={3} lines={4} sha256={5}" -f $verdict, $rimWorldVersion, $hasInheritanceLoad, $findings.Count, $lines.Count, $sha256)
if ($findings.Count -gt 0) {
    $findings | Select-Object -First 25 | ForEach-Object {
        Write-Output ("  L{0} [{1}] {2}" -f $_.LineNumber, $_.Code, $_.Text)
    }
    exit 1
}
if ($verdict -ne "PASS_CLEAN_LOG") { exit 1 }
exit 0
