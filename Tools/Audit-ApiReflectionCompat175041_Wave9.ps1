param(
    [string]$BaselinePath = 'C:\Inheritance\work\native-smoke-175036\runtime',
    [string]$CurrentPath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
    [string[]]$Dlc = @()
)
$ErrorActionPreference = 'Stop'
foreach ($item in $Dlc) {
    if ($item -cnotin @('Royalty', 'Ideology', 'Biotech', 'Odyssey')) { throw "Unsupported DLC: $item" }
}
$root = Split-Path $PSScriptRoot -Parent
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\431a-ApiCompat175041Proof.md'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# 431a API compatibility investigation — INCOMPLETE')
$lines.Add('')
$lines.Add('This inventory is not a complete API or reflection proof. Textual reflection candidates require semantic review; no signatures or runtime targets are resolved by this script.')
$lines.Add('')
$lines.Add('## Input hashes')
foreach ($name in @('Assembly-CSharp.dll', 'UnityStubs.dll')) {
    foreach ($dir in @($BaselinePath, $CurrentPath)) {
        $path = Join-Path $dir $name
        if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing input: $path" }
        $lines.Add(('- {0}: `{1}` SHA-256 `{2}`' -f $name, $path, (Get-FileHash -LiteralPath $path -Algorithm SHA256).Hash))
    }
}
$files = @(Get-ChildItem -LiteralPath (Join-Path $root 'Source') -Recurse -File -Filter 'RimWorld17*.cs' | Sort-Object FullName)
$lines.Add('')
$lines.Add(('## Reflection text candidates ({0} source files scanned)' -f $files.Count))
$lines.Add('Pattern search is not exhaustive: wrappers, aliases, multiline expressions and dynamically constructed names may be missed.')
$matches = @($files | Select-String -Pattern 'GetMethod\s*\(|GetField\s*\(|GetProperty\s*\(|GetMember\s*\(|GetType\s*\(|AccessTools\.|CreateDelegate\s*\(')
foreach ($match in $matches) {
    $relative = $match.Path.Substring($root.Length + 1)
    $content = $match.Line.Trim().Replace('`', "'")
    $lines.Add(('- `{0}:{1}`: `{2}`' -f $relative, $match.LineNumber, $content))
}
$lines.Add('')
$lines.Add('## Outstanding')
$lines.Add('- Extract bound source symbols and signatures with a semantic compiler model; compare the two versions, including UnityStubs.')
$lines.Add('- Resolve reflection target types, names, flags, overloads and dynamically supplied values; review candidate coverage.')
$lines.Add('- Verify runtime behavior and DLC combinations separately. A compiler success does not establish binary or reflection compatibility.')
$lines.Add('- The 369a report records successful warning-as-error compilation for both reference sets; it explicitly excludes reflection and binary proof.')
New-Item -ItemType Directory -Path (Split-Path $report -Parent) -Force | Out-Null
[IO.File]::WriteAllLines($report, $lines, (New-Object System.Text.UTF8Encoding($false)))
Write-Output "INCOMPLETE: $report; reflection candidates: $($matches.Count)"
