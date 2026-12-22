[CmdletBinding()]
param(
    [string]$OutDir = "C:\Inheritance\work\workshop-preview-0.4.17",
    [string]$Version = "0.4.17",
    [string]$RimWorldVersion = "1.7"
)

$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$jaBbcode = @"
[h1]継承圏 — Inheritance Sphere (v$Version / RimWorld $RimWorldVersion)[/h1]
六つの文化圏・四段階都市・委任拠点・外交と還元群への対抗を描く、RimWorld $RimWorldVersion 向け大型拡張MODシリーズです。

[h2]主な特徴[/h2]
[list]
[*][b]六つの文化圏と国家[/b]：星墓（Starmound）・鉄樹（Irontree）・炉（Forge）・白冠（Whitecrown）・潮環（Tidering）・空標（Skymark）
[*][b]直轄拠点＋委任拠点[/b]：プレイヤー直轄マップと多数の委任拠点を連携し、実物補給・医療・生産・救援キャラバンを管理
[*][b]六文化コンテンツ[/b]：60種の建築・武器・衣服・交易品、60＋研究ツリー、文化イベント、300遺伝子・16異種族（Biotech対応）
[*][b]外交・包囲・還元群[/b]：六国条約と評議会、都市包囲・避難・再建、還元群（Reduction Swarm）の侵攻と浄化作戦
[*][b]日英フル対応[/b]：日本語・英語の対訳を標準収録
[/list]

[h2]対応DLC・互換性[/h2]
[list]
[*][b]必須[/b]：RimWorld $RimWorldVersion 本体（[b]継承圏 — Core[/b]）
[*][b]任意対応DLC[/b]：Royalty（18爵位・勅許状）／Ideology（8ミーム・儀式・様式）／Biotech（300遺伝子・16異種族・育児）／Odyssey（軌道中継・古代遺物）
[*][b]対象外[/b]：Anomaly DLC には非対応（導入不要・対象外）
[/list]

[h2]推奨ロード順[/h2]
[list]
[*]Harmony（導入時）
[*]Core（RimWorld本体）
[*]Royalty / Ideology / Biotech / Odyssey（所持DLC）
[*]継承圏 — Core（[code]inheritance.core[/code]）
[*]継承圏 — World（[code]inheritance.world[/code]）
[*]継承圏 — Colony（[code]inheritance.colony[/code]）
[/list]
"@

$enBbcode = @"
[h1]Inheritance Sphere (v$Version / RimWorld $RimWorldVersion)[/h1]
A modular expansion series for RimWorld $RimWorldVersion featuring six distinct cultures, four-tier cities, delegated settlements, six-nation diplomacy, and defense against the Reduction Swarm.

[h2]Key Features[/h2]
[list]
[*][b]Six Cultures & Nations[/b]: Starmound, Irontree, Forge, Whitecrown, Tidering, and Skymark.
[*][b]Direct + Delegated Settlements[/b]: Link player-controlled maps with delegated settlements via physical ration deliveries, healthcare, production, and rescue caravans.
[*][b]Cultural Content[/b]: 60 buildings, weapons, apparel, and trade goods; dedicated research trees; cultural events; and 300 genes / 16 xenotypes (Biotech).
[*][b]Diplomacy, Sieges & Reduction Swarm[/b]: Six-nation treaties and council votes, city siege/evacuation/rebuilding, and frontline purification campaigns.
[*][b]Full Bilingual Support[/b]: English and Japanese localizations included.
[/list]

[h2]DLC Compatibility[/h2]
[list]
[*][b]Required[/b]: RimWorld $RimWorldVersion Base Game + [b]Inheritance Sphere — Core[/b].
[*][b]Optional DLC Integrations[/b]: Royalty (18 titles & permits), Ideology (8 memes, precepts & styles), Biotech (300 genes, 16 xenotypes & childcare), Odyssey (orbital relays & relics).
[*][b]Excluded[/b]: Anomaly DLC is not required and is excluded.
[/list]

[h2]Recommended Load Order[/h2]
[list]
[*]Harmony (if used)
[*]Core
[*]Royalty / Ideology / Biotech / Odyssey (whichever you own)
[*]Inheritance Sphere — Core ([code]inheritance.core[/code])
[*]Inheritance Sphere — World ([code]inheritance.world[/code])
[*]Inheritance Sphere — Colony ([code]inheritance.colony[/code])
[/list]
"@

function Test-BbcodeBalanced([string]$text, [string]$label) {
    $tags = @("h1","h2","b","list","code")
    foreach ($t in $tags) {
        $open = ([regex]::Matches($text, "\[$t\]")).Count
        $close = ([regex]::Matches($text, "\[/$t\]")).Count
        if ($open -ne $close) { throw "Unbalanced BBCode [$t] in $label (open=$open close=$close)" }
    }
}

Test-BbcodeBalanced $jaBbcode "JA"
Test-BbcodeBalanced $enBbcode "EN"

$jaPath = Join-Path $OutDir "WorkshopDescription_JA.bbcode"
$enPath = Join-Path $OutDir "WorkshopDescription_EN.bbcode"
Set-Content -LiteralPath $jaPath -Value $jaBbcode -Encoding UTF8
Set-Content -LiteralPath $enPath -Value $enBbcode -Encoding UTF8

Write-Output "WORKSHOP_PREVIEW_OK ja=$jaPath en=$enPath"
