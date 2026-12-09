[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("Error", "Code")]
    [string]$Mode,
    [Parameter(Mandatory = $true)]
    [string]$Path,
    [int]$StartLine = 0,
    [int]$EndLine = 0,
    [ValidateSet("Class", "Method")]
    [string]$Kind,
    [string]$Name,
    [ValidateRange(0, 1000)]
    [int]$Context = 30,
    [string]$OutputFile,
    [switch]$Clipboard
)
$ErrorActionPreference = "Stop"
if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
    throw "入力ファイルが見つかりません: $Path"
}
if ($OutputFile -and $Clipboard) {
    throw "OutputFile と Clipboard は同時に指定できません。"
}
$resolvedPath = (Resolve-Path -LiteralPath $Path).Path
$lines = @(Get-Content -LiteralPath $resolvedPath -Encoding UTF8)
if ($lines.Count -eq 0) {
    throw "入力ファイルが空です。"
}
$result = [System.Collections.Generic.List[string]]::new()
if ($Mode -eq "Error") {
    $pattern = '(?i)\berror\b|\bexception\b|エラー|例外'
    $hits = @()
    for ($i = 0; $i -lt $lines.Count; $i++) {
        if ($lines[$i] -match $pattern) {
            $hits += $i
        }
    }
    if ($hits.Count -eq 0) {
        $result.Add("エラー・例外に該当する行は見つかりませんでした。")
    } else {
        $ranges = [System.Collections.Generic.List[object]]::new()
        foreach ($hit in $hits) {
            $first = [Math]::Max(0, $hit - $Context)
            $last = [Math]::Min($lines.Count - 1, $hit + $Context)
            if ($ranges.Count -gt 0 -and
                $first -le ($ranges[$ranges.Count - 1].Last + 1)) {
                $ranges[$ranges.Count - 1].Last = [Math]::Max(
                    $ranges[$ranges.Count - 1].Last,
                    $last
                )
            } else {
                $ranges.Add([pscustomobject]@{
                    First = $first
                    Last = $last
                })
            }
        }
        $result.Add("ファイル: $resolvedPath")
        $result.Add("一致行数: $($hits.Count)")
        foreach ($range in $ranges) {
            $result.Add("--- 行 $($range.First + 1)-$($range.Last + 1) ---")
            for ($i = $range.First; $i -le $range.Last; $i++) {
                $result.Add(("{0,5}: {1}" -f ($i + 1), $lines[$i]))
            }
        }
    }
} else {
    if ([System.IO.Path]::GetExtension($resolvedPath) -ine ".cs") {
        throw "Code モードでは .cs ファイルを指定してください。"
    }
    if ($StartLine -gt 0 -or $EndLine -gt 0) {
        if ($Name -or $Kind) {
            throw "行範囲と定義名は同時に指定できません。"
        }
        if ($StartLine -lt 1 -or $EndLine -lt $StartLine -or
            $EndLine -gt $lines.Count) {
            throw "行範囲が不正です。1 から $($lines.Count) の範囲で指定してください。"
        }
        $firstLine = $StartLine
        $lastLine = $EndLine
    } else {
        if (-not $Name -or -not $Kind) {
            throw "StartLine と EndLine、または Kind と Name を指定してください。"
        }
        # 行番号を維持しながらコメントと文字列を空白に置換する。
        # C# の一般的な形式に対応。複雑な構文は行範囲指定を使う。
        $source = $lines -join "`n"
        $maskPattern = '(?s)/\*.*?\*/|//[^\r\n]*|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|''(?:\\.|[^''\\])*'''
        $masker = [System.Text.RegularExpressions.MatchEvaluator]{
            param($match)
            [regex]::Replace($match.Value, '[^\r\n]', ' ')
        }
        $masked = [regex]::Replace($source, $maskPattern, $masker)
        $escapedName = [regex]::Escape($Name)
        if ($Kind -eq "Class") {
            $definitionPattern = "(?m)^[ `t]*(?:(?:public|private|internal|protected|static|sealed|abstract|partial|new)\s+)*(?:class|struct|interface)\s+$escapedName\b"
        } else {
            $definitionPattern = "(?m)^[ `t]*(?:(?:public|private|internal|protected|static|virtual|override|abstract|sealed|partial|async|new|extern)\s+)+(?:[\w<>\[\],.?]+\s+)+$escapedName\s*\("
        }
        $matchesFound = @([regex]::Matches($masked, $definitionPattern))
        if ($matchesFound.Count -eq 0) {
            throw "定義が見つかりません。名前を確認するか、行範囲を指定してください。"
        }
        if ($matchesFound.Count -gt 1) {
            throw "同名の定義が複数あります。行範囲を指定してください。"
        }
        $match = $matchesFound[0]
        $bodyStart = -1
        for ($i = $match.Index + $match.Length; $i -lt $masked.Length; $i++) {
            if ($masked[$i] -eq '{') {
                $bodyStart = $i
                break
            }
            if ($masked[$i] -eq ';' -or
                ($masked[$i] -eq '=' -and $i + 1 -lt $masked.Length -and
                 $masked[$i + 1] -eq '>')) {
                throw "本文が波括弧形式ではありません。行範囲を指定してください。"
            }
        }
        if ($bodyStart -lt 0) {
            throw "定義の開始波括弧を見つけられませんでした。"
        }
        $depth = 0
        $bodyEnd = -1
        for ($i = $bodyStart; $i -lt $masked.Length; $i++) {
            if ($masked[$i] -eq '{') {
                $depth++
            } elseif ($masked[$i] -eq '}') {
                $depth--
                if ($depth -eq 0) {
                    $bodyEnd = $i
                    break
                }
            }
        }
        if ($bodyEnd -lt 0) {
            throw "定義の終わりを特定できません。行範囲を指定してください。"
        }
        $firstLine = 1 + ([regex]::Matches(
            $masked.Substring(0, $match.Index), "`n"
        )).Count
        $lastLine = 1 + ([regex]::Matches(
            $masked.Substring(0, $bodyEnd), "`n"
        )).Count
    }
    $result.Add("ファイル: $resolvedPath")
    $result.Add("--- 行 $firstLine-$lastLine ---")
    for ($i = $firstLine - 1; $i -lt $lastLine; $i++) {
        $result.Add(("{0,5}: {1}" -f ($i + 1), $lines[$i]))
    }
}
$text = $result -join [Environment]::NewLine
if ($Clipboard) {
    Set-Clipboard -Value $text
    Write-Host "クリップボードにコピーしました。"
} elseif ($OutputFile) {
    $fullOutputPath = [System.IO.Path]::GetFullPath(
        (Join-Path (Get-Location).Path $OutputFile)
    )
    $stream = [System.IO.File]::Open(
        $fullOutputPath,
        [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write
    )
    $writer = [System.IO.StreamWriter]::new(
        $stream,
        [System.Text.UTF8Encoding]::new($true)
    )
    try {
        $writer.Write($text)
    } finally {
        $writer.Dispose()
    }
    Write-Host "保存しました: $fullOutputPath"
} else {
    $result
}