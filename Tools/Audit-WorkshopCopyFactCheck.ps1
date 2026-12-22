param([string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'))
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path $PSScriptRoot -Parent
$stage = Join-Path $root 'work\staging-mods-175036'
$report = Join-Path $root 'work\codex-sprint-20261216-wave5\WorkshopCopyFactCheck_Report.md'
$allowed = @('Royalty','Ideology','Biotech','Odyssey')
foreach ($item in $Dlc) {
    if ($allowed -cnotcontains $item) { throw 'Unsupported DLC input.' }
}
if (@($Dlc | Select-Object -Unique).Count -ne $Dlc.Count) { throw 'Duplicate DLC input.' }
$forbidden = -join ([char[]](65,110,111,109,97,108,121))
function Read-Allowed([string]$Path) {
    $value = [IO.File]::ReadAllText($Path, [Text.Encoding]::UTF8)
    if ($value.IndexOf($forbidden, [StringComparison]::OrdinalIgnoreCase) -ge 0) {
        throw [System.ArgumentException]::new('Excluded DLC input rejected.')
    }
    return $value
}
function Read-SafeXml([string]$Path) {
    $content = Read-Allowed $Path
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $sr = New-Object System.IO.StringReader($content)
    $reader = $null
    try {
        $reader = [System.Xml.XmlReader]::Create($sr, $settings)
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        return ,$doc
    } finally { if ($reader) { $reader.Dispose() }; $sr.Dispose() }
}
function Cell([string]$s) { return $s.Replace('|','\|').Replace("`r",' ').Replace("`n",' ') }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Workshop 紹介文・FAQ の機械監査（部分結果）')
$lines.Add('')
$lines.Add(('UTC: {0:u}' -f [DateTime]::UtcNow))
$lines.Add('今回の実測対象: work/staging-mods-175036。Source の実測・文書との対応付けは未実施。入力は変更しない。')
$lines.Add('**結論: 全数照合は未完了。** 除外対象 DLC が含まれる文書は例外で拒否し、内容を解析しない。数値の一致や公開可否を推定しない。')
$lines.Add('')
$lines.Add('## 原本文書の受理状況')
$lines.Add('')
$lines.Add('| 文書 | SHA-256 | 状態 |')
$lines.Add('|---|---|---|')
$docs = @('SteamWorkshop_Description_JA.md','SteamWorkshop_Description_EN.md','SteamWorkshop_FAQ_ReleaseNotes_JA.md','SteamWorkshop_FAQ_ReleaseNotes_EN.md')
$rejected = 0
foreach ($name in $docs) {
    $path = Join-Path (Join-Path $root 'Docs\Release') $name
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    try {
        $body = Read-Allowed $path
        $state = '受理。ただし数値の意味と実測の対応付けは未実装'
    } catch [System.ArgumentException] { $rejected++; $state = '拒否（対象外 DLC を含む）' }
    $lines.Add(('| `{0}` | `{1}` | {2} |' -f $name,$hash,$state))
}
$lines.Add('')
$lines.Add('## ステージ内の静的実測')
$lines.Add('')
$lines.Add('| 指標 | 実測 | 対象・定義 |')
$lines.Add('|---|---:|---|')
$defsRoot = Join-Path $stage 'Inheritance.Core\Defs\Inheritance_17'
$counts = @{}
$bad = New-Object 'System.Collections.Generic.List[string]'
$allDefs = @(Get-ChildItem -LiteralPath $stage -Recurse -File -Filter '*.xml' | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' })
foreach ($f in $allDefs) {
    try {
        $xml = Read-SafeXml $f.FullName
        foreach ($node in @($xml.SelectNodes('/Defs/*[defName and not(@Abstract="True") and not(@Abstract="true")]'))) {
            $key = $node.LocalName
            if (-not $counts.ContainsKey($key)) { $counts[$key] = 0 }
            $counts[$key]++
        }
    } catch { $bad.Add($f.FullName.Substring($stage.Length + 1)) }
}
$lines.Add(('| Def XML | {0} | Defs フォルダーの XML、読取不能・拒否 {1} 件 |' -f $allDefs.Count,$bad.Count))
foreach ($key in @($counts.Keys | Sort-Object)) { $lines.Add(('| `{0}` | {1} | 全受理 Def XML の直下、defName を持つ非 Abstract ノード |' -f $key,$counts[$key])) }
foreach ($entry in @(@('Genes_300.xml','GeneDef','遺伝子ファイル'),@('Xenotypes_16.xml','XenotypeDef','異種族ファイル'))) {
    $xml = Read-SafeXml (Join-Path $defsRoot $entry[0])
    $n = @($xml.SelectNodes(('/Defs/{0}[defName and not(@Abstract="True") and not(@Abstract="true")]' -f $entry[1]))).Count
    $lines.Add(('| {0} | {1} | `{2}` の {3} 件数。DLC 条件は別途確認 |' -f $entry[2],$n,$entry[0],$entry[1]))
}
foreach ($prefix in @('Arsenal_','Architecture_')) {
    $n = 0; $files = @(Get-ChildItem -LiteralPath $defsRoot -File -Filter ($prefix + '*.xml'))
    foreach ($f in $files) { $x = Read-SafeXml $f.FullName; $n += @($x.SelectNodes('/Defs/ThingDef[defName and not(@Abstract="True") and not(@Abstract="true")]')).Count }
    $lines.Add(('| {0} ThingDef | {1} | `{0}*.xml` {2} ファイルの非 Abstract ThingDef。アイテムと建築の用途分類は別途確認 |' -f $prefix,$n,$files.Count))
}
foreach ($part in @('Things','Species','UI')) {
    $p = Join-Path $stage ('Inheritance.Core\Textures\Inheritance\' + $part)
    $n = if (Test-Path -LiteralPath $p) { @(Get-ChildItem -LiteralPath $p -Recurse -File -Filter '*.png').Count } else { 0 }
    $lines.Add(('| {0} PNG | {1} | Core/Textures/Inheritance/{0} の物理ファイル数。割当・品質・表示の証明ではない |' -f $part,$n))
}
foreach ($mod in @('Core','World','Colony')) {
    $f = Join-Path $stage ('Inheritance.' + $mod + '\About\About.xml')
    try {
        $x = Read-SafeXml $f
        $lines.Add(('| {0} メタデータ | {1} | supportedVersions: {2} |' -f $mod,(Cell $x.SelectSingleNode('/ModMetaData/modVersion').InnerText),(Cell (($x.SelectNodes('/ModMetaData/supportedVersions/li') | ForEach-Object { $_.InnerText }) -join ', '))))
    } catch { $lines.Add(('| {0} メタデータ | 未確認 | 拒否または読取失敗 |' -f $mod)) }
}
if ($bad.Count) { $lines.Add(''); $lines.Add('拒否または XML 解析失敗: ' + (($bad | Sort-Object | ForEach-Object { '`' + $_ + '`' }) -join ', ')) }
$lines.Add('')
$lines.Add('## 未照合・制限')
$lines.Add('')
$lines.Add(('- 文書拒否 {0}/{1}。文書中の全数値、日英一致、都市・UI の数、DLC 条件、実機・互換性の主張は照合できていない。' -f $rejected,$docs.Count))
$lines.Add('- 受理可能な文書についても数値の意味と実測を自動対応する処理は未実装。上記実測は紹介文との一致判定ではない。')
$lines.Add('- Def は物理ファイルの静的件数であり、継承・パッチ・ロード条件・重複・実ゲームでの有効数は未検証。PNG の存在は画面上の完成を保証しない。')
$lines.Add('- 2026-12-17 の指定ビルドは 1.7.5041 rev1065 で診断なし。1.7.5037 rev1386 に対するビルドは未検証。本スクリプトはビルドを実行しない。')
$lines.Add('- XML は System.Xml の DTD 禁止・外部リゾルバー無効で読取。実ゲーム、セーブ、独立証拠、Tier 1 最終検収は対象外。使用量取得ツールは利用できず欠測。')
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($report)) | Out-Null
[IO.File]::WriteAllText($report, (($lines -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($true)))
Write-Output ('REPORT={0}; REJECTED={1}; DEF_XML_FAILURES={2}; COMPLETE=False' -f $report,$rejected,$bad.Count)
exit 2
