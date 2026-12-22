$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root 'work\codex-sprint-20261219-wave10'
$sandbox = Join-Path $base ('481b-fixture-' + [guid]::NewGuid().ToString('N'))
$resultPath = Join-Path $base '481b-Verification.md'
$verifier = Join-Path $sandbox 'Tools\Verify-Batch408_417_Wave10.ps1'
New-Item -ItemType Directory -Force (Split-Path $verifier), (Join-Path $sandbox 'Source\Core'), (Join-Path $sandbox 'Source\Colony'), (Join-Path $sandbox 'Source\World') | Out-Null
Copy-Item (Join-Path $PSScriptRoot 'Verify-Batch408_417_Wave10.ps1') $verifier
$core = Join-Path $sandbox 'Source\Core\RimWorld17ThingComp_GenerationalHeirloom.cs'
$colony = Join-Path $sandbox 'Source\Colony\RimWorld17PrisonerParoleRuntimeBridge.cs'
$model = Join-Path $sandbox 'Source\Colony\PrisonerParoleAndRansomOfferModel.cs'
$cleanCore = '"INH_Heirloom_a" "INH_Heirloom_b" "INH_Heirloom_c" "INH_Heirloom_d"'
$cleanColony = '"INH_ParoleRt_a" "INH_ParoleRt_b" "INH_ParoleRt_c" "INH_ParoleRt_d" "INH_ParoleRt_e"'
$cleanModel = 'DtdProcessing = DtdProcessing.Prohibit; XmlResolver = null;'
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 481b self-test')
$lines.Add('Synthetic lexical fixtures; the files are not compiled or executed as C#.')
$lines.Add(('Fixture: {0}' -f $sandbox))
$failed = 0
function Run-Case([string]$name, [string]$kind, [string]$target) {
    [IO.File]::WriteAllText($core, $cleanCore)
    [IO.File]::WriteAllText($colony, $cleanColony)
    [IO.File]::WriteAllText($model, $cleanModel)
    $world = Join-Path $sandbox 'Source\World\Synthetic.cs'
    [IO.File]::WriteAllText($world, '')
    switch ($kind) {
        'syntax' { [IO.File]::AppendAllText($core, ' nameof(x)') }
        'keys' { [IO.File]::AppendAllText($colony, ' "INH_ParoleRt_a"') }
        'xml' { [IO.File]::WriteAllText($model, 'XmlResolver = null;') }
        'coredep' { [IO.File]::AppendAllText($core, ' Inheritance.World') }
        'colonydep' { [IO.File]::AppendAllText($colony, ' Inheritance.World') }
        'worlddep' { [IO.File]::WriteAllText($world, 'Inheritance.Colony') }
        'anomaly' { [IO.File]::AppendAllText($core, ' Anomaly') }
    }
    $output = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $verifier 2>&1)
    $code = $LASTEXITCODE
    $text = $output -join "`n"
    if ($kind -eq 'clean') {
        $ok = $code -eq 2 -and $text -notmatch ': FAIL;' -and ([regex]::Matches($text, ': PASS;').Count -eq 8)
    } else {
        $ok = $code -eq 1 -and $text.Contains(('- {0}: FAIL;' -f $target))
    }
    $status = if ($ok) { 'PASS' } else { $script:failed++; 'FAIL' }
    $script:lines.Add(('- {0}: {1}; verifier exit={2}; expected diagnostic={3}' -f $name, $status, $code, $target))
    $output | Set-Content -Encoding UTF8 (Join-Path $sandbox ($name + '.log'))
}
Run-Case 'clean' 'clean' 'eight checks pass, overall incomplete'
Run-Case 'syntax' 'syntax' 'Forbidden syntax and references (lexical)'
Run-Case 'keys' 'keys' 'Scribe key uniqueness within file'
Run-Case 'xml' 'xml' 'Parole model XML reader settings (lexical)'
Run-Case 'coredep' 'coredep' 'Core dependency namespace scan'
Run-Case 'colonydep' 'colonydep' 'Colony dependency namespace scan'
Run-Case 'worlddep' 'worlddep' 'World dependency namespace scan'
Run-Case 'anomaly' 'anomaly' 'Forbidden syntax and references (lexical)'
$lines.Add('Verifier exit 2 means incomplete coverage even when all lexical checks pass; exit 1 means a detected violation. The self-test exits 0 only when all expectations hold.')
$lines.Add('This does not test game runtime, save compatibility, XML attack execution, or full dependency analysis. Usage limits tool unavailable.')
[IO.File]::WriteAllLines($resultPath, $lines, (New-Object Text.UTF8Encoding($false)))
$lines | ForEach-Object { Write-Output $_ }
if ($failed -ne 0) { exit 1 }
exit 0
