param()
$ErrorActionPreference = 'Stop'
$source = Join-Path $PSScriptRoot 'Audit-JaEnTrueParityV3_Wave10.ps1'
$workspace = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\codex-sprint-20261219-wave10'
$run = Join-Path $workspace ('472b-fixtures-' + [guid]::NewGuid().ToString('N'))
$utf8 = New-Object System.Text.UTF8Encoding($false)
$cases = @(
    @{ Name='normal'; En='<K>Hello {0}</K>'; Ja='<K>Test {0}</K>'; Expected='none' },
    @{ Name='missing-ja'; En='<K>Hello {0}</K>'; Ja=''; Expected='present=English' },
    @{ Name='missing-en'; En=''; Ja='<K>Test {0}</K>'; Expected='present=Japanese' },
    @{ Name='placeholder'; En='<K>Hello {0}</K>'; Ja='<K>Test {1}</K>'; Expected='(?i)placeholder' },
    @{ Name='simplified'; En='<K>Hello</K>'; Ja='<K>&#x8FD9;&#x4E2A;</K>'; Expected='(?i)simplified' }
)
$results = New-Object 'System.Collections.Generic.List[string]'
$failed = 0
foreach ($case in $cases) {
    $root = Join-Path $run $case.Name
    $tools = Join-Path $root 'Tools'
    $mod = Join-Path $root 'Mods\Fixture\Languages'
    New-Item -ItemType Directory -Force -Path $tools, (Join-Path $root 'work\staging-mods-175036') | Out-Null
    Copy-Item -LiteralPath $source -Destination (Join-Path $tools 'Audit-JaEnTrueParityV3_Wave10.ps1')
    foreach ($lang in @('English','Japanese')) {
        $dir = Join-Path $mod "$lang\Keyed"
        New-Item -ItemType Directory -Force -Path $dir | Out-Null
        $content = if ($lang -eq 'English') { $case.En } else { $case.Ja }
        [System.IO.File]::WriteAllText((Join-Path $dir 'fixture.xml'), "<LanguageData>$content</LanguageData>", $utf8)
    }
    $output = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File (Join-Path $tools 'Audit-JaEnTrueParityV3_Wave10.ps1') 2>&1 | Out-String
    $exitCode = $LASTEXITCODE
    $reportPath = Join-Path $root 'work\codex-sprint-20261219-wave10\patches\472a-JaEnParityV3Report.md'
    $report = if (Test-Path -LiteralPath $reportPath) { [System.IO.File]::ReadAllText($reportPath) } else { '' }
    $passed = $exitCode -eq 0 -and $report.Length -gt 0
    if ($case.Expected -eq 'none') { $passed = $passed -and $report -match 'One-sided entries: 0' -and $report -notmatch '(?i)placeholder mismatch|simplified' }
    else { $passed = $passed -and $report -match $case.Expected }
    $status = if ($passed) { 'PASS' } else { $failed++; 'FAIL' }
    $results.Add("$($case.Name): $status (audit exit=$exitCode; expected=$($case.Expected))")
    if ($exitCode -ne 0) { $results.Add("  $output") }
}
$results | ForEach-Object { Write-Output $_ }
Write-Output "Fixtures: $run"
if ($failed -gt 0) { exit 1 }
exit 0
