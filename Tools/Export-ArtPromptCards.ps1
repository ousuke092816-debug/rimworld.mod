[CmdletBinding()]
param(
    [string]$CsvPath = "C:\Inheritance\Docs\ArtDirection\Inheritance_Prompts_132.csv",
    [string]$OutDir = "C:\Inheritance\Docs\ArtDirection"
)

$ErrorActionPreference = "Stop"
if (-not (Test-Path -LiteralPath $CsvPath)) { throw "CSV not found: $CsvPath" }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

$rows = Import-Csv -LiteralPath $CsvPath -Encoding UTF8
$cultures = @(
    @{ Code = "M1"; Key = "starmound";  Ja = "星墓の継承者"; Ref = "M1-Stargrave-male-female.png" },
    @{ Code = "M2"; Key = "irontree";   Ja = "鉄樹の民";     Ref = "M2-Ironwood-male-female.png" },
    @{ Code = "M3"; Key = "forge";      Ja = "炉の氏族";     Ref = "M3-Hearth-male-female-corrected.png" },
    @{ Code = "M4"; Key = "whitecrown"; Ja = "白冠の獣侯";   Ref = "M4-Whitecrown-male-female.png" },
    @{ Code = "M5"; Key = "tidering";   Ja = "潮環の民";     Ref = "M5-Tidering-male-female.png" },
    @{ Code = "M6"; Key = "skymark";    Ja = "空標の民";     Ref = "M6-Skymarker-male-female.png" }
)

$generated = 0
foreach ($c in $cultures) {
    $cRows = $rows | Where-Object { $_.文化.Trim() -eq $c.Key }
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("# $($c.Code) $($c.Ja)（$($c.Key)）— 本番イラスト生成プロンプト集（全 $($cRows.Count) 枚）")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("- **参照画像（チャット冒頭に添付）**：``C:\Inheritance\Art\Concepts\Species-v10-stronger\$($c.Ref)``")
    [void]$sb.AppendLine("- **保存先フォルダ**：``C:\Inheritance\Art\Raw\``（ファイル名は各見出しの ``<ID>.png``）")
    [void]$sb.AppendLine("- **一括変換コマンド**：``powershell -NoProfile -ExecutionPolicy Bypass -File C:\Inheritance\Tools\Process-ArtTextures.ps1``")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("## 最初に1回だけ貼る共通ルール（チャット1通目）")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine('```text')
    [void]$sb.AppendLine("今から RimWorld MOD「継承圏」の $($c.Ja)（$($c.Code)）向け本番2Dゲームテクスチャを1枚ずつ作成します。")
    [void]$sb.AppendLine("【厳守ルール】")
    [void]$sb.AppendLine("1. Python・Code Interpreter・SVG・図形描画・ZIP作成は絶対に使わないでください。必ず「画像生成機能（Image Generation）」で1枚ずつイラストとして描いてください。")
    [void]$sb.AppendLine("2. 添付した参照画像の種族デザインと RimWorld バニラ調（太め暗色輪郭 #1B1A19、フラット塗り＋硬い影1段）に忠実に合わせてください。")
    [void]$sb.AppendLine("3. 正方形 1:1、背景は完全な無地の白または透明（地面・影・文字・枠・グリッド禁止）。")
    [void]$sb.AppendLine("4. 本体シルエットはキャンバス中央 60〜65% に収め、上下左右に約 18〜20% の余白を残してください。")
    [void]$sb.AppendLine("5. 種族パーツ（頭・胴）は RimWorld 側で肌色を乗算着色するため、ベースを明るい無彩色（基本 #EEEEEE、影 #CCCCCC、特徴模様 #FFFFFF）で描いてください。胴の上端に長い棒状の首は描かず、なだらかな肩ラインにしてください。")
    [void]$sb.AppendLine("6. 建築・武器・衣服・交易品は指定の配色パレットで着色し、近接武器は「柄が左下→先端が右上の斜め45度」で描いてください。")
    [void]$sb.AppendLine("準備ができたら「了解」とだけ返事してください。次から1枚ずつ指示を送ります。")
    [void]$sb.AppendLine('```')
    [void]$sb.AppendLine("")

    $groups = @("種族", "建築", "武器", "衣服", "交易品")
    foreach ($g in $groups) {
        $gRows = $cRows | Where-Object { $_.区分.Trim() -eq $g }
        if (-not $gRows) { continue }
        [void]$sb.AppendLine("## $g（$($gRows.Count) 枚）")
        [void]$sb.AppendLine("")
        foreach ($r in $gRows) {
            $id = $r.ID.Trim()
            $name = $r.名称.Trim()
            $defName = $r.DefName.Trim()
            $extra = if ($g -eq "種族") {
                "【RimWorld用補正】ベースは乗算着色用の明るい無彩色（基本 #EEEEEE、影 #CCCCCC、特徴模様 #FFFFFF）、輪郭 #1B1A19。長い首柱なし。中央60%配置・周囲余白20%。"
            } elseif ($g -eq "武器") {
                "【RimWorld用補正】近接武器は柄を左下→先端を右上の斜め45度、輪郭 #1B1A19。中央70%配置・周囲余白15%。"
            } else {
                "【RimWorld用補正】輪郭 #1B1A19。中央65〜70%配置・周囲余白15〜20%。"
            }
            [void]$sb.AppendLine("### ``$id.png`` — $name（``$defName``）")
            [void]$sb.AppendLine('```text')
            [void]$sb.AppendLine("画像生成機能で描いてください（Python・図形描画・ZIP禁止）。")
            [void]$sb.AppendLine("ID: $id（$($c.Ja) / $g：$name）")
            [void]$sb.AppendLine($r.プロンプト.Trim())
            [void]$sb.AppendLine($extra)
            [void]$sb.AppendLine('```')
            [void]$sb.AppendLine("")
        }
    }

    $outPath = Join-Path $OutDir ("Prompts_" + $c.Code + "_" + $c.Key + ".md")
    Set-Content -LiteralPath $outPath -Value $sb.ToString() -Encoding UTF8
    $generated++
}

Write-Output "ART_PROMPT_CARDS_OK generated=$generated dir=$OutDir"
