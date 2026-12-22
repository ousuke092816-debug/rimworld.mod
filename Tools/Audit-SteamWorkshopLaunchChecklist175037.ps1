[CmdletBinding()]
param(
    [string]$ZipPath = 'C:\Inheritance\work\release-package-175037\InheritanceSphere_0.4.17-rw1.7.5037.zip',
    [string]$ManifestPath = 'C:\Inheritance\work\staging-mods-175036\StagingManifest.json',
    [string]$DocsPath = 'C:\Inheritance\Docs\Release',
    [string]$ReportPath = 'C:\Inheritance\work\codex-sprint-20261215-wave3\SteamWorkshopLaunchChecklist_Report.md'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)
$checks = New-Object 'System.Collections.Generic.List[object]'
function Add-Check([string]$Name, [string]$Status, [string]$Evidence) {
    $checks.Add([pscustomobject]@{ Name=$Name; Status=$Status; Evidence=$Evidence })
}
function Get-Bytes($Entry) {
    $stream = $Entry.Open(); $memory = New-Object IO.MemoryStream
    try { $stream.CopyTo($memory); return ,$memory.ToArray() } finally { $stream.Dispose(); $memory.Dispose() }
}
function Hash-Bytes([byte[]]$Bytes) {
    $sha = [Security.Cryptography.SHA256]::Create()
    try { return ([BitConverter]::ToString($sha.ComputeHash($Bytes))).Replace('-', '') } finally { $sha.Dispose() }
}
function Read-Xml([byte[]]$Bytes) {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $stream = New-Object IO.MemoryStream(,$Bytes)
    $reader = $null
    try {
        $reader = [System.Xml.XmlReader]::Create($stream, $settings)
        $doc = New-Object System.Xml.XmlDocument
        $doc.XmlResolver = $null; $doc.Load($reader); return $doc
    } finally { if ($reader) { $reader.Dispose() }; $stream.Dispose() }
}
# Reject prohibited DLC text without reproducing the name in reports or diagnostics.
function Assert-AllowedText([string]$Text) {
    $forbidden = -join ([char[]](65,110,111,109,97,108,121))
    if ($Text.IndexOf($forbidden, [StringComparison]::OrdinalIgnoreCase) -ge 0) { throw '対象外 DLC の記載を拒否しました' }
}
function Safe-Cell([string]$Text) { return $Text.Replace('|','\|').Replace("`r",' ').Replace("`n",' ') }

