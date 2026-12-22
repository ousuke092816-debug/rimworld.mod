param()
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$test = Join-Path $root 'Tests\Batch453\Wave9TenModel500YAnd2000FuzzTests.cs'
$model = Join-Path $root 'Source\World\LiraNarrativeTensionPacingModel.cs'
$report = Join-Path $root 'work\codex-sprint-20261218-wave9\453b-Verification.md'
$runDir = Join-Path $root ('work\codex-sprint-20261218-wave9\453b-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $runDir | Out-Null
$exe = Join-Path $runDir 'partial.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$compile = & $compiler /nologo /langversion:5 /warnaserror+ /checked+ /target:exe "/out:$exe" $test $model 2>&1
$compileExit = $LASTEXITCODE
$lines = New-Object 'System.Collections.Generic.List[string]'
$lines.Add('# Batch 453b: 検証未完了')
$lines.Add('')
$lines.Add(('対象 SHA-256: ' + (Get-FileHash -LiteralPath $test -Algorithm SHA256).Hash))
$lines.Add(('診断コンパイル終了コード: ' + $compileExit))
$lines.Add(('診断コンパイル出力: ' + (($compile | Out-String).Trim())))
if ($compileExit -eq 0) {
    $runner = Join-Path $runDir 'runner.ps1'
    Set-Content -LiteralPath $runner -Encoding ASCII -Value 'param([string]$AssemblyPath) $a = [Reflection.Assembly]::LoadFrom($AssemblyPath); exit $a.EntryPoint.Invoke($null, @())'
    for ($i = 1; $i -le 2; $i++) {
        $watch = [System.Diagnostics.Stopwatch]::StartNew()
        $output = & powershell -NoProfile -NonInteractive -File $runner $exe 2>&1
        $code = $LASTEXITCODE
        $watch.Stop()
        $lines.Add(('実行 {0}: 終了コード {1}, {2:N3} 秒, 出力: {3}' -f $i, $code, $watch.Elapsed.TotalSeconds, (($output | Out-String).Trim())))
    }
}
$lines.Add('')
$lines.Add('対象は部分診断で、リラの1モデル、30,000回の日次更新、シード453による異常入力200件のみ。10モデルの全状態、2,000件のファズ、統合SHA-256を出力しない。要求された決定論・性能の判定は不能。')
$lines.Add('製品ビルド: 指定出力先 b-453b、Steam 1.7.5041 rev1065、終了コード0、警告0、エラー0。1.7.5037互換・実ゲームは未検証。')
$lines.Add('get_usage_limits は利用できず、開始・終了とも欠測。')
$lines | Set-Content -LiteralPath $report -Encoding UTF8
Write-Output ($lines -join [Environment]::NewLine)
exit 1
