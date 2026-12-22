$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$run = Join-Path $root ('work/codex-terra-wave22/871a-portal-run-' + [guid]::NewGuid().ToString('N'))
$toolsDir = Join-Path $run 'Tools'
New-Item -ItemType Directory -Path $toolsDir -Force | Out-Null
$portals = @(
  @{ Name='UiPreview'; Tests=@('test-uipreview.js') },
  @{ Name='WikiSite'; Tests=@('test-wiki-portal.js','test-519.js','test-520.js','test-521.js','test-522.js','test-523.js') },
  @{ Name='BalanceLab'; Tests=@('test-balancelab.js') },
  @{ Name='ShowcasePage'; Tests=@('test-showcase.js') },
  @{ Name='ReleaseHub'; Tests=@('test-hub.js','test-releasehub.js') },
  @{ Name='ScenarioQuiz'; Tests=@('test-quiz.js') },
  @{ Name='CheatSheet'; Tests=@('test-cheatsheet.js') },
  @{ Name='CompatChecker'; Tests=@('test-compatchecker.js') },
  @{ Name='ChronicleAtlas'; Tests=@('test-atlas.js') },
  @{ Name='SaveInspectorWeb'; Tests=@('test-saveinspector.js') },
  @{ Name='XenotypePlanner'; Tests=@('test-xenotype.js') },
  @{ Name='FestivalAndHeirloomTracker'; Tests=@('test-tracker.js') }
)
foreach ($portal in $portals) { Copy-Item -Recurse -LiteralPath (Join-Path $root ('Tools/' + $portal.Name)) -Destination $toolsDir }
New-Item -ItemType Directory -Path (Join-Path $run 'Docs') -Force | Out-Null
foreach ($dir in @('CommunityKit','PlayerGuide','Release')) { Copy-Item -Recurse -LiteralPath (Join-Path $root ('Docs/' + $dir)) -Destination (Join-Path $run 'Docs') }
$pass = 0
Push-Location $run
try {
  foreach ($portal in $portals) {
    $ok = $true
    foreach ($test in $portal.Tests) {
      Write-Host ("RUN {0}/{1}" -f $portal.Name,$test)
      & node (Join-Path (Join-Path 'Tools' $portal.Name) $test)
      $code = $LASTEXITCODE
      Write-Host ("EXIT {0}/{1}: {2}" -f $portal.Name,$test,$code)
      if ($code -ne 0) { $ok = $false }
    }
    if ($ok) { $pass++; Write-Host ("PASS " + $portal.Name) } else { Write-Host ("FAIL " + $portal.Name) }
  }
} finally { Pop-Location }
Write-Host ("RESULT {0}/12 PASS; isolated copy: {1}" -f $pass,$run)
if ($pass -ne 12) { exit 1 }
exit 0
