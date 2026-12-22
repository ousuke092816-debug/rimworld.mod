[CmdletBinding()]
param(
    [string]$StagingModsDir = 'C:\Inheritance\work\s12cs',
    [string]$RuntimeDir = 'C:\Inheritance\work\visual-capture-runtime',
    [string]$OutDir = 'C:\Inheritance\work\visual-shots',
    [string[]]$Shots = @('hub_home', 'hub_nations', 'hub_growth', 'hub_culture', 'hub_threat', 'hub_goals', 'world_map'),
    [int]$TimeoutSeconds = 180
)

$Shots = @($Shots | ForEach-Object { $_ -split ',' } | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$gameSrc = 'C:\Program Files (x86)\Steam\steamapps\common\RimWorld'
$csc = 'C:\Windows\Microsoft.NET\Framework\v4.0.30319\csc.exe'

if (Test-Path $OutDir) { Remove-Item $OutDir -Recurse -Force }
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null

# 1. Prepare isolated GUI runtime (never touches real Steam Mods or real AppData saves)
if (!(Test-Path "$RuntimeDir\RimWorld.exe")) {
    New-Item -ItemType Directory -Force -Path $RuntimeDir | Out-Null
    & robocopy $gameSrc $RuntimeDir /MIR /MT:16 /NFL /NDL /NJH /NJS /NP /XD "$gameSrc\Mods" "$RuntimeDir\Mods" | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Runtime sync failed ($LASTEXITCODE)" }
}
$modsDir = Join-Path $RuntimeDir 'Mods'
New-Item -ItemType Directory -Force -Path $modsDir | Out-Null
foreach ($m in @('Inheritance.Core', 'Inheritance.World', 'Inheritance.Colony')) {
    $dst = Join-Path $modsDir $m
    if (Test-Path $dst) { Remove-Item $dst -Recurse -Force }
    Copy-Item (Join-Path $StagingModsDir $m) $dst -Recurse -Force
}

# 2. Build isolated VisualCaptureMod (never shipped in release ZIP)
$vcDir = Join-Path $modsDir 'Inheritance.VisualCapture'
New-Item -ItemType Directory -Force -Path "$vcDir\About", "$vcDir\Assemblies" | Out-Null
$aboutXml = @"
<?xml version="1.0" encoding="utf-8"?>
<ModMetaData>
  <name>Inheritance Visual Capture (Test Only)</name>
  <author>Antigravity</author>
  <packageId>inheritance.visualcapture</packageId>
  <supportedVersions><li>1.7</li></supportedVersions>
  <description>Automated GUI screenshot harness for visual inspection.</description>
</ModMetaData>
"@
[System.IO.File]::WriteAllText("$vcDir\About\About.xml", $aboutXml, (New-Object System.Text.UTF8Encoding($false)))

$refNames = @(
    'System.Private.CoreLib.dll','System.Runtime.dll','System.Collections.dll','System.Linq.dll',
    'System.IO.dll','System.IO.FileSystem.dll','System.Security.Cryptography.dll','System.Security.Cryptography.Primitives.dll',
    'System.Diagnostics.Process.dll','System.ComponentModel.Primitives.dll','System.Private.Uri.dll','System.Reflection.dll',
    'System.Console.dll','System.Runtime.Extensions.dll','System.Private.Xml.dll','System.Xml.ReaderWriter.dll',
    'System.Xml.XmlDocument.dll','System.Xml.XPath.dll','netstandard.dll','Assembly-CSharp.dll','UnityStubs.dll',
    'System.Xml.XmlSerializer.dll','System.ObjectModel.dll','System.Threading.dll','System.Threading.Thread.dll',
    'System.ComponentModel.TypeConverter.dll','System.Collections.NonGeneric.dll','System.Collections.Specialized.dll',
    'System.Runtime.InteropServices.dll','System.Numerics.Vectors.dll'
)
$refs = @(foreach ($rn in $refNames) { "/reference:$gameSrc\$rn" }) + @(
    "/reference:$StagingModsDir\Inheritance.Core\Assemblies\Inheritance.Core.dll",
    "/reference:$StagingModsDir\Inheritance.World\Assemblies\Inheritance.World.dll"
)
$vcSrc = Join-Path $PSScriptRoot 'VisualCaptureMod\VisualCaptureMod.cs'
$vcDll = "$vcDir\Assemblies\Inheritance.VisualCapture.dll"
& $csc /nologo /nostdlib+ /noconfig /target:library /langversion:5 /warn:4 /warnaserror+ /out:$vcDll $refs $vcSrc
if ($LASTEXITCODE -ne 0) { throw "VisualCaptureMod compile failed ($LASTEXITCODE)" }

# 3. Configure isolated SaveData (Japanese, 4 DLC, windowed 1600x900)
$saveData = Join-Path $OutDir 'savedata'
$cfgDir = Join-Path $saveData 'Config'
New-Item -ItemType Directory -Force -Path $cfgDir | Out-Null
$modsCfg = @"
<?xml version="1.0" encoding="utf-8"?>
<ModsConfigData>
  <version>1.7.5041 rev1065</version>
  <activeMods>
    <li>ludeon.rimworld</li>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
    <li>inheritance.core</li>
    <li>inheritance.world</li>
    <li>inheritance.colony</li>
    <li>inheritance.visualcapture</li>
  </activeMods>
  <knownExpansions>
    <li>ludeon.rimworld.royalty</li>
    <li>ludeon.rimworld.ideology</li>
    <li>ludeon.rimworld.biotech</li>
    <li>ludeon.rimworld.odyssey</li>
  </knownExpansions>
</ModsConfigData>
"@
$prefsXml = @"
<?xml version="1.0" encoding="utf-8"?>
<PrefsData>
  <volumeGame>0</volumeGame>
  <volumeMusic>0</volumeMusic>
  <volumeAmbient>0</volumeAmbient>
  <screenWidth>1600</screenWidth>
  <screenHeight>900</screenHeight>
  <fullscreen>False</fullscreen>
  <uiScale>1</uiScale>
  <langFolderName>Japanese (日本語)</langFolderName>
  <devMode>False</devMode>
  <runInBackground>True</runInBackground>
</PrefsData>
"@
[System.IO.File]::WriteAllText("$cfgDir\ModsConfig.xml", $modsCfg, (New-Object System.Text.UTF8Encoding($false)))
[System.IO.File]::WriteAllText("$cfgDir\Prefs.xml", $prefsXml, (New-Object System.Text.UTF8Encoding($false)))

# 4. Win32 window capture helper (DPI-aware + PrintWindow PW_CLIENTONLY|PW_RENDERFULLCONTENT, immune to overlapping windows)
Add-Type -AssemblyName System.Drawing
Add-Type -TypeDefinition @"
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

public static class WinCapture
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X; public int Y; }

    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOMOVE = 0x0002;
    private const uint SWP_SHOWWINDOW = 0x0040;
    private const uint PW_CLIENTONLY = 0x00000001;
    private const uint PW_RENDERFULLCONTENT = 0x00000002;

    private static bool _dpiInit;

    public static void EnsureDpiAware()
    {
        if (_dpiInit) return;
        _dpiInit = true;
        try { SetProcessDpiAwarenessContext(new IntPtr(-4)); return; } catch { }
        try { SetProcessDPIAware(); } catch { }
    }

    private static bool IsMostlyBlack(Bitmap bmp)
    {
        int nonBlack = 0;
        int stepX = Math.Max(1, bmp.Width / 24);
        int stepY = Math.Max(1, bmp.Height / 16);
        for (int y = stepY; y < bmp.Height - stepY; y += stepY)
        {
            for (int x = stepX; x < bmp.Width - stepX; x += stepX)
            {
                Color c = bmp.GetPixel(x, y);
                if (c.R > 8 || c.G > 8 || c.B > 8) nonBlack++;
            }
        }
        return nonBlack < 8;
    }

    public static bool CaptureWindow(IntPtr hWnd, string path)
    {
        EnsureDpiAware();
        if (hWnd == IntPtr.Zero) return false;
        ShowWindow(hWnd, 9);
        RECT crc;
        if (!GetClientRect(hWnd, out crc)) return false;
        int w = crc.Right - crc.Left;
        int h = crc.Bottom - crc.Top;
        if (w < 100 || h < 100) return false;

        using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            bool pwOk = false;
            using (Graphics g = Graphics.FromImage(bmp))
            {
                IntPtr hdc = g.GetHdc();
                try
                {
                    pwOk = PrintWindow(hWnd, hdc, PW_CLIENTONLY | PW_RENDERFULLCONTENT);
                }
                finally
                {
                    g.ReleaseHdc(hdc);
                }
            }

            if (pwOk && !IsMostlyBlack(bmp))
            {
                bmp.Save(path, ImageFormat.Png);
                return true;
            }
        }

        // Fallback: bring cleanly to top-left as topmost, capture client region, then restore non-topmost
        SetWindowPos(hWnd, HWND_TOPMOST, 20, 20, 0, 0, SWP_NOSIZE | SWP_SHOWWINDOW);
        SetForegroundWindow(hWnd);
        System.Threading.Thread.Sleep(250);

        if (!GetClientRect(hWnd, out crc)) return false;
        w = crc.Right - crc.Left;
        h = crc.Bottom - crc.Top;
        POINT pt = new POINT { X = 0, Y = 0 };
        ClientToScreen(hWnd, ref pt);

        using (Bitmap bmp2 = new Bitmap(w, h, PixelFormat.Format32bppArgb))
        {
            using (Graphics g2 = Graphics.FromImage(bmp2))
            {
                g2.CopyFromScreen(pt.X, pt.Y, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
            }
            bmp2.Save(path, ImageFormat.Png);
        }

        SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE);
        return true;
    }
}
"@ -ReferencedAssemblies System.Drawing

