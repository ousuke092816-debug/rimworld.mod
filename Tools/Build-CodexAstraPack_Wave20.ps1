[CmdletBinding()]
param(
    [string]$SprintDir = 'C:\Inheritance\work\codex-astra-wave20'
)

$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $SprintDir)) {
    New-Item -ItemType Directory -Path $SprintDir -Force | Out-Null
}

$commonRules = @"
【厳守制約（C:\Inheritance / Wave 20 Astra 深層耐久・多言語UI・Top15 MOD互換・公開セキュリティ監査パック / gpt-6.3-astra / xhigh）】
- C# 5 厳守（/langversion:5・/warnaserror+）。文字列補間($""), ?., ??, nameof, 式形式メンバー(=>), out var, タプル禁止。
- XML は System.Xml のみ（System.Xml.Linq 禁止）。XmlReaderSettings では必ず DtdProcessing = DtdProcessing.Prohibit、XmlResolver = null。
- Anomaly DLC は完全除外（文章・設計書・XML へ記載禁止。コード上の拒否検証のみ許可）。対象 DLC は Royalty / Ideology / Biotech / Odyssey。
- 正準 10 用語厳守：星墓(Starmound) / 鉄樹(Irontree) / 炉(Forge) / 白冠(Whitecrown) / 潮環(Tidering) / 空標(Skymark) / 還元群(Reduction Swarm) / 継承圏(Inheritance Sphere) / リラ・継ぎ手(Lira, the Inheritor) / この星の家(Home on This World)。簡体字中国語は 1 文字も使用禁止。
- 【同時稼働ロック（絶対触らないこと）】：
  裏で Stage 10A-2（実機検証）・Wave 16 Astra・Wave 19 Terra が稼働中のため、すべての成果物は **`work\codex-astra-wave20\` 配下のみ** に出力すること！以下は完全読み取り専用（変更・作成禁止）：
  - Source\Core\* / Source\World\* / Source\Colony\*
  - Tools\ReviewedContent\ / Tools\ReleaseHub\ / Tools\CompatChecker\ / Tools\ChronicleAtlas\ / Tools\CommunityKit\
  - Docs\CurrentStatus.md / Docs\ContextSummary.md / Docs\CommunityKit\ / Docs\PlayerGuide\ / Docs\Release\
  - Build\Build-1.7.ps1 / Tests\*Smoke\ / work\staging-mods-175036\ / work\native-smoke-175036\ / work\release-package-175037\ / work\codex-astra-wave16\ / work\codex-terra-wave19\ / work\stage10a2-challenges-1219\
- RimWorld.exe は起動しないこと。独立 C# 5 コンパイル/実行・XML 検証・実コード行番号照合で完結させること。
- 出力レポート末尾に実測根拠（コマンド・終了コード・件数・SHA-256）と未検証範囲を誠実に記載すること。
"@

function Write-Prompt([string]$tag, [string]$body) {
    $path = Join-Path $SprintDir ("prompt-$tag.txt")
    $full = $body.Trim() + "`r`n`r`n" + $commonRules.Trim() + "`r`n"
    [System.IO.File]::WriteAllText($path, $full, (New-Object System.Text.UTF8Encoding($false)))
}

# ============================================================
# Track A (816a/b - 820a/b): 10-Year (600-Day / 36M-Tick) Endurance & Memory/Save-Bloat Stress Sims
# ============================================================
$trackA = @(
    @{ Tag='816'; Name='TenYearGenealogyAndHeirloomSim'; Scope='10年間（600日・最大120入植者・世代交代・死亡/埋葬・18継承遺物移動）のセーブ肥大・リスト上限・孤児参照（削除Pawn参照漏れ）を現行 Source\Core & Source\World の実データ構造を読み取り専用で照合しつつ C# 5 10年シミュレーターで検証し、厳密な上限キャップ設計書をまとめる。' },
    @{ Tag='817'; Name='TenYearDiplomacyAndGazetteRingBufferSim'; Scope='10年間（600日・6国家×24都市の外交イベント・条約変遷・戦争/停戦振動・継承圏報アーカイブ）の履歴肥大と決定論再現性を現行 Source\World の実コントローラ構造と照合し、C# 5 10年シミュレーター＋リングバッファ上限設計書を作成する。' },
    @{ Tag='818'; Name='TenYearDelegatedOutpostAndCaravanSim'; Scope='10年間（600日・最大12委任拠点同時稼働・キャラバン輸送・腐敗予測・補給線途絶・孤立復帰）の負荷・メモリ・キュー滞留デッドロックを現行 Source\Colony & Source\World と照合し、C# 5 10年シミュレーター＋安全上限設計書を作成する。' },
    @{ Tag='819'; Name='TenYearSwarmEscalationAndPostVictorySim'; Scope='10年間（600日・還元群4フェーズボス連戦・包囲→解放ループ・勝利後フリープレイ継続）における脅威度発散・適応値オーバーフロー・報酬テーブル枯渇を現行ソースと照合し、C# 5 10年シミュレーター＋終盤安定化設計書を作成する。' }
)

foreach ($item in $trackA) {
    $t = $item.Tag
    $n = $item.Name
    $bodyA = @'
【Wave 20 Astra Batch __T__a：10年長期稼働ストレステスト＆設計『__N__』】
__SCOPE__

出力先：
- 設計＆実測分析書：`work\codex-astra-wave20\endurance\__T__a-__N__.md`
- 自己完結 C# 5 シミュレーター＆回帰テスト：`work\codex-astra-wave20\endurance\__N__.cs`
- 独立ビルドフォルダ：`work\codex-astra-wave20\build-__T__\`（`/langversion:5 /warnaserror+` でコンパイル＆実行し exit 0 を実証）
- レポート：`work\codex-astra-wave20\__T__a-report.md`
'@.Replace('__T__', $t).Replace('__N__', $n).Replace('__SCOPE__', $item.Scope)
    Write-Prompt "${t}a" $bodyA

    $bodyB = @'
【Wave 20 Astra Batch __T__b：『__N__』独立再ビルド＆ソース整合監査】
`work\codex-astra-wave20\endurance\__T__a-__N__.md` および `__N__.cs` を独立監査し、`work\codex-astra-wave20\build-__T__b\` で新規ビルド（`/langversion:5 /warnaserror+`）＆再実行して数値・exit 0・現行 Source\ の型/フィールド引用の一致・Anomaly除外・C#5準拠を検証すること。結果を `work\codex-astra-wave20\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n)
    Write-Prompt "${t}b" $bodyB
}

