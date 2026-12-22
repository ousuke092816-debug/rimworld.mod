param(
    [Parameter(Mandatory=$true)][string]$Directory,
    [Parameter(Mandatory=$true)][string]$ReportPath,
    [int]$ExpectedWidth = 0,
    [int]$ExpectedHeight = 0
)
$ErrorActionPreference = 'Stop'
if ($ExpectedWidth -lt 0 -or $ExpectedHeight -lt 0 -or (($ExpectedWidth -eq 0) -ne ($ExpectedHeight -eq 0))) { throw 'Specify both expected dimensions as positive values, or omit both.' }
$root = (Resolve-Path -LiteralPath $Directory).ProviderPath
if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw 'Directory must be a directory.' }
Add-Type -AssemblyName System.Drawing
$source = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
public static class PngGate528a {
    public static string Inspect(string path) {
        byte[] header = new byte[26];
        using (FileStream stream = File.OpenRead(path)) {
            int read = 0;
            while (read < header.Length) { int n = stream.Read(header, read, header.Length - read); if (n == 0) break; read += n; }
            byte[] signature = {137,80,78,71,13,10,26,10};
            if (read < header.Length) throw new InvalidDataException("Truncated PNG header");
            for (int i = 0; i < signature.Length; i++) if (header[i] != signature[i]) throw new InvalidDataException("Invalid PNG signature");
            if (header[8] != 0 || header[9] != 0 || header[10] != 0 || header[11] != 13 || header[12] != 73 || header[13] != 72 || header[14] != 68 || header[15] != 82) throw new InvalidDataException("Invalid IHDR");
        }
        using (Bitmap image = new Bitmap(path)) {
            if (image.RawFormat.Guid != ImageFormat.Png.Guid) throw new InvalidDataException("Not a PNG image");
            int width = image.Width; int height = image.Height; int count = 0; int firstX = -1; int firstY = -1;
            byte[] alpha = new byte[checked(width * height)];
            bool hasTransparency = false;
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) { byte a = image.GetPixel(x, y).A; alpha[y * width + x] = a; if (a < 255) hasTransparency = true; }
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++) {
                byte a = alpha[y * width + x]; if (a < 1 || a > 15) continue;
                bool near = false;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) {
                    int nx = x + dx; int ny = y + dy;
                    if (nx >= 0 && ny >= 0 && nx < width && ny < height && alpha[ny * width + nx] >= 16) near = true;
                }
                if (!near) { count++; if (firstX < 0) { firstX = x; firstY = y; } }
            }
            return String.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}|{1}|{2}|{3}|{4}|{5}|{6}", width, height, header[24], header[25], count, firstX + "," + firstY, hasTransparency);
        }
    }
}
'@
$compiler = New-Object System.CodeDom.Compiler.CompilerParameters
$compiler.CompilerOptions = '/langversion:5 /warnaserror+'
[void]$compiler.ReferencedAssemblies.Add('System.Drawing.dll')
[void]$compiler.ReferencedAssemblies.Add('System.dll')
Add-Type -TypeDefinition $source -CompilerParameters $compiler
$files = @(Get-ChildItem -LiteralPath $root -Recurse -File | Where-Object { $_.Extension -ieq '.png' } | Sort-Object FullName)
$rows = New-Object System.Collections.Generic.List[string]
$issues = New-Object System.Collections.Generic.List[string]
$groups = @{}
foreach ($file in $files) {
    $relative = $file.FullName.Substring($root.TrimEnd('\').Length).TrimStart('\')
    $safe = $relative.Replace('|','\|').Replace('`','\`')
    if ($file.BaseName -imatch '^(.*)_(south|north|east)$') {
        $key = Join-Path $file.DirectoryName $Matches[1]
        if (-not $groups.ContainsKey($key)) { $groups[$key] = @{} }
        $groups[$key][$Matches[2].ToLowerInvariant()] = $true
    }
    try {
        $data = [PngGate528a]::Inspect($file.FullName).Split('|')
        $problems = New-Object System.Collections.Generic.List[string]
        if ($data[2] -ne '8' -or $data[3] -ne '6') { $problems.Add('not PNG 8-bit RGBA') }
        if ($data[6] -eq 'False') { $problems.Add('fully opaque (all alpha 255)') }
        if ($ExpectedWidth -gt 0 -and ([int]$data[0] -ne $ExpectedWidth -or [int]$data[1] -ne $ExpectedHeight)) { $problems.Add('resolution mismatch') }
        if ([int]$data[4] -gt 0) { $problems.Add(('isolated alpha 1-15: {0}, first {1}' -f $data[4], $data[5])) }
        $status = if ($problems.Count) { $problems -join '; ' } else { 'OK' }
        if ($problems.Count) { $issues.Add(('{0}: {1}' -f $safe, $status)) }
        $rows.Add(('| {0} | {1}x{2} | {3}/{4} | {5} | {6} |' -f $safe,$data[0],$data[1],$data[2],$data[3],$data[4],$status))
    } catch {
        $message = $_.Exception.Message.Replace('|','\|').Replace("`r",' ').Replace("`n",' ')
        $issues.Add(('{0}: unreadable: {1}' -f $safe,$message))
        $rows.Add(('| {0} | - | - | - | unreadable: {1} |' -f $safe,$message))
    }
}
foreach ($key in @($groups.Keys | Sort-Object)) {
    $missing = @('south','north','east' | Where-Object { -not $groups[$key].ContainsKey($_) })
    if ($missing.Count) { $issues.Add(('Missing directions: {0}: {1}' -f $key.Substring($root.TrimEnd('\').Length).TrimStart('\'), ($missing -join ', '))) }
}
if ($files.Count -eq 0) { $issues.Add('No PNG files found.') }
$report = New-Object System.Collections.Generic.List[string]
$report.Add('# PNG quality gate')
$report.Add('')
$report.Add(('- Root: `{0}`' -f $root))
$report.Add(('- PNG files: {0}; directional groups: {1}; issues: {2}' -f $files.Count,$groups.Count,$issues.Count))
$report.Add(('- Result: {0}' -f $(if ($issues.Count) { 'FAIL' } else { 'PASS' })))
$report.Add(('- Resolution rule: {0}' -f $(if ($ExpectedWidth) { "${ExpectedWidth}x${ExpectedHeight}" } else { 'inventory only; no expected dimensions specified' })))
$report.Add('- Format rule: PNG IHDR bit depth 8, color type 6 (32-bit RGBA), with at least one pixel having alpha below 255.')
$report.Add('- Fringe rule: alpha 1-15 with no alpha 16-255 in its 8 neighboring pixels, anywhere in the image. Coordinates are zero-based.')
$report.Add('- Directions: a name ending in _south, _north, or _east requires all three in the same directory. Unmarked names are not treated as directional.')
$report.Add('')
$report.Add('## Issues')
if ($issues.Count) { foreach ($issue in $issues) { $report.Add('- ' + $issue) } } else { $report.Add('- None.') }
$report.Add('')
$report.Add('## Files')
$report.Add('| Path | Resolution | IHDR depth/type | Isolated pixels | Result |')
$report.Add('| --- | --- | --- | ---: | --- |')
foreach ($row in $rows) { $report.Add($row) }
$fullReport = [IO.Path]::GetFullPath($ReportPath)
$parent = [IO.Path]::GetDirectoryName($fullReport)
if (-not (Test-Path -LiteralPath $parent -PathType Container)) { throw 'Report parent directory does not exist.' }
[IO.File]::WriteAllLines($fullReport, $report, (New-Object System.Text.UTF8Encoding($false)))
Write-Host ("PNG quality gate: {0} files, {1} issues; report: {2}" -f $files.Count,$issues.Count,$fullReport)
if ($issues.Count) { exit 1 }
