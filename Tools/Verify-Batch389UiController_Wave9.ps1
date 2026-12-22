param([string]$Root = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$source = Join-Path $Root 'Source\Core\RimWorld17ArchitectureBlueprintGuideController.cs'
$report = Join-Path $Root 'work\codex-sprint-20261218-wave9\389b-Verification.md'
$s = [IO.File]::ReadAllText($source, [Text.Encoding]::UTF8)
$rows = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
function Check($name, $ok, $detail) {
    if ($ok) { $state = 'PASS' } else { $state = 'FAIL'; $script:failed++ }
    $script:rows.Add(('- {0}: **{1}** — {2}' -f $name, $state, $detail))
}
$patterns = '\$"|\?\.|\?\?|\bnameof\s*\(|=>|\bout\s+var\b|\b(?:ValueTuple|Tuple)\s*<' 
Check 'C# 禁止構文' (-not [regex]::IsMatch($s,$patterns)) '対象ソースのパターン検査。C# 5 コンパイルは別途実施。'
Check 'System.Xml.Linq' (-not ($s -match 'System\s*\.\s*Xml\s*\.\s*Linq')) '対象ソース'
Check 'Anomaly 参照' (-not ($s -match '(?i)anomaly')) '対象ソース'
$simple = '这为们没个发实选进过还应对关开闭产龙风门长东无从时说话让动电线组继传变类资级觉观标环铁树归众联议协权战场护备务启项优预设满员总览监测检验构获爱'
$hits = @($s.ToCharArray() | Where-Object { $simple.IndexOf($_) -ge 0 } | Select-Object -Unique)
Check '簡体字候補' ($hits.Count -eq 0) ('有限候補文字リスト; ヒット=' + ($hits -join ''))
$deps = @(@('Core','Inheritance\.(World|Colony)'),@('World','Inheritance\.Colony'),@('Colony','Inheritance\.World'))
$violations = @()
foreach ($pair in $deps) { $violations += @(Get-ChildItem (Join-Path $Root ('Source\' + $pair[0])) -Filter '*.cs' -File -Recurse | Select-String -Pattern $pair[1]) }
$rows.Add("- 依存方向: **要確認** — 文字列ヒット $($violations.Count) 件。コメント・パッケージ名を含む。Core/RimWorldAdapterContracts.cs:150-152 は反射による Colony/World の動的参照。DLL 静的参照は未検証。")
$calls = @([regex]::Matches($s,'Scribe_\w+\.Look\s*\([^;]+;'))
$keys = @($calls | ForEach-Object { $m = [regex]::Match($_.Value,'"(INH_[^"]+)"'); if ($m.Success) { $m.Groups[1].Value } })
Check 'Scribe プレフィックス' ($calls.Count -gt 0 -and $keys.Count -eq $calls.Count -and @($keys | Where-Object { -not $_.StartsWith('INH_ArchGuide_') }).Count -eq 0) ("呼出 $($calls.Count) 件: $($keys -join ', ')")
$other = @(Get-ChildItem (Join-Path $Root 'Source') -Recurse -Filter 'RimWorld17*.cs' -File | Where-Object { $_.FullName -ne $source })
$collision = @(); foreach ($file in $other) { $contents = [IO.File]::ReadAllText($file.FullName); foreach ($key in $keys) { if ($contents.Contains('"' + $key + '"')) { $collision += "$($file.FullName): $key" } } }
Check 'Scribe キー衝突' ($collision.Count -eq 0) ("既存 $($other.Count) ファイル、衝突 $($collision.Count) 件")
Check 'Window サイズ' ($s -match 'new\s+Vector2\s*\(\s*1080f?\s*,\s*680f?\s*\)') 'InitialSize のソースパターン'
$begin = [regex]::Matches($s,'Widgets\.BeginScrollView\s*\(').Count; $end = [regex]::Matches($s,'Widgets\.EndScrollView\s*\(').Count
Check 'ScrollView 対称性' ($begin -eq 2 -and $end -eq 2 -and [regex]::Matches($s,'finally\s*\{\s*Widgets\.EndScrollView\s*\(\s*\)').Count -eq 2) "Begin=$begin End=$end、finally で終了"
Check 'GUI 後片付け' ($s -match 'finally\s*\{\s*GUI\.color\s*=\s*Color\.white;\s*Text\.Font\s*=\s*GameFont\.Small;') 'finally 内の指定値設定'
Check 'AllPawnsDead List 誤用' (-not ($s -match 'AllPawnsDead')) '当該 API の参照なし'
$dll = Join-Path $Root 'work\build-codex-w9\b-389b\Inheritance.Core.dll'
Check 'DLL 存在' (Test-Path -LiteralPath $dll) '専用出力先'
$rows.Add('- DLL 公開型・メソッドのメタデータ検査: **未検証**（実行環境で適切な .NET 10 メタデータ検査器を用意できていない）。')
$rows.Add('- 純粋ロジック実行: **未検証**。')
$rows.Add('- ビルド: 指定 Build-1.7.ps1 を専用出力先で実行、終了コード 0、警告・エラー出力なし。対象 1.7.5041 rev1065。ビルドスクリプトには /warnaserror+ 指定なし。')
$rows.Add('- 制限: 正規表現は完全な C# 構文解析ではなく、簡体字は有限候補のみ。Scribe 動的キー、実ゲーム UI、セーブ互換、0-DLC 動作、1.7.5037 互換は未検証。')
$rows.Add('- 使用量: get_usage_limits ツールは提供されず、開始・終了とも取得不可。')
$body = @('# Batch 389b verification', '', '判定: 未完了（DLL シンボル・純粋ロジック未検証）。', '') + $rows
[IO.File]::WriteAllLines($report, $body, (New-Object Text.UTF8Encoding($false)))
$body | ForEach-Object { Write-Output $_ }
if ($failed -gt 0) { exit 1 }
exit 2
