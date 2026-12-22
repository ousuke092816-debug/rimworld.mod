param(
    [string]$ReportPath = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261218-wave8\372a-ScribeAndZeroDlcAudit.md')
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
# This scanner does not execute, alter, or load the product sources.
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
public class ScribeAuditToken {
 public string Text; public int Start; public int End; public int Line;
}
public class ScribeAuditCall {
 public string Path, Scope, Api, Key, Field, Code, Body, Args; public int Line, ArgCount; public bool Literal;
}
public static class ScribeAuditScanner {
 public static List<ScribeAuditCall> Scan(string path, string relative) {
  string s = File.ReadAllText(path); var t = new List<ScribeAuditToken>();
  var rx = new Regex(@"(?<space>\s+)|(?<comment>//[^\r\n]*|/\*[\s\S]*?\*/)|(?<str>@""(?:""""|[^""])*""|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*')|(?<id>[A-Za-z_][A-Za-z_0-9]*)|(?<punct>.)", RegexOptions.Singleline);
  int line=1; foreach(Match m in rx.Matches(s)) { int n=line; foreach(char c in m.Value) if(c=='\n') line++; if(m.Groups["space"].Success || m.Groups["comment"].Success) continue; t.Add(new ScribeAuditToken {Text=m.Value, Start=m.Index, End=m.Index+m.Length, Line=n}); }
  var result=new List<ScribeAuditCall>(); var braces=new Stack<int>(); var close=new Dictionary<int,int>();
  for(int i=0;i<t.Count;i++) { if(t[i].Text=="{") braces.Push(i); if(t[i].Text=="}") { if(braces.Count==0) throw new Exception("Unbalanced braces: "+relative); int o=braces.Pop(); close[o]=i; } } if(braces.Count!=0) throw new Exception("Unbalanced braces: "+relative);
  for(int i=0;i<t.Count;i++) {
   if(t[i].Text!="Scribe_Values" && t[i].Text!="Scribe_Collections" && t[i].Text!="Scribe_Deep" && t[i].Text!="Scribe_References") continue;
   if(i+3>=t.Count || t[i+1].Text!="." || t[i+2].Text!="Look") throw new Exception("Unsupported Scribe usage: "+relative+":"+t[i].Line);
   int p=i+3; if(t[p].Text=="<") { int d=1; p++; while(p<t.Count && d>0) { if(t[p].Text=="<") d++; if(t[p].Text==">") d--; p++; } }
   if(p>=t.Count || t[p].Text!="(") throw new Exception("Unsupported call: "+relative+":"+t[i].Line);
   int start=++p, depth=0; var args=new List<string>(); int end=-1;
   for(;p<t.Count;p++) { string v=t[p].Text; if(v==")" && depth==0) { args.Add(s.Substring(t[start].Start,t[p].Start-t[start].Start).Trim()); end=p; break; } if(v=="," && depth==0) { args.Add(s.Substring(t[start].Start,t[p].Start-t[start].Start).Trim()); start=p+1; continue; } if(v=="(" || v=="[" || v=="{") depth++; if(v==")" || v=="]" || v=="}") depth--; }
   if(end<0 || args.Count<2) throw new Exception("Cannot parse arguments: "+relative+":"+t[i].Line);
   int method=-1, type=-1; string typename="?", methodname="?";
   foreach(var pair in close) if(pair.Key<i && pair.Value>i) { int j=pair.Key-1; if(j>=0 && t[j].Text==")") { if(method<pair.Key) { method=pair.Key; int q=j, d=1; while(--q>=0 && d>0) { if(t[q].Text==")") d++; if(t[q].Text=="(") d--; } if(q>0) methodname=t[q-1].Text; } } else { for(int q=Math.Max(0,pair.Key-8); q<pair.Key-1; q++) if(t[q].Text=="class" || t[q].Text=="struct") { if(type<pair.Key) {type=pair.Key; typename=t[q+1].Text;} } } }
   string body=method>=0 ? s.Substring(t[method].Start,t[close[method]].End-t[method].Start) : "";
   string key=args[1]; bool lit=Regex.IsMatch(key,@"^""(?:\\.|[^""\\])*""$"); if(lit) key=key.Substring(1,key.Length-2);
   result.Add(new ScribeAuditCall {Path=relative,Line=t[i].Line,Scope=typename+"."+methodname,Api=t[i].Text,Key=key,Literal=lit,Field=Regex.Replace(args[0],@"^ref\s+",""),ArgCount=args.Count,Args=String.Join(", ",args.ToArray()),Code=s.Substring(t[i].Start,t[end].End-t[i].Start).Replace("\r"," ").Replace("\n"," "),Body=body}); i=end;
  }
  return result;
 }
}
'@
$files = @(Get-ChildItem -LiteralPath (Join-Path $root 'Source') -Filter 'RimWorld17*.cs' -File -Recurse)
if ($files.Count -eq 0) { throw 'No input files found' }
$calls = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in $files) {
    $rel = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    foreach ($call in [ScribeAuditScanner]::Scan($file.FullName, $rel)) { $calls.Add($call) }
}
$issues = New-Object 'System.Collections.Generic.List[object]'
function Add-Issue($kind, $call, $why, $fix) {
    $issues.Add([pscustomobject]@{ Kind=$kind; Call=$call; Why=$why; Fix=$fix })
}
# Method/class is only a lexical approximation of a Scribe node. Cross-method/base calls require review.
foreach ($group in @($calls | Where-Object Literal | Group-Object { $_.Path + '|' + $_.Scope + '|' + $_.Key } | Where-Object Count -gt 1)) {
    foreach ($c in $group.Group) { Add-Issue 'P1 重複候補' $c '同一ファイル・型・メソッドで同じリテラルキーを使用' '同一ノードと実行経路を確認し、必要なら旧キー読取を伴う移行を設計' }
}
foreach ($c in $calls) {
    if (-not $c.Literal) { Add-Issue 'P2 動的キー' $c '式の実値と衝突を静的に確定できない' '呼出元の値域と保存ノードを追跡' }
    elseif ($c.Key -cnotmatch '^INH_') { Add-Issue 'P2 接頭辞要確認' $c 'INH_ に一致しない（局所レコードや既存キーも含む）' '保存スコープと既存セーブ契約を確認。安易に改名しない' }
    if ($c.Api -eq 'Scribe_Values' -and $c.ArgCount -lt 3) { Add-Issue 'P2 既定値要確認' $c '既定値引数が省略されている' 'オーバーロード既定値と旧セーブ欠落時の期待値を照合' }
    if ($c.Api -eq 'Scribe_Collections') {
        $field = [regex]::Escape($c.Field)
        if ($c.Field -notmatch '^[A-Za-z_]\w*$' -or $c.Body -notmatch "(?s)\bif\s*\(\s*$field\s*==\s*null\s*\)\s*(?:\{\s*)?$field\s*=\s*new\b") {
            Add-Issue 'P2 復元要確認' $c '同一メソッド内に if (field == null) と new の復元形を検出できない' 'PostLoadInit を含む復元経路と利用前の null 保証を確認'
        }
    }
}
function Cell([string]$s) { return ($s -replace '\|','\|' -replace '[\r\n]+',' ' -replace '`','\`') }
$out = New-Object 'System.Collections.Generic.List[string]'
$out.Add('# Wave 8 Scribe キー静的監査')
$out.Add('')
$out.Add('対象: Source 配下の RimWorld17*.cs 全ファイル。製品ソースは読取専用。')
$out.Add(('ファイル {0} 件、呼出 {1} 件（Values {2}、Collections {3}、Deep {4}）、検査項目 4 種、候補行 {5} 件。' -f $files.Count,$calls.Count,@($calls | Where-Object Api -eq 'Scribe_Values').Count,@($calls | Where-Object Api -eq 'Scribe_Collections').Count,@($calls | Where-Object Api -eq 'Scribe_Deep').Count,$issues.Count))
$out.Add(('候補内訳: 同一メソッド内の重複 {0}、接頭辞 {1}、動的キー {2}、復元 {3}、既定値省略 {4}。同一呼出が複数の項目に現れうる。' -f @($issues | Where-Object Kind -eq 'P1 重複候補').Count,@($issues | Where-Object Kind -eq 'P2 接頭辞要確認').Count,@($issues | Where-Object Kind -eq 'P2 動的キー').Count,@($issues | Where-Object Kind -eq 'P2 復元要確認').Count,@($issues | Where-Object Kind -eq 'P2 既定値要確認').Count))
$out.Add('重複は同一ファイル・型・メソッド内のリテラルに限定。INH_ は機械的な参考基準であり既存仕様とは限らない。復元は同一メソッド内の特定構文のみを検出する。候補は不具合の確定ではない。')
$out.Add('動的キー、別メソッド・基底クラス間の重複、条件分岐と実行順序、型・API の既定値、別形式の復元は手動確認が必要。復元形を検出しても実行順序や PostLoadInit を保証しない。実ゲーム・旧セーブ互換は未検証。')
$out.Add('')
$out.Add('## 候補')
$out.Add('')
$out.Add('| 優先度・項目 | 位置 | 根拠コード | 根拠 | 推奨 |')
$out.Add('| --- | --- | --- | --- | --- |')
foreach ($x in $issues) { $c=$x.Call; $out.Add(('| {0} | {1}:{2} | `{3}` | {4} | {5} |' -f (Cell $x.Kind),(Cell $c.Path),$c.Line,(Cell $c.Code),(Cell $x.Why),(Cell $x.Fix))) }
if ($issues.Count -eq 0) { $out.Add('| なし | - | - | 対象全呼出に機械規則を適用 | 未対応構文は別途確認 |') }
$out.Add('')
$out.Add('## 全呼出レジストリ')
$out.Add('')
$out.Add('| 位置 | 型.メソッド | API | キー（式はそのまま） | コード |')
$out.Add('| --- | --- | --- | --- | --- |')
foreach ($c in $calls) { $out.Add(('| {0}:{1} | {2} | {3} | `{4}` | `{5}` |' -f (Cell $c.Path),$c.Line,(Cell $c.Scope),$c.Api,(Cell $c.Key),(Cell $c.Code))) }
$out.Add('')
$out.Add('使用量: get_usage_limits が提供されていないため開始・終了とも欠測。')
$out.Add('## 確認事項')
$out.Add('- Scribe_References の直接呼出は 0 件。静的構文走査のため別名・ラッパー・条件付きの保存ノードは対象外。')
$out.Add('- 指定条件との不一致: Source/Core/RimWorld17PurePortAdapters.cs:20 は ModsConfig.AnomalyActive を参照して Capture に渡し、例外を捕捉して false を返す。Source/Core/RimWorld17DebugActionsBridge.cs:25 も同フラグを参照する。Anomaly 完全参照禁止・入力時の例外伝播を満たすとは判定できない。製品は変更していない。')
$out.Add('- 0-DLC は Source/Core/RimWorld17GeneBrowserWindow.cs:209 に Biotech ガードがあるが、全経路の安全性の証明ではない。')
$out.Add('')
$out.Add('## 0-DLC と GUI 状態の調査索引')
$out.Add('下記は機械索引であり、安全性・復元漏れの有無は未確定。呼出先・例外経路と実機試験による確認が必要。')
$out.Add('| 位置 | 行 |')
$out.Add('| --- | --- |')
foreach ($file in $files) {
 $rel=$file.FullName.Substring($root.Length+1).Replace('\','/')
 $lines=[IO.File]::ReadAllLines($file.FullName)
 for ($i=0; $i -lt $lines.Length; $i++) {
  if ($lines[$i] -match 'ModsConfig\.|(GUI|Text)\.(color|backgroundColor|contentColor|enabled|matrix|font|anchor|wordWrap)\s*=') {
   $out.Add(('| {0}:{1} | `{2}` |' -f (Cell $rel),($i+1),(Cell $lines[$i].Trim())))
  }
 }
}
$out.Add('専用ビルドは 1.7.5041 rev1065 参照で成功、警告・エラー出力なし。1.7.5037 実参照ビルドは未実施。')
$parent = Split-Path $ReportPath -Parent
if (-not (Test-Path -LiteralPath $parent)) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
[IO.File]::WriteAllLines($ReportPath, $out, (New-Object Text.UTF8Encoding($true)))
Write-Output ("files={0} calls={1} candidates={2} report={3}" -f $files.Count,$calls.Count,$issues.Count,$ReportPath)
