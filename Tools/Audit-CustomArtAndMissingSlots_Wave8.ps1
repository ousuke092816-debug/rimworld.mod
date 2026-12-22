$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = 'C:\Inheritance'
$trees = @('Mods','work\staging-mods-175036')
$png = @(); $refs = @(); $errors = @()
foreach ($tree in $trees) {
 foreach ($f in (Get-ChildItem (Join-Path $root $tree) -Recurse -File)) {
  $path = $f.FullName.Substring($root.Length+1).Replace('\','/')
  if ($f.Extension -ieq '.png') {
   $key = ''
   if ($f.FullName -match '(?i)[\\/]Textures[\\/](.+)\.png$') { $key = $Matches[1].Replace('\','/') }
   try { $im = [Drawing.Image]::FromFile($f.FullName); try { $info = '{0}x{1} {2} alpha={3}' -f $im.Width,$im.Height,$im.PixelFormat,([Drawing.Image]::IsAlphaPixelFormat($im.PixelFormat)) } finally { $im.Dispose() } } catch { $info = 'DECODE ERROR: ' + $_.Exception.Message }
   $png += [pscustomobject]@{Tree=$tree; Path=$path; Key=$key; Info=$info}
  }
  if ($f.Extension -ieq '.xml') {
   try {
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($f.FullName,$settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader) } finally { $reader.Dispose() }
    foreach ($node in $doc.SelectNodes('//*[local-name()="texPath"]')) {
     $v = $node.InnerText.Trim().Replace('\','/')
     if ($v -match '(?i)(^|[/\\.])anomaly($|[/\\.])') { throw 'Excluded DLC texture reference' }
     $refs += [pscustomobject]@{Tree=$tree; Path=$path; Value=$v}
    }
   } catch { $errors += ('`{0}`: {1}' -f $path,$_.Exception.Message) }
  }
 }
}
function MatchTexture($p,$r) { return ($p.Tree -eq $r.Tree -and $p.Key -and $r.Value -and ($p.Key -ieq $r.Value -or $p.Key -imatch ('^'+[regex]::Escape($r.Value)+'_(south|north|east|west)$'))) }
$lines = New-Object 'System.Collections.Generic.List[string]'
function Line([string]$s) { [void]$lines.Add($s) }
Line '# Batch 376a: custom art audit'
Line ''
Line 'Physical copies are counted separately. PNG metadata is decoded with System.Drawing; XML is read with System.Xml, DTD prohibited and resolver disabled. Alpha indicates a channel, not actual transparent pixels. Visual quality and game rendering are not assessed.'
Line 'Matching uses texPath against Textures paths within each tree, including directional suffixes. No direct match does not prove unused: code and other XML fields may reference assets. Missing local matches are candidates only; vanilla and dependencies were not indexed.'
Line ("`n## PNG inventory: $($png.Count)`n")
foreach ($p in $png) { Line ('- `{0}` — {1}' -f $p.Path,$p.Info) }
Line "`n## No direct texPath match`n"
foreach ($p in $png) { $hit=$false; foreach ($r in $refs) { if (MatchTexture $p $r) { $hit=$true; break } }; if (!$hit) { Line ('- `{0}`' -f $p.Path) } }
Line ("`n## Unresolved local texPath candidates; references examined: $($refs.Count)`n")
foreach ($r in $refs) { $hit=$false; foreach ($p in $png) { if (MatchTexture $p $r) { $hit=$true; break } }; if (!$hit) { Line ('- `{0}` — `{1}`' -f $r.Path,$r.Value) } }
Line "`n## XML read errors`n"
if (!$errors.Count) { Line '- None' } else { foreach ($e in $errors) { Line ('- '+$e) } }
Line "`n## Hair slots`n"
Line 'Source: Docs/ArtDirection/ChatGPT_SixSpeciesHairstyles_16Styles_12Sheets_2x2.md. Documented path, H01–H16 and three directions; both trees checked.'
foreach ($i in 1..16) { foreach ($dir in @('south','east','north')) { foreach ($tree in $trees) { $p = '{0}/Inheritance.Core/Textures/Things/Pawn/Humanlike/Hairs/INH_Hair_H{1:D2}_{2}.png' -f $tree,$i,$dir; $state = if (Test-Path (Join-Path $root $p) -PathType Leaf) {'present'} else {'missing'}; Line ('- `{0}` — {1}' -f $p,$state) } } }
Line "`n## Reduction Swarm slots`n"
Line 'Source: Docs/ArtDirection/ChatGPT_ReductionSwarm_8Units_4Sheets_2x2.md. Seven mobile units have south/east/north views; GreatReductionBed has one south view. The source does not specify output paths: these paths are proposals, not established engine paths. The terrain tile is separate.'
foreach ($unit in @('Glider','Ingestor','MembraneShield','PressureSpitter','HardenedShell','Carrier','NodeCommander','GreatReductionBed')) { $dirs=@('south','east','north'); if ($unit -eq 'GreatReductionBed') { $dirs=@('south') }; foreach ($dir in $dirs) { foreach ($tree in $trees) { $p="$tree/Inheritance.World/Textures/Inheritance/Swarm/${unit}_${dir}.png"; $state=if (Test-Path (Join-Path $root $p) -PathType Leaf) {'present'} else {'missing'}; Line ('- `{0}` — {1} (proposed)' -f $p,$state) } } }
$out=Join-Path $root 'work\codex-sprint-20261218-wave8\376a-ArtAndMissingSlotsReport.md'
New-Item -ItemType Directory -Force (Split-Path $out) | Out-Null
[IO.File]::WriteAllLines($out,$lines,(New-Object Text.UTF8Encoding($false)))
Write-Output "PNG=$($png.Count) texPath=$($refs.Count) XML-errors=$($errors.Count) report=$out"
if ($errors.Count) { exit 1 }
