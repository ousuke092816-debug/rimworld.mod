[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$OutputDirectory,[string]$NativeLog)
$ErrorActionPreference='Stop'
if(Test-Path -LiteralPath $OutputDirectory){throw 'Use a new test output directory'}
[void][IO.Directory]::CreateDirectory([IO.Path]::GetFullPath($OutputDirectory))
Add-Type -Path "$PSScriptRoot/TokenLogIndex.cs"
$checks=[Collections.Generic.List[string]]::new()
function Require($value,$message){if(!$value){throw $message};$checks.Add($message)}
function Refuses([scriptblock]$action,$message){$refused=$false;try{& $action|Out-Null}catch{$refused=$true};Require $refused $message}
function Bytes($text){[Text.Encoding]::UTF8.GetBytes($text)}
function Fixture($name,[byte[]]$bytes){$p=Join-Path $OutputDirectory ($name+'.log');[IO.File]::WriteAllBytes($p,$bytes);$p}
function JsonFile($path,$value){[IO.File]::WriteAllText($path,($value|ConvertTo-Json -Depth 20),[Text.UTF8Encoding]::new($false))}
$samples=@(
 @{Name='empty';Data=[byte[]]@()},
 @{Name='no-final-newline';Data=(Bytes 'unchanged text')},
 @{Name='mixed-endings';Data=(Bytes "日本語とEnglish`r`nsecond`nthird`rfourth")},
 @{Name='bom';Data=[byte[]](@(239,187,191)+(Bytes "00:00:01  WARN 日本語 0xAB`r`n"))},
 @{Name='binary';Data=[byte[]]@(0,255,254,65,13,10,239,187,191,10,128)},
 @{Name='blank-lines';Data=(Bytes "`n`r`n`r`n`n")},
 @{Name='variables';Data=(Bytes "10:00:01  WARN address 0xABC and 0x1`r`n10:00:02  WARN address 0xDEF and 0x2`n")},
 @{Name='literal-placeholders';Data=(Bytes "{time} {address} is literal`n99:99:99  INFO 0x00`n")}
)
foreach($sample in $samples){
 $source=Fixture $sample.Name $sample.Data;$hash=(Get-FileHash $source).Hash;$index=Join-Path $OutputDirectory ($sample.Name+'-index')
 $manifest=[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($source,$index)
 $restore=Join-Path $OutputDirectory ($sample.Name+'-restored.log');$v=[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Restore($index,$restore)
 Require ((Get-FileHash $restore).Hash-ceq$hash) ('Exact byte restoration: '+$sample.Name)
 Require ((Get-FileHash $source).Hash-ceq$hash) ('Original unchanged: '+$sample.Name)
 Require (!$v.NativeTestPassed-and$manifest.RoundTripBytesVerified) ('No fabricated Native PASS: '+$sample.Name)
 if($sample.Name-eq'variables'){Require ($manifest.LineCount-eq2-and$manifest.TemplateCount-eq1) 'Same template groups all variable values/endings';$line=[Inheritance.DevTools.TokenLogs.TokenLogIndex]::ShowLine($index,2);Require ($line-ceq'10:00:02  WARN address 0xDEF and 0x2') 'Original line lookup restores variable values'}
}
$source=Join-Path $OutputDirectory 'variables.log';$index=Join-Path $OutputDirectory 'variables-index'
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Restore($index,$source)} 'Refuses original overwrite'
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Restore($index,(Join-Path $OutputDirectory 'variables-restored.log'))} 'Refuses existing output overwrite'
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($source,$index)} 'Refuses existing index directory'
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::ShowLine($index,3)} 'Refuses out-of-range original line'
$bad=Join-Path $OutputDirectory 'tampered-template';[void][Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($source,$bad)
[IO.File]::AppendAllText((Join-Path $bad 'Templates.json'),' ')
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Verify($bad,$source)} 'Detects template file mutation'
$bad=Join-Path $OutputDirectory 'tampered-sequence';[void][Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($source,$bad)
$p=Join-Path $bad 'Occurrences.jsonl';$rows=@([IO.File]::ReadAllLines($p)|ForEach-Object{$_|ConvertFrom-Json});$rows[1].Line=7
[IO.File]::WriteAllText($p,(($rows|ForEach-Object{$_|ConvertTo-Json -Compress})-join"`n")+"`n",[Text.UTF8Encoding]::new($false))
$manifestPath=Join-Path $bad 'Manifest.json';$m=Get-Content $manifestPath -Raw|ConvertFrom-Json;($m.Files|Where-Object Name -eq Occurrences.jsonl).Bytes=(Get-Item $p).Length;($m.Files|Where-Object Name -eq Occurrences.jsonl).SHA256=(Get-FileHash $p).Hash;JsonFile $manifestPath $m
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Verify($bad,$source)} 'Rejects reordered occurrence even with updated file pin'
$bad=Join-Path $OutputDirectory 'fabricated-pass';[void][Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($source,$bad);$p=Join-Path $bad 'Manifest.json';$m=Get-Content $p -Raw|ConvertFrom-Json;$m.NativeTestPassed=$true;JsonFile $p $m
Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Verify($bad,$source)} 'Rejects fabricated Native PASS claim'
$other=Fixture 'different-source' (Bytes 'different contents');Refuses {[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Verify($index,$other)} 'Rejects changed original source'
$nativeResult=$null
if($NativeLog){
 $before=Get-FileHash -LiteralPath $NativeLog;$nativeIndex=Join-Path $OutputDirectory 'native-index';$m=[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($NativeLog,$nativeIndex)
 $nativeRestore=Join-Path $OutputDirectory 'native-restored.log';$v=[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Restore($nativeIndex,$nativeRestore)
 Require ((Get-FileHash $nativeRestore).Hash-ceq$before.Hash-and(Get-FileHash $NativeLog).Hash-ceq$before.Hash) 'Actual Native log original and reconstruction hashes match'
 $nativeResult=[ordered]@{OriginalBytes=$m.SourceBytes;Lines=$m.LineCount;Templates=$m.TemplateCount;SummaryBytes=(Get-Item (Join-Path $nativeIndex 'Summary.md')).Length;SHA256=$m.SourceSHA256;Index=$nativeIndex;NativeTestPassed=$false}
}
$result=[ordered]@{Status='PASS_LOSSLESS_LOG_TOOL_TESTS_ONLY';CheckCount=$checks.Count;Checks=@($checks);NativeLogMeasurement=$nativeResult;GameLaunched=$false;NativeTestPassed=$false;Source=(Get-FileHash "$PSScriptRoot/TokenLogIndex.cs").Hash}
JsonFile (Join-Path $OutputDirectory 'Result.json') $result
[pscustomobject]@{Status=$result.Status;CheckCount=$checks.Count;Native=$nativeResult}|ConvertTo-Json -Depth 5
