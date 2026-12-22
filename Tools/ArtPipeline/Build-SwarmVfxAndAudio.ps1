[CmdletBinding()]
param(
    [string]$OutTexDir = 'C:\Inheritance\Art\Processed\Textures\Inheritance\SwarmVfx',
    [string]$OutSoundDir = 'C:\Inheritance\Art\Processed\Sounds\Inheritance\Swarm'
)

$ErrorActionPreference = 'Stop'
New-Item -ItemType Directory -Force -Path $OutTexDir, $OutSoundDir | Out-Null
Add-Type -AssemblyName System.Drawing

Add-Type -ReferencedAssemblies @('System.Drawing') -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class SwarmVfxAudioGen
{
    private static int ClampByte(double v)
    {
        if (v <= 0.0) return 0;
        if (v >= 255.0) return 255;
        return (int)Math.Round(v);
    }

    private static void SaveBitmap(string path, int size, Func<double, double, double, double, int[]> pixelFn)
    {
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb))
        {
            var rect = new Rectangle(0, 0, size, size);
            var data = bmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[size * size * 4];
            double half = (size - 1) * 0.5;
            for (int y = 0; y < size; y++)
            {
                double ny = (y - half) / half; // -1..1
                for (int x = 0; x < size; x++)
                {
                    double nx = (x - half) / half;
                    double r = Math.Sqrt(nx * nx + ny * ny);
                    double ang = Math.Atan2(ny, nx);
                    int[] rgba = pixelFn(nx, ny, r, ang);
                    // Keep PNG quality gate at 0 isolated alpha 1-15 fringe pixels while keeping bright glow crisp
                    int alpha = rgba[3];
                    if (alpha < 18)
                    {
                        rgba = new[] { 0, 0, 0, 0 };
                    }
                    int idx = (y * size + x) * 4;
                    buf[idx + 0] = (byte)rgba[2]; // B
                    buf[idx + 1] = (byte)rgba[1]; // G
                    buf[idx + 2] = (byte)rgba[0]; // R
                    buf[idx + 3] = (byte)rgba[3]; // A
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void GenerateAllTextures(string dir)
    {
        // 1. Expanding luminous energy ring (used by CommandAura + SpawnRing with color tint)
        SaveBitmap(Path.Combine(dir, "INH_Vfx_AuraRing.png"), 256, (nx, ny, r, ang) =>
        {
            double outer = Math.Exp(-Math.Pow((r - 0.78) / 0.055, 2.0));
            double inner = 0.55 * Math.Exp(-Math.Pow((r - 0.58) / 0.035, 2.0));
            double spokes = 0.25 * (0.5 + 0.5 * Math.Cos(ang * 12.0)) * Math.Exp(-Math.Pow((r - 0.68) / 0.14, 2.0));
            double edgeFade = r > 0.94 ? Math.Max(0.0, (0.98 - r) / 0.04) : 1.0;
            double intensity = Math.Min(1.0, (outer + inner + spokes) * edgeFade);
            if (intensity < 0.01) return new[] { 0, 0, 0, 0 };
            return new[] { ClampByte(235 + 20 * outer), ClampByte(248 + 7 * outer), 255, ClampByte(intensity * 245.0) };
        });

        // 2. Soft bio-mineral healing mist cloud
        SaveBitmap(Path.Combine(dir, "INH_Vfx_HealMist.png"), 256, (nx, ny, r, ang) =>
        {
            double edgeFade = r > 0.88 ? Math.Max(0.0, (0.96 - r) / 0.08) : 1.0;
            double baseCloud = Math.Exp(-r * r * 2.4);
            double wisp = 0.65 + 0.35 * Math.Sin(ang * 5.0 + r * 6.0) * Math.Cos(ang * 3.0 - r * 4.0);
            double ring = 0.45 * Math.Exp(-Math.Pow((r - 0.62) / 0.09, 2.0));
            double a = Math.Min(1.0, (baseCloud * wisp * 0.75 + ring) * edgeFade);
            if (a < 0.01) return new[] { 0, 0, 0, 0 };
            return new[] { ClampByte(140 + 80 * baseCloud), ClampByte(255), ClampByte(205 + 40 * baseCloud), ClampByte(a * 220.0) };
        });

        // 3. Hexagonal crystal shield barrier flash
        SaveBitmap(Path.Combine(dir, "INH_Vfx_ShieldHex.png"), 256, (nx, ny, r, ang) =>
        {
            double sector = Math.Abs(((ang + Math.PI) % (Math.PI / 3.0)) - (Math.PI / 6.0));
            double hexR = r * Math.Cos(sector) / Math.Cos(Math.PI / 6.0);
            double hexEdge = Math.Exp(-Math.Pow((hexR - 0.76) / 0.055, 2.0));
            double innerHex = 0.45 * Math.Exp(-Math.Pow((hexR - 0.50) / 0.04, 2.0));
            double fill = (hexR < 0.76) ? 0.22 * (1.0 - hexR * 0.6) : 0.0;
            double edgeFade = hexR > 0.90 ? Math.Max(0.0, (0.96 - hexR) / 0.06) : 1.0;
            double a = Math.Min(1.0, (hexEdge + innerHex + fill) * edgeFade);
            if (a < 0.01) return new[] { 0, 0, 0, 0 };
            return new[] { ClampByte(160 + 95 * hexEdge), ClampByte(240 + 15 * hexEdge), 255, ClampByte(a * 240.0) };
        });

        // 4. Star-shaped luminous muzzle burst
        SaveBitmap(Path.Combine(dir, "INH_Vfx_MuzzleBurst.png"), 256, (nx, ny, r, ang) =>
        {
            double core = Math.Exp(-r * r * 14.0);
            double rays = Math.Pow(0.5 + 0.5 * Math.Cos(ang * 6.0), 4.0) * Math.Exp(-r * 2.8);
            double edgeFade = r > 0.88 ? Math.Max(0.0, (0.96 - r) / 0.08) : 1.0;
            double a = Math.Min(1.0, (core + rays * 0.9) * edgeFade);
            if (a < 0.01) return new[] { 0, 0, 0, 0 };
            return new[] { ClampByte(210 + 45 * core), ClampByte(245 + 10 * core), 255, ClampByte(a * 255.0) };
        });

        // 5. Sleek glowing speed streak for Glider dash
        SaveBitmap(Path.Combine(dir, "INH_Vfx_DashTrail.png"), 256, (nx, ny, r, ang) =>
        {
            double streak1 = Math.Exp(-Math.Pow(nx / 0.14, 2.0)) * Math.Exp(-Math.Pow((ny + 0.05) / 0.65, 2.0));
            double streak2 = 0.65 * Math.Exp(-Math.Pow((Math.Abs(nx) - 0.30) / 0.09, 2.0)) * Math.Exp(-Math.Pow((ny - 0.12) / 0.50, 2.0));
            double edgeFade = r > 0.88 ? Math.Max(0.0, (0.96 - r) / 0.08) : 1.0;
            double a = Math.Min(1.0, (streak1 + streak2) * edgeFade);
            if (a < 0.01) return new[] { 0, 0, 0, 0 };
            return new[] { 190, 250, 255, ClampByte(a * 235.0) };
        });

        // 6. PressureSpitter Projectile: Bright glowing cyan crystalline spear (pointing North / -Y)
        SaveBitmap(Path.Combine(dir, "INH_Proj_MineralShard.png"), 256, (nx, ny, r, ang) =>
        {
            // RimWorld projectile sprites point NORTH (up, ny < 0 = tip, ny > 0 = tail)
            double halfW;
            if (ny < -0.78 || ny > 0.80) halfW = 0.0;
            else if (ny < -0.15) halfW = 0.22 * (ny - (-0.78)) / 0.63;
            else halfW = 0.22 * (0.80 - ny) / 0.95;

            double absX = Math.Abs(nx);
            double edgeFade = r > 0.90 ? Math.Max(0.0, (0.97 - r) / 0.07) : 1.0;

            // Outer glow aura around the crystal spear
            double distToBody = Math.Max(0.0, absX - halfW);
            double vertFactor = (ny > -0.84 && ny < 0.86) ? 1.0 : Math.Exp(-Math.Pow(Math.Max(-0.84 - ny, ny - 0.86) / 0.08, 2.0));
            double glow = 0.85 * Math.Exp(-distToBody * distToBody / 0.014) * vertFactor * edgeFade;

            if (halfW > 0.001 && absX <= halfW)
            {
                double core = 1.0 - (absX / halfW);
                bool outline = (absX > halfW - 0.032);
                if (outline) return new[] { 25, 70, 95, 255 };
                int rr = ClampByte(115 + 140 * core);
                int gg = ClampByte(235 + 20 * core);
                int bb = 255;
                return new[] { rr, gg, bb, 255 };
            }
            if (glow < 0.02) return new[] { 0, 0, 0, 0 };
            return new[] { 90, 235, 255, ClampByte(glow * 210.0) };
        });

        // 7. NodeCommander Projectile: Radiant turquoise-gold resonance pulse orb
        SaveBitmap(Path.Combine(dir, "INH_Proj_ResonancePulse.png"), 256, (nx, ny, r, ang) =>
        {
            double edgeFade = r > 0.90 ? Math.Max(0.0, (0.97 - r) / 0.07) : 1.0;
            double core = Math.Exp(-r * r * 12.0);
            double ring = 0.95 * Math.Exp(-Math.Pow((r - 0.52) / 0.07, 2.0));
            double halo = 0.55 * Math.Exp(-r * r * 3.2);
            double a = Math.Min(1.0, (core + ring + halo) * edgeFade);
            if (a < 0.02) return new[] { 0, 0, 0, 0 };
            // White-gold center, vivid cyan-gold ring
            double rr = Math.Min(255.0, 120.0 + 135.0 * core + 115.0 * ring);
            double gg = Math.Min(255.0, 235.0 + 20.0 * core);
            double bb = Math.Min(255.0, 225.0 + 30.0 * core - 45.0 * ring);
            return new[] { ClampByte(rr), ClampByte(gg), ClampByte(bb), ClampByte(a * 255.0) };
        });

        // 8. Overmind Boss Shockwave: Dual crimson-magenta outer wave + cyan inner crest + 16 radial crown spikes
        SaveBitmap(Path.Combine(dir, "INH_Vfx_OvermindShockwave.png"), 256, (nx, ny, r, ang) =>
        {
            double outer = Math.Exp(-Math.Pow((r - 0.80) / 0.055, 2.0));
            double inner = 0.88 * Math.Exp(-Math.Pow((r - 0.56) / 0.042, 2.0));
            double spikes = 0.45 * Math.Pow(0.5 + 0.5 * Math.Cos(ang * 16.0), 3.0) * Math.Exp(-Math.Pow((r - 0.68) / 0.14, 2.0));
            double edgeFade = r > 0.92 ? Math.Max(0.0, (0.98 - r) / 0.06) : 1.0;
            double a = Math.Min(1.0, (outer + inner + spikes) * edgeFade);
            if (a < 0.02) return new[] { 0, 0, 0, 0 };
            double rr = Math.Min(255.0, 255.0 * (outer + spikes * 0.85) + 95.0 * inner);
            double gg = Math.Min(255.0, 62.0 * outer + 245.0 * inner + 130.0 * spikes);
            double bb = Math.Min(255.0, 175.0 * outer + 255.0 * inner + 210.0 * spikes);
            return new[] { ClampByte(rr), ClampByte(gg), ClampByte(bb), ClampByte(a * 250.0) };
        });

        // 9. Overmind Boss Crown Hex Shield: Crimson-gold outer hexagon + luminous cyan crystal inner lattice
        SaveBitmap(Path.Combine(dir, "INH_Vfx_OvermindCrownShield.png"), 256, (nx, ny, r, ang) =>
        {
            double sector = Math.Abs(((ang + Math.PI) % (Math.PI / 3.0)) - (Math.PI / 6.0));
            double hexR = r * Math.Cos(sector) / Math.Cos(Math.PI / 6.0);
            double outerHex = Math.Exp(-Math.Pow((hexR - 0.80) / 0.05, 2.0));
            double innerHex = 0.85 * Math.Exp(-Math.Pow((hexR - 0.54) / 0.04, 2.0));
            double spokes = 0.40 * Math.Exp(-Math.Pow(Math.Sin(ang * 3.0) / 0.07, 2.0)) * (hexR < 0.80 ? 1.0 : 0.0);
            double fill = (hexR < 0.78) ? 0.24 * (1.0 - hexR * 0.5) : 0.0;
            double edgeFade = hexR > 0.91 ? Math.Max(0.0, (0.97 - hexR) / 0.06) : 1.0;
            double a = Math.Min(1.0, (outerHex + innerHex + spokes + fill) * edgeFade);
            if (a < 0.02) return new[] { 0, 0, 0, 0 };
            double rr = Math.Min(255.0, 255.0 * outerHex + 110.0 * innerHex + 225.0 * fill);
            double gg = Math.Min(255.0, 95.0 * outerHex + 248.0 * (innerHex + spokes) + 120.0 * fill);
            double bb = Math.Min(255.0, 165.0 * outerHex + 255.0 * (innerHex + spokes) + 210.0 * fill);
            return new[] { ClampByte(rr), ClampByte(gg), ClampByte(bb), ClampByte(a * 248.0) };
        });

        // 10. Overmind Boss Summon Sigil: 6-pointed crimson-cyan sovereign summoning circle
        SaveBitmap(Path.Combine(dir, "INH_Vfx_OvermindSummonSigil.png"), 256, (nx, ny, r, ang) =>
        {
            double outerRing = Math.Exp(-Math.Pow((r - 0.82) / 0.036, 2.0));
            double midRing = 0.75 * Math.Exp(-Math.Pow((r - 0.62) / 0.028, 2.0));
            double star = 0.85 * Math.Pow(0.5 + 0.5 * Math.Cos(ang * 6.0), 4.0) * Math.Exp(-Math.Pow((r - 0.44) / 0.26, 2.0));
            double core = 0.90 * Math.Exp(-r * r * 14.0);
            double edgeFade = r > 0.92 ? Math.Max(0.0, (0.98 - r) / 0.06) : 1.0;
            double a = Math.Min(1.0, (outerRing + midRing + star + core) * edgeFade);
            if (a < 0.02) return new[] { 0, 0, 0, 0 };
            double rr = Math.Min(255.0, 255.0 * (outerRing + core) + 210.0 * star + 90.0 * midRing);
            double gg = Math.Min(255.0, 70.0 * outerRing + 240.0 * (midRing + core) + 145.0 * star);
            double bb = Math.Min(255.0, 185.0 * outerRing + 255.0 * (midRing + core + star));
            return new[] { ClampByte(rr), ClampByte(gg), ClampByte(bb), ClampByte(a * 245.0) };
        });

        // 11. Overmind Boss Overload Vortex: Swirling crimson & cyan twin-helix overload aura
        SaveBitmap(Path.Combine(dir, "INH_Vfx_OvermindOverload.png"), 256, (nx, ny, r, ang) =>
        {
            double edgeFade = r > 0.88 ? Math.Max(0.0, (0.96 - r) / 0.08) : 1.0;
            double spiralA = Math.Pow(0.5 + 0.5 * Math.Cos(ang * 2.0 - r * 9.0), 3.0) * Math.Exp(-Math.Pow((r - 0.48) / 0.28, 2.0));
            double spiralB = Math.Pow(0.5 + 0.5 * Math.Cos(ang * 2.0 - r * 9.0 + Math.PI), 3.0) * Math.Exp(-Math.Pow((r - 0.48) / 0.28, 2.0));
            double center = 0.65 * Math.Exp(-r * r * 6.0);
            double a = Math.Min(1.0, (spiralA + spiralB + center) * edgeFade);
            if (a < 0.02) return new[] { 0, 0, 0, 0 };
            double rr = Math.Min(255.0, 255.0 * spiralA + 70.0 * spiralB + 230.0 * center);
            double gg = Math.Min(255.0, 55.0 * spiralA + 245.0 * spiralB + 150.0 * center);
            double bb = Math.Min(255.0, 170.0 * spiralA + 255.0 * spiralB + 245.0 * center);
            return new[] { ClampByte(rr), ClampByte(gg), ClampByte(bb), ClampByte(a * 232.0) };
        });
    }

    private static void WriteWav(string path, float[] samples, int sampleRate)
    {
        using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
        using (var bw = new BinaryWriter(fs))
        {
            int dataLen = samples.Length * 2;
            bw.Write(new char[] { 'R', 'I', 'F', 'F' });
            bw.Write(36 + dataLen);
            bw.Write(new char[] { 'W', 'A', 'V', 'E' });
            bw.Write(new char[] { 'f', 'm', 't', ' ' });
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(sampleRate);
            bw.Write(sampleRate * 2);
            bw.Write((short)2);
            bw.Write((short)16);
            bw.Write(new char[] { 'd', 'a', 't', 'a' });
            bw.Write(dataLen);
            for (int i = 0; i < samples.Length; i++)
            {
                float s = samples[i];
                if (s > 0.98f) s = 0.98f;
                if (s < -0.98f) s = -0.98f;
                bw.Write((short)Math.Round(s * 32767.0f));
            }
        }
    }

    public static void GenerateAllSounds(string dir)
    {
        const int sr = 44100;
        var rng = new Random(175041);

        // 1. Swarm_Spit.wav — PressureSpitter: pressurized valve hiss + sharp crystal snap (0.34s)
        {
            int n = (int)(sr * 0.34);
            float[] buf = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.008) * Math.Exp(-t * 11.5);
                double freq = 1480.0 * Math.Exp(-t * 8.0) + 320.0;
                phase += 2.0 * Math.PI * freq / sr;
                double crystal = Math.Sin(phase) * 0.55 + Math.Sin(phase * 2.71) * 0.25;
                double noise = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 16.0) * 0.45;
                buf[i] = (float)((crystal + noise) * env * 0.85);
            }
            WriteWav(Path.Combine(dir, "Swarm_Spit.wav"), buf, sr);
        }

        // 2. Swarm_Resonance.wav — NodeCommander pulse shot: deep harmonic crystal-bell chord + bass thump (0.52s)
        {
            int n = (int)(sr * 0.52);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.012) * Math.Exp(-t * 5.8);
                double bass = Math.Sin(2.0 * Math.PI * (140.0 * Math.Exp(-t * 4.0) + 65.0) * t) * Math.Exp(-t * 9.0) * 0.55;
                double bell = (Math.Sin(2.0 * Math.PI * 528.0 * t) * 0.35 +
                               Math.Sin(2.0 * Math.PI * 792.0 * t) * 0.25 +
                               Math.Sin(2.0 * Math.PI * 1320.0 * t) * 0.15) * env;
                buf[i] = (float)((bass + bell) * 0.88);
            }
            WriteWav(Path.Combine(dir, "Swarm_Resonance.wav"), buf, sr);
        }

        // 3. Swarm_CommandAura.wav — NodeCommander buff wave: ascending crystalline resonance fanfare (0.70s)
        {
            int n = (int)(sr * 0.70);
            float[] buf = new float[n];
            double p1 = 0, p2 = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Sin(Math.Min(1.0, t / 0.08) * Math.PI * 0.5) * Math.Exp(-Math.Max(0.0, t - 0.12) * 4.2);
                double f1 = 290.0 + 360.0 * (1.0 - Math.Exp(-t * 5.5));
                double f2 = f1 * 1.498;
                p1 += 2.0 * Math.PI * f1 / sr;
                p2 += 2.0 * Math.PI * f2 / sr;
                double shimmer = Math.Sin(2.0 * Math.PI * 1560.0 * t) * (0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 14.0 * t)) * 0.18;
                buf[i] = (float)((Math.Sin(p1) * 0.45 + Math.Sin(p2) * 0.32 + shimmer) * env * 0.85);
            }
            WriteWav(Path.Combine(dir, "Swarm_CommandAura.wav"), buf, sr);
        }

        // 4. Swarm_HealMist.wav — Carrier healing mist: gentle effervescent spray + warm harmonic chime (0.65s)
        {
            int n = (int)(sr * 0.65);
            float[] buf = new float[n];
            double lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.06) * Math.Exp(-Math.Max(0.0, t - 0.08) * 4.6);
                double raw = rng.NextDouble() * 2.0 - 1.0;
                lp = lp * 0.82 + raw * 0.18; // airy mist hiss
                double chord = (Math.Sin(2.0 * Math.PI * 587.33 * t) * 0.28 +
                                Math.Sin(2.0 * Math.PI * 880.00 * t) * 0.22 +
                                Math.Sin(2.0 * Math.PI * 1174.66 * t) * 0.16) * (0.6 + 0.4 * Math.Sin(2.0 * Math.PI * 9.0 * t));
                buf[i] = (float)((chord + lp * 0.55) * env * 0.82);
            }
            WriteWav(Path.Combine(dir, "Swarm_HealMist.wav"), buf, sr);
        }

        // 5. Swarm_Shield.wav — MembraneShield barrier harden: mineral thrum + crisp crystal lock (0.42s)
        {
            int n = (int)(sr * 0.42);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.01) * Math.Exp(-t * 7.8);
                double thrum = Math.Sin(2.0 * Math.PI * (195.0 + 70.0 * Math.Exp(-t * 14.0)) * t) * 0.50;
                double lockClick = Math.Sin(2.0 * Math.PI * 1120.0 * t) * Math.Exp(-t * 28.0) * 0.45;
                double overtone = Math.Sin(2.0 * Math.PI * 640.0 * t) * 0.22;
                buf[i] = (float)((thrum + overtone + lockClick) * env * 0.85);
            }
            WriteWav(Path.Combine(dir, "Swarm_Shield.wav"), buf, sr);
        }

        // 6. Swarm_Spawn.wav — GreatReductionBed birthing reinforcement: tectonic rumble + shell crack (0.85s)
        {
            int n = (int)(sr * 0.85);
            float[] buf = new float[n];
            double lp = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double rumbleEnv = Math.Min(1.0, t / 0.07) * Math.Exp(-Math.Max(0.0, t - 0.15) * 3.2);
                double rumble = (Math.Sin(2.0 * Math.PI * (62.0 + 18.0 * Math.Sin(2.0 * Math.PI * 4.5 * t)) * t) * 0.55 +
                                 Math.Sin(2.0 * Math.PI * 95.0 * t) * 0.25) * rumbleEnv;
                double crack = 0.0;
                if (t > 0.18)
                {
                    double ct = t - 0.18;
                    double raw = rng.NextDouble() * 2.0 - 1.0;
                    lp = lp * 0.65 + raw * 0.35;
                    crack = (lp * 0.5 + Math.Sin(2.0 * Math.PI * (760.0 * Math.Exp(-ct * 6.0) + 210.0) * ct) * 0.4) * Math.Exp(-ct * 9.5);
                }
                buf[i] = (float)((rumble + crack) * 0.88);
            }
            WriteWav(Path.Combine(dir, "Swarm_Spawn.wav"), buf, sr);
        }

        // 7. Swarm_GliderRush.wav — Glider fast skitter/chirp rush (0.28s)
        {
            int n = (int)(sr * 0.28);
            float[] buf = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double pulse = Math.Pow(Math.Sin(Math.PI * ((t * 7.5) % 1.0)), 2.0);
                double env = Math.Min(1.0, t / 0.01) * Math.Exp(-t * 9.0);
                double freq = 980.0 + 920.0 * pulse;
                ph += 2.0 * Math.PI * freq / sr;
                double whoosh = (rng.NextDouble() * 2.0 - 1.0) * 0.25;
                buf[i] = (float)((Math.Sin(ph) * 0.55 * pulse + whoosh) * env * 0.78);
            }
            WriteWav(Path.Combine(dir, "Swarm_GliderRush.wav"), buf, sr);
        }

        // 8. Swarm_Impact.wav — Crystalline mineral crunch on heavy melee / shard hit (0.26s)
        {
            int n = (int)(sr * 0.26);
            float[] buf = new float[n];
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Exp(-t * 18.0);
                double crunch = (rng.NextDouble() * 2.0 - 1.0) * 0.55;
                double ping = Math.Sin(2.0 * Math.PI * (1280.0 * Math.Exp(-t * 10.0) + 340.0) * t) * 0.45;
                double thud = Math.Sin(2.0 * Math.PI * 115.0 * t) * Math.Exp(-t * 24.0) * 0.45;
                buf[i] = (float)((crunch + ping + thud) * env * 0.88);
            }
            WriteWav(Path.Combine(dir, "Swarm_Impact.wav"), buf, sr);
        }

        // 9. Overmind_Shockwave.wav — Deep tectonic sub-bass boom + sweeping crimson-cyan harmonic chord (1.05s)
        {
            int n = (int)(sr * 1.05);
            float[] buf = new float[n];
            double pSub = 0, pMid = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.025) * Math.Exp(-Math.Max(0.0, t - 0.06) * 2.9);
                double fSub = 54.0 * Math.Exp(-t * 1.4) + 28.0;
                double fMid = 220.0 + 260.0 * Math.Exp(-t * 3.8);
                pSub += 2.0 * Math.PI * fSub / sr;
                pMid += 2.0 * Math.PI * fMid / sr;
                double choir = (Math.Sin(2.0 * Math.PI * 330.0 * t) * 0.20 + Math.Sin(2.0 * Math.PI * 495.0 * t) * 0.16) * (0.6 + 0.4 * Math.Sin(2.0 * Math.PI * 11.0 * t));
                double burst = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 16.0) * 0.35;
                buf[i] = (float)((Math.Sin(pSub) * 0.58 + Math.Sin(pMid) * 0.28 + choir + burst) * env * 0.92);
            }
            WriteWav(Path.Combine(dir, "Overmind_Shockwave.wav"), buf, sr);
        }

        // 10. Overmind_Summon.wav — Ascending sovereign resonance swell + crystalline shimmer (0.90s)
        {
            int n = (int)(sr * 0.90);
            float[] buf = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.10) * Math.Exp(-Math.Max(0.0, t - 0.22) * 3.6);
                double freq = 140.0 + 420.0 * Math.Pow(t / 0.90, 1.35);
                ph += 2.0 * Math.PI * freq / sr;
                double fifth = Math.Sin(ph * 1.5) * 0.30;
                double shimmer = Math.Sin(2.0 * Math.PI * 1480.0 * t) * (0.5 + 0.5 * Math.Sin(2.0 * Math.PI * 18.0 * t)) * 0.18;
                buf[i] = (float)((Math.Sin(ph) * 0.48 + fifth + shimmer) * env * 0.88);
            }
            WriteWav(Path.Combine(dir, "Overmind_Summon.wav"), buf, sr);
        }

        // 11. Overmind_Collapse.wav — Monumental crystal shatter + descending sub-bass collapse (1.45s)
        {
            int n = (int)(sr * 1.45);
            float[] buf = new float[n];
            double pSub = 0;
            for (int i = 0; i < n; i++)
            {
                double t = (double)i / sr;
                double env = Math.Min(1.0, t / 0.02) * Math.Exp(-t * 1.85);
                double fSub = 90.0 * Math.Exp(-t * 1.6) + 24.0;
                pSub += 2.0 * Math.PI * fSub / sr;
                double shatter = (rng.NextDouble() * 2.0 - 1.0) * Math.Exp(-t * 6.0) * 0.42;
                double chime = (Math.Sin(2.0 * Math.PI * 1320.0 * t) * 0.22 + Math.Sin(2.0 * Math.PI * 990.0 * t) * 0.20 + Math.Sin(2.0 * Math.PI * 660.0 * t) * 0.22) * Math.Exp(-t * 2.8);
                buf[i] = (float)((Math.Sin(pSub) * 0.55 + shatter + chime) * env * 0.92);
            }
            WriteWav(Path.Combine(dir, "Overmind_Collapse.wav"), buf, sr);
        }
    }
}
'@

[SwarmVfxAudioGen]::GenerateAllTextures($OutTexDir)
[SwarmVfxAudioGen]::GenerateAllSounds($OutSoundDir)
$texCount = @(Get-ChildItem -LiteralPath $OutTexDir -Filter '*.png').Count
$wavCount = @(Get-ChildItem -LiteralPath $OutSoundDir -Filter '*.wav').Count
Write-Output "SWARM_VFX_AUDIO_OK pngs=$texCount wavs=$wavCount"
