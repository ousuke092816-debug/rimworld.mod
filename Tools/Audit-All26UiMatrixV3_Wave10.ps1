param([string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey'))
$ErrorActionPreference = 'Stop'
foreach ($d in $Dlc) { if (@('Royalty','Ideology','Biotech','Odyssey') -cnotcontains $d) { throw "Unsupported DLC: $d" } }
$root = Split-Path $PSScriptRoot -Parent
$old = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'Audit-All26UiControllersMatrix_Wave9.ps1'))
$names = @([regex]::Matches($old, "'(?<name>RimWorld17[A-Za-z0-9]+(?:Controller|Window))'") | ForEach-Object { $_.Groups['name'].Value })
if ($names.Count -ne 26 -or @($names | Select-Object -Unique).Count -ne 26) { throw 'Invalid 26-controller catalog' }
$report = New-Object 'System.Collections.Generic.List[string]'
$report.Add('# Batch 478a: 26 UI static matrix')
$report.Add('')
$report.Add('This is a lexical screening, not a proof of save-node uniqueness or runtime DLC safety. Duplicate literal keys are candidates only; distinct nested save nodes can legitimately reuse keys. Dynamic keys, helper calls, control flow and comments require review. No game or save/load was run.')
$report.Add('')
$report.Add(('Selected DLC input: ' + ($Dlc -join ', ')))
$report.Add('')
$report.Add('| Controller | SHA256 | Literal Scribe keys | Other Scribe calls | DLC / lookup lines |')
$report.Add('| --- | --- | ---: | ---: | ---: |')
$entries = New-Object 'System.Collections.Generic.List[object]'
foreach ($name in $names) {
 $files = @(Get-ChildItem (Join-Path $root 'Source') -Recurse -File -Filter ($name+'.cs'))
 if ($files.Count -ne 1) { throw "Expected one source for $name; found $($files.Count)" }
 $f=$files[0]; $src=[IO.File]::ReadAllText($f.FullName)
 $calls=@([regex]::Matches($src, '\bScribe_\w+\s*\.\s*Look(?:\s*<[^>]+>)?\s*\('))
 $literals=@([regex]::Matches($src, '(?s)\bScribe_\w+\s*\.\s*Look(?:\s*<[^>]+>)?\s*\(\s*ref\s+[^,]+,\s*"(?<key>[^"\r\n]+)"'))
 foreach($m in $literals) { $line=1+([regex]::Matches($src.Substring(0,$m.Index),"`n")).Count; $entries.Add([pscustomobject]@{Key=$m.Groups['key'].Value; File=$f.FullName.Substring($root.Length+1); Line=$line; Controller=$name}) }
 $lookupCount=@([regex]::Matches($src,'(?m)^.*\b(?:ModsConfig\s*\.|GetNamed(?:SilentFail)?\s*\().*$')).Count
 $report.Add(('| `{0}` | `{1}` | {2} | {3} | {4} |' -f $name,(Get-FileHash -LiteralPath $f.FullName -Algorithm SHA256).Hash,$literals.Count,($calls.Count-$literals.Count),$lookupCount))
}
$duplicates=@($entries | Group-Object -Property Key | Where-Object { $_.Count -gt 1 })
$report.Add(''); $report.Add('## Duplicate literal key candidates'); $report.Add('')
if ($duplicates.Count -eq 0) { $report.Add('No repeated literal keys detected by this pattern; same-node collisions remain unproven.') }
foreach($group in $duplicates) { $report.Add(('- `{0}`: {1}' -f $group.Name,(($group.Group | ForEach-Object { $_.File + ':' + $_.Line }) -join ', '))) }
$report.Add(''); $report.Add('## 16 DLC input combinations'); $report.Add('')
$report.Add('These rows enumerate valid configurations only. The scanner does not execute or evaluate DLC branches, so safety is unverified in every row.')
$report.Add('')
for($mask=0; $mask -lt 16; $mask++) { $set=@(); $all=@('Royalty','Ideology','Biotech','Odyssey'); for($i=0;$i -lt 4;$i++){if(($mask -band (1 -shl $i)) -ne 0){$set += $all[$i]}}; if($set.Count -eq 0){$label='Base (0 DLC)'}else{$label=$set -join ', '}; $report.Add(('- {0}: unverified' -f $label)) }
$report.Add(''); $report.Add('Usage observations unavailable: get_usage_limits tool is not exposed.')
$out=Join-Path $root 'work/codex-sprint-20261219-wave10/478a-All26UiMatrixV3Report.md'
[IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
[IO.File]::WriteAllLines($out,$report,(New-Object Text.UTF8Encoding($false)))
Write-Output "Report: $out; duplicate literal key groups: $($duplicates.Count)"

