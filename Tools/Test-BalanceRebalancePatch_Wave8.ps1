param(
    [string]$Candidate = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261218-wave8\patches\374a-BalanceRebalanceCandidate.xml'),
    [string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty','Ideology','Biotech','Odyssey')
foreach ($item in $Dlc) { if ($allowed -cnotcontains $item) { throw ('Unsupported DLC: ' + $item) } }
function Read-SafeXml([string]$Text) {
    if ($Text -match '(?i)anomaly') { throw 'Excluded DLC reference.' }
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $inputText = New-Object System.IO.StringReader($Text)
    $reader = [System.Xml.XmlReader]::Create($inputText, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose(); $inputText.Dispose() }
    foreach ($attr in $doc.SelectNodes('//@*')) {
        if ($attr.Name -match '^(MayRequire|MayRequireAnyOf|IfModActive|IfModNotActive)$') {
            foreach ($id in ($attr.Value -split '[,;\s]+' | Where-Object { $_ })) {
                if (@($allowed | Where-Object { $id -ieq ('Ludeon.RimWorld.' + $_) }).Count -eq 0) { throw ('Unsupported package: ' + $id) }
            }
        }
    }
    foreach ($match in [regex]::Matches($doc.OuterXml, '(?i)Ludeon\.RimWorld\.[A-Za-z0-9_]+')) {
        if (@($allowed | Where-Object { $match.Value -ieq ('Ludeon.RimWorld.' + $_) }).Count -eq 0) { throw ('Unsupported package: ' + $match.Value) }
    }
    return ,$doc
}
function Expect-Rejection([string]$Text) {
    $rejected = $false
    try { $null = Read-SafeXml $Text } catch { $rejected = $true }
    if (-not $rejected) { throw 'Negative self-test was accepted.' }
}
Expect-Rejection '<Patch>'
Expect-Rejection '<!DOCTYPE Patch [<!ENTITY x "x">]><Patch>&x;</Patch>'
Expect-Rejection '<Patch MayRequire="Ludeon.RimWorld.Anomaly" />'
Expect-Rejection '<Patch MayRequire="Ludeon.RimWorld.Unknown" />'
$doc = Read-SafeXml ([System.IO.File]::ReadAllText($Candidate))
if ($doc.DocumentElement.Name -cne 'Patch') { throw 'Expected Patch root.' }
$ops = @($doc.SelectNodes('/Patch/Operation'))
if ($ops.Count -ne 1 -or $ops[0].GetAttribute('Class') -cne 'PatchOperationReplace' -or $ops[0].SelectSingleNode('xpath').InnerText -cne 'Defs/ThingDef[defName="INH_Exch_CoastalScoutGear"]/statBases/WorkToMake' -or $ops[0].SelectSingleNode('value/WorkToMake').InnerText -cne '1820') { throw 'Unexpected candidate operations.' }
Write-Output 'PASS: XML syntax, equipment operation, DLC checks, four negative self-tests.'
Write-Output 'FAIL: candidate has no xenotype or gene metabolism changes; full post-patch metabolism cannot be established from this patch.'
throw 'Metabolism -2..0 verification incomplete.'
