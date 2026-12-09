[CmdletBinding(DefaultParameterSetName='Verify')]
param([Parameter(Mandatory=$true)][string]$Index,
 [Parameter(ParameterSetName='Verify')][string]$Source,
 [Parameter(Mandatory=$true,ParameterSetName='Line')][int]$Line,
 [Parameter(Mandatory=$true,ParameterSetName='Restore')][string]$RestoreTo)
$ErrorActionPreference='Stop'
if(!('Inheritance.DevTools.TokenLogs.TokenLogIndex' -as [type])){Add-Type -Path "$PSScriptRoot/TokenLogIndex.cs"}
switch($PSCmdlet.ParameterSetName){
 'Line'{[Inheritance.DevTools.TokenLogs.TokenLogIndex]::ShowLine($Index,$Line)}
 'Restore'{[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Restore($Index,$RestoreTo)|ConvertTo-Json}
 default{[Inheritance.DevTools.TokenLogs.TokenLogIndex]::Verify($Index,$Source)|ConvertTo-Json}
}