# Output is confined to work and cannot overwrite an input.
$workRoot = [IO.Path]::GetFullPath((Join-Path (Split-Path $PSScriptRoot -Parent) 'work')).TrimEnd('\') + '\'
$reportFull = [IO.Path]::GetFullPath($ReportPath)
if (-not $reportFull.StartsWith($workRoot, [StringComparison]::OrdinalIgnoreCase) -or
    $reportFull.StartsWith((Join-Path $workRoot 'staging-mods-175036\'), [StringComparison]::OrdinalIgnoreCase) -or
    $reportFull.StartsWith((Join-Path $workRoot 'release-package-175037\'), [StringComparison]::OrdinalIgnoreCase)) { throw 'レポート出力先が許可範囲外です。' }
foreach ($path in @($ZipPath, $ManifestPath, $DocsPath)) { if (-not (Test-Path -LiteralPath $path)) { throw "入力がありません: $path" } }
foreach ($path in @($ZipPath, $ManifestPath)) { if ([IO.Path]::GetFullPath($path) -eq $reportFull) { throw 'レポートで入力を上書きできません。' } }
$startZipHash = (Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash
$startManifestHash = (Get-FileHash -LiteralPath $ManifestPath -Algorithm SHA256).Hash
$startDocs = @{}
foreach ($doc in @(Get-ChildItem -LiteralPath $DocsPath -Filter '*.md' -File)) { $startDocs[$doc.Name] = (Get-FileHash -LiteralPath $doc.FullName -Algorithm SHA256).Hash }
$manifest = Get-Content -LiteralPath $ManifestPath -Raw -Encoding UTF8 | ConvertFrom-Json
$zip = [IO.Compression.ZipFile]::OpenRead((Resolve-Path -LiteralPath $ZipPath).Path)
try {
    $entries = @{}; $badPaths = New-Object 'System.Collections.Generic.List[string]'
    foreach ($entry in $zip.Entries) {
        $name = $entry.FullName.Replace('\','/')
        if ($name.EndsWith('/')) { continue }
        if ($name.StartsWith('/') -or $name -match '(^|/)\.\.(/|$)|^[A-Za-z]:' -or $entries.ContainsKey($name)) { $badPaths.Add($name); continue }
        $entries[$name] = $entry
    }
    Add-Check 'ZIP パス・重複' $(if ($badPaths.Count -eq 0) {'PASS'} else {'FAIL'}) ("ファイル {0} 件、不正または重複 {1} 件" -f $entries.Count,$badPaths.Count)
    $sums = @{}; $sumErrors = New-Object 'System.Collections.Generic.List[string]'
    if ($entries.ContainsKey('SHA256SUMS.txt')) {
        $sumText = $utf8.GetString((Get-Bytes $entries['SHA256SUMS.txt']))
        foreach ($line in ($sumText -split "`r?`n")) {
            if (-not $line.Trim()) { continue }
            if ($line -notmatch '^([0-9a-fA-F]{64})  (.+)$') { $sumErrors.Add('形式不正'); continue }
            $hash = $Matches[1]; $name = $Matches[2]
            if ($sums.ContainsKey($name)) { $sumErrors.Add("重複: $name"); continue }; $sums[$name] = $hash
        }
        foreach ($name in $sums.Keys) {
            if (-not $entries.ContainsKey($name)) { $sumErrors.Add("欠落: $name"); continue }
            if ((Hash-Bytes (Get-Bytes $entries[$name])) -ne $sums[$name]) { $sumErrors.Add("不一致: $name") }
        }
        foreach ($name in $entries.Keys) { if ($name -ne 'SHA256SUMS.txt' -and -not $sums.ContainsKey($name)) { $sumErrors.Add("未掲載: $name") } }
    } else { $sumErrors.Add('SHA256SUMS.txt 欠落') }
    Add-Check 'ZIP 内 SHA-256 と網羅性' $(if ($sumErrors.Count -eq 0) {'PASS'} else {'FAIL'}) ("掲載 {0} 件、問題 {1} 件 {2}" -f $sums.Count,$sumErrors.Count,($sumErrors -join '; '))

    $stageErrors = New-Object 'System.Collections.Generic.List[string]'; $stageNames = @{}
    foreach ($file in $manifest.Files) {
        $name = [string]$file.RelativePath
        if ($stageNames.ContainsKey($name)) { $stageErrors.Add("重複: $name"); continue }; $stageNames[$name] = $true
        if (-not $entries.ContainsKey($name)) { $stageErrors.Add("ZIP に欠落: $name"); continue }
        $entry = $entries[$name]
        $actualHash = Hash-Bytes (Get-Bytes $entry)
        if ($entry.Length -ne [long]$file.Bytes -or $actualHash -ne $file.Sha256) { $stageErrors.Add(("差異: {0} (manifest {1} bytes {2}; ZIP {3} bytes {4})" -f $name,$file.Bytes,$file.Sha256,$entry.Length,$actualHash)) }
    }
    foreach ($name in $entries.Keys) { if ($name -match '^Inheritance\.(Core|World|Colony)/' -and -not $stageNames.ContainsKey($name)) { $stageErrors.Add("manifest 未掲載: $name") } }
    if ($manifest.TotalStagedFiles -ne $manifest.Files.Count) { $stageErrors.Add('manifest 件数不一致') }
    Add-Check 'ステージ manifest と ZIP 照合' $(if ($stageErrors.Count -eq 0) {'PASS'} else {'FAIL'}) ("manifest {0} 件、差異 {1} 件 {2}" -f $manifest.Files.Count,$stageErrors.Count,($stageErrors -join '; '))
    Add-Check '実機検証済みフラグ' $(if ($manifest.NativeVerified -eq $true) {'PASS'} else {'未確認'}) ("manifest NativeVerified={0}。ZIP と実機証拠の対応は別途原本確認が必要" -f $manifest.NativeVerified)

    $xmlFailures = New-Object 'System.Collections.Generic.List[string]'; $excluded = New-Object 'System.Collections.Generic.List[string]'; $textErrors = New-Object 'System.Collections.Generic.List[string]'
    foreach ($name in $entries.Keys) {
        if ($name -notmatch '\.(xml|txt|md|json)$') { continue }
        try {
            $bytes = Get-Bytes $entries[$name]
            if ($name -match '\.xml$') { try { $null = Read-Xml $bytes } catch { $xmlFailures.Add($name) } }
            try { Assert-AllowedText ($utf8.GetString($bytes)) } catch { if ($_.Exception.Message -like '*対象外 DLC*') { $excluded.Add("ZIP: $name") } else { throw } }
        } catch { $textErrors.Add($name) }
    }
    $docs = @(Get-ChildItem -LiteralPath $DocsPath -Filter '*.md' -File)
    foreach ($doc in $docs) {
        try { Assert-AllowedText ($utf8.GetString([IO.File]::ReadAllBytes($doc.FullName))) } catch { if ($_.Exception.Message -like '*対象外 DLC*') { $excluded.Add("Docs/Release/$($doc.Name)") } else { $textErrors.Add("Docs/Release/$($doc.Name)") } }
    }
    Add-Check 'XML 構文と DTD 拒否' $(if ($xmlFailures.Count -eq 0) {'PASS'} else {'FAIL'}) ("不正 XML {0} 件 {1}。外部リゾルバー無効" -f $xmlFailures.Count,($xmlFailures -join '; '))
    Add-Check '対象外 DLC の入力拒否' $(if ($excluded.Count -eq 0 -and $textErrors.Count -eq 0) {'PASS'} else {'FAIL'}) ("拒否 {0} 件: {1}。読取失敗 {2} 件: {3}" -f $excluded.Count,($excluded -join '; '),$textErrors.Count,($textErrors -join '; '))

    foreach ($mod in @('Core','World','Colony')) {
        $base = 'Inheritance.' + $mod; $issues = New-Object 'System.Collections.Generic.List[string]'
        foreach ($part in @('About/About.xml','About/Preview.png',('Assemblies/Inheritance.' + $mod + '.dll'))) { if (-not $entries.ContainsKey("$base/$part")) { $issues.Add("欠落: $part") } }
        if ($entries.ContainsKey("$base/About/About.xml")) {
            try {
                $x = Read-Xml (Get-Bytes $entries["$base/About/About.xml"])
                if ($x.DocumentElement.LocalName -ne 'ModMetaData' -or $x.ModMetaData.packageId -ne ('inheritance.' + $mod.ToLowerInvariant()) -or $x.ModMetaData.modVersion -ne '0.4.17' -or @($x.SelectNodes('/ModMetaData/supportedVersions/li') | Where-Object { $_.InnerText -eq '1.7' }).Count -eq 0) { $issues.Add('packageId/version/対応版が不正') }
                if ($mod -ne 'Core' -and @($x.SelectNodes('/ModMetaData/modDependencies/li/packageId') | Where-Object { $_.InnerText -eq 'inheritance.core' }).Count -eq 0) { $issues.Add('Core 依存が欠落') }
                if ($x.ModMetaData.description -match '制作予定|地区訪問・戦争AIはまだ行いません|通常の委任生活と生産は制作中') { $issues.Add(('紹介文と矛盾し得る旧記述: ' + $Matches[0])) }
            } catch { $issues.Add('About.xml を解析できません') }
        }
        if ($entries.ContainsKey("$base/About/Preview.png")) {
            $mem = $null; $img = $null
            try { $mem = New-Object IO.MemoryStream(,(Get-Bytes $entries["$base/About/Preview.png"])); $img = [Drawing.Image]::FromStream($mem); if ($img.RawFormat.Guid -ne [Drawing.Imaging.ImageFormat]::Png.Guid -or $img.Width -ne 640 -or $img.Height -ne 360) { $issues.Add('プレビュー PNG 640×360 でない') } } catch { $issues.Add('プレビューを解析できません') } finally { if ($img) { $img.Dispose() }; if ($mem) { $mem.Dispose() } }
        }
        Add-Check "$base 必須構成・メタデータ" $(if ($issues.Count -eq 0) {'PASS'} else {'FAIL'}) $(if ($issues.Count -eq 0) {'版・依存・プレビュー寸法を確認'} else { $issues -join '; ' })
    }
    $docIssues = New-Object 'System.Collections.Generic.List[string]'
    foreach ($name in @('SteamWorkshop_Description_JA.md','SteamWorkshop_Description_EN.md','PlayerGuide_SixCultures_JA.md','ArtAndReleaseChecklist_JA.md')) {
        $path = Join-Path $DocsPath $name
        if (-not (Test-Path -LiteralPath $path)) { $docIssues.Add("原本欠落: $name"); continue }
        if ($name -ne 'ArtAndReleaseChecklist_JA.md') {
            $zipName = 'Docs/' + $name
            if (-not $entries.ContainsKey($zipName)) { $docIssues.Add("ZIP 欠落: $name") } elseif ((Hash-Bytes (Get-Bytes $entries[$zipName])) -ne (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash) { $docIssues.Add("原本と ZIP の差異: $name") }
        }
    }
    Add-Check '紹介文・ガイド原本と同梱版' $(if ($docIssues.Count -eq 0) {'PASS'} else {'FAIL'}) $(if ($docIssues.Count -eq 0) {'4 原本存在、同梱対象 3 件が一致'} else {$docIssues -join '; '})
    Add-Check '実ゲーム・旧セーブ・DLC 組合せ・正式証拠' '未確認' '本監査は原ログ・全フィールドの独立レビューや実機試験を代替しない。現 ZIP のハッシュに結び付いた証拠を Tier 1 が確認する。'
    Add-Check 'Workshop 公開準備・権利・最終検収' '未確認' 'アップロード画面、公開情報、権利、最終承認は自動判定できない。'
    $changed = New-Object 'System.Collections.Generic.List[string]'
    if ((Get-FileHash -LiteralPath $ZipPath -Algorithm SHA256).Hash -ne $startZipHash) { $changed.Add('ZIP') }
    if ((Get-FileHash -LiteralPath $ManifestPath -Algorithm SHA256).Hash -ne $startManifestHash) { $changed.Add('manifest') }
    $endDocs = @{}
    foreach ($doc in @(Get-ChildItem -LiteralPath $DocsPath -Filter '*.md' -File)) { $endDocs[$doc.Name] = (Get-FileHash -LiteralPath $doc.FullName -Algorithm SHA256).Hash }
    foreach ($name in $startDocs.Keys) { if (-not $endDocs.ContainsKey($name) -or $endDocs[$name] -ne $startDocs[$name]) { $changed.Add("文書: $name") } }
    foreach ($name in $endDocs.Keys) { if (-not $startDocs.ContainsKey($name)) { $changed.Add("追加文書: $name") } }
    Add-Check '監査中の入力安定性' $(if ($changed.Count -eq 0) {'PASS'} else {'FAIL'}) $(if ($changed.Count -eq 0) {'開始時と終了時の ZIP・manifest・全対象文書の SHA-256 が一致'} else { '変更を検出。結果を使わず再実行: ' + ($changed -join '; ') })

    $lines = New-Object 'System.Collections.Generic.List[string]'
    $lines.Add('# Steam Workshop 出荷前チェック — 継承圏 (Inheritance Sphere)')
    $lines.Add(''); $lines.Add(('監査日時 UTC: {0:u}' -f [DateTime]::UtcNow)); $lines.Add(('ZIP 開始時 SHA-256: `{0}`' -f $startZipHash))
    $lines.Add(('manifest 開始時 SHA-256: `{0}`' -f $startManifestHash))
    foreach ($name in ($startDocs.Keys | Sort-Object)) { $lines.Add(('文書 `{0}` 開始時 SHA-256: `{1}`' -f $name,$startDocs[$name])) }
    $lines.Add('対象: Royalty / Ideology / Biotech / Odyssey。ハッシュは同一性検査であり、正当性や実機動作の証明ではない。')
    $fails = @($checks | Where-Object { $_.Status -eq 'FAIL' }).Count; $unknown = @($checks | Where-Object { $_.Status -eq '未確認' }).Count
    $lines.Add(''); $lines.Add(('**判定: 公開可否は未承認。必須項目 FAIL {0}、未確認 {1}。** 不適合の解消と実証・最終検収が必要。' -f $fails,$unknown))
    $lines.Add(''); $lines.Add('## 出荷必須項目'); $lines.Add(''); $lines.Add('| 項目 | 状態 | 根拠・残作業 |'); $lines.Add('|---|---|---|')
    foreach ($c in $checks) { $lines.Add(('| {0} | {1} | {2} |' -f (Safe-Cell $c.Name),$c.Status,(Safe-Cell $c.Evidence))) }
    $lines.Add(''); $lines.Add('## 任意アート（出荷必須項目と別管理）'); $lines.Add('')
    $lines.Add('| 項目 | 状態 | 根拠・次の作業 |'); $lines.Add('|---|---|---|')
    $lines.Add('| 髪型 H01〜H09（9 シート、12 種） | 未完了・任意 | リリースチェックリストでは将来の作成・切り出し・配線として記載。完成と見た目の品質は本監査で認定しない。 |')
    $lines.Add('| 還元群 (Reduction Swarm) の 7 種ビジュアル | 未完了・任意 | リリースチェックリストでは既存 5 種からの差し替えと専用テクスチャ配線が将来作業。 |')
    $lines.Add(''); $lines.Add('## 監査範囲と限界'); $lines.Add('')
    $lines.Add('ZIP 内ファイルを展開せず読み、全 SHA256SUMS と manifest 記載のサイズ・ハッシュ、XML の構文、限定されたメタデータ、4 文書を点検。ステージ実ファイルやゲーム実行は対象外。名前・紹介内容・全 DLC 条件・画像の視覚的品質・権利は自動的に保証できない。')
    $lines.Add('正準名: 星墓 (Starmound) / 鉄樹 (Irontree) / 炉 (Forge) / 白冠 (Whitecrown) / 潮環 (Tidering) / 空標 (Skymark) / 還元群 (Reduction Swarm) / 継承圏 (Inheritance Sphere)。')
    $lines.Add('XML は DTD と外部リゾルバーを無効化。検出された対象外 DLC 記載は例外で拒否し、ファイル名のみ記録。')
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($reportFull)) | Out-Null
    [IO.File]::WriteAllText($reportFull, (($lines -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding($true)))
    Write-Output ("REPORT={0}; FAIL={1}; UNCONFIRMED={2}" -f $reportFull,$fails,$unknown)
} finally { $zip.Dispose() }
