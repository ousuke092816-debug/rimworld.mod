[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Prompt,
    [ValidateSet('read-only', 'workspace-write')][string]$Sandbox = 'read-only',
    [ValidateSet('low', 'medium', 'high')][string]$ReasoningEffort = 'medium',
    [string]$Model = 'gpt-6.1-terra',
    [string]$WorkingDir = '',
    [string]$OutputFile
)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($WorkingDir)) {
    $WorkingDir = Split-Path $PSScriptRoot -Parent
}

$codexArgs = @(
    'exec',
    '-m', $Model,
    '-s', $Sandbox,
    '-c', 'approval_policy="never"',
    '-c', ("model_reasoning_effort=""$ReasoningEffort"""),
    '-C', $WorkingDir,
    '--ephemeral'
)
if (-not [string]::IsNullOrWhiteSpace($OutputFile)) {
    $parent = Split-Path $OutputFile -Parent
    if ($parent) { New-Item -ItemType Directory -Path $parent -Force | Out-Null }
    $codexArgs += @('-o', $OutputFile)
}
$codexArgs += '-'

$Prompt | & codex @codexArgs
if ($LASTEXITCODE -ne 0) {
    throw "codex ($Model) exited with code $LASTEXITCODE"
}
