$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-sprint-20261218-wave8\patches\368a-ExcludedDlcCleanPatch.md'
$files = @(Get-ChildItem (Join-Path $root 'Docs\Release') -File -Recurse) + @(Get-ChildItem (Join-Path $root 'Mods\*\About\About.xml') -File) + @(Get-ChildItem (Join-Path $root 'Source\*\RimWorld17*.cs') -File)
if ($files.Count -eq 0) { throw 'No input files found.' }
$files = @($files | Sort-Object FullName -Unique)
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 8 Batch 368a — read-only audit')
$lines.Add('')
$lines.Add('Source files are not modified. Literal before/after lines below are candidates; verify the source hash before applying. Historical test claims are not promoted to new test results. Source guard references require Tier 1 design review before modification.')
$lines.Add('')
$lines.Add("Scanned files: $($files.Count). UTF-8 line search; matching is case-insensitive. Search terms: excluded DLC name, Japanese name, package ID, and 1.7 build numbers.")
$lines.Add('')
$lines.Add('## Findings and exact line replacements')
$lines.Add('')
$hits = 0; $candidates = 0
foreach ($f in $files) {
    $rel = $f.FullName.Substring($root.Length + 1)
    $sha = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
    $content = [System.IO.File]::ReadAllLines($f.FullName, [System.Text.Encoding]::UTF8)
    for ($i = 0; $i -lt $content.Length; $i++) {
        $s = $content[$i]
        if ($s -notmatch '(?i)anomaly|アノマリー|1\.7\.\d+') { continue }
        $hits++
        $replacement = $s
        if ($rel -like 'Docs\Release\*') {
            $replacement = $replacement.Replace(' [i](No Anomaly dependency or horror content required.)[/i]', '').Replace(' [i](Anomaly not required)[/i]', '')
            $replacement = $replacement.Replace('（※Anomaly DLC は非依存・不要で、ホラー要素はありません）', '').Replace('（※Anomaly DLC は非依存・不要）', '')
            $replacement = $replacement.Replace(' Do I need Anomaly?', '').Replace(' Anomaly DLC は必要ですか？', '')
            $replacement = $replacement.Replace('[b]Anomaly DLC is not required and has no dependency[/b] (no horror elements are included).', 'No official DLC is required.')
            $replacement = $replacement.Replace('なお、[b]Anomaly DLC は不要・非依存[/b]であり、ホラー系ギミックは含まれません。', '公式 DLC は必須ではありません。')
            $replacement = $replacement.Replace(' No dependency on Anomaly DLC.', '').Replace('Anomaly DLC には依存しません。', '')
            $replacement = $replacement.Replace(' (no Anomaly dependency; no horror elements)', '').Replace('（Anomaly 非依存・ホラー要素なし）', '')
        }
        $lines.Add("### ${rel}:$($i + 1)")
        $lines.Add("SHA-256: ``$sha``")
        $lines.Add('')
        $lines.Add('Before:')
        $lines.Add('```text'); $lines.Add($s); $lines.Add('```')
        if ($replacement -cne $s) {
            $candidates++
            $lines.Add('After:')
            $lines.Add('```text'); $lines.Add($replacement); $lines.Add('```')
        } else {
            $lines.Add('Disposition: review required; no automatic replacement proposed. A historical build reference does not establish current runtime validation; source symbols may implement exclusion guards or mean a general anomaly.')
        }
        $lines.Add('')
    }
}
$lines.Add("Total matching lines: $hits; exact replacement candidates: $candidates.")
$lines.Add('Scope limits: lexical search cannot prove absence of misspellings or simplified Chinese. Verify historical release-package paths and test claims against their evidence; do not rewrite them as newly verified results.')
[System.IO.Directory]::CreateDirectory((Split-Path -Parent $out)) | Out-Null
[System.IO.File]::WriteAllLines($out, $lines, (New-Object System.Text.UTF8Encoding($true)))
Write-Output "AUDIT files=$($files.Count) hits=$hits candidates=$candidates output=$out"
