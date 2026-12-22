[CmdletBinding()]
param([string]$ProjectRoot)

$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($ProjectRoot)) { $ProjectRoot = Split-Path $PSScriptRoot -Parent }
$root = [IO.Path]::GetFullPath($ProjectRoot).TrimEnd('\')
$sourceRoot = Join-Path $root 'Source'
$out = Join-Path $root 'work\codex-sprint-20261216-wave5\223-ZeroDlcAndBoundaryAudit.md'
if (-not (Test-Path -LiteralPath $sourceRoot -PathType Container)) { throw 'Source directory not found.' }
$files = @(Get-ChildItem -LiteralPath $sourceRoot -Filter 'RimWorld17*.cs' -File -Recurse | Sort-Object FullName)
if ($files.Count -eq 0) { throw 'No RimWorld17 sources found.' }
$findings = New-Object 'System.Collections.Generic.List[object]'
$inventory = New-Object 'System.Collections.Generic.List[object]'
$fileRows = New-Object 'System.Collections.Generic.List[object]'
$lookupCount = 0
$lookupNoNearbyNull = 0
function Esc([string]$s) { return ($s.Trim() -replace '\|', '\|' -replace '`', "'") }
function Add-Row($list, [string]$kind, [string]$path, [int]$line, [string]$code, [string]$note) {
    $list.Add([pscustomobject]@{ Kind=$kind; Path=$path; Line=$line; Code=$code; Note=$note })
}

# Build a conservative identifier inventory from all direct build sources, not just adapters.
$layerTypes = @{}
foreach ($layer in @('Core','World','Colony')) {
    $dir = Join-Path $sourceRoot $layer
    if (-not (Test-Path -LiteralPath $dir -PathType Container)) { throw "Missing layer: $layer" }
    $names = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::Ordinal)
    foreach ($sf in @(Get-ChildItem -LiteralPath $dir -Filter '*.cs' -File)) {
        $text = [IO.File]::ReadAllText($sf.FullName)
        foreach ($m in [regex]::Matches($text, '(?m)^ {4}(?! )(?:(?:public|internal|sealed|static|abstract|partial|readonly)\s+)*(?:class|interface|struct|enum)\s+([A-Za-z_]\w*)')) {
            [void]$names.Add($m.Groups[1].Value)
        }
    }
    $layerTypes[$layer] = $names
}

