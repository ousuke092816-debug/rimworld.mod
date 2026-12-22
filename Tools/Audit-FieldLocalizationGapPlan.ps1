param(
    [string]$CsvPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261214-wave2\DlcFieldLevelLocalization_All-4-DLC.csv'),
    [string]$StageRoot = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\staging-mods-175036'),
    [string]$OutputPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261215-wave3\FieldLocalizationGap_ActionPlan.md'),
    [string[]]$ActiveDlc = @('Royalty','Ideology','Biotech','Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty','Ideology','Biotech','Odyssey')
if ($ActiveDlc.Count -ne 4 -or @($ActiveDlc | Sort-Object -Unique).Count -ne 4) { throw 'Exactly the four supported DLCs are required.' }
foreach ($id in $ActiveDlc) { if ($allowed -inotcontains $id) { throw "Unsupported DLC: $id" } }
$stage = [IO.Path]::GetFullPath($StageRoot).TrimEnd([char[]]'\/')
$output = [IO.Path]::GetFullPath($OutputPath)
if ($output.StartsWith($stage + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Output must be outside stage.' }
$csv = [IO.Path]::GetFullPath($CsvPath)
$work = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'work')).TrimEnd([char[]]'\/')
if (-not $output.StartsWith($work + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or $output -ieq $csv) { throw 'Output must be a distinct file under work.' }
$allowedPackages = @($allowed | ForEach-Object { 'ludeon.rimworld.' + $_ }) + @('erdelf.HumanoidAlienRaces')
$cache = @{}
function Read-SafeXml([string]$Path) {
    $pathFull = [IO.Path]::GetFullPath($Path)
    if (-not $pathFull.StartsWith($stage + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw "Input XML outside stage: $Path" }
    if ($cache.ContainsKey($pathFull)) { return ,$cache[$pathFull] }
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($pathFull, $settings)
    try {
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null
        $doc.Load($reader)
        foreach ($element in $doc.SelectNodes('//*')) {
            foreach ($name in @('IfModActive','MayRequire','MayRequireAnyOf')) {
                if (-not $element.HasAttribute($name)) { continue }
                $conditions = @($element.GetAttribute($name) -split ',' | ForEach-Object { $_.Trim() })
                foreach ($condition in $conditions) { if ([string]::IsNullOrWhiteSpace($condition) -or $allowedPackages -inotcontains $condition) { throw "Unsupported XML condition: $condition" } }
            }
        }
        $cache[$pathFull] = $doc
        return ,$doc
    } finally { $reader.Dispose() }
}
function Escape-Cell([string]$value) { return $value.Replace('|','\|').Replace("`r",' ').Replace("`n",' ') }
function Resolve-Field([System.Xml.XmlElement]$def, [string]$field) {
    $node = $def
    foreach ($part in ($field -split '\.')) {
        if ($part -match '^\d+$') {
            $children = @($node.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element -and $_.LocalName -eq 'li' })
            $index = [int]$part
            if ($index -ge $children.Count) { throw "Missing index $field" }
            $node = $children[$index]
        } else {
            $children = @($node.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element -and $_.LocalName -ceq $part })
            if ($children.Count -ne 1) { throw "Missing or non-unique path $field" }
            $node = $children[0]
        }
    }
    return ,$node
}
$mods = @('Inheritance.Core','Inheritance.World','Inheritance.Colony')
$roots = New-Object 'System.Collections.Generic.List[object]'
foreach ($mod in $mods) {
    $modRoot = Join-Path $stage $mod
    $load = Join-Path $modRoot 'LoadFolders.xml'
    if (-not (Test-Path -LiteralPath $load)) { $roots.Add([pscustomobject]@{Mod=$mod; Path=$modRoot}); continue }
    $doc = Read-SafeXml $load
    $version = $doc.SelectSingleNode('/loadFolders/v1.7')
    if ($null -eq $version) { throw "Missing v1.7: $load" }
    foreach ($li in $version.ChildNodes) {
        if ($li.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($li.LocalName -ne 'li') { throw 'Unexpected load folder element.' }
        foreach ($attr in $li.Attributes) { if ($attr.Name -ne 'IfModActive') { throw 'Unexpected load folder attribute.' } }
        if ($li.HasAttribute('IfModActive')) {
            $condition = $li.GetAttribute('IfModActive')
            if ($condition -ieq 'erdelf.HumanoidAlienRaces') { continue }
            $valid = @($allowed | ForEach-Object { 'ludeon.rimworld.' + $_ })
            if ($valid -inotcontains $condition) { throw "Unsupported load condition: $condition" }
        }
        $relative = $li.InnerText.Trim()
        if ($relative -eq '/') { $folder = $modRoot } else {
            if ([IO.Path]::IsPathRooted($relative) -or $relative -match '(^|[/\\])\.\.([/\\]|$)') { throw 'Unsafe load folder.' }
            $folder = Join-Path $modRoot $relative
        }
        if (-not (Test-Path -LiteralPath $folder -PathType Container)) { throw "Missing folder: $folder" }
        $roots.Add([pscustomobject]@{Mod=$mod; Path=$folder})
    }
}
$translations = @{}
foreach ($root in $roots) {
    $base = Join-Path $root.Path 'Languages\Japanese\DefInjected'
    if (-not (Test-Path -LiteralPath $base -PathType Container)) { continue }
    foreach ($file in @(Get-ChildItem -LiteralPath $base -Filter '*.xml' -File -Recurse | Sort-Object FullName)) {
        $type = ($file.FullName.Substring($base.Length).TrimStart('\','/') -split '[/\\]')[0]
        $doc = Read-SafeXml $file.FullName
        if ($doc.DocumentElement.LocalName -ne 'LanguageData') { throw "Unexpected language root: $file" }
        foreach ($entry in $doc.DocumentElement.ChildNodes) {
            if ($entry.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
            $key = $type + '|' + $entry.LocalName
            if (-not $translations.ContainsKey($key)) { $translations[$key] = New-Object 'System.Collections.Generic.List[object]' }
            $translations[$key].Add([pscustomobject]@{Value=$entry.InnerText.Trim(); File=$file.FullName})
        }
    }
}
$proposals = @{
    'handle'='柄'; 'head'='頭部'; 'edge'='刃'
    'Shared foundation of the Inheritance series.'='継承圏シリーズの共通基盤。'
    'inheritance core'='継承圏コア'; 'inheritance world'='継承圏ワールド'; '継承圏 Colony'='継承圏コロニー'
    'Seasonal festival'='季節の祭り'; 'Technology exchange fair'='技術交流市'; 'Diplomatic envoy'='外交使節'; 'Trade caravan boom'='交易キャラバンの活況'
    'Supply disruption'='補給の途絶'; 'Swarm omen'='還元群の前兆'; 'Swarm raid pressure'='還元群の襲撃圧力'; 'Recovery relief'='復興支援'
    'Starmound archivists cross-referenced your logs and sent silver and masonry supplies.'='星墓の記録官があなたの記録を照合し、シルバーと石工用の資材を送ってくれた。'
    'Irontree botanical couriers delivered hardy herbal and industrial medicine.'='鉄樹の植物専門の使者が、薬草薬と工業製の医薬品を届けてくれた。'
    'Master smiths of the Forge guild delivered alloy steel and components.'='炉の組合の熟練鍛冶師が、合金鋼とコンポーネントを届けてくれた。'
    'Whitecrown coalition envoys mediated regional goodwill and gifted silver.'='白冠連合の使節が地域の友好関係を仲介し、シルバーを贈ってくれた。'
    'Tidering waterway engineers routed chemfuel and preserved rations.'='潮環の水路技師が、化学燃料と保存食を輸送してくれた。'
    'Skymark beacon observers locked onto your relay and sent plasteel and components.'='空標の標識観測員があなたの中継地点を捉え、プラスチールとコンポーネントを送ってくれた。'
}
$culture = @{starmound='星墓'; irontree='鉄樹'; forge='炉'; whitecrown='白冠'; tidering='潮環'; skymark='空標'}
$rows = @(Import-Csv -LiteralPath $csv -Encoding UTF8)
$result = New-Object 'System.Collections.Generic.List[object]'
$seen = @{}
foreach ($row in $rows) {
    if ($mods -notcontains $row.Mod) { throw "Unsupported mod: $($row.Mod)" }
    if (@('japanese-script','missing','ambiguous-duplicate','empty-or-non-japanese-script','no-selected-fields') -notcontains $row.Status) { throw "Unsupported status: $($row.Status)" }
    $defFile = [IO.Path]::GetFullPath($row.DefFile)
    $belongs = $false
    foreach ($root in $roots) { if ($root.Mod -eq $row.Mod -and $defFile.StartsWith((Join-Path $root.Path 'Defs') + [IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) { $belongs = $true } }
    if (-not $belongs) { throw "Def outside loaded roots: $defFile" }
    $doc = Read-SafeXml $defFile
    $defs = @($doc.DocumentElement.ChildNodes | Where-Object { $_.NodeType -eq [System.Xml.XmlNodeType]::Element -and $_.LocalName -ceq $row.Type -and $null -ne $_.SelectSingleNode('defName') -and $_.SelectSingleNode('defName').InnerText.Trim() -ceq $row.DefName })
    if ($defs.Count -ne 1) { throw "Missing or ambiguous def: $($row.DefName)" }
    if (-not $row.Field) { if ($row.Status -ne 'no-selected-fields') { throw 'Unexpected blank field.' }; continue }
    $key = $row.Type + '|' + $row.DefName + '.' + $row.Field
    if ($seen.ContainsKey($key)) { throw "Duplicate source key: $key" }; $seen[$key] = $true
    $node = Resolve-Field $defs[0] $row.Field
    if ($node.InnerText.Trim() -cne $row.Source) { throw "Source changed: $key" }
    $entries = @(); if ($translations.ContainsKey($key)) { $entries = $translations[$key].ToArray() }
    $actualStatus = 'missing'
    if ($entries.Count -gt 1) { $actualStatus = 'ambiguous-duplicate' }
    elseif ($entries.Count -eq 1) { if ($entries[0].Value -match '[\u3040-\u30ff\u3400-\u9fff]') { $actualStatus = 'japanese-script' } else { $actualStatus = 'empty-or-non-japanese-script' } }
    if ($actualStatus -ne $row.Status -or (($entries | ForEach-Object { $_.Value }) -join ' || ') -cne $row.Translation -or (($entries | ForEach-Object { $_.File }) -join ' || ') -cne $row.TranslationFiles) { throw "Translation inventory changed: $key" }
    if ($actualStatus -eq 'japanese-script') { continue }
    $proposal = $null
    if ($actualStatus -eq 'ambiguous-duplicate') { $proposal = $entries[0].Value }
    elseif ($proposals.ContainsKey($row.Source)) { $proposal = $proposals[$row.Source] }
    elseif ($row.Type -eq 'RoyalTitleDef' -and $row.Field -eq 'description' -and $row.DefName -match '^INH_Title_([a-z]+)_[123]$') {
        $nation = $Matches[1]; $labelKey = $row.Type + '|' + $row.DefName + '.label'
        if (-not $culture.ContainsKey($nation) -or -not $translations.ContainsKey($labelKey) -or $translations[$labelKey].Count -ne 1) { throw "No title label: $key" }
        $proposal = $culture[$nation] + 'の' + $translations[$labelKey][0].Value + '。'
    }
    if ([string]::IsNullOrWhiteSpace($proposal)) { throw "No proposal: $key" }
    $result.Add([pscustomobject]@{Row=$row; Proposal=$proposal; Entries=$entries})
}
$selected = @($rows | Where-Object { $_.Field }).Count
$ok = @($rows | Where-Object { $_.Status -eq 'japanese-script' }).Count
$needed = [int][Math]::Ceiling($selected * 0.995) - $ok
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# フィールド単位日本語化の実装表（静的照合・提案）')
$lines.Add('')
$lines.Add('対象: Royalty / Ideology / Biotech / Odyssey の同時有効構成。入力 CSV と指定ステージの Def および読み込み対象日本語 XML を照合。製品 XML は変更していない。')
$lines.Add(('CSV: {0}（SHA-256 `{1}`）' -f $csv,(Get-FileHash -LiteralPath $csv -Algorithm SHA256).Hash))
$lines.Add(('対象フィールド {0}、単一日本語候補 {1}、欠落 {2}、重複 {3}。現状 {4:F2}%、99.5% に {5} 件の解決が必要。全 {6} 件を解決した場合の計算上の上限は 100.00%。' -f $selected,$ok,@($result | Where-Object {$_.Row.Status -eq 'missing'}).Count,@($result | Where-Object {$_.Row.Status -eq 'ambiguous-duplicate'}).Count,(100.0*$ok/$selected),$needed,$result.Count))
$lines.Add('「対象フィールドなし」の Def 37 行は分母外。重複は翻訳欠落ではなく、既存候補の重複により監査が数えない項目。既存候補のうち、原文に近い第1候補を提案とし、重複解消時は出典の両ファイルと実際の有効ロード順を確認する。')
$lines.Add('XML パスは Def 内のドット記法で、数字は li の 0 始まり位置。DefInjected キーは `defName.フィールドパス`、格納型は DefType。列の出典はステージからの相対パス。')
$lines.Add('')
$lines.Add('| 種別 | Mod | DefType | defName | XML フィールドパス | 原文 | 推奨日本語訳案 | Def XML | 既存訳 XML |')
$lines.Add('|---|---|---|---|---|---|---|---|---|')
foreach ($item in $result) {
    $r = $item.Row
    $defRel = $r.DefFile.Substring($stage.Length).TrimStart('\','/')
    $sources = @($item.Entries | ForEach-Object { $_.File.Substring($stage.Length).TrimStart('\','/') }) -join ' ; '
    $kind = if ($r.Status -eq 'ambiguous-duplicate') { '重複整理' } else { '追加' }
    $lines.Add(('| {0} | {1} | `{2}` | `{3}` | `{4}` | {5} | {6} | `{7}` | {8} |' -f $kind,(Escape-Cell $r.Mod),(Escape-Cell $r.Type),(Escape-Cell $r.DefName),(Escape-Cell $r.Field),(Escape-Cell $r.Source),(Escape-Cell $item.Proposal),(Escape-Cell $defRel),(Escape-Cell $sources)))
}
$lines.Add('')
$lines.Add('実装時は各キーを有効な日本語 DefInjected に一意に配置し、既存の重複を統合する。原文・ゲーム効果と訳の整合、正準名、表記を人手で最終確認後、同じ静的監査を再実行し 99.5% 以上と重複残数を確認する。文字種だけで簡体字ゼロや翻訳品質を証明できないため、全文を日本語として校閲する。')
$lines.Add('本表の割合は元監査の明示フィールドを使った静的推計。継承、パッチ、動的文字列、言語適用や実ゲーム表示は未検証。実装対象や読み込み順の最終判断は Tier 1 に委ねる。')
[IO.Directory]::CreateDirectory((Split-Path -Parent $output)) | Out-Null
[IO.File]::WriteAllLines($output,$lines,(New-Object System.Text.UTF8Encoding($true)))
Write-Output ("Wrote {0}: {1} action rows; {2} selected fields" -f $output,$result.Count,$selected)
