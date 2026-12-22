param(
    [string[]]$Dlc = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$allowed = @('Royalty', 'Ideology', 'Biotech', 'Odyssey')
foreach ($item in $Dlc) { if ($allowed -cnotcontains $item) { throw 'Unsupported DLC.' } }
if ($Dlc -cnotcontains 'Biotech') { throw 'Biotech is required.' }
$root = Split-Path $PSScriptRoot -Parent
$game = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$geneDir = Join-Path $game 'Data\Biotech\Defs\GeneDefs'
$stage = Join-Path $root 'work\staging-mods-175036\Inheritance.Core\Defs\Inheritance_17'
$report = Join-Path $root 'work\codex-sprint-20261215-wave3\XenotypeRebalance_ActionPlan.md'
$inputs = @((Get-ChildItem -LiteralPath $geneDir -Filter '*.xml' -File | Sort-Object Name | ForEach-Object { $_.FullName }))
$inputs += @((Get-ChildItem -LiteralPath (Join-Path $game 'Data\Core\Defs\GeneDefs') -Filter '*.xml' -File | Sort-Object Name | ForEach-Object { $_.FullName }))
$inputs += @((Join-Path $stage 'Genes_300.xml'), (Join-Path $stage 'SpeciesBiotechVisuals.xml'), (Join-Path $stage 'Xenotypes_16.xml'), (Join-Path $game 'Data\Core\Defs\SkillDefs\Skills.xml'))
$version = (Get-Content -LiteralPath (Join-Path $game 'Version.txt') -Raw).Trim()
if ($version -cne '1.7.5037 rev1386') { throw "Unexpected game version: $version" }
$inputHashes = @{}
foreach ($path in $inputs) { $inputHashes[$path] = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash }
function Read-SafeXml([string]$Path) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $doc = New-Object System.Xml.XmlDocument
    $doc.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($Path, $settings)
    try { $doc.Load($reader) } finally { $reader.Dispose() }
    return ,$doc
}
function Check-Requirements($Node) {
    foreach ($element in @($Node.SelectNodes('.//*[@MayRequire or @MayRequireAnyOf]')) + @($Node)) {
        foreach ($attribute in @('MayRequire','MayRequireAnyOf')) {
            $text = $element.GetAttribute($attribute)
            if ($text) {
                foreach ($package in ($text -split '[,;\s]+' | Where-Object { $_ })) {
                    $matchesAllowed = $false
                    foreach ($pack in $Dlc) { if ($package -ieq ('Ludeon.RimWorld.' + $pack)) { $matchesAllowed = $true } }
                    if (-not $matchesAllowed) { throw 'Unsupported or unavailable requirement.' }
                }
            }
        }
    }
}
$named = @{}; $genes = @{}; $templates = @{}; $xenos = @(); $skills = @{}
foreach ($path in $inputs) {
    $doc = Read-SafeXml $path
    if ($doc.DocumentElement.Name -cne 'Defs') { throw "Unexpected root: $path" }
    foreach ($node in $doc.DocumentElement.ChildNodes) {
        if ($node.NodeType -ne [System.Xml.XmlNodeType]::Element) { continue }
        if ($node.LocalName -ceq 'SkillDef') { $n = $node.SelectSingleNode('defName'); if ($n) { $skills[$n.InnerText.Trim()] = $true }; continue }
        if ($node.LocalName -ceq 'XenotypeDef' -and $path -eq (Join-Path $stage 'Xenotypes_16.xml')) { $xenos += $node; continue }
        if ($node.LocalName -cne 'GeneDef' -and $node.LocalName -cne 'GeneTemplateDef') { continue }
        $name = $node.GetAttribute('Name')
        if ($name) { $key = $node.LocalName + ':' + $name; if ($named.ContainsKey($key)) { throw "Duplicate parent $key" }; $named[$key] = $node }
        $def = $node.SelectSingleNode('defName')
        if ($def -and $node.GetAttribute('Abstract') -ine 'true') {
            $key = $def.InnerText.Trim()
            $map = if ($node.LocalName -ceq 'GeneDef') { $genes } else { $templates }
            if ($map.ContainsKey($key)) { throw "Duplicate defName $key" }; $map[$key] = $node
        }
    }
}
function Resolve-Fields($Node, [string[]]$Chain) {
    Check-Requirements $Node
    $met = 0; $tags = @(); $prefix = ''; $type = ''; $origin = @()
    $parent = $Node.GetAttribute('ParentName')
    if ($parent) {
        $key = $Node.LocalName + ':' + $parent
        if ($Chain -ccontains $key) { throw "Parent cycle: $key" }
        if (-not $named.ContainsKey($key)) { throw "Missing parent: $key" }
        $base = Resolve-Fields $named[$key] ($Chain + $key)
        $met = $base.Met; $tags = @($base.Tags); $prefix = $base.Prefix; $type = $base.Type; $origin = @($base.Origin)
    }
    $field = $Node.SelectSingleNode('biostatMet')
    if ($field) { $met = [int]::Parse($field.InnerText.Trim(), [System.Globalization.CultureInfo]::InvariantCulture) }
    $field = $Node.SelectSingleNode('exclusionTags')
    if ($field) {
        if ($field.GetAttribute('Inherit') -ieq 'false') { $tags = @() }
        foreach ($li in $field.SelectNodes('li')) { $tags += $li.InnerText.Trim() }
    }
    $field = $Node.SelectSingleNode('exclusionTagPrefix'); if ($field) { $prefix = $field.InnerText.Trim() }
    $field = $Node.SelectSingleNode('geneTemplateType'); if ($field) { $type = $field.InnerText.Trim() }
    $nodeDef = $Node.SelectSingleNode('defName')
    if ($nodeDef) { $origin += $nodeDef.InnerText.Trim() } elseif ($Node.GetAttribute('Name')) { $origin += $Node.GetAttribute('Name') }
    return @{ Met = $met; Tags = $tags; Prefix = $prefix; Type = $type; Origin = $origin }
}
function Resolve-Gene([string]$Name) {
    if ($genes.ContainsKey($Name)) { return Resolve-Fields $genes[$Name] @() }
    foreach ($templateName in $templates.Keys) {
        $prefix = $templateName + '_'
        if (-not $Name.StartsWith($prefix, [System.StringComparison]::Ordinal)) { continue }
        $suffix = $Name.Substring($prefix.Length)
        $result = Resolve-Fields $templates[$templateName] @()
        if ($result.Type -cne 'Skill') { throw "Unsupported referenced template type: $Name" }
        if (-not $skills.ContainsKey($suffix)) { throw "Unknown skill: $Name" }
        if (-not $result.Prefix) { throw "Missing template exclusion prefix: $Name" }
        $result.Tags = @($result.Tags) + @($result.Prefix + '_' + $suffix)
        $result.Origin = @($result.Origin) + @('generated:' + $suffix)
        return $result
    }
    throw "Unresolved gene: $Name"
}
function Get-GeneSource([string]$Name) {
    if ($genes.ContainsKey($Name)) { return ([Uri]$genes[$Name].OwnerDocument.BaseURI).LocalPath }
    foreach ($templateName in $templates.Keys) {
        if ($Name.StartsWith($templateName + '_', [System.StringComparison]::Ordinal)) {
            return ([Uri]$templates[$templateName].OwnerDocument.BaseURI).LocalPath
        }
    }
    throw "Missing source: $Name"
}
function Inspect-Set([string[]]$GeneNames) {
    $sum = 0; $owners = @{}; $seen = @{}; $collisions = New-Object 'System.Collections.Generic.List[string]'
    foreach ($gene in $GeneNames) {
        if ($seen.ContainsKey($gene)) { throw "Duplicate gene: $gene" }
        $seen[$gene] = $true
        $resolved = Resolve-Gene $gene
        $sum += $resolved.Met
        foreach ($tag in @($resolved.Tags | Select-Object -Unique)) {
            if ($owners.ContainsKey($tag)) { $collisions.Add(('{0}: {1} / {2}' -f $tag, $owners[$tag], $gene)) }
            else { $owners[$tag] = $gene }
        }
    }
    return @{ Met = $sum; Collisions = @($collisions.ToArray()) }
}
function Gene-Row([string]$Name) {
    $g = Resolve-Gene $Name
    $tags = if (@($g.Tags).Count) { (@($g.Tags) | ForEach-Object { '`' + $_ + '`' }) -join ', ' } else { 'なし' }
    return ('| `{0}` | {1} | {2} | `{3}` | {4} |' -f $Name, $g.Met, $tags, (Get-GeneSource $Name), ((@($g.Origin) | ForEach-Object { '`' + $_ + '`' }) -join ' → '))
}
function Food-Factor([int]$Met) {
    $value = if ($Met -lt 0) { 100 - 25 * $Met } else { 100 - 10 * $Met }
    return [Math]::Max(50, [Math]::Min(225, $value))
}
if ($xenos.Count -ne 16) { throw "Expected 16 xenotypes, got $($xenos.Count)" }
$proposals = @(
    @{ Name = 'INH_Xeno_BioPurifier'; Expected = -5; Add = @('AptitudeTerrible_Artistic', 'AptitudePoor_Shooting'); Impact = '芸術適性 -8 と情熱喪失、射撃適性 -4。医療・植物の得意分野を維持する一方、芸術と戦闘の役割を限定する。' },
    @{ Name = 'INH_Xeno_FrontierExplorer'; Expected = -4; Add = @('AptitudePoor_Artistic', 'AptitudePoor_Intellectual'); Impact = '芸術・知力の適性が各 -4。射撃・動物と移動の役割を維持し、芸術と研究の兼任を制限する。' },
    @{ Name = 'INH_Xeno_HorizonPathfinder'; Expected = -4; Add = @('AptitudePoor_Artistic', 'AptitudePoor_Intellectual'); Impact = '芸術・知力の適性が各 -4。射撃・動物と移動の役割を維持し、芸術と研究の兼任を制限する。' }
)
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 特化3異種族の代謝再調整案 — 1.7.5037 rev1386')
$lines.Add('')
$lines.Add('設計提案のみ。入力 XML は読み取り専用で、製品定義には適用しない。各案は現行遺伝子を維持し、バニラ遺伝子を追加する。候補選択は専門分野を残すための設計判断であり、ゲーム内バランスの最適性を実証したものではない。')
$lines.Add('')
$lines.Add('GeneDef と GeneTemplateDef の ParentName を解決し、exclusionTags は親から継承、Inherit=false は置換として扱う。Skill テンプレートは Core SkillDefs の実在技能で展開し、exclusionTagPrefix + _ + 技能名をタグとする。全遺伝子のタグ所有者を比較し、重複遺伝子・未解決定義・衝突があれば停止する。')
$lines.Add('')
$lines.Add('食料倍率は負の代謝値に対して 100% - 25% × biostatMet、0 は 100% とする静的換算。遺伝子以外の補正、遺伝子発現、セーブ移行、実機での体感は未検証。')
$lines.Add('')
$lines.Add('| 異種族 | 現行代謝 / 食料 | 追加 | 案の代謝 / 食料 | 衝突 前 → 後 |')
$lines.Add('|---|---:|---|---:|---:|')
$sections = New-Object 'System.Collections.Generic.List[string]'
foreach ($proposal in $proposals) {
    $match = @($xenos | Where-Object { $_.SelectSingleNode('defName').InnerText.Trim() -ceq $proposal.Name })
    if ($match.Count -ne 1) { throw "Expected one xenotype: $($proposal.Name)" }
    Check-Requirements $match[0]
    $existing = @($match[0].SelectNodes('genes/li') | ForEach-Object { $_.InnerText.Trim() })
    $before = Inspect-Set $existing
    $after = Inspect-Set ($existing + $proposal.Add)
    if ($before.Met -ne $proposal.Expected -or $before.Collisions.Count -ne 0) { throw "Unexpected baseline: $($proposal.Name)" }
    if ($after.Met -lt -2 -or $after.Met -gt 0 -or $after.Collisions.Count -ne 0) { throw "Invalid proposal: $($proposal.Name)" }
    foreach ($gene in $proposal.Add) {
        $source = Get-GeneSource $gene
        if (-not $source.StartsWith($geneDir + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw "Candidate is not from Biotech: $gene" }
    }
    $lines.Add(('| `{0}` | {1} / {2}% | {3} | {4} / {5}% | {6} → {7} |' -f $proposal.Name, $before.Met, (Food-Factor $before.Met), (($proposal.Add | ForEach-Object { '`' + $_ + '`' }) -join ', '), $after.Met, (Food-Factor $after.Met), $before.Collisions.Count, $after.Collisions.Count))
    $sections.Add(('## {0}' -f $proposal.Name)); $sections.Add('')
    $sections.Add(('追加差分: {0} → {1}（+{2}）。{3}' -f $before.Met, $after.Met, ($after.Met - $before.Met), $proposal.Impact)); $sections.Add('')
    $sections.Add('候補および既存遺伝子の根拠。パスは定義元、継承列は解決した親・定義名。候補の技能遺伝子は下記テンプレートと Core SkillDefs に基づく生成名。')
    $sections.Add(''); $sections.Add('| 遺伝子 | 代謝 | 実効排他タグ | XML パス | 継承・生成 |'); $sections.Add('|---|---:|---|---|---|')
    foreach ($gene in ($existing + $proposal.Add)) { $sections.Add((Gene-Row $gene)) }
    $sections.Add('')
}
$lines.Add(''); foreach ($section in $sections) { $lines.Add($section) }
$lines.Add('## 引き継ぎと検証範囲'); $lines.Add('')
$lines.Add('- 対象 XenotypeDef の genes リストに上記遺伝子を追加する提案。追加前後の全タグを上表から確認し、Tier 1 が設計とトレードオフを判断する。')
$lines.Add('- 新規生成個体と既存個体の適用・優先順位、他の遺伝子や MOD との相互作用、食料以外の実際の性能は別途実機検証が必要。既存セーブに自動反映されるとは限らない。')
$lines.Add('- 技能テンプレート生成タグと食料倍率は静的モデルであり、ゲームコードの実行による検証ではない。')
$lines.Add(''); $lines.Add('## 入力の保全と出典'); $lines.Add('')
$lines.Add(('Steam バージョン: `{0}`。各入力は解析前後の SHA-256 を比較し、一致しなければ出力しない。' -f $version)); $lines.Add('')
foreach ($path in $inputs) {
    $hash = (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash
    if ($hash -cne $inputHashes[$path]) { throw "Input changed during audit: $path" }
    $lines.Add(('- `{0}` — SHA-256 `{1}`' -f $path, $hash))
}
$outputDir = Split-Path $report -Parent
if (-not (Test-Path -LiteralPath $outputDir -PathType Container)) { New-Item -ItemType Directory -Path $outputDir -Force | Out-Null }
[System.IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("AUDIT_OK proposals={0} report={1}" -f $proposals.Count, $report)
