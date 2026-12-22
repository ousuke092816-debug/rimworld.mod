[CmdletBinding()]
param([string]$BatchDir = "C:\Inheritance\work\local-strata-batch-20261214")
$stopFile = Join-Path $BatchDir "STOP"
[IO.File]::WriteAllText($stopFile, (Get-Date).ToString("o"))
Write-Host "STOP signal created: $stopFile (current job finishes cleanly, then runner exits)."
