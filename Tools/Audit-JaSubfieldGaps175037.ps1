[CmdletBinding()]
param(
    [string]$StageRoot,
    [string]$ReportPath,
    [string[]]$ActiveDlc = @('Royalty','Ideology','Biotech','Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
if (-not $StageRoot) { $StageRoot = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\staging-mods-175036' }
if (-not $ReportPath) { $ReportPath = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261216-wave5\JaSubfieldGaps_Report.md' }
$allowed = @('Royalty','Ideology','Biotech','Odyssey')
foreach ($dlc in $ActiveDlc) { if ($allowed -inotcontains $dlc) { throw "Unsupported DLC: $dlc" } }
if ($ActiveDlc.Count -ne 4 -or @($ActiveDlc | Sort-Object -Unique).Count -ne 4) { throw 'Exactly the four supported DLCs are required.' }
$stage = [IO.Path]::GetFullPath($StageRoot).TrimEnd([char[]]'\/')
$report = [IO.Path]::GetFullPath($ReportPath)
$work = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'work')).TrimEnd([char[]]'\/')
if (-not (Test-Path -LiteralPath $stage -PathType Container)) { throw 'Stage root does not exist.' }
if (-not $report.StartsWith($work + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or $report.StartsWith($stage + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be in work and outside stage.' }
function Relative([string]$Path) { return $Path.Substring($stage.Length).TrimStart([char[]]'\/').Replace('\','/') }
function Cell([string]$Text) { return $Text.Replace('|','\|').Replace('`','\`').Replace("`r",' ').Replace("`n",' ') }
function Read-SafeXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path,$settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        foreach ($node in $doc.SelectNodes('//*')) {
            foreach ($attr in @('IfModActive','MayRequire','MayRequireAnyOf')) {
                if ($node.HasAttribute($attr)) {
                    foreach ($condition in ($node.GetAttribute($attr) -split ',')) {
                        $id = $condition.Trim()
                        $packages = @('ludeon.rimworld.royalty','ludeon.rimworld.ideology','ludeon.rimworld.biotech','ludeon.rimworld.odyssey','erdelf.humanoidalienraces')
                        if ($packages -inotcontains $id) { throw "Unsupported XML condition '$id' in $Path" }
                    }
                }
            }
        }
        return ,$doc
    } finally { $reader.Dispose() }
}
function Collect-Leaves([System.Xml.XmlElement]$Node, [string]$Prefix, $Fields) {
    $children = @($Node.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element })
    if ($children.Count -eq 0) { $Fields.Add([pscustomobject]@{Field=$Prefix; Value=$Node.InnerText}); return }
    $index = 0
    foreach ($child in $children) {
        if ($child.LocalName -ceq 'li') { $part = [string]$index; $index++ } else { $part = $child.LocalName }
        Collect-Leaves $child ($Prefix + '.' + $part) $Fields
    }
}
$all = @(Get-ChildItem -LiteralPath $stage -Recurse -Force | Sort-Object FullName)
foreach ($item in $all) {
    if (($item.Attributes -band [IO.FileAttributes]::ReparsePoint) -ne 0) { throw "Reparse point in stage: $($item.FullName)" }
    if ((Relative $item.FullName) -match '(?i)(^|[/\\._-])anomaly([/\\._-]|$)') { throw "Unsupported Anomaly input: $($item.FullName)" }
}
$xml = @($all | Where-Object { -not $_.PSIsContainer -and $_.Extension -ieq '.xml' })
$loadFiles = @($xml | Where-Object { $_.Name -ieq 'LoadFolders.xml' })
foreach ($file in $loadFiles) { $null = Read-SafeXml $file.FullName }
$defs = @($xml | Where-Object { (Relative $_.FullName) -match '(^|/)Defs/' })
$langs = @($xml | Where-Object { (Relative $_.FullName) -match '(^|/)Languages/Japanese/DefInjected/([^/]+)/.+\.xml$' })
if ($defs.Count -eq 0 -or $langs.Count -eq 0) { throw 'Missing Defs or Japanese DefInjected input.' }
$translations = New-Object System.Collections.Hashtable ([StringComparer]::Ordinal)
foreach ($file in $langs) {
    $rel = Relative $file.FullName
    if ($rel -notmatch '(^|/)Languages/Japanese/DefInjected/([^/]+)/.+\.xml$') { throw "Unexpected path: $rel" }
    $type = $Matches[2]
    $doc = Read-SafeXml $file.FullName
    if ($doc.DocumentElement.LocalName -cne 'LanguageData') { throw "Unexpected language root: $rel" }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        $key = $type + '|' + $node.LocalName
        if (-not $translations.ContainsKey($key)) { $translations[$key] = New-Object 'System.Collections.Generic.List[object]' }
        $translations[$key].Add([pscustomobject]@{Text=$node.InnerText; File=$rel})
    }
}
$rows = New-Object 'System.Collections.Generic.List[object]'
$selected = 0; $present = 0
foreach ($file in $defs) {
    $rel = Relative $file.FullName
    $doc = Read-SafeXml $file.FullName
    if ($doc.DocumentElement.LocalName -cne 'Defs') { throw "Unexpected Defs root: $rel" }
    foreach ($def in $doc.DocumentElement.ChildNodes) {
        if ($def.NodeType -ne [System.Xml.XmlNodeType]::Element -or $def.GetAttribute('Abstract') -ieq 'true') { continue }
        $name = $def.SelectSingleNode('defName')
        if ($null -eq $name -or [string]::IsNullOrWhiteSpace($name.InnerText)) { throw "Def without defName: $rel" }
        $type = $def.LocalName
        if ($type -ceq 'AlienRace.ThingDef_AlienRace') { $type = 'ThingDef' }
        $fields = New-Object 'System.Collections.Generic.List[object]'
        foreach ($field in @('description','letterLabel','letterText')) {
            foreach ($node in $def.SelectNodes('./' + $field)) { Collect-Leaves $node $field $fields }
        }
        foreach ($node in $def.SelectNodes('./stages/li[1]/*')) { Collect-Leaves $node ('stages.0.' + $node.LocalName) $fields }
        foreach ($toolsNode in $def.SelectNodes('./tools')) {
            $index = 0
            foreach ($tool in $toolsNode.SelectNodes('./li')) {
                foreach ($label in $tool.SelectNodes('./label')) { Collect-Leaves $label ('tools.' + $index + '.label') $fields }
                $index++
            }
        }
        foreach ($field in $fields) {
            $selected++
            $key = $name.InnerText.Trim() + '.' + $field.Field
            $id = $type + '|' + $key
            $entries = @(); if ($translations.ContainsKey($id)) { $entries = @($translations[$id].ToArray()) }
            if ($entries.Count -gt 0 -and @($entries | Where-Object { -not [string]::IsNullOrWhiteSpace($_.Text) }).Count -gt 0) { $present++; continue }
            $status = if ($entries.Count -eq 0) { 'missing' } else { 'empty' }
            $translationFiles = @($entries | ForEach-Object { $_.File }) -join '; '
            $rows.Add([pscustomobject]@{Type=$type; Key=$key; Status=$status; Source=$field.Value; File=$rel; Translations=$translationFiles})
        }
    }
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 日本語 DefInjected サブフィールド欠落一覧（静的監査）')
$lines.Add('')
$lines.Add('対象: ステージ内の全 Defs XML と日本語 DefInjected XML。Royalty / Ideology / Biotech / Odyssey および HAR 条件付きファイルを含む静的な和集合。XML の条件は検証するが有効構成ごとの絞り込みはしない。')
$lines.Add('明示された具象 Def の直下 description / letterLabel / letterText、stages の先頭 li の全末端、tools の各 li の label を照合。数値や空の原文も含むため翻訳対象としての適否は個別確認する。数値は li のゼロ始まり位置。')
$lines.Add('同一 DefType とキーを全ファイル横断で照合。キー不在を missing、存在するが値がすべて空白を empty とする。非空なら文字種・品質・重複・条件一致を問わず存在扱い。継承、パッチ、ロード順、ゲーム内適用は未評価。')
$lines.Add(('Defs XML {0}、日本語 DefInjected XML {1}、対象フィールド {2}、非空キーあり {3}、欠落・空 {4}。件数は原文フィールド単位。' -f $defs.Count,$langs.Count,$selected,$present,$rows.Count))
$lines.Add('')
$lines.Add('| DefType | DefInjected キー | 状態 | 原文 | 原本 XML | 空の翻訳 XML |')
$lines.Add('|---|---|---|---|---|---|')
foreach ($row in ($rows | Sort-Object Type,Key,File)) {
    $lines.Add(('| `{0}` | `{1}` | {2} | {3} | `{4}` | {5} |' -f (Cell $row.Type),(Cell $row.Key),$row.Status,(Cell $row.Source),(Cell $row.File),(Cell $row.Translations)))
}
[void][IO.Directory]::CreateDirectory((Split-Path -Parent $report))
[IO.File]::WriteAllLines($report,$lines,(New-Object System.Text.UTF8Encoding($true)))
Write-Output ("Report: {0}; selected={1} present={2} gaps={3}" -f $report,$selected,$present,$rows.Count)
