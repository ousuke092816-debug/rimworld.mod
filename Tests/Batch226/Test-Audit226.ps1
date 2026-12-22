param()
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$project = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$audit = Join-Path $project 'Tools\Audit-Wave5CanonicalParityAndJaEn.ps1'
$base = Join-Path $project ('work\codex-sprint-20261216-wave5\selftest-226\run-' + [guid]::NewGuid().ToString('N'))
$utf8 = New-Object System.Text.UTF8Encoding($true)
$failures = New-Object 'System.Collections.Generic.List[string]'
$checks = 0
function Check([bool]$condition, [string]$name, [string]$detail) {
    $script:checks++
    if (-not $condition) { $script:failures.Add(("{0}: {1}" -f $name, $detail)); Write-Host "FAIL $name : $detail" }
    else { Write-Host "PASS $name" }
}
function Write-Fixture([string]$path, [string]$content) {
    New-Item -ItemType Directory -Force -Path (Split-Path $path -Parent) | Out-Null
    [IO.File]::WriteAllText($path, $content, $utf8)
}
function Run-Case([string]$name, [string]$source, [string]$release, [string[]]$expected) {
    $root = Join-Path $base $name
    $src = Join-Path $root 'Source\RimWorld17Fixture.cs'
    $doc = Join-Path $root 'Docs\Release\Fixture.md'
    $report = Join-Path $root 'work\report.md'
    Write-Fixture $src $source
    Write-Fixture $doc $release
    $before = @((Get-FileHash $src -Algorithm SHA256).Hash, (Get-FileHash $doc -Algorithm SHA256).Hash)
    & $audit -ProjectRoot $root -ReportPath $report | Out-Null
    $content = [IO.File]::ReadAllText($report, [Text.Encoding]::UTF8)
    $rows = @([regex]::Matches($content, '(?m)^\| (P[012]) \| ([^|]+) \| `([^`]+)` \|') | ForEach-Object { $_.Groups[1].Value + ':' + $_.Groups[2].Value.Trim() + ':' + $_.Groups[3].Value })
    $actualText = (@($rows | Sort-Object) -join ';')
    $expectedText = (@($expected | Sort-Object) -join ';')
    Check ($actualText -ceq $expectedText) $name ("expected=[$expectedText] actual=[$actualText]")
    $after = @((Get-FileHash $src -Algorithm SHA256).Hash, (Get-FileHash $doc -Algorithm SHA256).Hash)
    Check (($before -join ',') -ceq ($after -join ',')) ($name + '-inputs-unchanged') 'fixture input changed'
    return $root
}

