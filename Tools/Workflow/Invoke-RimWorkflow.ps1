[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$PythonPath,
      [Parameter(Mandatory=$true,Position=0)][ValidateSet('preflight','xml-diff','usage-record','usage-compare')][string]$Command,
      [Parameter(ValueFromRemainingArguments=$true)][string[]]$Arguments)
$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath $PythonPath -PathType Leaf)){throw 'Specify an installed Python 3.10+ executable'}
& $PythonPath (Join-Path $PSScriptRoot 'rim_workflow.py') $Command @Arguments
exit $LASTEXITCODE
