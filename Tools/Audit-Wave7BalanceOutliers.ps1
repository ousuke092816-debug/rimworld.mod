param(
    [string]$Stage = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\staging-mods-175036'),
    [string]$Report = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261218-wave7\316a-BalanceOutliersAudit.md'),
    [string[]]$Dlc = @('Royalty','Ideology','Biotech','Odyssey')
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
foreach ($item in $Dlc) { if ($item -notin @('Royalty','Ideology','Biotech','Odyssey')) { throw "Unsupported DLC: $item" } }
$root = (Resolve-Path -LiteralPath $Stage).Path
$out = [IO.Path]::GetFullPath($Report)
if ($out.StartsWith($root + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase) -or $out -eq $root) { throw 'Report must be outside stage.' }
$files = @(Get-ChildItem -LiteralPath $root -Recurse -File -Filter '*.xml' | Where-Object { $_.FullName -match '[\\/]Defs[\\/]' } | Sort-Object FullName)
$defs = New-Object 'System.Collections.Generic.List[object]'
$rows = New-Object 'System.Collections.Generic.List[object]'
$hash = @{}
$inv = [Globalization.CultureInfo]::InvariantCulture
function Number($node, [string]$path) {
    $n = $node.SelectSingleNode($path)
    if ($null -eq $n) { return $null }
    $v = 0.0
    if (-not [double]::TryParse($n.InnerText.Trim(), [Globalization.NumberStyles]::Float, $inv, [ref]$v) -or [double]::IsNaN($v) -or [double]::IsInfinity($v)) { throw "Invalid number at $path : $($n.InnerText)" }
    return $v
}
function Add-Value($def, [string]$metric, $value) {
    if ($null -ne $value) { $rows.Add([pscustomobject]@{ Group=($def.Type + ' / ' + $metric); Name=$def.Name; File=$def.File; Value=[double]$value }) }
}
foreach ($file in $files) {
    if ($file.FullName -match '(?i)anomaly') { throw "Anomaly input rejected: $($file.FullName)" }
    $hash[$file.FullName] = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
    $settings = New-Object System.Xml.XmlReaderSettings
    $settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
    $settings.XmlResolver = $null
    $reader = [System.Xml.XmlReader]::Create($file.FullName, $settings)
    try { $doc = New-Object System.Xml.XmlDocument; $doc.XmlResolver = $null; $doc.Load($reader) } finally { $reader.Dispose() }
    foreach ($attribute in $doc.SelectNodes('//@MayRequire | //@MayRequireAnyOf')) { if ($attribute.Value -match '(?i)(ludeon\.rimworld\.)?anomaly') { throw "Anomaly dependency rejected: $($file.FullName)" } }
    foreach ($dependency in $doc.SelectNodes('//modDependencies/li/packageId | //packageId | //li[not(*)]')) { if ($dependency.InnerText.Trim() -match '(?i)^ludeon\.rimworld\.anomaly$') { throw "Anomaly dependency rejected: $($file.FullName)" } }
    foreach ($node in $doc.SelectNodes('/Defs/*[defName]')) {
        $d = [pscustomobject]@{ Type=$node.Name; Name=$node.SelectSingleNode('defName').InnerText.Trim(); File=$file.FullName.Substring($root.Length + 1) }
        $defs.Add($d)
        foreach ($spec in @(@('HP','statBases/MaxHitPoints'),@('sharp armor','statBases/ArmorRating_Sharp'),@('blunt armor','statBases/ArmorRating_Blunt'),@('heat armor','statBases/ArmorRating_Heat'),@('WorkToBuild','statBases/WorkToBuild'),@('WorkToMake','statBases/WorkToMake'),@('MarketValue','statBases/MarketValue'),@('biostatMet','biostatMet'),@('costStuffCount','costStuffCount'))) { Add-Value $d $spec[0] (Number $node $spec[1]) }
        foreach ($cost in $node.SelectNodes('costList/*')) { Add-Value $d ('costList/' + $cost.Name) (Number $node ('costList/' + $cost.Name)) }
        $idx = 0
        foreach ($tool in $node.SelectNodes('tools/li')) {
            $idx++; $power = Number $tool 'power'; $cooldown = Number $tool 'cooldownTime'
            if ($null -ne $power -and $null -ne $cooldown -and $cooldown -gt 0) { Add-Value $d ('tool power/cooldown #' + $idx) ($power / $cooldown) }
        }
    }
}
if ($files.Count -eq 0) { throw 'No Def XML files found.' }
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Wave 7 316a — ステージ Def の統計監査')
$lines.Add('')
$lines.Add(('UTC: {0:u} / 入力: `{1}` / Def XML: {2} / defName を持つ Def: {3}' -f [DateTime]::UtcNow,$root,$files.Count,$defs.Count))
$lines.Add('対象は Defs 配下 XML の /Defs 直下で defName を明記した全定義。defName のないテンプレートやパッチは除外。件数は期待値 688 と照合する。')
$lines.Add('明記値のみ、欠損は除外。Def 型・指標別に昇順で Q1/Q3 = floor((n-1)×0.25/0.75)、1.5 IQR の外を候補とし、各群の上下最大5件も示す。同値・IQR=0・小標本には注意。材料は種類別に比較し異種材料を合算しない。')
$lines.Add('近接 DPS 代用値は各 tool の power/cooldownTime であり、選択確率・防具・実攻撃間隔を含まない。射撃 DPS は弾・連射・照準を解決できないため未算出。継承、パッチ、ゲーム既定値、素材、品質を解決しておらず、実効性能や調整の合否を意味しない。')
$lines.Add(('期待 688 との差: {0:+#;-#;0}。' -f ($defs.Count - 688)))
$lines.Add('')
$lines.Add('## Def 種別')
foreach ($g in @($defs | Group-Object Type | Sort-Object Name)) { $lines.Add(('- {0}: {1}' -f $g.Name,$g.Count)) }
$lines.Add('')
$lines.Add('## 指標別候補と上下端')
foreach ($g in @($rows | Group-Object Group | Sort-Object Name)) {
    $sorted = @($g.Group | Sort-Object Value,Name,File); $n = $sorted.Count
    $q1 = $sorted[[int][Math]::Floor(($n-1)*0.25)].Value; $q3 = $sorted[[int][Math]::Floor(($n-1)*0.75)].Value
    $low = $q1 - 1.5*($q3-$q1); $high = $q3 + 1.5*($q3-$q1)
    $flag = @($sorted | Where-Object { $_.Value -lt $low -or $_.Value -gt $high })
    $lines.Add(''); $lines.Add(('### {0} — n={1}, Q1={2}, Q3={3}, 候補={4}' -f $g.Name,$n,$q1.ToString('G',$inv),$q3.ToString('G',$inv),$flag.Count))
    if ($n -lt 4) { $lines.Add('標本4件未満：IQR 判定は参考値。') }
    $lines.Add('| 区分 | Def | 値 | 原本 |'); $lines.Add('|---|---|---:|---|')
    foreach ($entry in @(@{Label='下位';Items=@($sorted | Select-Object -First 5)},@{Label='上位';Items=@($sorted | Select-Object -Last 5)},@{Label='IQR外';Items=$flag})) {
        foreach ($r in $entry.Items) { $lines.Add(('| {0} | `{1}` | {2} | `{3}` |' -f $entry.Label,$r.Name,$r.Value.ToString('0.######',$inv),$r.File)) }
    }
}
$lines.Add(''); $lines.Add('## 入力整合性')
foreach ($file in $files) { if ((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne $hash[$file.FullName]) { throw "Input changed during audit: $($file.FullName)" }; $lines.Add(('- `{0}` SHA256 `{1}`' -f $file.FullName.Substring($root.Length+1),$hash[$file.FullName])) }
[IO.Directory]::CreateDirectory((Split-Path $out -Parent)) | Out-Null
[IO.File]::WriteAllLines($out, $lines, (New-Object Text.UTF8Encoding($true)))
Write-Output ("Report: $out; files=$($files.Count); defs=$($defs.Count); observations=$($rows.Count)")