$clean = @'
"星墓", "Starmound"
"鉄樹", "Irontree"
"炉", "Forge"
"白冠", "Whitecrown"
"潮環", "Tidering"
"空標", "Skymark"
"還元群", "Reduction Swarm"
"継承圏", "Inheritance Sphere"
"リラ・継ぎ手", "Lira, the Inheritor"
"この星の家", "Home on This World"
ja ? "数 {0} / {1:N0}" : "Count {1:N0} / {0}"
ja ? "数 {{0}}" : "Count {{0}}"
"星墓", "SM"
'@
$okRoot = Run-Case 'clean' $clean 'Nation: [b]Stelefield Council[/b]' @()
$cases = @(
    @{ Name='canonical'; Source='"星墓", "Wrong Name"'; Doc='No fields'; Expected=@('P1:正準名の対不一致:Source/RimWorld17Fixture.cs:1') },
    @{ Name='canonical-case'; Source='"星墓", "starmound"'; Doc='No fields'; Expected=@('P1:正準名の対不一致:Source/RimWorld17Fixture.cs:1') },
    @{ Name='placeholder'; Source='ja ? "数 {0}" : "Count {1}"'; Doc='No fields'; Expected=@('P1:日英プレースホルダー不一致:Source/RimWorld17Fixture.cs:1') },
    @{ Name='format'; Source='isJapanese() ? "数 {0:N0}" : "Count {0:N1}"'; Doc='No fields'; Expected=@('P1:日英プレースホルダー不一致:Source/RimWorld17Fixture.cs:1') },
    @{ Name='language-en'; Source='ja ? "数" : "数"'; Doc='No fields'; Expected=@('P2:日英言語候補:Source/RimWorld17Fixture.cs:1') },
    @{ Name='language-ja'; Source='japanese ? "Count" : "Count"'; Doc='No fields'; Expected=@('P2:日英言語候補:Source/RimWorld17Fixture.cs:1') },
    @{ Name='simplified'; Source='// 这'; Doc='No fields'; Expected=@('P2:簡体字候補:Source/RimWorld17Fixture.cs:1') },
    @{ Name='nation'; Source='// clean'; Doc='Nation: [b]Wrong Nation[/b]'; Expected=@('P1:リリース国家・首都候補:Docs/Release/Fixture.md:1') },
    @{ Name='capital'; Source='// clean'; Doc='Capital: [b]Wrong Capital[/b]'; Expected=@('P1:リリース国家・首都候補:Docs/Release/Fixture.md:1') },
    @{ Name='combined'; Source="// clean`n`"星墓`", `"Wrong Name`"`nja ? `"数 {0}`" : `"Count {1}`""; Doc='No fields'; Expected=@('P1:正準名の対不一致:Source/RimWorld17Fixture.cs:2','P1:日英プレースホルダー不一致:Source/RimWorld17Fixture.cs:3') }
)
foreach ($case in $cases) { $null = Run-Case $case.Name $case.Source $case.Doc $case.Expected }
$names = @('星墓','鉄樹','炉','白冠','潮環','空標','還元群','継承圏','リラ・継ぎ手','この星の家')
for ($i = 0; $i -lt $names.Count; $i++) {
    $null = Run-Case ('name-' + $i) ('"' + $names[$i] + '", "Wrong Name"') 'No fields' @('P1:正準名の対不一致:Source/RimWorld17Fixture.cs:1')
}

$first = [IO.File]::ReadAllText((Join-Path $okRoot 'work\report.md'), [Text.Encoding]::UTF8)
$secondPath = Join-Path $okRoot 'work\repeat.md'
& $audit -ProjectRoot $okRoot -ReportPath $secondPath | Out-Null
$second = [IO.File]::ReadAllText($secondPath, [Text.Encoding]::UTF8)
$timePattern = '実行 UTC: \d{4}-\d\d-\d\d \d\d:\d\d:\d\d'
Check (([regex]::Replace($first, $timePattern, 'TIME')) -ceq ([regex]::Replace($second, $timePattern, 'TIME'))) 'reproducible-report' 'reports differed beyond UTC timestamp'
foreach ($dlc in @('Royalty','Ideology','Biotech','Odyssey')) {
    $accepted = $true
    try { & $audit -ProjectRoot $okRoot -ReportPath (Join-Path $okRoot ('work\' + $dlc + '.md')) -Dlc @($dlc) | Out-Null } catch { $accepted = $false }
    Check $accepted ('dlc-' + $dlc) 'supported DLC rejected'
}
$rejected = $false
$rejectPath = Join-Path $okRoot 'work\rejected.md'
try { & $audit -ProjectRoot $okRoot -ReportPath $rejectPath -Dlc @('Royalty','Anomaly') | Out-Null } catch { $rejected = $_.Exception.Message -like '*Unsupported DLC*' }
Check ($rejected -and -not (Test-Path $rejectPath)) 'dlc-Anomaly-rejected' 'expected exception and no report'
$outside = Join-Path $okRoot 'outside.md'
$rejected = $false
try { & $audit -ProjectRoot $okRoot -ReportPath $outside | Out-Null } catch { $rejected = $_.Exception.Message -like '*Report must be inside work*' }
Check ($rejected -and -not (Test-Path $outside)) 'outside-report-rejected' 'expected exception and no report'
Write-Host ("Checks=$checks Failures=$($failures.Count) Fixtures=$base")
if ($failures.Count -gt 0) { throw ($failures -join "`n") }
