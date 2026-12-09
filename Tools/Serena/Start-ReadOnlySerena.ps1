[CmdletBinding()]
param([Parameter(Mandatory=$true)][string]$SerenaRoot,
      [Parameter(Mandatory=$true)][string]$StateRoot)
$ErrorActionPreference='Stop'
$env:SERENA_HOME=[IO.Path]::GetFullPath($StateRoot)
$env:PATH=(Join-Path $SerenaRoot 'dotnet')+[IO.Path]::PathSeparator+$env:PATH
$exe=Join-Path $SerenaRoot 'uv-tools/serena-agent/Scripts/serena.exe'
$project=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
& $exe start-mcp-server --project $project --context codex --agent-interface tools --mode no-onboarding --enable-web-dashboard False --enable-gui-log-window False --open-web-dashboard False --log-level WARNING
exit $LASTEXITCODE
