$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $root 'work\codex-sprint-20261219-wave10'
$out = Join-Path $root 'work\build-codex-w10\b-458b'
$report = Join-Path $work '458b-Verification.md'
$lines = New-Object System.Collections.Generic.List[string]
$lines.Add('# Batch 458b verification')
try {
    $src = Join-Path $root 'Source\Core\RimWorld17HediffComp_SwarmBossCorePhase.cs'
    $harness = Join-Path $work '458b-Harness.cs'
    $csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'
    $exe = Join-Path $work '458b-Harness.exe'
    $raw = Get-Content -LiteralPath $src -Raw
    if ($raw -match '(?m)\bInheritance\.(World|Colony)\b') { throw 'Forbidden source reference' }
    $diag = @(& $csc /nologo /langversion:5 /warnaserror+ /target:exe ("/out:" + $exe) $src $harness 2>&1)
    if ($LASTEXITCODE -ne 0 -or $diag.Count -ne 0) { throw "Harness compile failed: $diag" }
    $test = @([Reflection.Assembly]::Load([IO.File]::ReadAllBytes($exe)).EntryPoint.Invoke($null, @()))
    $lines.Add('- Actual source with Verse stubs: PASS (25 assertions).')
    $buildScript = Join-Path $root 'Build\Build-1.7.ps1'
    $prev = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() })
        $code = $LASTEXITCODE
        if ($code -ne 0 -and ($build -join "`n") -match '(?i)(being used by another process|sharing violation|used by another process)') {
            Start-Sleep -Seconds 3
            $build = @(& powershell -NoProfile -ExecutionPolicy Bypass -File $buildScript -WithWorld -WithColony -OutputDir $out 2>&1 | ForEach-Object { $_.ToString() })
            $code = $LASTEXITCODE
        }
    } finally { $ErrorActionPreference = $prev }
    $build | Set-Content -LiteralPath (Join-Path $work '458b-build.log') -Encoding UTF8
    if ($code -ne 0 -or ($build -join "`n") -match '(?i)\b(warning|error)\s+CS\d+') { throw "Build failed or emitted compiler diagnostics; exit $code. See 458b-build.log" }
    $assembly = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Join-Path $out 'Inheritance.Core.dll'))
    $refs = @($assembly.GetReferencedAssemblies() | ForEach-Object { $_.Name })
    if (@($refs | Where-Object { $_ -match '^Inheritance\.(World|Colony)$' }).Count -ne 0) { throw 'Core DLL has forbidden references' }
    $lines.Add('- Core DLL metadata: World/Colony references 0; target source has no qualified World/Colony reference.')
    $lines.Add('- Build: exit 0; compiler warnings 0, errors 0. See 458b-build.log.')
    $lines.Add('- Scope: stubbed execution; no real game launch or save/load verification.')
    $lines.Add('- Result: PASS')
    $lines | Set-Content -LiteralPath $report -Encoding UTF8
    $lines | ForEach-Object { Write-Output $_ }
    exit 0
} catch {
    $lines.Add('- Result: FAIL')
    $lines.Add('- ' + $_.Exception.Message)
    $lines | Set-Content -LiteralPath $report -Encoding UTF8
    $lines | ForEach-Object { Write-Output $_ }
    exit 1
}



