param(
 [string]$GamePath = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld',
 [string]$BaselinePath = 'C:\Inheritance\work\native-smoke-175036\runtime'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root 'work\codex-sprint-20261218-wave8'
$fixture = Join-Path $base ('369b-fixture-' + [guid]::NewGuid().ToString('N'))
foreach ($dir in @('Tools','Build','Source\Core','Source\World','Source\Colony')) {
 New-Item -ItemType Directory -Force -Path (Join-Path $fixture $dir) | Out-Null
}
Copy-Item (Join-Path $PSScriptRoot 'Audit-Steam175041Compatibility_Wave8.ps1') (Join-Path $fixture 'Tools')
Copy-Item (Join-Path $root 'Build\Build-1.7.ps1') (Join-Path $fixture 'Build')
$audit = Join-Path $fixture 'Tools\Audit-Steam175041Compatibility_Wave8.ps1'
$report = Join-Path $fixture 'work\codex-sprint-20261218-wave8\369a-Steam175041CompatAudit.md'
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Set-Source([string]$part, [string]$source) {
 [IO.File]::WriteAllText((Join-Path $fixture "Source\$part\Fixture.cs"), $source, $utf8)
}
function Assert([bool]$condition, [string]$message) {
 if (-not $condition) { throw "FAIL: $message" }
 Write-Output "PASS: $message"
}
function Run-Audit {
 & $audit -GamePath $GamePath -BaselinePath $BaselinePath | Out-Null
 return [IO.File]::ReadAllText($report)
}
Set-Source 'World' 'public class WorldFixture { }'
Set-Source 'Colony' 'public class ColonyFixture { }'
Set-Source 'Core' 'public class CoreFixture { public int Value() { return 1; } }'
$clean = Run-Audit
Assert (([regex]::Matches($clean, 'compiler exit 0')).Count -eq 6) 'clean: all six compiler exits zero'
Assert (([regex]::Matches($clean, '\(no diagnostics\)')).Count -eq 6) 'clean: all six diagnostics empty'
Set-Source 'World' 'public class WorldFixture { private int unused; }'
$warning = Run-Audit
Assert (([regex]::Matches($warning, 'World: 1 source files; compiler exit [1-9]')).Count -eq 2) 'unused field: both World builds fail under warnaserror'
Assert (([regex]::Matches($warning, 'error CS0169:')).Count -eq 2) 'unused field: CS0169 reported for both versions'
Assert (([regex]::Matches($warning, 'compiler exit 0')).Count -eq 4) 'unused field: other targets remain clean'
Set-Source 'World' 'public class WorldFixture { }'
Set-Source 'Colony' 'public class ColonyFixture { [System.Obsolete("old")] public static void Old() {} public static void Use() { Old(); } }'
$obsolete = Run-Audit
Assert (([regex]::Matches($obsolete, 'Colony: 1 source files; compiler exit [1-9]')).Count -eq 2) 'obsolete use: both Colony builds fail under warnaserror'
Assert (([regex]::Matches($obsolete, 'error CS0618:')).Count -eq 2) 'obsolete use: CS0618 reported for both versions'
Assert (([regex]::Matches($obsolete, 'compiler exit 0')).Count -eq 4) 'obsolete use: other targets remain clean'
$rejected = $false
try { & $audit -GamePath $GamePath -BaselinePath $BaselinePath -Dlc @('Royalty','Anomaly') | Out-Null } catch { $rejected = $_.Exception.Message -match 'Unsupported DLC: Anomaly' }
Assert $rejected 'Anomaly rejected with exception'
Write-Output "Fixture: $fixture"
