[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261216-wave5\225-UiLayoutAndStateRestoreAudit.md'
$rows = New-Object 'System.Collections.Generic.List[string]'
$inventory = New-Object 'System.Collections.Generic.List[string]'
$counts = @{classes=0; files=0; begin=0; protected=0; ends=0; fonts=0; anchors=0; colors=0; buttons=0; sizes=0; risks=0}
function Mask([string]$s) {
    # Preserve all offsets and newlines while removing C# comments and literals.
    return [regex]::Replace($s, '(?s)@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''|/\*.*?\*/|//[^\r\n]*', { param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
}
function CloseBrace([string]$s, [int]$open) {
    if ($open -lt 0 -or $s[$open] -ne '{') { return -1 }
    $d=0
    for ($i=$open; $i -lt $s.Length; $i++) {
        if ($s[$i] -eq '{') { $d++ } elseif ($s[$i] -eq '}') { $d--; if ($d -eq 0) { return $i } }
    }
    return -1
}
function LineNo([string]$s, [int]$p) { return 1 + ([regex]::Matches($s.Substring(0,$p), "`n")).Count }
function Evidence([string]$s, [int]$p) {
    $start=$s.LastIndexOf("`n",[Math]::Max(0,$p-1)); $end=$s.IndexOf("`n",$p)
    if ($end -lt 0) { $end=$s.Length }; return $s.Substring($start+1,$end-$start-1).Trim().Replace('|','&#124;').Replace('`','')
}
function Finding([string]$priority,[string]$file,[int]$line,[string]$evidence,[string]$reason,[string]$fix) {
    $rows.Add(('| {0} | `{1}:{2}` | `{3}` | {4} | {5} |' -f $priority,$file,$line,$evidence,$reason,$fix))
}
$files = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter 'RimWorld17*.cs' | Sort-Object FullName)
foreach ($file in $files) {
    $source=[IO.File]::ReadAllText($file.FullName); $masked=Mask $source
    $classes=@([regex]::Matches($masked,'\bclass\s+(RimWorld17\w*Window)\s*:\s*(?:Verse\.)?Window\b'))
    if (!$classes.Count) { continue }; $counts.files++
    $rel=$file.FullName.Substring($root.Length+1).Replace('\','/')
    foreach ($cl in $classes) {
        $open=$masked.IndexOf('{',$cl.Index+$cl.Length); $close=CloseBrace $masked $open
        if ($close -lt 0) { throw "Unbalanced class $rel $($cl.Groups[1].Value)" }
        $body=$masked.Substring($open,$close-$open+1); $counts.classes++
        $size=[regex]::Match($body,'\bInitialSize\b'); $sizeText='未検出'
        if ($size.Success) { $counts.sizes++; $sizeText=Evidence $source ($open+$size.Index) } else { Finding P2 $rel (LineNo $source $cl.Index) (Evidence $source $cl.Index) 'InitialSize override が見つからず、基底サイズの確認が必要。' '基底のサイズと最小画面での可視性を確認。' }
        $begins=@([regex]::Matches($body,'\bWidgets\s*\.\s*BeginScrollView\s*\(')); $ends=@([regex]::Matches($body,'\bWidgets\s*\.\s*EndScrollView\s*\('))
        $counts.begin += $begins.Count; $counts.ends += $ends.Count
        foreach ($b in $begins) {
            # Recognize only an immediately following try { ... } finally { EndScrollView(); }.
            $semi=$body.IndexOf(';',$b.Index); $ok=$false
            if ($semi -ge 0) {
                $next=[regex]::Match($body.Substring($semi+1),'^\s*try\s*\{')
                if ($next.Success) {
                    $to=$semi+1+$next.Value.LastIndexOf('{'); $tc=CloseBrace $body $to
                    if ($tc -ge 0) {
                        $fin=[regex]::Match($body.Substring($tc+1),'^\s*finally\s*\{')
                        if ($fin.Success) { $fo=$tc+1+$fin.Value.LastIndexOf('{'); $fc=CloseBrace $body $fo; if ($fc -ge 0 -and $body.Substring($fo,$fc-$fo+1) -match 'Widgets\s*\.\s*EndScrollView\s*\(') { $ok=$true } }
                    }
                }
            }
            if ($ok) { $counts.protected++ } else { Finding P1 $rel (LineNo $source ($open+$b.Index)) (Evidence $source ($open+$b.Index)) '直後の try/finally による EndScrollView 保証を認識できない。例外・早期 return 経路を要確認。' 'Begin 成功直後から try を開始し finally で対応する End を呼ぶ。' }
        }
        $entry=[regex]::Match($body,'\bvoid\s+DoWindowContents\s*\([^)]*\)\s*\{')
        $entryBody=''; $entryOffset=0
        if ($entry.Success) { $eo=$entry.Index+$entry.Value.LastIndexOf('{'); $ec=CloseBrace $body $eo; if ($ec -lt 0) { throw "Unbalanced DoWindowContents in $rel" }; $entryBody=$body.Substring($eo,$ec-$eo+1); $entryOffset=$eo }
        foreach ($spec in @(@('Text\s*\.\s*Font','fonts','Text.Font'),@('Text\s*\.\s*Anchor','anchors','Text.Anchor'),@('GUI\s*\.\s*color','colors','GUI.color'))) {
            $assign=@([regex]::Matches($body,($spec[0]+'\s*=(?!=)'))); $counts[$spec[1]] += $assign.Count
            $entryAssign=@([regex]::Matches($entryBody,($spec[0]+'\s*=(?!=)')))
            if ($entryAssign.Count) {
                $saved=[regex]::Match($entryBody,('\b(\w+)\s*=\s*'+$spec[0]+'\s*;'))
                $restored=$false
                if ($saved.Success) { $restored=$entryBody -match ('(?s)\bfinally\s*\{[^{}]*'+$spec[0]+'\s*=\s*'+[regex]::Escape($saved.Groups[1].Value)+'\s*;') }
                if (!$restored) { $a=$entryAssign[0]; Finding P2 $rel (LineNo $source ($open+$entryOffset+$a.Index)) (Evidence $source ($open+$entryOffset+$a.Index)) ($spec[2]+' を描画入口で変更。元値を保存して finally で復元する単純なパターンを認識できない。') '呼出時の元値を保存し finally で復元。例外と早期 return を確認。' }
            }
        }
        $buttons=@([regex]::Matches($body,'\bWidgets\s*\.\s*ButtonText\s*\(')); $counts.buttons += $buttons.Count
        # Definite arithmetic conditional on width: max(minimum, width-offset)+buttonWidth.
        $maxes=@([regex]::Matches($body,'ButtonText\s*\(\s*new\s+Rect\s*\(\s*Math\.Max\s*\(\s*(\d+(?:\.\d+)?)f?\s*,\s*width\s*-\s*(\d+(?:\.\d+)?)f?\s*\)\s*,[^,]+,\s*(\d+(?:\.\d+)?)f?'))
        foreach($m in $maxes) {
            $minimum=[double]::Parse($m.Groups[1].Value,[Globalization.CultureInfo]::InvariantCulture); $bw=[double]::Parse($m.Groups[3].Value,[Globalization.CultureInfo]::InvariantCulture); $threshold=$minimum+$bw; $counts.risks++
            Finding P2 $rel (LineNo $source ($open+$m.Index)) (Evidence $source ($open+$m.Index)) ("width が $threshold 未満なら右端が width を超える。実際に到達可能な幅は未確認。") '幅を使って折返し・縮小するか、最小幅を保証し狭い画面を実機確認。'
        }
        $inventory.Add(('| `{0}` | `{1}:{2}` | `{3}` | {4} / {5} | {6} |' -f $cl.Groups[1].Value,$rel,(LineNo $source $cl.Index),$sizeText.Replace('|','&#124;').Replace('`',''),$begins.Count,$ends.Count,$buttons.Count))
    }
}
if (!$counts.classes) { throw 'No window classes found; refusing empty audit.' }
$lines=New-Object 'System.Collections.Generic.List[string]'
@('# Wave 5 Batch 225a UI レイアウト・状態復元監査','',('実行日時 UTC: '+[DateTime]::UtcNow.ToString('u')),'', '対象は Source 以下の RimWorld17*.cs に直接 Window を継承する RimWorld17*Window クラス。読み取り専用。依頼時点の15種に対し現行ソースは増加しており、検出した全クラスを対象とした。', '', ('対象 {0} ファイル / {1} クラス。6 項目: InitialSize、スクロール対、Text.Font、Text.Anchor、GUI.color、ボタン幅。' -f $counts.files,$counts.classes), ('Begin {0} 件中、直後の try/finally に End を認識 {1} 件。End {2} 件。Font/Anchor/color 代入 {3}/{4}/{5} 件、ButtonText {6} 件、InitialSize 検出 {7} 件。' -f $counts.begin,$counts.protected,$counts.ends,$counts.fonts,$counts.anchors,$counts.colors,$counts.buttons,$counts.sizes), '', '優先度は静的候補であり再現や重大度の確定ではない。P1 はスクロールの例外経路、P2 は描画入口の状態復元の未証明・狭い幅でのはみ出しを指す。状態候補は描画入口・プロパティ単位に集約する。', '', '## 候補', '', '| 優先度 | ファイル:行 | 根拠コード | 判定・条件 | 推奨修正 |','| --- | --- | --- | --- | --- |') | ForEach-Object { $lines.Add($_) }
if ($rows.Count) { $lines.AddRange($rows) } else { $lines.Add('| - | - | - | 上記の有限規則では候補なし。 | - |') }
@('', '## 全対象一覧', '', '| クラス | ファイル:行 | InitialSize の行 | Begin / End | ButtonText |','| --- | --- | --- | --- | --- |') | ForEach-Object { $lines.Add($_) }
$lines.AddRange($inventory)
@('', '## 限界', '', '- 字句解析による候補抽出であり C# 構文木や制御フロー解析ではない。直後の try/finally 以外の正しい構造は候補になる。End の対応・二重呼び出し・finally 内の条件分岐や例外は保証しない。', '- 状態復元の候補検出は DoWindowContents 内の直接代入に限定する。単純な保存変数と finally の復元が見つかっても、その try が全変更を包むことや実際の制御フローを保証しない。補助メソッド内部、間接呼び出し、他の描画入口の全経路は未判定。', '- ボタン幅は特定の Math.Max 定数パターンだけ数値評価。固定幅、複数ボタン行、翻訳文字幅、画面倍率、リサイズ、動的座標と親のクリッピングは未判定。InitialSize は一覧化のみで画面適合性は未検証。', '- 実機・例外注入・Tier 1 最終検収は未実施。実行環境のゲーム版とビルド結果は別途確認する。') | ForEach-Object { $lines.Add($_) }
[IO.Directory]::CreateDirectory((Split-Path $report -Parent)) | Out-Null
[IO.File]::WriteAllLines($report,$lines,[Text.UTF8Encoding]::new($false))
Write-Output ("classes={0} files={1} findings={2} report={3}" -f $counts.classes,$counts.files,$rows.Count,$report)
