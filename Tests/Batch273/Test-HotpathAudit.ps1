$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$sandbox = Join-Path $root ('work\batch273b-fixture-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Force (Join-Path $sandbox 'Tools'), (Join-Path $sandbox 'Source') | Out-Null
Copy-Item (Join-Path $root 'Tools\Audit-Wave6HotpathPerformance.ps1') (Join-Path $sandbox 'Tools')
$fixture = @'
class Fixture {
 public void DoWindowContents() {
  // new Texture2D(1,1); DefDatabase<Fake>.X(); while (true) {}
  string s = "new Texture2D(1,1) { foreach }";
  var t = new Texture2D(1, 1);
  var x = DefDatabase<Fake>.AllDefs;
  foreach (var item in items) { var y = new Widget(); }
  var z = items.Where(predicate).ToList();
  counter.Count();
 }
 public async Task GetReport() { var t = new Texture2D(1,1); }
 private void Helper() { var t = new Texture2D(1,1); }
}
'@
[IO.File]::WriteAllText((Join-Path $sandbox 'Source\RimWorld17Fixture.cs'), $fixture)
& (Join-Path $sandbox 'Tools\Audit-Wave6HotpathPerformance.ps1')
$data = Get-Content -Raw (Join-Path $sandbox 'work\codex-sprint-20261216-wave6\273a-hotpath-scan.json') | ConvertFrom-Json
$failed = 0; $passed = 0
function Check($name, $condition) {
 if ($condition) { $script:passed++; Write-Host "PASS $name" }
 else { $script:failed++; Write-Host "FAIL $name" }
}
Check 'one input file' ($data.sourceCount -eq 1)
$method = @($data.methods | Where-Object { $_.name -eq 'DoWindowContents' })
Check 'normal method detected' ($method.Count -eq 1)
$hits = @($method[0].hits)
Check 'comments and strings masked for texture' (@($hits | Where-Object kind -eq 'texture').Count -eq 1)
Check 'DefDatabase detected once' (@($hits | Where-Object kind -eq 'defDatabase').Count -eq 1)
Check 'foreach detected once' (@($hits | Where-Object kind -eq 'loop').Count -eq 1)
Check 'two LINQ calls detected without unrelated Count method' (@($hits | Where-Object kind -eq 'linq').Count -eq 2)
Check 'async target method detected' (@($data.methods | Where-Object name -eq 'GetReport').Count -eq 1)
Check 'global texture includes helper and async but not comment' (@($data.globalTextureAndDefDatabaseHits | Where-Object kind -eq 'texture').Count -eq 3)
Check 'helper not treated as target' (@($data.methods | Where-Object name -eq 'Helper').Count -eq 0)
Write-Host "RESULT passed=$passed failed=$failed fixture=$sandbox"
if ($failed -ne 0) { exit 1 }
