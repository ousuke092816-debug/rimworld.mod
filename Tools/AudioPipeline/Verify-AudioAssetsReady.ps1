<#
.SYNOPSIS
Checks the audio delivery tree and optionally writes a SoundDef draft.
.DESCRIPTION
AssetRoot contains Inheritance.World and optionally Inheritance.Music. Short
clips are required; use -IncludeMusic to require the separate six-song pack.
WAV PCM is inspected as a production source but fails delivery readiness.
ffprobe and ffmpeg must be on PATH. No assets are modified. OutputXml must not
already exist. Loudness, true peak, fades, listening and game loading require
separate review; a successful exit is not release approval.
.EXAMPLE
./Verify-AudioAssetsReady.ps1 -AssetRoot C:/audio -IncludeMusic -OutputXml C:/draft/Sounds.xml
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$AssetRoot,
    [switch]$IncludeMusic,
    [string]$OutputXml
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version 2
try {
    $root = (Resolve-Path -LiteralPath $AssetRoot).Path
    if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw 'AssetRoot must be a directory.' }
    $probe = (Get-Command ffprobe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    $decoder = (Get-Command ffmpeg -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
    $cultures = @('Starmound','Irontree','Forge','Whitecrown','Tidering','Skymark')
    $groups = [ordered]@{
        Festival = $cultures
        Specimen = @('Glider','Ingestor','MembraneShield','PressureSpitter','HardenedShell','Carrier','NodeCommander','GreatReductionBed')
        Swarm = @('Scan1','Scan2','Scan3','Scan4','Omen','Wave')
        UI = @('Paper','Select','Seal')
        Story = @('Lira','Home')
    }
    $expected = @{}
    foreach ($group in $groups.Keys) {
        foreach ($name in $groups[$group]) {
            $key = 'Inheritance.World/Sounds/Inheritance/' + $group + '/' + $name
            $expected[$key] = @{ Channels = 1; Group = $group; Name = $name }
        }
    }
    if ($IncludeMusic) {
        foreach ($name in $cultures) {
            $expected['Inheritance.Music/Sounds/Inheritance/Songs/' + $name] = @{ Channels = 2; Group = 'Songs'; Name = $name }
        }
    }
    $errors = New-Object 'System.Collections.Generic.List[string]'
    $found = @{}
    $total = 0L
    $base = $root.TrimEnd([char[]]@('\','/')) + [IO.Path]::DirectorySeparatorChar
    foreach ($module in @('Inheritance.World','Inheritance.Music')) {
        $soundRoot = Join-Path $root ($module + '/Sounds')
        if (-not (Test-Path -LiteralPath $soundRoot)) { continue }
        if ((Get-Item -LiteralPath $soundRoot -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) { $errors.Add('Linked sound directory is not permitted: ' + $soundRoot); continue }
        $pending = New-Object 'System.Collections.Generic.Stack[string]'
        $pending.Push($soundRoot)
        while ($pending.Count -gt 0) {
            $dir = $pending.Pop()
            foreach ($item in Get-ChildItem -LiteralPath $dir -Force) {
                if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { $errors.Add('Linked item is not permitted: ' + $item.FullName); continue }
                if ($item.PSIsContainer) { $pending.Push($item.FullName); continue }
                $relative = $item.FullName.Substring($base.Length).Replace('\','/')
                $ext = $item.Extension
                if ($ext -cne '.ogg' -and $ext -cne '.wav') { $errors.Add('Unexpected file or extension: ' + $relative); continue }
                $key = $relative.Substring(0, $relative.Length - $ext.Length)
                if (-not $expected.ContainsKey($key)) { $errors.Add('Unexpected name: ' + $relative); continue }
                # Hashtable lookup is case-insensitive, so check the actual spelling separately.
                $canonical = @($expected.Keys | Where-Object { $_ -ceq $key })
                if ($canonical.Count -ne 1) { $errors.Add('Incorrect name casing: ' + $relative); continue }
                if ($found.ContainsKey($key)) { $errors.Add('Duplicate clip: ' + $key); continue }
                $found[$key] = $true
                $total += $item.Length
                try {
                    $json = & $probe -v error -show_entries 'stream=codec_type,codec_name,sample_rate,channels:format=duration,format_name' -of json -- $item.FullName 2>&1
                    if ($LASTEXITCODE -ne 0) { throw 'ffprobe failed' }
                    $info = ($json -join "`n") | ConvertFrom-Json
                    $streams = @($info.streams)
                    if ($streams.Count -ne 1 -or $streams[0].codec_type -ne 'audio') { throw 'Expected exactly one audio stream' }
                    $stream = $streams[0]
                    if ([int]$stream.sample_rate -ne 48000 -or [int]$stream.channels -ne $expected[$key].Channels) { throw 'Expected 48000 Hz and the specified channel count' }
                    $duration = 0.0
                    if (-not [double]::TryParse([string]$info.format.duration, [Globalization.NumberStyles]::Float, [Globalization.CultureInfo]::InvariantCulture, [ref]$duration) -or $duration -le 0 -or [double]::IsInfinity($duration) -or [double]::IsNaN($duration)) { throw 'Invalid duration' }
                    if ($ext -ceq '.ogg' -and ($stream.codec_name -ne 'vorbis' -or $info.format.format_name -ne 'ogg')) { throw 'Expected Ogg Vorbis' }
                    if ($ext -ceq '.wav' -and ($stream.codec_name -ne 'pcm_s24le' -or $info.format.format_name -ne 'wav')) { throw 'Expected 24-bit PCM WAV' }
                    & $decoder -v error -xerror -i $item.FullName -f null - 2>&1 | Out-Null
                    if ($LASTEXITCODE -ne 0) { throw 'Full decode failed' }
                    if ($ext -ceq '.wav') { $errors.Add('WAV is a production source; delivery requires Ogg Vorbis: ' + $relative) }
                    if ($expected[$key].Group -eq 'Songs' -and [Math]::Abs($duration - 160.0) -gt 0.1) { $errors.Add('Song duration must be 160 seconds: ' + $relative) }
                    Write-Host ('Checked: ' + $relative)
                } catch { $errors.Add(('Invalid audio {0}: {1}' -f $relative, $_.Exception.Message)) }
            }
        }
    }
    foreach ($key in $expected.Keys) { if (-not $found.ContainsKey($key)) { $errors.Add('Missing: ' + $key + '.ogg') } }
    if ($total -gt 22MB) { $errors.Add('Audio exceeds 22 MiB.') }
    if ($errors.Count -gt 0) { foreach ($message in $errors) { [Console]::Error.WriteLine($message) }; exit 1 }
    if ($OutputXml) {
        $destination = [IO.Path]::GetFullPath($OutputXml)
        $settings = New-Object System.Xml.XmlWriterSettings
        $settings.Indent = $true
        $settings.Encoding = New-Object System.Text.UTF8Encoding($false)
        $stream = [IO.File]::Open($destination, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
        try {
            $writer = [Xml.XmlWriter]::Create($stream, $settings)
            try {
                $writer.WriteStartDocument(); $writer.WriteStartElement('Defs')
                foreach ($group in $groups.Keys) { foreach ($name in $groups[$group]) {
                    $writer.WriteStartElement('SoundDef')
                    $writer.WriteElementString('defName', ('INH_Audio_' + $group + '_' + $name))
                    $writer.WriteElementString('maxVoices', '1'); $writer.WriteElementString('maxSimultaneous', '1')
                    $writer.WriteStartElement('subSounds'); $writer.WriteStartElement('li')
                    $writer.WriteElementString('onCamera', 'True'); $writer.WriteElementString('pitchRange', '1')
                    $writer.WriteStartElement('grains'); $writer.WriteStartElement('li'); $writer.WriteAttributeString('Class', 'AudioGrain_Clip')
                    $writer.WriteElementString('clipPath', ('Inheritance/' + $group + '/' + $name))
                    $writer.WriteEndElement(); $writer.WriteEndElement(); $writer.WriteEndElement(); $writer.WriteEndElement(); $writer.WriteEndElement()
                } }
                $writer.WriteEndElement(); $writer.WriteEndDocument()
            } finally { $writer.Dispose() }
        } finally { $stream.Dispose() }
        Write-Host ('Draft written: ' + $destination)
    }
    Write-Host 'Automated checks passed. Loudness, peaks, fades, listening, game loading and release review remain.'
    exit 0
} catch { [Console]::Error.WriteLine($_.Exception.Message); exit 1 }
