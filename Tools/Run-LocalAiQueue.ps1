[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$project = Split-Path -Parent $PSScriptRoot
$queue = Join-Path $project 'LocalAI_Queue'
$done = Join-Path $queue 'Done'
$failed = Join-Path $queue 'Failed'
$output = Join-Path $project 'LocalAI_Out'
$api = 'http://localhost:1234/v1'
$expectedModel = 'inkling-2-mini'
$maxChars = 12000
$utf8 = New-Object System.Text.UTF8Encoding($false, $true)

function Assert-OrdinaryItem {
    param([System.IO.FileSystemInfo] $Item)

    if ($Item.Attributes -band [System.IO.FileAttributes]::ReparsePoint) {
        throw "リンク経由のアクセスはできません。$($Item.FullName)"
    }
}

function Read-LimitedText {
    param([string] $Path, [int] $Limit)

    $reader = [System.IO.StreamReader]::new($Path, $utf8, $true)
    try {
        $buffer = New-Object char[] ($Limit + 1)
        $length = $reader.ReadBlock($buffer, 0, $buffer.Length)
        $used = [Math]::Min($length, $Limit)
        if ($used -gt 0 -and [char]::IsHighSurrogate($buffer[$used - 1])) {
            $used--
        }
        [pscustomobject]@{
            Text = [string]::new($buffer, 0, $used)
            Truncated = $length -gt $used
        }
    } finally {
        $reader.Dispose()
    }
}

function Resolve-Reference {
    param([string] $RelativePath)

    $parts = $RelativePath -split '[\\/]'
    $path = $project
    foreach ($part in $parts) {
        if ($part -match '^[. ]|[. ]$|[<>:"|?*\x00-\x1f]' -or $part.Length -eq 0) {
            throw "参照にはプロジェクト内の相対パスを指定してください。$RelativePath"
        }
        $path = Join-Path $path $part
        Assert-OrdinaryItem (Get-Item -LiteralPath $path)
    }
    if ([System.IO.Path]::GetExtension($path) -notin '.md', '.txt', '.cs', '.xml', '.log', '.json', '.ps1' -or
        -not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "参照できるのはテキストファイルです。$RelativePath"
    }
    $path
}

function Get-Prompt {
    param([string] $Path)

    $request = Read-LimitedText $Path $maxChars
    if ($request.Truncated) {
        throw "依頼本文と参照行の合計は $maxChars 文字までです。"
    }
    $refs = [regex]::Matches($request.Text, '(?m)^[ \t]*#REF:[ \t]*([^\r\n]*)\r?$')
    $body = [regex]::Replace($request.Text, '(?m)^[ \t]*#REF:[^\r\n]*(?:\r?\n|$)', '').Trim()
    if (-not $body) {
        throw '依頼本文が空です。'
    }
    if ($refs.Count -gt 5) {
        throw '参照は5件までです。'
    }

    $prompt = [System.Text.StringBuilder]::new($body)
    foreach ($ref in $refs) {
        $relative = $ref.Groups[1].Value.Trim()
        $path = Resolve-Reference $relative
        $excerpt = Read-LimitedText $path $maxChars
        [void] $prompt.AppendLine().AppendLine().AppendLine("## 参照 $relative").AppendLine($excerpt.Text)
        if ($excerpt.Truncated) {
            [void] $prompt.AppendLine("（先頭 $maxChars 文字まで）")
        }
    }
    $prompt.ToString()
}

function Get-ModelId {
    $response = Invoke-RestMethod -Uri "$api/models" -TimeoutSec 5 -MaximumRedirection 0 -ErrorAction Stop
    foreach ($model in $response.data) {
        if ($model.id -ceq $expectedModel) {
            return $model.id
        }
    }
    throw "LM Studio のモデル一覧に $expectedModel がありません。"
}

function Move-QueueItem {
    param([System.IO.FileInfo] $Job, [string] $Destination)

    [System.IO.File]::Move($Job.FullName, (Join-Path $Destination $Job.Name))
}

function Write-Result {
    param([string] $Path, [string] $Text)

    $temporary = Join-Path $output ('.' + [guid]::NewGuid() + '.tmp')
    $stream = [System.IO.File]::Open($temporary, 'CreateNew', 'Write', 'None')
    try {
        try {
            $bytes = $utf8.GetBytes($Text + [Environment]::NewLine)
            $stream.Write($bytes, 0, $bytes.Length)
        } finally {
            $stream.Dispose()
        }
        [System.IO.File]::Move($temporary, $Path)
    } finally {
        if ([System.IO.File]::Exists($temporary)) {
            [System.IO.File]::Delete($temporary)
        }
    }
}

foreach ($directory in @($project, $queue, $done, $failed, $output)) {
    $item = Get-Item -LiteralPath $directory
    Assert-OrdinaryItem $item
    if (-not $item.PSIsContainer) {
        throw "フォルダが必要です。$directory"
    }
}

$sha256 = [System.Security.Cryptography.SHA256]::Create()
try {
    $key = [BitConverter]::ToString($sha256.ComputeHash($utf8.GetBytes($project.ToUpperInvariant())))
} finally {
    $sha256.Dispose()
}
$mutex = [System.Threading.Mutex]::new($false, ('RimLocalAiQueue-' + $key))
$locked = $false
try {
    try {
        $locked = $mutex.WaitOne(0)
    } catch [System.Threading.AbandonedMutexException] {
        $locked = $true
    }
    if (-not $locked) {
        Write-Warning 'このプロジェクトでキュー処理が実行中です。'
        return
    }

    try {
        $modelId = Get-ModelId
    } catch {
        Write-Warning ('キューを保持して終了しました。' + $_.Exception.Message)
        return
    }

    $jobs = Get-ChildItem -LiteralPath $queue -File |
        Where-Object { $_.Extension -ieq '.txt' } |
        Sort-Object Name

    foreach ($job in $jobs) {
        $resultPath = Join-Path $output ($job.BaseName + '_out.md')
        $exists = (Test-Path -LiteralPath $resultPath) -or
            (Test-Path -LiteralPath (Join-Path $done $job.Name)) -or
            (Test-Path -LiteralPath (Join-Path $failed $job.Name))
        if ($exists) {
            Write-Warning "同名の出力または処理済み依頼があるため、キューに保持しました。$($job.Name)"
            continue
        }

        try {
            Assert-OrdinaryItem $job
            $prompt = Get-Prompt $job.FullName
        } catch {
            Write-Warning "依頼の読み取りに失敗しました。$($job.Name) $($_.Exception.Message)"
            Move-QueueItem $job $failed
            continue
        }

        $request = @{
            model = $modelId
            messages = @(@{ role = 'user'; content = $prompt })
            max_tokens = 2000
            stream = $false
        }
        $post = @{
            Uri = "$api/chat/completions"
            Method = 'Post'
            TimeoutSec = 180
            MaximumRedirection = 0
            ContentType = 'application/json; charset=utf-8'
            Body = $utf8.GetBytes(($request | ConvertTo-Json -Depth 5 -Compress))
            ErrorAction = 'Stop'
        }
        try {
            $response = Invoke-RestMethod @post
            $answer = [string] $response.choices[0].message.content
            if ([string]::IsNullOrWhiteSpace($answer)) {
                throw 'モデルの回答が空です。'
            }
        } catch {
            $reason = $_.Exception.Message
            try {
                $null = Get-ModelId
            } catch {
                Write-Warning "LM Studio への接続またはモデルの確認ができないため、残りのキューを保持しました。$($job.Name)"
                break
            }
            Write-Warning "モデルの応答取得に失敗しました。$($job.Name) $reason"
            Move-QueueItem $job $failed
            continue
        }

        Write-Result $resultPath $answer
        Move-QueueItem $job $done
        Write-Output "Done $($job.Name) -> $resultPath"
    }
} finally {
    if ($locked) {
        $mutex.ReleaseMutex()
    }
    $mutex.Dispose()
}

