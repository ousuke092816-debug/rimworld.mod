[CmdletBinding()]
param(
    [string]$StagingRoot = "C:\Inheritance\work\staging-mods-175036",
    [string]$ReleaseRoot = "C:\Inheritance\work\release-package-175037",
    [string]$VersionTag = "0.8.0-rc1-rw1.7.5041"
)

$ErrorActionPreference = "Stop"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$projectRoot = Split-Path $PSScriptRoot -Parent

if (-not (Test-Path -LiteralPath (Join-Path $StagingRoot "StagingManifest.json"))) {
    throw "Staging manifest not found under $StagingRoot. Run Tools\Stage-Mod175036.ps1 -IncludeGeneratedContent first."
}

$stage = Get-Content -LiteralPath (Join-Path $StagingRoot "StagingManifest.json") -Raw -Encoding UTF8 | ConvertFrom-Json
if (!$stage.FullContent -or $stage.Files.Count -ne $stage.TotalStagedFiles) { throw "Expected a full staging manifest." }
if ($VersionTag -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(-rc[1-9][0-9]*)?-rw[0-9]+\.[0-9]+\.[0-9]+$') { throw "Invalid version tag" }
$bundleDir = Join-Path $ReleaseRoot ("InheritanceSphere_" + $VersionTag)
$zipPath   = Join-Path $ReleaseRoot ("InheritanceSphere_" + $VersionTag + ".zip")
if (Test-Path -LiteralPath $bundleDir) { Remove-Item -LiteralPath $bundleDir -Recurse -Force }
if (Test-Path -LiteralPath $zipPath)   { Remove-Item -LiteralPath $zipPath -Force }
New-Item -ItemType Directory -Force -Path $bundleDir | Out-Null

foreach ($modName in @("Inheritance.Core", "Inheritance.World", "Inheritance.Colony")) {
    $src = Join-Path $StagingRoot $modName
    if (-not (Test-Path -LiteralPath $src)) { throw "Missing staged mod: $src" }
    Copy-Item -LiteralPath $src -Destination (Join-Path $bundleDir $modName) -Recurse -Force
}

foreach ($entry in $stage.Files) {
    $payload = Join-Path $bundleDir $entry.RelativePath
    if ((Get-FileHash -LiteralPath $payload).Hash -ne $entry.Sha256) { throw "Payload drift: $payload" }
}
if (@(Get-ChildItem -LiteralPath $bundleDir -File -Recurse).Count -ne $stage.TotalStagedFiles) { throw "Unexpected staged file count" }

$docsDir = Join-Path $bundleDir "Docs"
New-Item -ItemType Directory -Force -Path $docsDir | Out-Null
foreach ($doc in @("SteamWorkshop_Description_JA.md", "SteamWorkshop_Description_EN.md", "PlayerGuide_SixCultures_JA.md")) {
    $srcDoc = Join-Path $projectRoot ("Docs\Release\" + $doc)
    if (-not (Test-Path -LiteralPath $srcDoc)) { throw "Missing release document: $doc" }
    Copy-Item -LiteralPath $srcDoc -Destination (Join-Path $docsDir $doc) -Force
}

$readmeJa = @"
継承圏（Inheritance Sphere） v$VersionTag — RimWorld 1.7 配布パッケージ
========================================================================

■ 導入方法
1. 以下の 3 フォルダを RimWorld の Mods フォルダへコピーしてください。
   - Inheritance.Core
   - Inheritance.World
   - Inheritance.Colony
2. ゲームを起動し、MOD 設定画面で以下の順に有効化してください。
   Core → (Royalty / Ideology / Biotech / Odyssey ※任意) →
   継承圏 — Core → 継承圏 — World → 継承圏 — Colony
   必須DLCなし。Royalty / Ideology / Biotech / Odyssey に対応。

■ 主な同梱物
- 6 文化・6 種族（全 599 枚完全オリジナルアート・男女各 3 顔計 36 顔パターン・体格差＆頭身バランス調整済）・6 正規ゼノタイプ・300 遺伝子・32 専用アニメ髪型
- 6 文化の固有アイテム・食料/飲料/医療/工芸/追加武器/装身具・着用 3 方向防具・自動タレット/家具/照明/記念碑・家宝 18 種（計 150+ 固有品）
- 還元群 8 種の専用生物鉱物種族＆役割別戦闘 AI＋専用 VFX 7 種＋固有効果音 8 種 WAV
- 24〜600 拠点ワールド・3D 領土/安全度オーバーレイ・プレイ可能な都市地区マップ（Tier 1〜4）
- ストーリーテラー《リラ・継ぎ手》・6 大固有イベント・10 大外交 3 択レター・12 文化依頼・年代記
- 多拠点委任システム＆専門産出ドロップポッド
- 日本語／英語に対応（DLC 別 LoadFolders.xml ゲート搭載）

詳しくは Docs\PlayerGuide_SixCultures_JA.md をご覧ください。
"@
[IO.File]::WriteAllText((Join-Path $bundleDir "README_JA.txt"), $readmeJa, $utf8NoBom)

# Generate SHA-256 manifest for all packaged files
$allFiles = @(Get-ChildItem -LiteralPath $bundleDir -Recurse -File | Sort-Object FullName)
$shaLines = foreach ($f in $allFiles) {
    $rel = $f.FullName.Substring($bundleDir.Length + 1).Replace('\', '/')
    $h = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
    "$h  $rel"
}
[IO.File]::WriteAllText((Join-Path $bundleDir "SHA256SUMS.txt"), ($shaLines -join "`n") + "`n", $utf8NoBom)

Compress-Archive -Path (Join-Path $bundleDir "*") -DestinationPath $zipPath -CompressionLevel Optimal
$zipItem = Get-Item -LiteralPath $zipPath
$zipSha  = (Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash
Write-Host ("RELEASE_PACKAGE_OK files={0} payload={4} zip={1} sizeKB={2} sha256={3}" -f ($allFiles.Count + 1), $zipPath, [math]::Round($zipItem.Length / 1KB, 1), $zipSha, $allFiles.Count)
