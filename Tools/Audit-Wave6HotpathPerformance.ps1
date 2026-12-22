param()
$ErrorActionPreference = 'Stop'
if ($args.Count -ne 0) { throw 'This read-only audit accepts no arguments or DLC input.' }
$root = Split-Path $PSScriptRoot -Parent
$sourceRoot = Join-Path $root 'Source'
$outDir = Join-Path $root 'work\codex-sprint-20261216-wave6'
$outPath = Join-Path $outDir '273a-hotpath-scan.json'
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$files = @(Get-ChildItem -LiteralPath $sourceRoot -Filter 'RimWorld17*.cs' -File -Recurse | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No RimWorld17 source files found.' }
# Mask comments, quoted literals and characters while preserving offsets and newlines.
$maskPattern = '(?s)//[^\r\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
$declaration = '(?m)\b(?:public|protected|private|internal)\s+(?:(?:override|virtual|static|sealed|new|abstract)\s+)*[\w.<>\[\]]+\s+(DoWindowContents|WorldComponentTick|GetReport)\s*\([^;{}]*\)\s*\{'
$patterns = [ordered]@{
    texture = '\bnew\s+(?:UnityEngine\.)?Texture2D\s*\('
    defDatabase = '\bDefDatabase\s*<'
    loop = '\b(?:for|foreach|while|do)\b'
    allocation = '\bnew\s+[\w.<>\[\]]+\s*[\[(]'
    linq = '\.\s*(?:Where|Select|OrderBy|OrderByDescending|ThenBy|ToList|ToArray|GroupBy|Distinct|Count|Sum|Any|FirstOrDefault)\s*\('
}
$inventory = New-Object 'System.Collections.Generic.List[object]'
$methods = New-Object 'System.Collections.Generic.List[object]'
$globalHits = New-Object 'System.Collections.Generic.List[object]'
foreach ($file in $files) {
    $text = [System.IO.File]::ReadAllText($file.FullName)
    $masked = [regex]::Replace($text, $maskPattern, [System.Text.RegularExpressions.MatchEvaluator]{ param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
    $relative = $file.FullName.Substring($root.Length + 1)
    $inventory.Add([pscustomobject]@{ path=$relative; sha256=(Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash; bytes=$file.Length })
    foreach ($kind in @('texture','defDatabase')) {
        foreach ($hit in [regex]::Matches($masked, $patterns[$kind])) {
            $line = 1 + ([regex]::Matches($masked.Substring(0, $hit.Index), "`n")).Count
            $globalHits.Add([pscustomobject]@{ path=$relative; line=$line; kind=$kind })
        }
    }
    foreach ($decl in [regex]::Matches($masked, $declaration)) {
        $open = $decl.Index + $decl.Length - 1
        $depth = 1; $end = $open + 1
        while ($end -lt $masked.Length -and $depth -gt 0) {
            if ($masked[$end] -eq '{') { $depth++ }
            elseif ($masked[$end] -eq '}') { $depth-- }
            $end++
        }
        if ($depth -ne 0) { throw "Unbalanced method body: $relative at $($decl.Index)" }
        $body = $masked.Substring($open, $end - $open)
        $startLine = 1 + ([regex]::Matches($masked.Substring(0, $decl.Index), "`n")).Count
        $endLine = 1 + ([regex]::Matches($masked.Substring(0, $end), "`n")).Count
        $hits = New-Object 'System.Collections.Generic.List[object]'
        foreach ($kind in $patterns.Keys) {
            foreach ($hit in [regex]::Matches($body, $patterns[$kind])) {
                $line = 1 + ([regex]::Matches($masked.Substring(0, $open + $hit.Index), "`n")).Count
                $hits.Add([pscustomobject]@{ line=$line; kind=$kind; token=$hit.Value })
            }
        }
        $methods.Add([pscustomobject]@{ path=$relative; name=$decl.Groups[1].Value; start=$startLine; end=$endLine; hits=@($hits.ToArray()) })
    }
}
$output = [pscustomobject]@{ generatedUtc=[DateTime]::UtcNow.ToString('o'); sourceCount=$files.Count; files=@($inventory.ToArray()); methods=@($methods.ToArray()); globalTextureAndDefDatabaseHits=@($globalHits.ToArray()); limitations='Lexical candidates only; no type resolution, call graph, reachability, frequency, loop bound proof, or runtime profiling. Inspect helpers and event guards manually.' }
$json = $output | ConvertTo-Json -Depth 8
[System.IO.File]::WriteAllText($outPath, $json, (New-Object System.Text.UTF8Encoding($false)))
Write-Output ("Scanned {0} files, {1} target method declarations; evidence: {2}" -f $files.Count, $methods.Count, $outPath)
