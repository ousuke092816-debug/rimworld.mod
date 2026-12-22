param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$base = Join-Path $root ('work\codex-sprint-20261218-wave8\375b-fixture-' + [guid]::NewGuid().ToString('N'))
foreach ($dir in @('Tools','Mods\A\Languages\English\Keyed','Mods\A\Languages\Japanese\Keyed','Mods\B\Languages\English\Keyed','Mods\B\Languages\Japanese\Keyed','work\staging-mods-175036','Source')) {
    New-Item -ItemType Directory -Path (Join-Path $base $dir) -Force | Out-Null
}
$audit = Join-Path $base 'Tools\Audit-JaEnKeyParityAndFill_Wave8.ps1'
Copy-Item (Join-Path $PSScriptRoot 'Audit-JaEnKeyParityAndFill_Wave8.ps1') $audit
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Put($path, $value) { [System.IO.File]::WriteAllText((Join-Path $base $path), $value, $utf8) }
Put 'Mods\A\Languages\English\Keyed\test.xml' '<LanguageData><MissingJa>English</MissingJa><Placeholder>Count {0}</Placeholder><Simplified>Normal</Simplified><Clean>Normal</Clean></LanguageData>'
Put 'Mods\A\Languages\Japanese\Keyed\test.xml' '<LanguageData><MissingEn>Japanese</MissingEn><Placeholder>Count {1}</Placeholder><Simplified>&#27721;&#35821;</Simplified><Clean>&#26085;&#26412;&#35486;</Clean></LanguageData>'
Put 'Mods\B\Languages\Japanese\Keyed\test.xml' '<LanguageData><MissingJa>&#26085;&#26412;&#35486;</MissingJa></LanguageData>'
Put 'Mods\B\Languages\English\Keyed\test.xml' '<LanguageData><MissingEn>English</MissingEn></LanguageData>'
$results = New-Object System.Collections.Generic.List[object]
function Check($name, $ok, $detail) { $results.Add([pscustomobject]@{ Name=$name; Pass=[bool]$ok; Detail=$detail }) }
& $audit | Out-Null
$output = Join-Path $base 'work\codex-sprint-20261218-wave8\patches'
$report = [System.IO.File]::ReadAllText((Join-Path $output '375a-JaEnParityReport.md'))
$candidatePath = Join-Path $output '375a-MissingJaEnKeys_Candidate.xml'
$settings = New-Object System.Xml.XmlReaderSettings
$settings.DtdProcessing = [System.Xml.DtdProcessing]::Prohibit
$settings.XmlResolver = $null
$reader = [System.Xml.XmlReader]::Create($candidatePath, $settings)
$doc = New-Object System.Xml.XmlDocument
$doc.XmlResolver = $null
try { $doc.Load($reader) } finally { $reader.Dispose() }
Check 'JA missing' ($report -match 'Mods\|A\|Keyed\|MissingJa \| present: English') 'Expected one-sided key in report'
Check 'EN missing' ($report -match 'Mods\|A\|Keyed\|MissingEn \| present: Japanese') 'Expected one-sided key in report'
Check 'JA candidate' (@($doc.SelectNodes('/Candidates/Candidate') | Where-Object { $_.GetAttribute('scope') -eq 'Mods|A|Keyed|MissingJa' -and $_.GetAttribute('language') -eq 'Japanese' }).Count -eq 1) 'Expected reused JA candidate'
Check 'EN candidate' (@($doc.SelectNodes('/Candidates/Candidate') | Where-Object { $_.GetAttribute('scope') -eq 'Mods|A|Keyed|MissingEn' -and $_.GetAttribute('language') -eq 'English' }).Count -eq 1) 'Expected reused EN candidate'
Check 'Placeholder mismatch' ($report -match '(?im)^.*(?:placeholder|placeholder.mismatch).*(?:Mods\|A\|Keyed\|Placeholder|\{0\}.*\{1\}).*$' -and $report -match '(?im)^.*(?:mismatch|\u4e0d\u4e00\u81f4).*$') 'Expected explicit mismatch diagnostic, not merely a key name'
Check 'Simplified Chinese' ($report -match '(?im)^.*(?:simplified|\u7c21\u4f53\u5b57).*(?:Mods\|A\|Keyed\|Simplified|&#27721;).*$' -and $report -match '(?im)^.*(?:chinese|\u7c21\u4f53\u5b57).*$') 'Expected explicit language diagnostic'
try { & $audit -Dlc @('Anomaly') | Out-Null; $rejected = $false } catch { $rejected = $_.Exception.Message -match 'Unsupported DLC' }
Check 'Excluded DLC argument' $rejected 'Anomaly must throw'
Put 'Mods\A\Languages\English\Keyed\test.xml' '<!DOCTYPE LanguageData [<!ENTITY x "x">]><LanguageData><X>&x;</X></LanguageData>'
try { & $audit | Out-Null; $rejected = $false } catch { $rejected = $true }
Check 'DTD prohibited' $rejected 'DTD input must throw'
$results | Format-Table -AutoSize | Out-String | Write-Output
$results | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $base 'results.json')
Write-Output "Fixture: $base"
if (@($results | Where-Object { -not $_.Pass }).Count -gt 0) { exit 1 }
