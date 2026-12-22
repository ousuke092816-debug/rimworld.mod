param()
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$out = Join-Path $root 'work\codex-terra-wave11\518a-StaticHygieneAndHotPathReport.md'
$files = @(@(foreach ($dir in @('Core','World','Colony')) { Get-ChildItem -LiteralPath (Join-Path $root "Source\$dir") -Filter '*.cs' -File -Recurse }) | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No source files found.' }
$hot = New-Object 'System.Collections.Generic.List[object]'
$hygiene = New-Object 'System.Collections.Generic.List[object]'
$inventory = New-Object 'System.Collections.Generic.List[string]'
$methodCount = 0
foreach ($file in $files) {
    $text = [System.IO.File]::ReadAllText($file.FullName)
    $relative = $file.FullName.Substring($root.Length + 1).Replace('\','/')
    $hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $inventory.Add("- ``$relative`` SHA256 ``$hash``")
    # Preserve offsets and line numbers while masking comments and literals.
    $maskPattern = '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
    $masked = [regex]::Replace($text, $maskPattern, { param($m) [regex]::Replace($m.Value, '[^\r\n]', ' ') })
    $lines = $masked -split "`n"
    $original = $text -split "`n"
    $methods = [regex]::Matches($masked, '\b(?:WorldComponentTick|MapComponentTick|CompTick|DoWindowContents)\s*\([^;{}]*\)\s*\{')
    foreach ($method in $methods) {
        $name = ([regex]::Match($method.Value, '^(WorldComponentTick|MapComponentTick|CompTick|DoWindowContents)')).Value
        $start = $method.Index + $method.Length - 1
        $depth = 1; $end = $start + 1
        while ($end -lt $masked.Length -and $depth -gt 0) {
            if ($masked[$end] -eq '{') { $depth++ } elseif ($masked[$end] -eq '}') { $depth-- }
            $end++
        }
        if ($depth -ne 0) { throw "Unbalanced method: $relative at $start" }
        $methodCount++
        $startLine = ([regex]::Matches($masked.Substring(0, $start), "`n")).Count
        $endLine = ([regex]::Matches($masked.Substring(0, $end), "`n")).Count
        for ($i = $startLine; $i -le $endLine -and $i -lt $lines.Count; $i++) {
            $line = $lines[$i]; $kinds = New-Object 'System.Collections.Generic.List[string]'; $score = 0
            if ($line -match 'DefDatabase\s*<.*?>\s*\.\s*(AllDefs|AllDefsListForReading)') { $kinds.Add('DefDatabase enumeration'); $score += 5 }
            if ($line -match '\.\s*(Where|Select|OrderBy|OrderByDescending|GroupBy|ToList|ToArray|FirstOrDefault|Any|Count|Sum)\s*\(') { $kinds.Add('LINQ or collection operation'); $score += 3 }
            if ($line -match '\bnew\s+(List|Dictionary|HashSet|Queue|Stack)\s*<|\bnew\s+\w+\s*\[') { $kinds.Add('collection allocation'); $score += 3 }
            if ($line -match '\b(for|foreach|while)\s*\(') { $kinds.Add('loop'); $score += 1 }
            if ($score -gt 0) { $hot.Add([pscustomobject]@{ Score=$score; File=$relative; Line=$i+1; Method=$name; Kind=($kinds -join ', '); Code=$original[$i].Trim() }) }
        }
    }
    for ($i = 0; $i -lt $lines.Count; $i++) {
        $line = $lines[$i]
        if ($line -match '\bScribe(?:_\w+)?\s*\.\s*(Look|EnterNode|GetNode|loader|mode)\b') { $hygiene.Add([pscustomobject]@{File=$relative; Line=$i+1; Kind='Scribe review'; Code=$original[$i].Trim()}) }
        if ($line -match '\b(Find|Current|parent|map|pawn|faction|world|def)\s*\.\s*\w+\s*\.') { $hygiene.Add([pscustomobject]@{File=$relative; Line=$i+1; Kind='chained dereference review'; Code=$original[$i].Trim()}) }
    }
}
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Wave 11 Batch 518a: static hot path and hygiene inventory')
$report.Add('')
$report.Add("Files: $($files.Count); target method bodies: $methodCount; hot-path lexical hits: $($hot.Count); hygiene lexical hits: $($hygiene.Count).")
$report.Add('Static triage only: scores rank lexical cost signals per line, not measured TPS or confirmed defects. Tick throttles, reachability, call frequency, guards, helper calls and allocation behavior require manual review. DoWindowContents is a UI callback, not a tick callback. Loop matches include cheap loops; LINQ-like names can be non-LINQ methods.')
$report.Add('Method bodies use balanced braces after masking comments and string/character literals. This is not a C# parser: conditional compilation, unusual literals, multiline expressions, indirect helper costs, indirect null dereferences and missing Scribe calls can evade detection. Hygiene entries are review locations, not claims that guards are absent; inspect surrounding control flow and save/load modes. Absence of a hit is not proof of safety.')
$report.Add('Score: DefDatabase enumeration 5; LINQ-like operation or materialization 3; collection allocation 3; loop 1. Multiple signals on one line add. Scores do not account for guards or loops surrounding a line.')
$report.Add('Usage limits: unavailable in this environment; no raw observation or comparison can be recorded. Source files were read only. No game execution or runtime profiling was performed.')
$report.Add('')
$report.Add('## Context reviewed for Stage 9')
$report.Add('- Priority 1, UI allocation: Source/Colony/ColonyMod.cs:98 makes three arrays during each window draw; profile with large transport and base counts, then consider a cache with explicit invalidation. Drawing is event-driven, not every tick.')
$report.Add('- Priority 2, map scaling: Source/Colony/RimWorld17MapComp_HospitalityDistrictTracker.cs:49-57 scans spawned pawns at Interval; Observe creates a visitor list and searches it for each qualifying pawn (see lines 75 onward). Measure visitor count and interval before changing behavior.')
$report.Add('- Priority 3, season transition: Source/World/RimWorld17SeasonalFestivalRuntimeBridge.cs:54-69 checks at 2500 tick intervals and allocates only after a season transition, so its lexical allocation score overstates its recurring cost.')
$report.Add('- Low recurring allocation: Source/World/RimWorld17SphereGazetteController.cs:322 initializes issues only when null, after the interval guard. Its PublishIssueNow helper and other indirect work need separate profiling.')
$report.Add('- Defensive review: Source/World/RimWorld17SphereGazetteController.cs near line 332 checks host.Campaign before accessing host.Campaign.World.Threat; verify the World invariant and load lifecycle before deciding whether a guard is required. This is a candidate, not a confirmed null defect.')
$report.Add('- Scribe inventory below enumerates review sites rather than proving a missing guard. In particular, inspect collection reconstruction, PostLoadInit and old-save defaults with the surrounding code; no save compatibility claim follows from this scan.')
$report.Add('')
$report.Add('## Ranked hot-path candidates')
$report.Add('')
foreach ($hit in @($hot | Sort-Object @{Expression='Score';Descending=$true}, File, Line)) { $code = $hit.Code.Replace('`','\`'); $report.Add("- [$($hit.Score)] ``$($hit.File):$($hit.Line)`` $($hit.Method) - $($hit.Kind): ``$code``") }
$report.Add('')
$report.Add('## Null and Scribe review inventory')
$report.Add('')
foreach ($hit in $hygiene) { $code = $hit.Code.Replace('`','\`'); $report.Add("- ``$($hit.File):$($hit.Line)`` $($hit.Kind): ``$code``") }
$report.Add('')
$report.Add('## Source inventory and SHA-256')
$report.Add('')
foreach ($entry in $inventory) { $report.Add($entry) }
[System.IO.Directory]::CreateDirectory((Split-Path -Parent $out)) | Out-Null
[System.IO.File]::WriteAllLines($out, $report, (New-Object System.Text.UTF8Encoding($true)))
Write-Host "Wrote $out; files=$($files.Count); methods=$methodCount; hot=$($hot.Count); hygiene=$($hygiene.Count)"