Write-Prompt '820a' @"
【Wave 20 Astra Batch 820a：10年長期セーブ容量予算＆全リスト上限エンフォースメント統合設計書】
Track A（816a〜819a）および既存の `work\codex-terra-wave18\782a-report.md`（81セーブ肥大監査）・`work\stage9-perf-1219\LongRunPerformanceReport.md` を統合し、600日（10年）プレイ時のコンポーネント別 XML バイト予算表・リングバッファ上限（fault log / gazette / diplomacy / caravan / graveyard / swarm history）・Schema v9 非破壊トリミング規約をまとめた決定版設計書 `work\codex-astra-wave20\endurance\820a-TenYearSaveEnduranceBlueprint.md` を作成し、`work\codex-astra-wave20\820a-report.md` に報告する。
"@

Write-Prompt '820b' @"
【Wave 20 Astra Batch 820b：820a 統合設計書 独立監査】
`work\codex-astra-wave20\endurance\820a-TenYearSaveEnduranceBlueprint.md` を 816a〜819a の実測値と照合し、算術整合・Schema v9 互換・矛盾ゼロを確認して `work\codex-astra-wave20\820b-report.md` に報告する。
"@

# ============================================================
# Track B (821a/b - 824a/b): All 46 Windows Multilingual Text-Expansion (DE/RU/FR +35-45%) Overflow Audit
# ============================================================
$trackB = @(
    @{ Tag='821'; Name='WorldDashboardAndControllers01To15_MultilingualUiAudit'; Scope='Source\World\RimWorld17WorldDashboardWindow.cs およびコントローラ #01〜#15 を読み取り専用で全行監査し、ドイツ語/ロシア語/フランス語（英語比+35〜45%長文）および韓国語/繁体字で 1280×720（1.0x/1.25x/1.5x）描画時にボタンラベル・見出し・表列が溢れる箇所を全件特定し、外科的Rect/折返し修正diff案を作成する。' },
    @{ Tag='822'; Name='WorldControllers16To29AndColonyDashboard_MultilingualUiAudit'; Scope='Source\World\ コントローラ #16〜#29 および Source\Colony\RimWorld17DelegatedDashboardWindow.cs 配下を読み取り専用で全行監査し、独/露/仏/韓/繁の 1280×720（1.0x/1.25x/1.5x）テキスト溢れ・スクロール高さ不足を全件特定し、外科的修正diff案を作成する。' },
    @{ Tag='823'; Name='CoreDialogsAlertsGizmos_MultilingualUiAudit'; Scope='残り17のCore/サブダイアログ・ModSettings・Letter/Alert/Gizmoラベルを読み取り専用で全行監査し、多言語長文切捨て・CJK禁則折返し・Tooltip溢れを全件特定し、外科的修正diff案を作成する。' }
)

