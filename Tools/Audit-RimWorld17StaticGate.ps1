[CmdletBinding()]
param(
    [string]$ProjectRoot = "C:\Inheritance",
    [string]$GeneratedPacksDir = "C:\Inheritance\work\generated-packs-175033",
    [string]$ReportJsonPath = "C:\Inheritance\work\tier1-static-gate-report.json"
)

$ErrorActionPreference = "Stop"

$findings = New-Object System.Collections.Generic.List[object]
function Add-Finding([string]$sev, [string]$code, [string]$file, [int]$line, [string]$detail) {
    $rel = if ($file.StartsWith($ProjectRoot, [StringComparison]::OrdinalIgnoreCase)) {
        $file.Substring($ProjectRoot.Length).TrimStart('\', '/') -replace '\\', '/'
    } else { $file }
    $findings.Add([pscustomobject]@{
        Severity = $sev
        Code     = $code
        File     = $rel
        Line     = $line
        Detail   = $detail
    })
}

# 1. Scan all C# sources under Source/
$csFiles = Get-ChildItem -LiteralPath (Join-Path $ProjectRoot "Source") -Recurse -Filter "*.cs" -File | Sort-Object FullName
$driftPatterns = @(
    @{ Code = "TERM_DRIFT_STARMOUND"; Pattern = "星塚"; Expected = "星墓" },
    @{ Code = "TERM_DRIFT_SKYMARK";   Pattern = "天標"; Expected = "空標" },
    @{ Code = "TERM_DRIFT_SWARM";     Pattern = "リダクション群体"; Expected = "還元群" },
    @{ Code = "TERM_DRIFT_SWARM2";    Pattern = "還元群体"; Expected = "還元群" }
)
$badRimWorldTokens = @(
    @{ Code = "INVALID_RW_FIELD"; Pattern = "orbitalTraderKinds"; Detail = "FactionDef has no orbitalTraderKinds field in RimWorld 1.7" },
    @{ Code = "INVALID_RW_TEX";   Pattern = "Things/Building/Misc/MonumentMarker"; Detail = "MonumentMarker texture does not exist in Core 1.7" }
)

foreach ($f in $csFiles) {
    $lines = Get-Content -LiteralPath $f.FullName -Encoding UTF8
    $isValidatorOrAuditor = ($f.Name -match 'Auditor|Validator|Gate|Glossary|Lint|Migration|Diff')
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $ln = $lines[$i]
        if ($ln -match 'using\s+System\.Xml\.Linq') {
            Add-Finding "P0" "FORBIDDEN_XML_LINQ" $f.FullName ($i + 1) "System.Xml.Linq is not in Build-1.7.ps1 30 fixed refs"
        }
        if (-not $isValidatorOrAuditor) {
            $trimmed = $ln.TrimStart()
            $isComment = $trimmed.StartsWith("//")
            if (-not $isComment) {
                foreach ($dp in $driftPatterns) {
                    if ($ln.Contains($dp.Pattern)) {
                        Add-Finding "P2" $dp.Code $f.FullName ($i + 1) ("Found '$($dp.Pattern)' (canonical: '$($dp.Expected)')")
                    }
                }
                foreach ($bt in $badRimWorldTokens) {
                    if ($ln.Contains($bt.Pattern)) {
                        Add-Finding "P0" $bt.Code $f.FullName ($i + 1) $bt.Detail
                    }
                }
            }
        }
    }
}

# 2. Scan all XML files in GeneratedPacksDir and Mods/
$xmlRoots = @((Join-Path $ProjectRoot "Mods"))
if (Test-Path -LiteralPath $GeneratedPacksDir) { $xmlRoots += $GeneratedPacksDir }
$xmlFiles = @()
foreach ($r in $xmlRoots) {
    $xmlFiles += Get-ChildItem -LiteralPath $r -Recurse -Filter "*.xml" -File -ErrorAction SilentlyContinue
}
$xmlFiles = $xmlFiles | Sort-Object FullName

