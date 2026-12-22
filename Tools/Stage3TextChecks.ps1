. "$PSScriptRoot\Read-StagedXml.ps1"
# Reviewed Japanese repertoire. Shared Japanese/Chinese forms (e.g. 国) are valid Japanese.
$kanji = [IO.File]::ReadAllText("$PSScriptRoot\Stage3JapaneseKanji.txt").Trim()
$foreignHan = [regex]("[\u3400-\u9fff\uf900-\ufaff-[$kanji]]|[\ud840-\ud87f][\udc00-\udfff]")
$excluded = 'Anomaly|アノマリー|アノマリティ|異常存在|death\s*pall|fleshbeast|shambler|void monolith|gorehulk|devourer|sightstealer|nociosphere'
function Test-Stage3Text([string]$value,[string]$origin) {
    if ($foreignHan.IsMatch($value)) { throw "Unreviewed Han '$($foreignHan.Match($value).Value)' in $origin" }
    if ($value -match $excluded -or $value -match '[\uFFFD\u200B\uFEFF]|縺[ゅぁ]|繧[｢ｯ]|譁蟄|Ã.|â€') { throw "Invalid text in $origin" }
}
function Get-Stage3Slots([string]$value) {
    $tokens = @([regex]::Matches($value,'\{[^{}]*\}') | ForEach-Object Value)
    if (($value -replace '\{[^{}]*\}','') -match '[{}]') { throw "Unbalanced placeholder $value" }
    [Array]::Sort($tokens,[StringComparer]::Ordinal)
    return ($tokens -join '|')
}
