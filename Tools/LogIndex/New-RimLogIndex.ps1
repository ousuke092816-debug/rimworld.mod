[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$Source,[Parameter(Mandatory=$true)][string]$OutputDirectory)
$ErrorActionPreference='Stop'
if(!('Inheritance.DevTools.TokenLogs.TokenLogIndex' -as [type])){Add-Type -Path "$PSScriptRoot/TokenLogIndex.cs"}
$manifest=[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Build($Source,$OutputDirectory)
[pscustomobject]@{Status='INDEX_BUILT_EXACT_BYTES_VERIFIED_NOT_GAME_PASS';SourceBytes=$manifest.SourceBytes;Lines=$manifest.LineCount;Templates=$manifest.TemplateCount;SHA256=$manifest.SourceSHA256;Summary=(Join-Path ([IO.Path]::GetFullPath($OutputDirectory)) 'Summary.md')}|ConvertTo-Json