# 5. Launch GUI RimWorld with -quicktest + visual shot list
$shotArg = ($Shots -join ',')
$argsList = @(
    "-savedatafolder=$saveData",
    "-logFile", "$OutDir\Player.log",
    "-quicktest",
    "-inh-visual-dir=$OutDir",
    "-inh-visual-shots=$shotArg"
)
Write-Host "[VISUAL] Launching isolated GUI RimWorld ($shotArg)..."
$proc = Start-Process -FilePath "$RuntimeDir\RimWorld.exe" -ArgumentList $argsList -WorkingDirectory $RuntimeDir -PassThru
$deadline = (Get-Date).AddSeconds($TimeoutSeconds)
$captured = 0

try {
    for ($i = 1; $i -le $Shots.Count; $i++) {
        $name = $Shots[$i - 1].Trim().ToLowerInvariant()
        $readyPath = Join-Path $OutDir ("ready-{0:00}-{1}.txt" -f $i, $name)
        $ackPath = Join-Path $OutDir ("ack-{0:00}.txt" -f $i)
        $pngPath = Join-Path $OutDir ("{0:00}_{1}.png" -f $i, $name)

        while (!(Test-Path $readyPath)) {
            if ($proc.HasExited) { throw "RimWorld exited early before shot $i ($name), exit=$($proc.ExitCode)" }
            if ((Get-Date) -gt $deadline) { throw "Timed out waiting for shot $i ($name)" }
            Start-Sleep -Milliseconds 250
        }

        $proc.Refresh()
        $hwnd = $proc.MainWindowHandle
        $waitHwnd = 0
        while ($hwnd -eq [IntPtr]::Zero -and $waitHwnd -lt 20) {
            Start-Sleep -Milliseconds 200
            $proc.Refresh()
            $hwnd = $proc.MainWindowHandle
            $waitHwnd++
        }
        $ok = [WinCapture]::CaptureWindow($hwnd, $pngPath)
        if (!$ok -or !(Test-Path $pngPath)) { throw "Failed to capture PNG for shot $i ($name) hwnd=$hwnd" }
        $captured++
        Write-Host "[VISUAL] Captured $pngPath ($((Get-Item $pngPath).Length) bytes)"
        [System.IO.File]::WriteAllText($ackPath, "OK")
    }

    # Wait briefly for clean shutdown
    $null = $proc.WaitForExit(15000)
}
finally {
    if (!$proc.HasExited) {
        try { $proc.Kill() } catch { }
    }
}

Write-Host "VISUAL_CAPTURE_OK count=$captured dir=$OutDir"