foreach ($item in $trackB) {
    $t = $item.Tag
    $n = $item.Name
    $bodyA = @'
【Wave 20 Astra Batch __T__a：多言語UIテキスト溢れ精密監査『__N__』】
__SCOPE__
出力先：
- 監査＆修正diff設計書：`work\codex-astra-wave20\ui-multilingual\__T__a-__N__.md`（実ファイルパス・実メソッド・実Rect数値・修正前後の擬似コードdiffを明記）
- レポート：`work\codex-astra-wave20\__T__a-report.md`
'@.Replace('__T__', $t).Replace('__N__', $n).Replace('__SCOPE__', $item.Scope)
    Write-Prompt "${t}a" $bodyA

    $bodyB = @'
【Wave 20 Astra Batch __T__b：『__N__』実コード行番号＆修正妥当性 独立検証】
`work\codex-astra-wave20\ui-multilingual\__T__a-__N__.md` の全ファイルパス・メソッド名・行番号・Rect計算が現行 `Source\` と一致し、修正案が C# 5 厳守かつ EndScrollView finally 規約を維持しているかを独立検証し、`work\codex-astra-wave20\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n)
    Write-Prompt "${t}b" $bodyB
}

Write-Prompt '824a' @"
【Wave 20 Astra Batch 824a：全46画面 多言語UI強化マスター計画＆C#5文字列幅検証ハーネス】
821a〜823a の全監査結果を統合した `work\codex-astra-wave20\ui-multilingual\824a-MultilingualUiOverflowFixPlan.md` を作成し、さらに `Docs\CommunityKit\Locales\`（存在分）と JA/EN Keyed を読み込んで独/露/仏/西/葡/伊/韓/繁/日/英の推定ピクセル幅を 1.0x/1.25x/1.5x で一括検査する純 C# 5 ハーネス `work\codex-astra-wave20\ui-multilingual\MultilingualUiWidthAuditHarness.cs` を `work\codex-astra-wave20\build-824\` でビルド＆実行して結果を `work\codex-astra-wave20\824a-report.md` に記録する。
"@

Write-Prompt '824b' @"
【Wave 20 Astra Batch 824b：824a 多言語UI強化マスター計画＆ハーネス独立検証】
`MultilingualUiWidthAuditHarness.cs` を `work\codex-astra-wave20\build-824b\` で独立再ビルド（`/langversion:5 /warnaserror+`）＆再実行し、System.Xml.Linq未使用・DTD禁止・exit 0・824a集計の整合性を確認して `work\codex-astra-wave20\824b-report.md` に記録する。
"@

# ============================================================
# Track C (825a/b - 830a/b): Top-10 Additional Popular Mod Compat Deep Audit & Patch Kits
# ============================================================
$trackC = @(
    @{ Tag='825'; Name='PerfMods_RocketMan_PerfFish_RimPy'; Mods='RocketMan, Performance Fish, RimPy Mod Manager'; Focus='Tick間引き/キャッシュ最適化MODと LiveCampaignController・SpoilageForecastBridge・WorldComponent Tick の相互作用、キャッシュ無効化安全性、RimPy ソート規則（loadAfter/loadBefore）の精密監査＆MayRequire互換パッチ草案。' },
    @{ Tag='826'; Name='QoLMods_PUAH_AllowTool_Numbers'; Mods='Pick Up And Haul, Allow Tool, Numbers / Work Tab'; Focus='運搬ジョブ・WorkGiver・委任拠点ジョブ・カスタムギズモとの競合有無を Source\Colony & Source\Core の実コードと照合して監査し、安全な競合回避パッチ草案を作成。' },
    @{ Tag='827'; Name='SocialMods_Hospitality_Gastronomy_PrisonLabor'; Mods='Hospitality, Gastronomy, Prison Labor'; Focus='24都市地区訪問・難民保護・ゲストベッド・派閥関係変動との競合リスクを Source\World & Source\Colony の実コードで監査し、MayRequire パッチ草案を作成。' },
    @{ Tag='828'; Name='GeneMods_AlphaGenes_VRE'; Mods='Alpha Genes, Vanilla Races Expanded series'; Focus='継承圏16種ゼノタイプ（471a代謝再調整済）の遺伝子排他タグ・代謝範囲・Biotech MayRequire パッチの衝突有無を監査し、安全共存パッチ草案を作成。' },
    @{ Tag='829'; Name='SpaceEndgameMods_SOS2_SRTS_Odyssey'; Mods='Save Our Ship 2, SRTS Expanded, Odyssey Orbital Hooks'; Focus='Odyssey軌道資料(620a)・《この星の家》勝利条件・ワールドマップ描画レイヤー・シャトル/キャラバン移動との競合を監査し、MayRequire パッチ草案を作成。' }
)

foreach ($item in $trackC) {
    $t = $item.Tag
    $n = $item.Name
    $bodyA = @'
【Wave 20 Astra Batch __T__a：人気MOD互換深層監査＆パッチキット『__MODS__』】
対象：__MODS__
観点：__FOCUS__

出力先（すべて `work\codex-astra-wave20\mod-compat\` 配下）：
- 深層監査書：`work\codex-astra-wave20\mod-compat\__T__a-__N__.md`（現行 Source\・Stage 8 レポート `work\stage8-compat-1219\ModCompatVerificationReport.md` を参照し、実クラス/実メソッド単位で衝突有無を判定）
- 投入準備済 MayRequire 互換 XML パッチ草案：`work\codex-astra-wave20\mod-compat\__T__a-__N___Patch.xml`（System.Xml で構文＋DTD禁止チェック済、Anomaly 参照 0）
- レポート：`work\codex-astra-wave20\__T__a-report.md`
'@.Replace('__T__', $t).Replace('__N__', $n).Replace('__MODS__', $item.Mods).Replace('__FOCUS__', $item.Focus)
    Write-Prompt "${t}a" $bodyA

    $bodyB = @'
【Wave 20 Astra Batch __T__b：『__MODS__』互換監査＆パッチXML 独立検証】
`__T__a-__N__.md` と `__T__a-__N___Patch.xml` を独立検証する（System.Xml, DtdProcessing.Prohibit, XmlResolver=null でXML検証、MayRequire属性厳格確認、Anomaly 0、実ソース引用照合）。結果を `work\codex-astra-wave20\__T__b-report.md` に記録する。
'@.Replace('__T__', $t).Replace('__N__', $n).Replace('__MODS__', $item.Mods)
    Write-Prompt "${t}b" $bodyB
}

Write-Prompt '830a' @"
【Wave 20 Astra Batch 830a：Top-15 人気MOD互換マトリクス統合＆パッチ一括XML検証】
Stage 8 実測済み5MOD（HAR / CE / RimHUD / Dubs Bad Hygiene / VEF）＋Wave 20 監査10グループ（825a〜829a）を統合した `work\codex-astra-wave20\mod-compat\830a-Top15ModCompatMasterMatrix.md` を作成し、`work\codex-astra-wave20\mod-compat\8*_*_Patch.xml` 全5本の System.Xml（DtdProcessing.Prohibit, XmlResolver=null）＋Anomaly 0＋MayRequire 一括検証スクリプトを実行して `work\codex-astra-wave20\830a-report.md` に報告する。
"@

Write-Prompt '830b' @"
【Wave 20 Astra Batch 830b：830a Top-15 MOD互換マトリクス独立監査】
`830a-Top15ModCompatMasterMatrix.md` と全5パッチXMLを独立再検証し、事実（Stage 8 実測済）と設計監査済（Wave 20 静的監査・未実機）の境界が誠実に区別されていることを確認して `work\codex-astra-wave20\830b-report.md` に記録する。
"@

# ============================================================
# Track D (831a/b - 834a/b): Security Fuzzing, Crash-Triage, Schema v9->v10 & v1.0 Go/No-Go Gate
# ============================================================
Write-Prompt '831a' @"
【Wave 20 Astra Batch 831a：セーブ/XML セキュリティ＆破損入力ファジング監査ハーネス】
現行 `Source\` の全 XML 読込および Scribe 境界を読み取り専用で棚卸しし、以下を網羅テストする純 C# 5 ファジングハーネス `work\codex-astra-wave20\security\SaveAndXmlFuzzHarness.cs` と報告書 `work\codex-astra-wave20\security\831a-SecurityAndFuzzAudit.md` を作成すること：
- DTD / Billion Laughs / XXE 外部エンティティ拒否
- 途中切断 XML・不正UTF-8・巨大属性・深層ネスト
- NaN / Infinity / 負のティック / 0・負のID / 重複ID / 空リスト・null参照境界
独立ディレクトリ `work\codex-astra-wave20\build-831\` で `/langversion:5 /warnaserror+` ビルド＆実行（最低100ファズケース）し exit 0 を実証、結果を `work\codex-astra-wave20\831a-report.md` に記録する。
"@

Write-Prompt '831b' @"
【Wave 20 Astra Batch 831b：831a ファジングハーネス 独立再ビルド＆検証】
`SaveAndXmlFuzzHarness.cs` を `work\codex-astra-wave20\build-831b\` で独立再ビルド＆再実行し、全ファズケース PASS・System.Xml.Linq未使用・DTD禁止を確認して `work\codex-astra-wave20\831b-report.md` に記録する。
"@

Write-Prompt '832a' @"
【Wave 20 Astra Batch 832a：公開後クラッシュ・トリアージ＆5分ホットフィックス即応手順書】
Steam Workshop 公開後にプレイヤーから届き得る上位25パターンの `Player.log` エラー署名（Mod順違反・DLC欠落・他MOD競合・旧セーブ破損・UIスケール異常・翻訳キー欠落・還元群イベント例外等）を現行 `Source\` の実ファイル/クラスへ1対1対応させた決定版運用書 `work\codex-astra-wave20\release-ops\832a-PostLaunchCrashTriageRunbook.md` を作成し、`work\codex-astra-wave20\832a-report.md` に記録する。
"@

Write-Prompt '832b' @"
【Wave 20 Astra Batch 832b：832a クラッシュ・トリアージ手順書 独立検証】
`832a-PostLaunchCrashTriageRunbook.md` の全25パターンに記載されたクラス名・ファイルパス・コマンドが現行リポジトリと実在一致すること、Anomaly 0・正準10語順守を確認し、`work\codex-astra-wave20\832b-report.md` に記録する。
"@

Write-Prompt '833a' @"
【Wave 20 Astra Batch 833a：SaveHeader Schema v9 → v10 将来互換・無破壊移行仕様書】
v0.5.0 RC（Schema v9 厳守）から将来の v1.0 / v1.1 パッチへ進む際に既存プレイヤーのセーブを絶対に壊さないための前方・後方互換仕様書 `work\codex-astra-wave20\release-ops\833a-SaveSchemaV9ToV10ForwardCompatSpec.md` を作成すること。現行の全 Scribe フィールド（Stage 2/5/9 実績）を棚卸しし、デフォルト値補完規約・欠落キー耐性・ロールバック不能境界・事前バックアップ規約を定義し、`work\codex-astra-wave20\833a-report.md` に記録する。
"@

Write-Prompt '833b' @"
【Wave 20 Astra Batch 833b：833a Schema v9→v10 仕様書 独立査読】
`833a-SaveSchemaV9ToV10ForwardCompatSpec.md` を現行 `SaveHeader` および主要 Scribe コンポーネントと照合し、Schema v9 維持方針に矛盾がないことを検証して `work\codex-astra-wave20\833b-report.md` に記録する。
"@

Write-Prompt '834a' @"
【Wave 20 Astra Batch 834a：v0.5.0 RC → v1.0 Steam Workshop 最終 Go/No-Go 検収ゲート仕様】
Stage 1〜10A・Wave 13〜20・最終アートフェーズのすべてを 1 枚の客観的合否表へ統合した最終出荷検収仕様書 `work\codex-astra-wave20\release-ops\834a-V10SteamWorkshopGoNoGoGate.md` を作成すること（コード・ビルド・14シナリオ・10言語・46画面UI・Top15 MOD・10年耐久・配布ZIP `excluded_hits=0`・最終アート投入・Vulkan実機目視・Tier 1最終署名）。結果を `work\codex-astra-wave20\834a-report.md` に記録する。
"@

Write-Prompt '834b' @"
【Wave 20 Astra Batch 834b：834a Go/No-Go ゲート仕様 独立査読】
`834a-V10SteamWorkshopGoNoGoGate.md` の各ゲート条件・コマンド・実測済み vs 未実施の区分が誠実かつ漏れゼロであることを検証し、`work\codex-astra-wave20\834b-report.md` に記録する。
"@

# ============================================================
# Track E (835a/b): Sequential Final Cross-Audit & Wave 20 Executive Summary
# ============================================================
Write-Prompt '835a' @"
【Wave 20 Astra Batch 835a：Wave 20 全C#5ハーネス＆XMLパッチ一括再実行・統合監査】
Wave 20 で作成した全6本の C# 5 ハーネス（816, 817, 818, 819, 824, 831）を独立一時フォルダで `/langversion:5 /warnaserror+` 再ビルド＆実行し、さらに Track C の全5本互換パッチ XML（825〜829）を System.Xml（DtdProcessing.Prohibit, XmlResolver=null）で再検証し、全成果物の SHA-256 台帳 `work\codex-astra-wave20\835a-Wave20VerificationLedger.md` と `work\codex-astra-wave20\835a-report.md` を出力すること。
"@

Write-Prompt '835b' @"
【Wave 20 Astra Batch 835b：Wave 20 Astra 最終総括レポート】
Batch 816a〜835a の全成果を誠実に集約した `work\codex-astra-wave20\835b-Wave20FinalSummary.md` および `work\codex-astra-wave20\835b-report.md` を作成すること。
- 10年長期耐久シム 4本＋予算統合書の結果
- 全46画面 多言語UIテキスト溢れ監査＋幅検証ハーネスの結果
- Top-15 MOD互換監査＋5パッチXMLの結果
- セキュリティファジング・クラッシュトリアージ・Schema v9→v10・Go/No-Go ゲートの結果
- ロック領域（`Source\` 等）無変更の事実確認、および未実施範囲（実機RimWorld未起動・最終アート未投入・Tier 1最終検収）の明記
"@

$count = (Get-ChildItem -LiteralPath $SprintDir -Filter 'prompt-*.txt' -File).Count
Write-Host "Generated $count prompt files in $SprintDir"
if ($count -ne 40) {
    throw "Expected 40 prompt files, got $count"
}
