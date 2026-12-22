param(
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-terra-wave12\533a-FullBalanceMatrixReport.md'
$reviewed = Join-Path $root 'Tools\ReviewedContent\Inheritance.Core\Defs\Inheritance_17\449a-SixCultureHeirlooms_Defs.xml'
& (Join-Path $PSScriptRoot 'Audit-GameBalance175037.ps1') -Report $report -Game $Game
function Read-SafeXml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { $reader.Dispose() }
}
function Field($node, [string]$path) {
    $v = $node.SelectSingleNode($path)
    if ($null -eq $v) { return '未記載' }
    return $v.InnerText.Trim().Replace('|','/')
}
$hash = (Get-FileHash -LiteralPath $reviewed -Algorithm SHA256).Hash
$doc = Read-SafeXml $reviewed
$items = @($doc.SelectNodes('/Defs/ThingDef[starts-with(defName,"INH_Heirloom_")]'))
if ($items.Count -ne 18) { throw "Expected 18 reviewed heirlooms; found $($items.Count)" }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('')
$lines.Add('## 名工家宝 18 種：ReviewedContent 原本')
$lines.Add('材料・工数は直記値のみ。未記載はゼロを意味しない。実装上の機能や継承後の値は未検証。')
$lines.Add('| defName | 市場価値 | HP | 材料 | 製造工数 |')
$lines.Add('|---|---:|---:|---|---:|')
foreach ($n in $items) {
    $cost = @($n.SelectNodes('costList/*') | ForEach-Object { $_.Name + ':' + $_.InnerText.Trim() }) -join ', '
    if (-not $cost) { $cost = '未記載' }
    $lines.Add(('| {0} | {1} | {2} | {3} | {4} |' -f (Field $n 'defName'),(Field $n 'statBases/MarketValue'),(Field $n 'statBases/MaxHitPoints'),$cost,(Field $n 'statBases/WorkToMake')))
}
if ((Get-FileHash -LiteralPath $reviewed -Algorithm SHA256).Hash -ne $hash) { throw 'Reviewed input changed during audit.' }
$lines.Add(('原本: `{0}` SHA-256 `{1}`' -f $reviewed,$hash))
$lines.Add('')
$lines.Add('## 比較上の未解決事項')
$lines.Add('本レポートはバニラ装備・建築の対応品と基準値を抽出しておらず、対バニラ比較マトリクスとしては未完成。射撃 DPS・貫通、近接の実効 DPS、素材・品質・継承・パッチ後の値は未算出。外れ値は内部群の明記値による候補であり、バニラ比の外れ値ではない。')
$lines.Add('ゼノタイプの表は遺伝子明記値の単純合計であり、実効代謝ではない。')
[IO.File]::AppendAllLines($report, $lines, (New-Object Text.UTF8Encoding($false)))
Write-Output ('Reviewed heirlooms: ' + $items.Count)
