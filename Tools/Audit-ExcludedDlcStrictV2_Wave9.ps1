param([string]$Root = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath($Root).TrimEnd('\')
$out = Join-Path $root 'work\codex-sprint-20261218-wave9\patches\427a-TrueExcludedDlcCleanupPatch.md'
$files = @()
foreach ($path in @('Docs\Release','Mods','Source')) {
    $dir = Join-Path $root $path
    if (Test-Path -LiteralPath $dir) { $files += @(Get-ChildItem -LiteralPath $dir -File -Recurse | Where-Object { $_.FullName -like "$root\Docs\Release\*" -or $_.FullName -like "$root\Mods\*\About\About.xml" -or ($_.DirectoryName -match '[\\/]Source[\\/][^\\/]+$' -and $_.Name -like 'RimWorld17*.cs') }) }
}
if (!$files.Count) { throw 'No audit inputs found.' }
$replacements = [ordered]@{
 ' [i](No Anomaly dependency or horror content required.)[/i]' = ''
 ' [i](Anomaly not required)[/i]' = ''
 '（※Anomaly DLC は非依存・不要で、ホラー要素はありません）' = ''
 '（※Anomaly DLC は非依存・不要）' = ''
 ' Do I need Anomaly?' = ''
 ' Anomaly DLC は必要ですか？' = ''
 '[b]Anomaly DLC is not required and has no dependency[/b] (no horror elements are included).' = 'No official DLC is required.'
 'なお、[b]Anomaly DLC は不要・非依存[/b]であり、ホラー系ギミックは含まれません。' = '公式 DLC は必須ではありません。'
 ' No dependency on Anomaly DLC.' = ''
 'Anomaly DLC には依存しません。' = ''
 ' (no Anomaly dependency; no horror elements)' = ''
 '（Anomaly 非依存・ホラー要素なし）' = ''
}
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 427a read-only audit and replacement candidates')
$lines.Add('Originals remain unchanged. Verify SHA-256 and exact line before applying. Unresolved findings require human review; no complete classification is claimed. Historical version claims are not rewritten as new evidence.')
$lines.Add('Scope: Docs/Release, Mods/*/About/About.xml, Source/*/RimWorld17*.cs. Simplified Chinese detection is limited to the known fixture 継承圏 written as U+7EE7 U+627F U+5708; it is not a general language detector.')
$lines.Add('')
$count = 0; $changed = 0; $unresolved = 0
$simplified = [string][char]0x7ee7 + [char]0x627f + [char]0x5708
foreach ($f in @($files | Sort-Object FullName -Unique)) {
 $rel = $f.FullName.Substring($root.Length + 1)
 $sha = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
 $content = [IO.File]::ReadAllLines($f.FullName, [Text.Encoding]::UTF8)
 for ($i = 0; $i -lt $content.Length; $i++) {
  $s = $content[$i]
  $excluded = $s -match '(?i)anomaly|アノマリー'
  $chinese = $s.Contains($simplified)
  $old = $s -match '(?<!\d)1\.7\.5033(?!\d)'
  if (!$excluded -and !$chinese -and !$old) { continue }
  $count++
  $after = $s
  if ($rel -like 'Docs\Release\*') { foreach ($key in $replacements.Keys) { $after = $after.Replace($key, $replacements[$key]) } }
  $lines.Add(('### {0}:{1}' -f $rel, ($i + 1)))
  $lines.Add(('SHA-256: `{0}`' -f $sha))
  $lines.Add('Before:'); $lines.Add('```text'); $lines.Add($s); $lines.Add('```')
  if ($after -cne $s -and $after -notmatch '(?i)anomaly|アノマリー' -and !$chinese -and !$old) {
   $changed++; $lines.Add('After:'); $lines.Add('```text'); $lines.Add($after); $lines.Add('```')
  } else { $unresolved++; $lines.Add('Disposition: unresolved; inspect context, including rejection guards and historical evidence. No replacement authorized automatically.') }
  $lines.Add('')
 }
}
$lines.Add(('Scanned files: {0}; matching lines: {1}; replacement candidates: {2}; unresolved: {3}.' -f $files.Count,$count,$changed,$unresolved))
[IO.Directory]::CreateDirectory((Split-Path -Parent $out)) | Out-Null
[IO.File]::WriteAllLines($out, $lines, (New-Object Text.UTF8Encoding($true)))
Write-Output "AUDIT files=$($files.Count) hits=$count candidates=$changed unresolved=$unresolved output=$out"
