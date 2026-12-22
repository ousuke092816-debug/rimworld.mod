$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$tool = Join-Path $root 'Tools\Audit-Wave6WorkshopShipReadiness.ps1'
$id = [Guid]::NewGuid().ToString('N')
$fixture = Join-Path $root ('work\batch276b-fixture-' + $id)
$docs = Join-Path $fixture 'docs'
$stage = Join-Path $fixture 'stage'
$report = Join-Path $root ('work\codex-sprint-20261216-wave6\276b-fixture-' + $id + '.md')
$encoding = New-Object Text.UTF8Encoding($true)
$null = New-Item -ItemType Directory -Force -Path $docs, $stage
$excluded = -join ([char[]](65,110,111,109,97,108,121))
$names = @('SteamWorkshop_Description_JA.md','SteamWorkshop_Description_EN.md','SteamWorkshop_FAQ_ReleaseNotes_JA.md','SteamWorkshop_FAQ_ReleaseNotes_EN.md')
foreach ($name in $names) {
    $s = [IO.File]::ReadAllText((Join-Path $root ('Docs\Release\' + $name)))
    [IO.File]::WriteAllText((Join-Path $docs $name), $s.Replace($excluded, 'ExcludedDLC'), $encoding)
}
foreach ($mod in @('Core','World','Colony')) {
    $src = Join-Path $root ('work\staging-mods-175036\Inheritance.' + $mod)
    $dst = Join-Path $stage ('Inheritance.' + $mod)
    $null = New-Item -ItemType Directory -Force -Path (Join-Path $dst 'About')
    Copy-Item -LiteralPath (Join-Path $src 'About\About.xml') -Destination (Join-Path $dst 'About\About.xml')
    Copy-Item -LiteralPath (Join-Path $src 'About\Preview.png') -Destination (Join-Path $dst 'About\Preview.png')
    if (Test-Path -LiteralPath (Join-Path $src 'LoadFolders.xml')) { Copy-Item -LiteralPath (Join-Path $src 'LoadFolders.xml') -Destination $dst }
    foreach ($sub in @('Biotech','Royalty','Ideology','HAR','Odyssey')) { $null = New-Item -ItemType Directory -Force -Path (Join-Path $dst ('Compat\' + $sub)) }
}
function Invoke-Audit {
    & powershell -NoProfile -ExecutionPolicy Bypass -File $tool -DocsPath $docs -StagePath $stage -ReportPath $report | Out-Null
    if ($LASTEXITCODE -ne 1 -or -not (Test-Path -LiteralPath $report)) { throw 'Audit did not produce the expected blocked report.' }
    return [IO.File]::ReadAllText($report)
}
function Has-Fail([string]$Text, [string]$Pattern) {
    return [regex]::IsMatch($Text, ('(?m)^\| ' + $Pattern + ' \| FAIL \|'))
}
function Has-NewFail([string]$Text, [string]$Before, [string]$Pattern) {
    $regex = '(?m)^\| ' + $Pattern + ' \| FAIL \|[^\r\n]*'
    foreach ($match in [regex]::Matches($Text, $regex)) {
        if (-not $Before.Contains($match.Value)) { return $true }
    }
    return $false
}
$failed = 0
$passed = 0
function Check([bool]$Condition, [string]$Name) {
    if ($Condition) { $script:passed++; Write-Output ('PASS ' + $Name) }
    else { $script:failed++; Write-Output ('FAIL ' + $Name) }
}
$description = Join-Path $docs 'SteamWorkshop_Description_JA.md'
$faq = Join-Path $docs 'SteamWorkshop_FAQ_ReleaseNotes_EN.md'
$about = Join-Path $stage 'Inheritance.Core\About\About.xml'
$initial = Invoke-Audit
Check (-not (Has-Fail $initial 'BBCode SteamWorkshop_Description_JA\.md')) 'baseline BBCode'
Check (-not (Has-Fail $initial 'Core About\.xml')) 'baseline About'
$original = [IO.File]::ReadAllText($about)
try {
    $mutated = $original.Replace('<modVersion>0.4.17</modVersion>', '<modVersion>0.4.18</modVersion>')
    if ($mutated -ceq $original) { throw 'About version fixture mutation did not apply.' }
    [IO.File]::WriteAllText($about, $mutated, $encoding)
    Check (Has-NewFail (Invoke-Audit) $initial 'Core About\.xml') 'About version mismatch detected'
} finally { [IO.File]::WriteAllText($about, $original, $encoding) }
$original = [IO.File]::ReadAllText($faq)
try {
    [IO.File]::WriteAllText($faq, ($original + "`r`nRelease version: 0.4.18`r`n"), $encoding)
    Check (Has-NewFail (Invoke-Audit) $initial '.*SteamWorkshop_FAQ_ReleaseNotes_EN\.md') 'conflicting FAQ version detected'
} finally { [IO.File]::WriteAllText($faq, $original, $encoding) }
$original = [IO.File]::ReadAllText($description)
try {
    [IO.File]::WriteAllText($description, ($original + "`r`n[broken](missing-276b-fixture.md)`r`n"), $encoding)
    Check (Has-NewFail (Invoke-Audit) $initial '.*SteamWorkshop_Description_JA\.md') 'missing relative link detected'
    $simplified = -join ([char[]](0x7b80,0x4f53,0x5b57))
    [IO.File]::WriteAllText($description, ($original + "`r`n" + $simplified + "`r`n"), $encoding)
    Check (Has-NewFail (Invoke-Audit) $initial '.*SteamWorkshop_Description_JA\.md') 'simplified Chinese detected'
    [IO.File]::WriteAllText($description, ($original + "`r`n[b]unclosed`r`n"), $encoding)
    Check (Has-NewFail (Invoke-Audit) $initial 'BBCode SteamWorkshop_Description_JA\.md') 'unclosed BBCode detected'
} finally { [IO.File]::WriteAllText($description, $original, $encoding) }
Write-Output ("Result: {0} passed; {1} failed. Fixture: {2}; report: {3}" -f $passed, $failed, $fixture, $report)
if ($failed -gt 0) { exit 1 }
