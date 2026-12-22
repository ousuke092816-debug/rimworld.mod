param([string]$OutputPath = (Join-Path $PSScriptRoot '..\work\codex-sprint-20261219-wave10\479a-ModelWiringGraphV3Report.md'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$files = @(@(foreach ($area in 'Core','World','Colony') { Get-ChildItem (Join-Path $root "Source\$area") -Filter '*.cs' -File -Recurse }) | Sort-Object FullName)
$decl = @{}; $data = @{}; $byName = [Collections.Generic.Dictionary[string,Collections.Generic.List[string]]]::new([StringComparer]::Ordinal)
# Replace comments and string/character literals with spaces while preserving line numbers.
$strip = '(?s)//[^\r\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
foreach ($file in $files) {
    $path = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    $raw = [IO.File]::ReadAllText($file.FullName)
    $clean = [regex]::Replace($raw, $strip, { param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
    $types = @([regex]::Matches($clean, '(?m)^[ \t]*(?:(?:public|internal|private|protected|static|sealed|abstract|partial|new|unsafe)\s+)*(?:class|struct|interface|enum)\s+(\w+)') | ForEach-Object { $_.Groups[1].Value } | Select-Object -Unique)
    $clean = [regex]::Replace($clean, '(\b(?:class|struct|interface|enum)\s+)(\w+)', { param($m) $m.Groups[1].Value + (' ' * $m.Groups[2].Length) }); $data[$path] = @{ Text=$clean; Types=$types; Model=($file.BaseName -match 'Model'); Bridge=($file.Name -like 'RimWorld17*.cs') }
    foreach ($type in $types) {
        if (-not $byName.ContainsKey($type)) { $byName[$type] = [Collections.Generic.List[string]]::new() }
        $byName[$type].Add($path)
    }
}
$edges = @{}; $incoming = @{}
foreach ($path in ($data.Keys | Sort-Object)) {
    $edges[$path] = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
    $lines = $data[$path].Text -split "`n"
    for ($i=0; $i -lt $lines.Count; $i++) {
        foreach ($match in [regex]::Matches($lines[$i], '\b[A-Za-z_][A-Za-z0-9_]*\b')) {
            $name = $match.Value
            if (-not $byName.ContainsKey($name)) { continue }
            foreach ($target in $byName[$name]) {
                if ($target -eq $path) { continue }
                [void]$edges[$path].Add($target)
                $key = "$path|$target"
                if (-not $incoming.ContainsKey($key)) { $incoming[$key] = [Collections.Generic.List[string]]::new() }
                if ($incoming[$key].Count -lt 5) { $entry = "$name`:$($i+1)"; if (-not $incoming[$key].Contains($entry)) { $incoming[$key].Add($entry) } }
            }
        }
    }
}
$bridges = @($data.Keys | Where-Object { $data[$_].Bridge } | Sort-Object)
$models = @($data.Keys | Where-Object { $data[$_].Model -and -not $data[$_].Bridge } | Sort-Object)
$reached = @{}; $queue = [Collections.Generic.Queue[string]]::new()
foreach ($b in $bridges) { $reached[$b] = $null; $queue.Enqueue($b) }
while ($queue.Count -gt 0) { $current = $queue.Dequeue(); foreach ($next in $edges[$current]) { if (-not $reached.ContainsKey($next)) { $reached[$next] = $current; $queue.Enqueue($next) } } }
$direct = @(); foreach ($b in $bridges) { foreach ($t in ($edges[$b] | Sort-Object)) { if ($data[$t].Model -and -not $data[$t].Bridge) { $direct += [pscustomobject]@{Bridge=$b; Model=$t; Evidence=($incoming["$b|$t"] -join ', ')} } } }
$duplicates = @($byName.Keys | Where-Object { $byName[$_].Count -gt 1 } | Sort-Object)
$sb = [Text.StringBuilder]::new()
[void]$sb.AppendLine('# Wave 10 model wiring graph: incomplete lexical draft')
[void]$sb.AppendLine('')
[void]$sb.AppendLine('Scope: all C# files recursively under Source/Core, Source/World and Source/Colony. Model candidates are non-RimWorld17 files with Model in the filename; runtime roots are RimWorld17*.cs files. This is a lexical, file-level over-approximation, not compiler symbol binding or proof of execution. Same-name ambiguity can create false edges; aliases, reflection, generated code, conditional compilation and nonstandard names can hide edges. Unreached means no path detected under these rules, not proof of disconnection. Types declared in one file are conflated. Comments and string/character literals are excluded. Line numbers are one-based; evidence is capped at five occurrences per file pair.')
[void]$sb.AppendLine('')
[void]$sb.AppendLine("Files: $($files.Count); model candidates: $($models.Count); bridge roots: $($bridges.Count); direct bridge-to-model edges: $($direct.Count); reachable models: $( @($models | Where-Object { $reached.ContainsKey($_) }).Count ); unreached models: $( @($models | Where-Object { -not $reached.ContainsKey($_) }).Count ); repeated simple type names: $($duplicates.Count).")
[void]$sb.AppendLine(''); [void]$sb.AppendLine('## Direct bridge to model references'); [void]$sb.AppendLine('')
foreach ($d in $direct) { [void]$sb.AppendLine("- ``$($d.Bridge)`` -> ``$($d.Model)`` ($($d.Evidence))") }
[void]$sb.AppendLine(''); [void]$sb.AppendLine('## Reachable model paths (one shortest file path per model)'); [void]$sb.AppendLine('')
foreach ($m in $models) { if ($reached.ContainsKey($m)) { $pathList = [Collections.Generic.List[string]]::new(); $p=$m; while ($null -ne $p) { $pathList.Insert(0, $p); $p=$reached[$p] }; [void]$sb.AppendLine('- ' + (($pathList | ForEach-Object { '``' + $_ + '``' }) -join ' -> ')) } }
[void]$sb.AppendLine(''); [void]$sb.AppendLine('## Model candidates with no detected path'); [void]$sb.AppendLine('')
foreach ($m in $models) { if (-not $reached.ContainsKey($m)) { [void]$sb.AppendLine("- ``$m`` (types: $($data[$m].Types -join ', '))") } }
[void]$sb.AppendLine(''); [void]$sb.AppendLine('## Duplicate simple type names across files'); [void]$sb.AppendLine(''); [void]$sb.AppendLine('These include different namespaces and partial types; they are not necessarily compiler conflicts.')
foreach ($n in $duplicates) { [void]$sb.AppendLine("- ``$n``: $(($byName[$n] | Sort-Object) -join ', ')") }
[void]$sb.AppendLine(''); [void]$sb.AppendLine('## All detected file reference edges'); [void]$sb.AppendLine('')
foreach ($from in ($edges.Keys | Sort-Object)) { foreach ($to in ($edges[$from] | Sort-Object)) { [void]$sb.AppendLine("- ``$from`` -> ``$to`` ($($incoming["$from|$to"] -join ', '))") } }
$full = [IO.Path]::GetFullPath($OutputPath); [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($full)) | Out-Null
[IO.File]::WriteAllText($full, $sb.ToString(), [Text.UTF8Encoding]::new($false))
Write-Output "Wrote $full"