$xmlSettings = New-Object System.Xml.XmlReaderSettings
$xmlSettings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
$xmlSettings.XmlResolver = $null

$xmlChecked = 0
foreach ($xf in $xmlFiles) {
    $xmlChecked++
    $raw = Get-Content -LiteralPath $xf.FullName -Raw -Encoding UTF8
    if ($xf.FullName -notmatch 'Audit|Lint|Manifest|Report' -and $raw -match 'ludeon\.rimworld\.anomaly') {
        Add-Finding "P0" "ANOMALY_IN_XML" $xf.FullName 1 "Generated/Mod XML contains Anomaly package reference"
    }
    foreach ($dp in $driftPatterns) {
        if ($raw.Contains($dp.Pattern)) {
            Add-Finding "P2" ($dp.Code + "_XML") $xf.FullName 1 ("XML contains '$($dp.Pattern)' (canonical: '$($dp.Expected)')")
        }
    }

    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    try {
        $sr = New-Object System.IO.StringReader($raw)
        $xr = [System.Xml.XmlReader]::Create($sr, $xmlSettings)
        $doc.Load($xr)
        $xr.Close(); $sr.Close()
    } catch {
        Add-Finding "P0" "XML_PARSE_ERROR" $xf.FullName 1 $_.Exception.Message
        continue
    }

    $root = $doc.DocumentElement
    if ($null -eq $root) { continue }
    $normPath = $xf.FullName -replace '\\', '/'
    if ($normPath -match '/Defs/' -and $root.Name -ne 'Defs') {
        Add-Finding "P0" "NON_DEFS_ROOT_UNDER_DEFS" $xf.FullName 1 ("Root element is <$($root.Name)> under Defs/")
    }
    if ($root.Name -eq 'Defs') {
        foreach ($node in $root.ChildNodes) {
            if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $el = [System.Xml.XmlElement]$node
            $isAbs = [string]::Equals($el.GetAttribute("Abstract"), "True", [StringComparison]::OrdinalIgnoreCase)
            $defNameNode = $el.SelectSingleNode("defName")
            if ($isAbs -and $null -ne $defNameNode) {
                Add-Finding "P0" "ABSTRACT_WITH_DEFNAME" $xf.FullName 1 ("<$($el.Name)> has both Abstract=True and defName=$($defNameNode.InnerText)")
            }
            if ($null -ne $defNameNode) {
                $dn = $defNameNode.InnerText.Trim()
                if ($dn -notmatch '^[A-Za-z0-9_]+$') {
                    Add-Finding "P0" "INVALID_DEFNAME" $xf.FullName 1 ("Invalid defName '$dn' in <$($el.Name)>")
                }
            }
        }
    }
}

$p0 = @($findings | Where-Object { $_.Severity -eq 'P0' }).Count
$p1 = @($findings | Where-Object { $_.Severity -eq 'P1' }).Count
$p2 = @($findings | Where-Object { $_.Severity -eq 'P2' }).Count

$report = [pscustomobject]@{
    CheckedAtUtc = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")
    CsFilesScanned = $csFiles.Count
    XmlFilesScanned = $xmlChecked
    P0Count = $p0
    P1Count = $p1
    P2Count = $p2
    TotalFindings = $findings.Count
    Findings = $findings
}
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ReportJsonPath) | Out-Null
$report | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath $ReportJsonPath -Encoding UTF8

Write-Output ("STATIC_GATE cs={0} xml={1} P0={2} P1={3} P2={4} total={5}" -f $csFiles.Count, $xmlChecked, $p0, $p1, $p2, $findings.Count)
foreach ($item in $findings) {
    Write-Output ("  [{0}] {1} {2}:{3} -- {4}" -f $item.Severity, $item.Code, $item.File, $item.Line, $item.Detail)
}
