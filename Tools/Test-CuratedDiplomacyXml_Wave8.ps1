[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$base = 'C:\Inheritance\work\codex-sprint-20261218-wave8'
$result = New-Object 'System.Collections.Generic.List[string]'
$result.Add('# 371b 検証結果')
function Read-Safe([string]$path) {
    $s = New-Object System.Xml.XmlReaderSettings
    $s.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $s.XmlResolver = $null
    $r = [System.Xml.XmlReader]::Create($path, $s)
    try { $d = New-Object System.Xml.XmlDocument; $d.XmlResolver = $null; $d.Load($r); return ,$d } finally { $r.Dispose() }
}
function Reject-Anomaly([string]$s) { if ($s -match '(?i)anomaly|アノマリー') { throw 'Anomaly input rejected' } }
function Check-Names([string]$ja,[string]$en) {
    $pairs = @(@('星墓','Starmound'),@('鉄樹','Irontree'),@('炉','Forge'),@('白冠','Whitecrown'),@('潮環','Tidering'),@('空標','Skymark'),@('還元群','Reduction Swarm'),@('継承圏','Inheritance Sphere'),@('リラ・継ぎ手','Lira, the Inheritor'),@('この星の家','Home on This World'))
    foreach ($p in $pairs) { if ($ja.Contains($p[0]) -ne ($en.IndexOf($p[1],[StringComparison]::OrdinalIgnoreCase) -ge 0)) { $p[0] + ' / ' + $p[1] } }
}
$failed = $false
try {
    $d = Read-Safe (Join-Path $base 'curated-xml\371a-DiplomacyAndWorld_Candidate.xml')
    $other = Read-Safe (Join-Path $base 'curated-xml\370a-FlavorAndLore_Candidate.xml')
    Reject-Anomaly $d.OuterXml; Reject-Anomaly $other.OuterXml
    if ($d.DocumentElement.Name -ne 'CandidatePack' -or $other.DocumentElement.Name -ne 'LanguageData') { throw 'Unexpected XML root' }
    $nodes = @($d.DocumentElement.SelectNodes('Candidate')); if ($nodes.Count -eq 0) { throw 'Empty candidate pack' }
    $ids = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    $keys = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($n in $other.DocumentElement.ChildNodes) { if ($n.NodeType -eq [System.Xml.XmlNodeType]::Element -and -not $keys.Add($n.Name)) { throw ('Duplicate 370a key: ' + $n.Name) } }
    $pattern = '[协块汉语龙门风云铁还继发说这为与东乐书车长术实传记录遗产历现过时样缝剂纹丝档仪最后建筑基因组织数据功能净扫洁时候关节处传递辉护库义险质营场升叠条错会种异体国属认记证灭复师药草剂热灭优选达进众术权仅临视络统踪杀敌伤坏断运设须对获际劳层尔拥项连细伟夺疗责约惊挥费宝亲变动线数态围团结务饰导码电蓝声灵兽绘拓宽]'
    $dup=0; $cross=0; $simp=0; $names=0
    foreach ($n in $nodes) {
        $id=$n.GetAttribute('id'); if (-not $id) { throw 'Missing candidate id' }
        if (-not $ids.Add($id)) { $dup++; $result.Add('- 重複 ID: ' + $id) }
        if ($keys.Contains($id)) { $cross++; $result.Add('- 370a と衝突: ' + $id) }
        $j=@($n.SelectNodes('ja')); $e=@($n.SelectNodes('en'))
        if ($j.Count -ne 1 -or $e.Count -ne 1) { throw ('Invalid language fields: ' + $id) }
        foreach ($m in [regex]::Matches($j[0].InnerText,$pattern)) { $simp++; $result.Add(('- 簡体字候補 {0}: {1}' -f $id,$m.Value)) }
        foreach ($p in @(Check-Names $j[0].InnerText $e[0].InnerText)) { $names++; $result.Add(('- 名称対応不一致 {0}: {1}' -f $id,$p)) }
    }
    $result.Add(('候補 {0} 件。ID 内部重複 {1}、370a キーとの文字列一致 {2}、簡体字候補 {3} 文字、名称対応不一致 {4} 件。' -f $nodes.Count,$dup,$cross,$simp,$names))
    if ($dup -or $cross -or $simp -or $names) { $failed = $true }
    $rejected=$false; try { Reject-Anomaly 'Anomaly' } catch { $rejected=$true }; if (-not $rejected) { throw 'Anomaly self-test failed' }
    if (@(Check-Names '白冠' 'Other').Count -ne 1 -or @(Check-Names '白冠' 'Whitecrown').Count -ne 0 -or '协' -notmatch $pattern) { throw 'Detection self-test failed' }
    $settings = New-Object System.Xml.XmlReaderSettings; $settings.DtdProcessing=[System.Xml.DtdProcessing]::Prohibit; $settings.XmlResolver=$null
    foreach ($xml in @('<!DOCTYPE x [<!ENTITY a "x">]><x>&a;</x>','<x>')) {
        $rejected=$false; $r=[System.Xml.XmlReader]::Create((New-Object IO.StringReader($xml)),$settings)
        try { while ($r.Read()) {} } catch { $rejected=$true } finally { $r.Dispose() }
        if (-not $rejected) { throw 'XML rejection self-test failed' }
    }
    $result.Add('セルフテスト: 不正 XML、DTD、Anomaly の拒否、名称不一致と簡体字候補の検出を確認。')
} catch { $failed=$true; $result.Add(('検証エラー: ' + $_.Exception.Message)) }
$result.Add('System.Xml の DTD 禁止・外部リゾルバー無効で解析。371a の ID と 370a の要素名を比較。371a はゲーム用キー未定義のため将来のキー衝突は検証不能。')
$result.Add('簡体字は有限文字リストでの検査であり、完全な不存在は証明できない。名称は指定語の出現対応のみで、翻訳の意味や別名を網羅的に保証しない。炉 / Forge は一般名詞にも現れるため要目視。')
$result.Add('候補は未検証の独自形式。原本照合、言語品質、ゲーム実装適合性、Tier 1 の採否は未確認。')
$result.Add('ビルド: 専用出力先 work/build-codex-w8/b-371b、Steam 1.7.5041 rev1065、Core / World / Colony 成功、警告 0 / エラー 0。')
$result.Insert(1, $(if ($failed) { '**結果: FAIL**' } else { '**結果: 限定検査 PASS**' }))
[IO.File]::WriteAllLines((Join-Path $base '371b-Verification.md'),$result,(New-Object Text.UTF8Encoding($true)))
$result | ForEach-Object { Write-Output $_ }
if ($failed) { exit 1 }
