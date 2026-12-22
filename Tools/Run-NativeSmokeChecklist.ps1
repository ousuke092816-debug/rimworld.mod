[CmdletBinding()]
param(
    [ValidateRange(0, 8)]
    [int]$Scenario = 0,
    [string]$LogPath = "",
    [string]$EvidenceDir = "C:\Inheritance\work\native-smoke-175036",
    [switch]$Status
)

$ErrorActionPreference = "Stop"
$verifier = Join-Path $PSScriptRoot "Verify-NativePlayerLog.ps1"
New-Item -ItemType Directory -Force -Path $EvidenceDir | Out-Null

$scenarios = @(
    @{ Id = 1; Code = "S01_Base_EN";        Title = "Baseのみ（英語UI）起動→新規開始→1000Tick→セーブ＆リロード"; Dlcs = "None"; Lang = "English" },
    @{ Id = 2; Code = "S02_Base_JA";        Title = "Baseのみ（日本語UI）設定画面・メインタブ・アラート生キー0確認"; Dlcs = "None"; Lang = "Japanese" },
    @{ Id = 3; Code = "S03_Royalty";        Title = "Base + Royalty（18爵位・6カ国ファクションタグ・勅許状）"; Dlcs = "Royalty"; Lang = "Japanese" },
    @{ Id = 4; Code = "S04_Ideology";       Title = "Base + Ideology（8ミーム・8プリセプト・6様式カテゴリ）"; Dlcs = "Ideology"; Lang = "Japanese" },
    @{ Id = 5; Code = "S05_Biotech";        Title = "Base + Biotech（300遺伝子・4カテゴリ・16異種族・アイコン）"; Dlcs = "Biotech"; Lang = "Japanese" },
    @{ Id = 6; Code = "S06_Odyssey";        Title = "Base + Odyssey（軌道中継サイト・古代遺物サイト）"; Dlcs = "Odyssey"; Lang = "Japanese" },
    @{ Id = 7; Code = "S07_All4DLC_JA";     Title = "全4DLC（Anomaly無効・JA）6国家・キャラバン・委任・セーブ＆1000Tick"; Dlcs = "Royalty+Ideology+Biotech+Odyssey"; Lang = "Japanese" },
    @{ Id = 8; Code = "S08_Schema9Upgrade"; Title = "旧Schema 9（0.4.16）セーブ保全コピーの0.4.17互換ロード"; Dlcs = "MatchingSave"; Lang = "Japanese" }
)

function Write-SummaryReport {
    $sb = New-Object System.Text.StringBuilder
    [void]$sb.AppendLine("# Steam RimWorld 1.7.5036 実機スモーク検証サマリー")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("- 更新時刻 (UTC): " + (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"))
    [void]$sb.AppendLine("- 証拠フォルダ: ``$EvidenceDir``")
    [void]$sb.AppendLine("")
    [void]$sb.AppendLine("| # | コード | 構成 | 判定 | 赤エラー数 | RimWorld版 | ログSHA-256 |")
    [void]$sb.AppendLine("|---:|---|---|---|---:|---|---|")

    $passCount = 0
    foreach ($s in $scenarios) {
        $jsonPath = Join-Path $EvidenceDir ("scenario-0$($s.Id).json")
        if (Test-Path -LiteralPath $jsonPath) {
            $obj = Get-Content -LiteralPath $jsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
            if ($obj.Verdict -eq "PASS_CLEAN_LOG") { $passCount++ }
            $shortHash = if ($obj.LogSha256) { $obj.LogSha256.Substring(0, 12) + "..." } else { "-" }
            [void]$sb.AppendLine("| $($s.Id) | $($s.Code) | $($s.Dlcs) / $($s.Lang) | **$($obj.Verdict)** | $($obj.RedErrorCount) | $($obj.RimWorldVersion) | ``$shortHash`` |")
        } else {
            [void]$sb.AppendLine("| $($s.Id) | $($s.Code) | $($s.Dlcs) / $($s.Lang) | NOT_EXECUTED | - | - | - |")
        }
    }
    [void]$sb.AppendLine("")
    $overall = if ($passCount -eq 8) { "ALL_8_NATIVE_PASS (Tier 1目視確認後に出荷判定可)" } else { "INCOMPLETE ($passCount / 8 PASS — Native PASS未達)" }
    [void]$sb.AppendLine("**総合判定**: $overall")
    $summaryPath = Join-Path $EvidenceDir "NativeSmokeSummary.md"
    Set-Content -LiteralPath $summaryPath -Value $sb.ToString() -Encoding UTF8
    Write-Output "SUMMARY=$summaryPath pass=$passCount/8"
}

if ($Status -or $Scenario -eq 0) {
    Write-SummaryReport
    exit 0
}

$target = $scenarios | Where-Object { $_.Id -eq $Scenario }
if ([string]::IsNullOrWhiteSpace($LogPath)) {
    $LogPath = Join-Path $env:USERPROFILE "AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Player.log"
}
if (-not (Test-Path -LiteralPath $LogPath)) {
    throw "Player.log not found at $LogPath. Launch Steam RimWorld 1.7.5036 first or pass -LogPath."
}

$copyLog = Join-Path $EvidenceDir ("scenario-0$($target.Id)-Player.log")
Copy-Item -LiteralPath $LogPath -Destination $copyLog -Force
$reportJson = Join-Path $EvidenceDir ("scenario-0$($target.Id).json")

Write-Host "Evaluating Scenario $($target.Id): $($target.Code) ($($target.Title))..."
$prevEap = $ErrorActionPreference
$ErrorActionPreference = "Continue"
& powershell -NoProfile -ExecutionPolicy Bypass -File $verifier -LogPath $copyLog -ScenarioName $target.Code -ReportOut $reportJson
$vExit = $LASTEXITCODE
$ErrorActionPreference = $prevEap

Write-SummaryReport
exit $vExit
