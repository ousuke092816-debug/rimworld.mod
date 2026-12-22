param([string]$DllDirectory = (Join-Path (Split-Path $PSScriptRoot -Parent) 'work\build-codex-w7\b-319a'))
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$modules = @('Core', 'World', 'Colony')
$issues = New-Object 'System.Collections.Generic.List[string]'
foreach ($module in $modules) {
    $dir = Join-Path $root ("Source\" + $module)
    $files = @(Get-ChildItem -LiteralPath $dir -Filter '*.cs' -File -Recurse)
    if ($files.Count -eq 0) { throw "No source files: $dir" }
    Write-Output ("{0}: {1} sources" -f $module, $files.Count)
    foreach ($file in $files) {
        if ($file.DirectoryName -ne $dir) { $issues.Add("Source omitted by build: $($file.FullName)") }
        $lines = [IO.File]::ReadAllLines($file.FullName)
        for ($i = 0; $i -lt $lines.Length; $i++) {
            foreach ($target in $modules) {
                if ($target -eq $module -or ($target -eq 'Core' -and $module -ne 'Core')) { continue }
                if ($lines[$i] -match ('Inheritance\.' + $target + '(\.|\b)')) {
                    $issues.Add(('{0}:{1}: possible {2} -> {3}: {4}' -f $file.FullName, ($i + 1), $module, $target, $lines[$i].Trim()))
                }
            }
        }
    }
    $dll = Join-Path $DllDirectory ("Inheritance.$module.dll")
    if (-not (Test-Path -LiteralPath $dll -PathType Leaf)) { throw "Missing DLL: $dll" }
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom($dll)
    foreach ($reference in $assembly.GetReferencedAssemblies()) {
        foreach ($target in $modules) {
            if ($reference.Name -eq "Inheritance.$target" -and $target -ne $module -and -not ($target -eq 'Core' -and $module -ne 'Core')) {
                $issues.Add("Forbidden assembly reference: $module -> $target")
            }
        }
    }
    Write-Output ("{0} DLL SHA256: {1}" -f $module, (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash)
}
Write-Output ("Potential violations: {0}" -f $issues.Count)
$issues | ForEach-Object { Write-Output $_ }
if ($issues.Count -gt 0) { exit 1 }