foreach ($f in $files) {
    $rel = $f.FullName.Substring($root.Length).TrimStart('\') -replace '\\','/'
    $layer = if ($rel -match '^Source/(Core|World|Colony)/') { $Matches[1] } else { 'Other' }
    if ($layer -eq 'Other') { Add-Row $findings 'P2 layer' $rel 1 '(file path)' 'Classify this source and review its build inclusion.' }
    $lines = [IO.File]::ReadAllLines($f.FullName)
    $hash = (Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash
    $fileRows.Add([pscustomobject]@{ Path=$rel; Layer=$layer; Lines=$lines.Count; Hash=$hash })
    $block = $false
    for ($i=0; $i -lt $lines.Length; $i++) {
        $line = $lines[$i]
        # Remove comments while preserving strings for API/def inventory. Not a C# parser.
        $s = $line
        if ($block) { $end = $s.IndexOf('*/'); if ($end -lt 0) { continue }; $s = $s.Substring($end + 2); $block = $false }
        if ($s.TrimStart().StartsWith('//')) { continue }
        if ($s -match '^\s*/\*') { if ($s -notmatch '\*/') { $block = $true }; continue }
        $n = $i + 1
        if ($s -match '\bModsConfig\s*\.\s*AnomalyActive\b') {
            Add-Row $findings 'P1 Anomaly API' $rel $n $line 'Remove the Anomaly API dependency; preserve explicit rejection at the input boundary without accepting content. Confirm Tier 1 policy.'
        }
        if ($s -match '\bModsConfig\s*\.\s*(Royalty|Ideology|Biotech|Odyssey|Anomaly)Active\b|\b(?:GetNamedSilentFail|GetNamed)\s*\(') {
            $note = 'Check control flow; a flag alone is not proof of safety.'
            if ($s -match '\bGetNamedSilentFail\s*\(') {
                $lookupCount++
                $last = [Math]::Min($i + 8, $lines.Length - 1)
                $near = ($lines[$i..$last] -join ' ')
                if ($near -match '\bnull\b') { $note = 'A null token occurs within this line or 8 following lines; verify the correct variable and every path.' }
                else { $lookupNoNearbyNull++; $note = 'No null token in this line or the following 8 lines; inspect downstream null handling.'; Add-Row $findings 'P2 null review' $rel $n $line 'Check the returned Def before dereference or use; inspect interprocedural handling.' }
            }
            Add-Row $inventory 'DLC/Def' $rel $n $line $note
        }
        if ($s -match '\bGetNamed\s*\(' -and $s -notmatch 'GetNamedSilentFail') {
            Add-Row $findings 'P2 strict lookup' $rel $n $line 'Check that the Def is always present; prefer GetNamedSilentFail and a null fallback for optional content.'
        }
        if ($s -match '\b(?:GeneDef|XenotypeDef|RoyalTitleDef|PreceptDef|Ideo|Genepack|ThingSetMakerDefOf\.Gravship)\b') {
            Add-Row $inventory 'DLC type/name' $rel $n $line 'Check whether all paths accessing the optional API are guarded; token detection is incomplete.'
        }
        if ($s -match '\bExcludedPack\s*\(.*\).*\bcontinue\s*;') {
            Add-Row $findings 'P2 rejection' $rel $n $line 'Anomaly-owned input is skipped rather than raising an exception; verify the input contract and reject explicitly if required.'
        }
        if ($s -match 'ludeon\.rimworld\.anomaly|\b(?:CreepJoiner|EntityHolder|VoidMonolith|AnomalyResearch|KnowledgeCategoryDef|Shambler|Fleshbeast|Gorehulk|Sightstealer|Noctol|Devourer)\b|\bModsConfig\s*\.\s*AnomalyActive\b') {
            Add-Row $inventory 'Anomaly token' $rel $n $line 'Review rejection/diagnostic context versus actual use; a token alone does not establish a DLC dependency.'
        }
        if ($layer -eq 'Core') { $forbidden = @('World','Colony') } elseif ($layer -eq 'Colony') { $forbidden = @('World') } else { $forbidden = @() }
        # Strip ordinary strings and inline comments before boundary identifier matching.
        $codeOnly = [regex]::Replace($s, '@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*''|//.*$', ' ')
        foreach ($target in $forbidden) {
            $qualified = $codeOnly -match ('\bInheritance\s*\.\s*' + $target + '\b')
            $hit = $null
            foreach ($token in [regex]::Matches($codeOnly, '\b[A-Za-z_]\w*\b')) {
                $name = $token.Value
                if ($layerTypes[$target].Contains($name) -and -not $layerTypes[$layer].Contains($name)) { $hit = $name; break }
            }
            if ($qualified -or $hit) { Add-Row $findings 'P2 boundary' $rel $n $line ("Possible $target dependency ($hit); resolve the symbol and remove or invert the dependency if confirmed.") }
        }
    }
}

$sb = New-Object System.Text.StringBuilder
function W([string]$s) { [void]$sb.AppendLine($s) }
W '# Wave 5 Batch 223a: 0-DLC / boundary static audit'
W ''
W ('UTC: ' + [DateTime]::UtcNow.ToString('yyyy-MM-dd HH:mm:ss'))
W ('Scope: Source/**/RimWorld17*.cs, {0} files (Core {1}, World {2}, Colony {3}, other {4}); {5} lines. SHA-256 inventory below.' -f $files.Count, @($fileRows | Where-Object Layer -eq 'Core').Count, @($fileRows | Where-Object Layer -eq 'World').Count, @($fileRows | Where-Object Layer -eq 'Colony').Count, @($fileRows | Where-Object Layer -eq 'Other').Count, (($fileRows | Measure-Object Lines -Sum).Sum))
W 'Checks: 8 pattern families per file: supported DLC active flags, optional Def lookups, strict Def lookups, selected DLC type/name tokens, Anomaly API/tokens, excluded-pack silent skips, forbidden qualified namespaces, and forbidden-layer type identifiers. The last inventory uses declarations indented exactly four spaces in all direct Source/{Core,World,Colony}/*.cs files; nested declarations are excluded. Findings are candidates, not runtime verdicts.'
W 'The source set is the live Source tree, not archived work, generated copies, tests, XML or other named C# files. Inline comments, multiline expressions, aliases, reflection, dynamic Def names, shared type names and unlisted DLC-specific APIs can evade or distort these lexical checks. A nearby guard is not proof of dominance or null safety. No game execution or save compatibility is established.'
W 'Build/Build-1.7.ps1 compiles Core alone, World with Core, and Colony with Core, providing additional compiler evidence of the direct boundary for included files; reflection and runtime calls remain outside that proof.'
W 'Run-specific fixture and build results: [223-Verification.md](223-Verification.md). This scanner does not itself execute the game or compiler.'
W ''
W ('Findings: P0={0}; P1={1}; P2={2}. Anomaly rejection/diagnostic text is inventoried separately; AnomalyActive is explicitly reported under the requested zero-reference policy.' -f @($findings | Where-Object Kind -like 'P0*').Count, @($findings | Where-Object Kind -like 'P1*').Count, @($findings | Where-Object Kind -like 'P2*').Count)
W ('Configured boundary matches: {0}; strict GetNamed matches: {1}; silent lookups: {2}, of which {3} lack any null token within the same or next eight lines. This proximity count is not a control-flow or variable-specific proof.' -f @($findings | Where-Object Kind -eq 'P2 boundary').Count, @($findings | Where-Object Kind -eq 'P2 strict lookup').Count, $lookupCount, $lookupNoNearbyNull)
W ''
W '| Priority / rule | File | Line | Evidence | Recommended action |'
W '|---|---|---:|---|---|'
foreach ($x in $findings) { W ('| {0} | {1} | {2} | `{3}` | {4} |' -f (Esc $x.Kind), (Esc $x.Path), $x.Line, (Esc $x.Code), (Esc $x.Note)) }
if ($findings.Count -eq 0) { W '| none | - | - | No configured finding pattern matched. | Manual control-flow review remains necessary. |' }
W ''
W '## Twelve UI families: source coverage'
W 'These are included in the full file inventory and all configured scans. Inclusion is not a separate runtime PASS.'
W '| UI family | Primary source |'
W '|---|---|'
foreach ($ui in @(
    @('Faction situation','Source/World/RimWorld17FactionSituationWindow.cs'),
    @('Home on This World','Source/World/RimWorld17HomeOnThisWorldController.cs'),
    @('Sphere gazette','Source/World/RimWorld17SphereGazetteController.cs'),
    @('Player city tiers','Source/World/RimWorld17PlayerCityTierController.cs'),
    @('Gene browser','Source/Core/RimWorld17GeneBrowserWindow.cs'),
    @('Intrigue and betrayal','Source/World/RimWorld17IntrigueAndBetrayalController.cs'),
    @('Occupation and evacuation','Source/World/RimWorld17OccupationAndEvacuationController.cs'),
    @('Delegated roster and crisis','Source/Colony/RimWorld17DelegatedRosterAndCrisisController.cs'),
    @('Swarm campaign command','Source/World/RimWorld17SwarmCampaignCommandController.cs'),
    @('Generational archive','Source/World/RimWorld17GenerationalLegacyArchiveController.cs'),
    @('District encounters and hospitality','Source/World/RimWorld17DistrictEncounterAndHospitalityController.cs'),
    @('Campaign presets and balance','Source/Core/RimWorld17CampaignPresetAndBalanceController.cs')
)) {
    $present = @($fileRows | Where-Object Path -eq $ui[1]).Count
    W ('| {0} | {1} ({2}) |' -f $ui[0], $ui[1], $(if ($present) { 'scanned' } else { 'MISSING' }))
    if (-not $present) { throw ('UI source missing: ' + $ui[1]) }
}
W ''
W '## DLC / Def and Anomaly evidence inventory'
W ('{0} matching lines, including overlapping categories. Review each lookup and each path that consumes optional DLC APIs; this is not a list of confirmed defects.' -f $inventory.Count)
W '| Category | File | Line | Source | Review |'
W '|---|---|---:|---|---|'
foreach ($x in $inventory) { W ('| {0} | {1} | {2} | `{3}` | {4} |' -f (Esc $x.Kind), (Esc $x.Path), $x.Line, (Esc $x.Code), (Esc $x.Note)) }
W ''
W '## Source inventory'
W '| File | Layer | Lines | SHA-256 |'
W '|---|---|---:|---|'
foreach ($x in $fileRows) { W ('| {0} | {1} | {2} | {3} |' -f (Esc $x.Path), $x.Layer, $x.Lines, $x.Hash) }
W ''
W 'Usage-limit API was unavailable in this session; begin/end observations are missing, not estimated.'
[IO.Directory]::CreateDirectory((Split-Path -Parent $out)) | Out-Null
[IO.File]::WriteAllText($out, $sb.ToString(), (New-Object System.Text.UTF8Encoding($true)))
Write-Output ('AUDIT files={0} findings={1} evidence={2} report={3}' -f $files.Count, $findings.Count, $inventory.Count, $out)
