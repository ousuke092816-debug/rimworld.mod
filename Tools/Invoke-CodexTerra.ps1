[CmdletBinding()]
param(
    [string]$Prompt = '',
    [string]$PromptFile = '',
    [ValidateSet('read-only', 'workspace-write')][string]$Sandbox = 'read-only',
    [ValidateSet('low', 'medium', 'high', 'xhigh')][string]$ReasoningEffort = 'medium',
    [string]$Model = 'gpt-6.1-terra',
    [string]$WorkingDir = '',
    [string]$OutputFile
)
$ErrorActionPreference = 'Stop'
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)
$OutputEncoding = $utf8NoBom
try { [Console]::InputEncoding = $utf8NoBom } catch {}
try { [Console]::OutputEncoding = $utf8NoBom } catch {}
if (-not [string]::IsNullOrWhiteSpace($PromptFile)) {
    if (-not (Test-Path -LiteralPath $PromptFile -PathType Leaf)) {
        throw "Prompt file not found: $PromptFile"
    }
    $Prompt = Get-Content -LiteralPath $PromptFile -Raw -Encoding UTF8
}
if ([string]::IsNullOrWhiteSpace($Prompt)) {
    throw "Either -Prompt or -PromptFile must be provided."
}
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
