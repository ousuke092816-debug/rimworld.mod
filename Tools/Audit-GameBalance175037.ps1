param(
    [string]$Stage = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\staging-mods-175036'),
    [string]$Report = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261214\GameBalance175037_AuditReport.md'),
    [string]$Game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$cultureNames = [ordered]@{ Starmound='星墓'; Irontree='鉄樹'; Forge='炉'; Whitecrown='白冠'; Tidering='潮環'; Skymark='空標' }
$inv = [System.Globalization.CultureInfo]::InvariantCulture
function Read-Xml([string]$path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($path, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader); return ,$doc } finally { $reader.Dispose() }
}
function Val($node, [string]$path) {
    $n = $node.SelectSingleNode($path)
    if ($null -eq $n) { return $null }
    return $n.InnerText.Trim()
}
function Num($node, [string]$path) {
    $s = Val $node $path
    if ([string]::IsNullOrWhiteSpace($s)) { return $null }
    $v = 0.0
    if (-not [double]::TryParse($s, [System.Globalization.NumberStyles]::Float, $inv, [ref]$v)) { throw "Invalid number: $s ($path)" }
    return $v
}
function Fmt($value) { if ($null -eq $value) { return '未記載' }; return $value.ToString('0.######', $inv) }
function Cost($node) {
    $list = @($node.SelectNodes('costList/*') | ForEach-Object { $_.Name + ':' + $_.InnerText.Trim() })
    if ($list.Count -eq 0) { return '未記載' }; return ($list -join ', ')
}
function Culture([string]$name) {
    foreach ($c in $cultureNames.Keys) { if ($name -match ('(?i)(^|_)' + $c + '($|_|[A-Z])')) { return $c } }
    return 'その他'
}
function Mean($items, [string]$property) {
    $v = @($items | Where-Object { $null -ne $_.$property } | ForEach-Object { $_.$property })
    if ($v.Count -eq 0) { return $null }; return ($v | Measure-Object -Average).Average
}
function Outliers($rows, [string]$prop) {
    $valid = @($rows | Where-Object { $null -ne $_.$prop } | Sort-Object $prop)
    if ($valid.Count -lt 4) { return @() }
    $n = $valid.Count
    $q1 = [double]$valid[[int][math]::Floor(($n-1)*0.25)].$prop
    $q3 = [double]$valid[[int][math]::Floor(($n-1)*0.75)].$prop
    $iqr = $q3 - $q1
    return @($valid | Where-Object { $_.$prop -lt ($q1 - 1.5*$iqr) -or $_.$prop -gt ($q3 + 1.5*$iqr) })
}
if (-not (Test-Path -LiteralPath $Stage -PathType Container)) { throw "Stage missing: $Stage" }
$stagePath = (Resolve-Path -LiteralPath $Stage).Path
$reportPath = [System.IO.Path]::GetFullPath($Report)
if ($reportPath.StartsWith($stagePath + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Report must be outside stage.' }
$files = @(Get-ChildItem -LiteralPath $stagePath -Recurse -File -Filter '*.xml' | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No XML files found.' }
$hashes = @{}; $defs = New-Object System.Collections.Generic.List[object]
foreach ($file in $files) {
    $hashes[$file.FullName] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $doc = Read-Xml $file.FullName
    foreach ($node in $doc.SelectNodes('/Defs/ThingDef | /Defs/GeneDef | /Defs/XenotypeDef | /Defs/TraderKindDef')) {
        $defs.Add([pscustomobject]@{ Type=$node.Name; Name=(Val $node 'defName'); Node=$node; File=$file.FullName.Substring($stagePath.Length+1); Abstract=($node.GetAttribute('Abstract') -eq 'True') })
    }
}
$genes = @{}; $duplicates = New-Object System.Collections.Generic.List[string]
foreach ($d in @($defs | Where-Object { $_.Type -eq 'GeneDef' -and $_.Name })) {
    if ($genes.ContainsKey($d.Name)) { $duplicates.Add('GeneDef ' + $d.Name) } else { $genes[$d.Name] = $d }
}
# Game genes are read only as supporting references; missing biostat and inherited fields remain unknown.
$baseGenes = @{}; $geneDir = Join-Path $Game 'Data\Biotech\Defs\GeneDefs'
if (Test-Path -LiteralPath $geneDir) {
    foreach ($f in @(Get-ChildItem -LiteralPath $geneDir -Filter '*.xml' -File | Sort-Object FullName)) {
        $doc = Read-Xml $f.FullName
        foreach ($n in $doc.SelectNodes('/Defs/GeneDef[defName]')) {
            $name = Val $n 'defName'
            if ($baseGenes.ContainsKey($name)) { $duplicates.Add('Game GeneDef ' + $name) } else { $baseGenes[$name] = $n }
        }
    }
}
$catalog = @($defs | Where-Object { $_.Type -eq 'GeneDef' -and $_.File -match '(^|\\)Genes_300\.xml$' -and $_.Name })
$buildings = @(); $equipment = @()
foreach ($d in @($defs | Where-Object { $_.Type -eq 'ThingDef' -and $_.Name })) {
    $n=$d.Node; $hp=Num $n 'statBases/MaxHitPoints'; $work=Num $n 'statBases/WorkToMake'; $market=Num $n 'statBases/MarketValue'
    $power=Num $n 'comps/li[basePowerConsumption]/basePowerConsumption'
    if ($d.File -match '(^|\\)Architecture_[^\\]+\.xml$') {
        $buildings += [pscustomobject]@{ Name=$d.Name; Culture=(Culture $d.Name); HP=$hp; Work=$work; Market=$market; Cost=(Cost $n); Power=$power; File=$d.File }
    }
    if ($d.File -match '(^|\\)Arsenal_[^\\]+\.xml$' -and $d.Name -match '^INH_(Wep|App)_') {
        $kind=if ($d.Name -match '^INH_App_') { '衣服' } elseif ($null -ne $n.SelectSingleNode('verbs/li[defaultProjectile]')) { '射撃' } else { '近接' }
        $sharp=Num $n 'statBases/ArmorRating_Sharp'; $blunt=Num $n 'statBases/ArmorRating_Blunt'
        $tools=@($n.SelectNodes('tools/li') | ForEach-Object { $p=Num $_ 'power'; $cd=Num $_ 'cooldownTime'; if ($null -ne $p -and $null -ne $cd -and $cd -gt 0) { $p/$cd } })
        $best=if ($tools.Count) { ($tools | Measure-Object -Maximum).Maximum } else { $null }
        $ratio=$null; if ($null -ne $market -and $market -gt 0) { if ($kind -eq '衣服' -and $null -ne $sharp) { $ratio=$sharp/$market } elseif ($kind -eq '近接' -and $null -ne $best) { $ratio=$best/$market } }
        $equipment += [pscustomobject]@{ Name=$d.Name; Culture=(Culture $d.Name); Kind=$kind; Cost=(Cost $n); Work=$work; Market=$market; Sharp=$sharp; Blunt=$blunt; Best=$best; Ratio=$ratio; Projectile=(Val $n 'verbs/li/defaultProjectile'); Range=(Num $n 'verbs/li/range'); File=$d.File }
    }
}
$lines = New-Object System.Collections.Generic.List[string]
function L([string]$s) { $lines.Add($s) }
L '# Game balance 175037 — XML 統計監査'
L ''
L ('実行 UTC: ' + [DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss') + ' / 入力: `' + $stagePath + '`')
L '静的な候補抽出であり、実ゲームの調整済み性能や合否を保証しない。XML は変更しない。'
L ''
L '## 対象と方法'
L ('XML ' + $files.Count + ' ファイルを System.Xml で解析。Defs 直下の対象定義を全件計数（抽象定義も含む）。')
foreach ($type in @('ThingDef','GeneDef','XenotypeDef','TraderKindDef')) { L ('- ' + $type + ': ' + @($defs | Where-Object { $_.Type -eq $type }).Count) }
L ('- 300 件カタログ: ' + $catalog.Count + ' / 文化建築: ' + $buildings.Count + ' / 武器・衣服: ' + $equipment.Count)
L ('- 文化 Arsenal の全 ThingDef: ' + @($defs | Where-Object { $_.Type -eq 'ThingDef' -and $_.File -match '(^|\\)Arsenal_[^\\]+\.xml$' }).Count + '（武器・衣服以外の交易品も含む）。建築 24 件と合わせて 60 件。')
L '- 建築費は材料名と数量、作業量、MarketValue を併記。異素材の数量を合算しない。電力は明記された basePowerConsumption（負は発電）で、未記載は 0 としない。'
L '- 装備の比較は代用指標：近接は最大 tool の power/cooldown ÷ MarketValue、衣服は Sharp ÷ MarketValue。射撃は弾・連射・命中・継承が未解決のため比率を算出しない。MarketValue は製造原価ではない。部位や機能の違うものの順位は調整候補にすぎない。'
L '- 外れ値は対象群の明記値について四分位数を並べ替え値の floor((n-1)×0.25/0.75) として求め、1.5 IQR の外側を抽出。少数群や IQR=0 の結果は要注意候補。'
L '- 遺伝子の tradeoff は説明文上の申告と、負の biostatMet を別々に数える。申告は実装された不利益の証明ではない。異種族は参照遺伝子の明記値の単純合計であり、欠損・継承・排他・ゲーム既定値を解決した実効代謝ではない。'
L ''
L '## 建築：文化別平均と全件'
L '| 文化 | 件数 | HP 平均 | 作業量平均 | MarketValue 平均 | 電力明記件数 | 電力平均 W |'
L '|---|---:|---:|---:|---:|---:|---:|'
foreach ($c in $cultureNames.Keys) { $b=@($buildings | Where-Object Culture -eq $c); L ('| '+$cultureNames[$c]+' ('+$c+') | '+$b.Count+' | '+(Fmt (Mean $b 'HP'))+' | '+(Fmt (Mean $b 'Work'))+' | '+(Fmt (Mean $b 'Market'))+' | '+@($b | Where-Object { $null -ne $_.Power }).Count+' | '+(Fmt (Mean $b 'Power'))+' |') }
L ''; L '| defName | 文化 | HP | 材料 | 作業量 | MarketValue | 電力 W |'
L '|---|---|---:|---|---:|---:|---:|'
foreach ($b in $buildings | Sort-Object Culture,Name) { L ('| '+$b.Name+' | '+$b.Culture+' | '+(Fmt $b.HP)+' | '+$b.Cost+' | '+(Fmt $b.Work)+' | '+(Fmt $b.Market)+' | '+(Fmt $b.Power)+' |') }
L ''; L '## 武器・衣服：全件'; L '| defName | 文化 | 種別 | 材料 | 作業量 | MarketValue | Sharp / Blunt | 最大 tool power/秒 | 代用比率 | 弾・射程 |'
L '|---|---|---|---|---:|---:|---|---:|---:|---|'
foreach ($e in $equipment | Sort-Object Culture,Name) { L ('| '+$e.Name+' | '+$e.Culture+' | '+$e.Kind+' | '+$e.Cost+' | '+(Fmt $e.Work)+' | '+(Fmt $e.Market)+' | '+(Fmt $e.Sharp)+' / '+(Fmt $e.Blunt)+' | '+(Fmt $e.Best)+' | '+(Fmt $e.Ratio)+' | '+$e.Projectile+' / '+(Fmt $e.Range)+' |') }
L ''; L '## 300 遺伝子：分布とトレードオフ'
L '| biostatMet | 件数 |'; L '|---:|---:|'
$grouped=@($catalog | Group-Object { $v=Val $_.Node 'biostatMet'; if ($null -eq $v) { '未記載' } else { $v } } | Sort-Object Name)
foreach ($g in $grouped) { L ('| '+$g.Name+' | '+$g.Count+' |') }
$declared=@($catalog | Where-Object { $s=Val $_.Node 'description'; $s -match '(?i)tradeoff:\s*(?!none\b)[^.;\s]+' })
$negative=@($catalog | Where-Object { $v=Num $_.Node 'biostatMet'; $null -ne $v -and $v -lt 0 })
$noneg=@($catalog | Where-Object { $v=Num $_.Node 'biostatMet'; $null -ne $v -and $v -ge 0 })
L ('説明文に tradeoff あり: '+$declared.Count+' / なし・未記載: '+($catalog.Count-$declared.Count)+'。biostatMet が負: '+$negative.Count+' / 0 以上: '+$noneg.Count+'。')
$mismatch=@($catalog | Where-Object { $v=Num $_.Node 'biostatMet'; $decl=(Val $_.Node 'description') -match '(?i)tradeoff:\s*(?!none\b)[^.;\s]+'; ($null -ne $v) -and (($v -lt 0 -and -not $decl) -or ($v -ge 0 -and $decl)) })
L ('説明文の申告と代謝負担の有無の不一致: '+$mismatch.Count+' 件。' + $(if ($mismatch.Count) { ' ' + (($mismatch | ForEach-Object { $_.Name }) -join ', ') } else { '' }))
L '| 文化 | 件数 | 負 | 0 | 正 | 説明文に tradeoff あり |'; L '|---|---:|---:|---:|---:|---:|'
foreach ($c in $cultureNames.Keys) { $g=@($catalog | Where-Object { (Culture $_.Name) -eq $c }); $neg=@($g | Where-Object { $v=Num $_.Node 'biostatMet'; $null -ne $v -and $v -lt 0 }).Count; $zero=@($g | Where-Object { $v=Num $_.Node 'biostatMet'; $null -ne $v -and $v -eq 0 }).Count; $pos=@($g | Where-Object { $v=Num $_.Node 'biostatMet'; $null -ne $v -and $v -gt 0 }).Count; $dec=@($g | Where-Object { (Val $_.Node 'description') -match '(?i)tradeoff:\s*(?!none\b)[^.;\s]+' }).Count; L ('| '+$cultureNames[$c]+' ('+$c+') | '+$g.Count+' | '+$neg+' | '+$zero+' | '+$pos+' | '+$dec+' |') }
L ''; L '## 異種族：遺伝子明記値の単純合計'; L '| defName | 参照数 | 明記値合計 | 値未確定または未解決 | 排他タグ重複 |'; L '|---|---:|---:|---|---|'
$xrows=@()
foreach ($x in @($defs | Where-Object { $_.Type -eq 'XenotypeDef' -and $_.Name } | Sort-Object Name)) {
    $names=@($x.Node.SelectNodes('genes/li') | ForEach-Object { $_.InnerText.Trim() }); $sum=0.0; $unknown=@(); $tags=@{}; $conflicts=@()
    foreach ($name in $names) {
        $gn=$null; if ($genes.ContainsKey($name)) { $gn=$genes[$name].Node } elseif ($baseGenes.ContainsKey($name)) { $gn=$baseGenes[$name] }
        if ($null -eq $gn) { $unknown+=($name+'(未解決)'); continue }
        $met=Num $gn 'biostatMet'; if ($null -eq $met) { $unknown+=($name+'(未記載)') } else { $sum+=$met }
        foreach ($tag in $gn.SelectNodes('exclusionTags/li')) { $key=$tag.InnerText.Trim(); if ($tags.ContainsKey($key)) { $conflicts+=($key+': '+$tags[$key]+' / '+$name) } else { $tags[$key]=$name } }
    }
    $xrows += [pscustomobject]@{ Name=$x.Name; Sum=$sum; Unknown=$unknown.Count; Conflicts=$conflicts.Count }
    $u=if ($unknown.Count) { $unknown -join ', ' } else { 'なし' }; $co=if ($conflicts.Count) { $conflicts -join '; ' } else { 'なし（明記タグのみ）' }
    L ('| '+$x.Name+' | '+$names.Count+' | '+(Fmt $sum)+' | '+$u+' | '+$co+' |')
}
L ''; L '## TraderKindDef 全件'; L '| defName | faction | stockGenerators 数 | 明記された INH_ 商品 |'; L '|---|---|---:|---|'
foreach ($t in @($defs | Where-Object { $_.Type -eq 'TraderKindDef' } | Sort-Object Name)) { $stock=@($t.Node.SelectNodes('stockGenerators/li')); $names=@($t.Node.SelectNodes('stockGenerators/li/thingDef') | ForEach-Object { $_.InnerText.Trim() } | Where-Object { $_ -like 'INH_*' }); L ('| '+$t.Name+' | '+(Val $t.Node 'faction')+' | '+$stock.Count+' | '+($names -join ', ')+' |') }
L ''; L '## ThingDef 全件の原本・明記値一覧'; L '| defName | 原本 | ParentName | HP | 材料 | WorkToMake | WorkToBuild | MarketValue |'; L '|---|---|---|---:|---|---:|---:|---:|'
foreach ($d in @($defs | Where-Object { $_.Type -eq 'ThingDef' } | Sort-Object File,Name)) { L ('| '+$d.Name+' | '+$d.File+' | '+$d.Node.GetAttribute('ParentName')+' | '+(Fmt (Num $d.Node 'statBases/MaxHitPoints'))+' | '+(Cost $d.Node)+' | '+(Fmt (Num $d.Node 'statBases/WorkToMake'))+' | '+(Fmt (Num $d.Node 'statBases/WorkToBuild'))+' | '+(Fmt (Num $d.Node 'statBases/MarketValue'))+' |') }
L ''; L '## 外れ値・要確認';
foreach ($entry in @(@('建築 HP',$buildings,'HP'),@('建築 WorkToMake',$buildings,'Work'),@('建築 MarketValue',$buildings,'Market'),@('建築電力（符号付き）',$buildings,'Power'),@('近接代用比率',@($equipment | Where-Object Kind -eq '近接'),'Ratio'),@('衣服代用比率',@($equipment | Where-Object Kind -eq '衣服'),'Ratio'))) {
    $found=@(Outliers $entry[1] $entry[2]); if ($found.Count) { L ('- '+$entry[0]+': '+(($found | ForEach-Object { $_.Name+'='+ (Fmt $_.($entry[2])) }) -join ', ')) } else { L ('- '+$entry[0]+': 1.5 IQR 外なし、または有効値 4 件未満。') }
}
L ('- 異種族の明記値合計: '+(($xrows | Sort-Object Sum | ForEach-Object { $_.Name+'='+ (Fmt $_.Sum) }) -join ', ')+'。未確定や排他がある場合、この数値でバランス判定しない。')
L ('- 異種族の未確定参照あり: '+@($xrows | Where-Object { $_.Unknown -gt 0 }).Count+' 件、明記された排他タグの重複あり: '+@($xrows | Where-Object { $_.Conflicts -gt 0 }).Count+' 件。参照先はステージとゲームの Biotech GeneDefs ディレクトリのみで探索。')
if ($duplicates.Count) { L ('- 重複定義: '+($duplicates -join ', ')) } else { L '- GeneDef の同一ソース内重複なし。' }
if ($catalog.Count -ne 300 -or $buildings.Count -ne 24 -or $xrows.Count -ne 16) { L '- 期待件数と差異あり。入力と対象定義を確認すること。' }
L ''; L '## 制約・原本'
L '- 全 ThingDef の明記値を一覧化し、建築・装備は対象ファイルから抽出。その他の ThingDef と商人の在庫全般について性能・価格を網羅評価したものではない。'
L '- 商品のゲーム内価格、品質、継承、パッチ、実行時の電力条件、遺伝子の実効値は未検証。遺伝子説明の負担は実際の statOffsets 等との照合が必要。'
L '- 使用したステージ XML の SHA-256 は別添 CSV に記録。ゲームの Biotech GeneDefs は参照用で、ゲーム側のパッチや既定値は解決していない。'
$manifest = [IO.Path]::ChangeExtension($reportPath, '.inputs.csv')
foreach ($file in $files) { if ((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $hashes[$file.FullName]) { throw ('Input changed: '+$file.FullName) } }
New-Item -ItemType Directory -Force -Path (Split-Path $reportPath -Parent) | Out-Null
$rows=@(foreach ($file in $files) { [pscustomobject]@{ RelativePath=$file.FullName.Substring($stagePath.Length+1); SHA256=$hashes[$file.FullName] } })
$rows | Export-Csv -LiteralPath $manifest -NoTypeInformation -Encoding UTF8
[IO.File]::WriteAllLines($reportPath, $lines, (New-Object System.Text.UTF8Encoding($true)))
Write-Output ('Report: ' + $reportPath)
Write-Output ('Inputs: ' + $manifest)
Write-Output ('XML={0}; buildings={1}; equipment={2}; catalog genes={3}; xenotypes={4}' -f $files.Count,$buildings.Count,$equipment.Count,$catalog.Count,$xrows.Count)
