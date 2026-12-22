$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$code = @'
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class HiveBiomeTexGen {
    private static int Clamp(double v) {
        if (v <= 0.0) return 0;
        if (v >= 255.0) return 255;
        return (int)Math.Round(v);
    }

    // Periodic tileable value noise (seamless across 0..1 boundaries!)
    private static double Hash2(int x, int y, int period, int seed) {
        int px = ((x % period) + period) % period;
        int py = ((y % period) + period) % period;
        int n = px * 374761393 + py * 668265263 + seed * 1442695041;
        n = (n ^ (n >> 13)) * 1274126177;
        return ((n ^ (n >> 16)) & 0x7FFFFFFF) / (double)0x7FFFFFFF;
    }

    private static double TileNoise(double u, double v, int period, int seed) {
        double fx = u * period;
        double fy = v * period;
        int x0 = (int)Math.Floor(fx);
        int y0 = (int)Math.Floor(fy);
        double tx = fx - x0;
        double ty = fy - y0;
        tx = tx * tx * (3.0 - 2.0 * tx);
        ty = ty * ty * (3.0 - 2.0 * ty);
        double a = Hash2(x0, y0, period, seed);
        double b = Hash2(x0 + 1, y0, period, seed);
        double c = Hash2(x0, y0 + 1, period, seed);
        double d = Hash2(x0 + 1, y0 + 1, period, seed);
        return (a + (b - a) * tx) * (1.0 - ty) + (c + (d - c) * tx) * ty;
    }

    private static double Fbm(double u, double v, int basePeriod, int seed) {
        double sum = 0.0, amp = 0.52, norm = 0.0;
        int p = basePeriod;
        for (int o = 0; o < 4; o++) {
            sum += amp * TileNoise(u, v, p, seed + o * 31);
            norm += amp;
            amp *= 0.5;
            p *= 2;
        }
        return sum / norm;
    }

    // Seamless periodic Worley cellular distance (f2 - f1 gives crisp organic mineral plates & veins!)
    private static void Worley(double u, double v, int cells, int seed, out double f1, out double f2) {
        double fx = u * cells;
        double fy = v * cells;
        int cx = (int)Math.Floor(fx);
        int cy = (int)Math.Floor(fy);
        f1 = 99.0; f2 = 99.0;
        for (int dy = -1; dy <= 1; dy++) {
            for (int dx = -1; dx <= 1; dx++) {
                int nx = cx + dx;
                int ny = cy + dy;
                double px = nx + 0.15 + 0.70 * Hash2(nx, ny, cells, seed);
                double py = ny + 0.15 + 0.70 * Hash2(nx, ny, cells, seed + 17);
                double d = Math.Sqrt((fx - px) * (fx - px) + (fy - py) * (fy - py));
                if (d < f1) { f2 = f1; f1 = d; }
                else if (d < f2) { f2 = d; }
            }
        }
    }

    private static void SaveOpaque(string path, int size, Func<double, double, int[]> fn) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb)) {
            var data = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[size * size * 4];
            for (int y = 0; y < size; y++) {
                double v = (double)y / size;
                for (int x = 0; x < size; x++) {
                    double u = (double)x / size;
                    int[] rgb = fn(u, v);
                    int idx = (y * size + x) * 4;
                    buf[idx + 0] = (byte)Clamp(rgb[2]);
                    buf[idx + 1] = (byte)Clamp(rgb[1]);
                    buf[idx + 2] = (byte)Clamp(rgb[0]);
                    buf[idx + 3] = (byte)((x == 0 && y == 0) ? 254 : 255);
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    private static void SaveAlpha(string path, int size, Func<double, double, double, double, int[]> fn) {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using (var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb)) {
            var data = bmp.LockBits(new Rectangle(0, 0, size, size), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[size * size * 4];
            double half = (size - 1) * 0.5;
            for (int y = 0; y < size; y++) {
                double ny = (y - half) / half;
                for (int x = 0; x < size; x++) {
                    double nx = (x - half) / half;
                    double r = Math.Sqrt(nx * nx + ny * ny);
                    double ang = Math.Atan2(ny, nx);
                    int[] rgba = fn(nx, ny, r, ang);
                    int a = Clamp(rgba[3]);
                    if (a < 18) { rgba = new[] { 0, 0, 0, 0 }; a = 0; }
                    int idx = (y * size + x) * 4;
                    buf[idx + 0] = (byte)Clamp(rgba[2]);
                    buf[idx + 1] = (byte)Clamp(rgba[1]);
                    buf[idx + 2] = (byte)Clamp(rgba[0]);
                    buf[idx + 3] = (byte)a;
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    public static void BuildAll(string texRoot) {
        // 1. World Map Biome Texture: Bleached Pearlescent Mineral Hive with Cyan Nutrient Veins & Slate Fissures
        SaveOpaque(Path.Combine(texRoot, @"World\Biomes\INH_Biome_ReductionHive.png"), 512, (u, v) => {
            double n1 = Fbm(u, v, 6, 101);
            double n2 = Fbm(u + 0.13 * n1, v - 0.11 * n1, 10, 207);
            double f1, f2;
            Worley(u, v, 7, 311, out f1, out f2);
            double edge = Math.Exp(-Math.Pow((f2 - f1) / 0.085, 2.0));
            double fine1, fine2;
            Worley(u, v, 16, 419, out fine1, out fine2);
            double crack = Math.Exp(-Math.Pow((fine2 - fine1) / 0.055, 2.0));

            // Base: bleached alabaster-slate pearlescent membrane
            double r = 178.0 + 44.0 * n2 - 38.0 * crack;
            double g = 192.0 + 42.0 * n2 - 26.0 * crack;
            double b = 204.0 + 38.0 * n2 - 14.0 * crack;

            // Luminous cyan-teal nutrient veins along major cell seams
            double vein = edge * (0.55 + 0.45 * n1);
            r = r * (1.0 - vein * 0.65) + 72.0 * vein;
            g = g * (1.0 - vein * 0.25) + 236.0 * vein * 0.65;
            b = b * (1.0 - vein * 0.15) + 232.0 * vein * 0.70;

            // Subtle deep crimson-violet mineral pockets in cell cores
            double pocket = Math.Max(0.0, 1.0 - f1 * 2.4) * (n1 > 0.56 ? (n1 - 0.56) * 2.2 : 0.0);
            r += 58.0 * pocket;
            g -= 36.0 * pocket;
            b += 28.0 * pocket;
            return new[] { Clamp(r), Clamp(g), Clamp(b) };
        });

        // 2. Tactical Battle Map Ground: Bleached Bio-Mineral Membrane Floor (512x512 seamless)
        SaveOpaque(Path.Combine(texRoot, @"Terrain\Surfaces\INH_HiveMembrane.png"), 512, (u, v) => {
            double n1 = Fbm(u, v, 8, 503);
            double n2 = Fbm(u + 0.08 * n1, v + 0.08 * n1, 16, 613);
            double f1, f2;
            Worley(u, v, 9, 709, out f1, out f2);
            double seam = Math.Exp(-Math.Pow((f2 - f1) / 0.07, 2.0));
            double r = 186.0 + 34.0 * n2 - 22.0 * seam;
            double g = 198.0 + 32.0 * n2 + 12.0 * seam;
            double b = 204.0 + 28.0 * n2 + 18.0 * seam;
            double glow = seam * (0.45 + 0.55 * n1);
            r = r * (1.0 - glow * 0.45) + 64.0 * glow * 0.45;
            g = Math.Min(245.0, g + 34.0 * glow);
            b = Math.Min(248.0, b + 38.0 * glow);
            return new[] { Clamp(r), Clamp(g), Clamp(b) };
        });

        // 3. Tactical Battle Map Crust: Calcified Slate Mineral Strata (512x512 seamless)
        SaveOpaque(Path.Combine(texRoot, @"Terrain\Surfaces\INH_HiveMineralCrust.png"), 512, (u, v) => {
            double n1 = Fbm(u, v, 6, 811);
            double n2 = Fbm(u, v, 14, 907);
            double f1, f2;
            Worley(u, v, 11, 1013, out f1, out f2);
            double seam = Math.Exp(-Math.Pow((f2 - f1) / 0.06, 2.0));
            double r = 74.0 + 38.0 * n1 + 18.0 * n2 - 18.0 * seam;
            double g = 92.0 + 42.0 * n1 + 16.0 * n2 + 52.0 * seam;
            double b = 108.0 + 44.0 * n1 + 14.0 * n2 + 64.0 * seam;
            return new[] { Clamp(r), Clamp(g), Clamp(b) };
        });

        // 4. Sleek World Map Crystal Node Icons (NO text, NO square borders!)
        // Inner Guard (r=1): Faceted Crimson-Ruby Sovereign Crystal Diamond
        SaveAlpha(Path.Combine(texRoot, @"Inheritance\UI\INH_HiveNode_Inner.png"), 128, (nx, ny, r, ang) => {
            double d = Math.Abs(nx) + Math.Abs(ny); // diamond metric
            if (d > 0.94) return new[] { 0, 0, 0, 0 };
            double halo = Math.Exp(-Math.Pow((d - 0.72) / 0.15, 2.0)) * 0.55;
            if (d > 0.72) return new[] { 255, 65, 130, Clamp(halo * 220.0) };
            bool outline = d > 0.62;
            if (outline) return new[] { 40, 14, 28, 255 };
            double core = Math.Max(0.0, 1.0 - d / 0.62);
            double facet = (nx * ny > 0 ? 1.08 : 0.92);
            double rr = Math.Min(255.0, (220.0 + 35.0 * core) * facet);
            double gg = Math.Min(255.0, (38.0 + 185.0 * Math.Pow(core, 1.8)) * facet);
            double bb = Math.Min(255.0, (105.0 + 145.0 * Math.Pow(core, 1.4)) * facet);
            return new[] { Clamp(rr), Clamp(gg), Clamp(bb), 255 };
        });

        // Barrier Ring (r=2): Faceted Amethyst-Cyan Hex Crystal Node
        SaveAlpha(Path.Combine(texRoot, @"Inheritance\UI\INH_HiveNode_Mid.png"), 128, (nx, ny, r, ang) => {
            double sector = Math.Abs(((ang + Math.PI) % (Math.PI / 3.0)) - (Math.PI / 6.0));
            double hr = r * Math.Cos(sector) / Math.Cos(Math.PI / 6.0);
            if (hr > 0.92) return new[] { 0, 0, 0, 0 };
            double halo = Math.Exp(-Math.Pow((hr - 0.68) / 0.15, 2.0)) * 0.45;
            if (hr > 0.68) return new[] { 170, 95, 255, Clamp(halo * 200.0) };
            if (hr > 0.58) return new[] { 28, 22, 48, 255 };
            double core = Math.Max(0.0, 1.0 - hr / 0.58);
            double rr = 148.0 + 95.0 * Math.Pow(core, 1.6);
            double gg = 82.0 + 168.0 * Math.Pow(core, 1.5);
            double bb = 235.0 + 20.0 * core;
            return new[] { Clamp(rr), Clamp(gg), Clamp(bb), 255 };
        });

        // Outer Patrol (r=3): Subtle Luminous Cyan-Teal Bio-Spore Orb
        SaveAlpha(Path.Combine(texRoot, @"Inheritance\UI\INH_HiveNode_Outer.png"), 128, (nx, ny, r, ang) => {
            if (r > 0.88) return new[] { 0, 0, 0, 0 };
            double halo = Math.Exp(-Math.Pow((r - 0.56) / 0.16, 2.0)) * 0.42;
            if (r > 0.56) return new[] { 85, 230, 225, Clamp(halo * 190.0) };
            if (r > 0.46) return new[] { 20, 44, 54, 245 };
            double core = Math.Max(0.0, 1.0 - r / 0.46);
            return new[] { Clamp(85.0 + 155.0 * core), Clamp(215.0 + 40.0 * core), Clamp(222.0 + 33.0 * core), 245 };
        });

        // 5. Dedicated RimWorld 4x4 Linked Carapace Wall Atlas (512x512, 16 cells of 128x128)
        // Bitmask per cell index 0..15: bit0=North, bit1=East, bit2=South, bit3=West
        string wallPath = Path.Combine(texRoot, @"Things\Building\Linked\INH_HiveWall_Atlas.png");
        Directory.CreateDirectory(Path.GetDirectoryName(wallPath));
        using (var bmp = new Bitmap(512, 512, PixelFormat.Format32bppArgb)) {
            var data = bmp.LockBits(new Rectangle(0, 0, 512, 512), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            byte[] buf = new byte[512 * 512 * 4];
            for (int mask = 0; mask < 16; mask++) {
                bool connN = (mask & 1) != 0;
                bool connE = (mask & 2) != 0;
                bool connS = (mask & 4) != 0;
                bool connW = (mask & 8) != 0;
                int col = mask % 4;
                int row = mask / 4;
                // RimWorld atlas row 0 is at bottom of texture in UV space (row 0 => top-down y row 3)
                int py0 = (3 - row) * 128;
                int px0 = col * 128;
                for (int ly = 0; ly < 128; ly++) {
                    double v = ly / 127.0; // 0=top(North), 1=bottom(South)
                    for (int lx = 0; lx < 128; lx++) {
                        double u = lx / 127.0; // 0=left(West), 1=right(East)
                        double gu = (px0 + lx) / 512.0;
                        double gv = (py0 + ly) / 512.0;

                        // Distance to exposed edges (unconnected sides get crisp organic beveled margins)
                        double n1 = Fbm(gu, gv, 8, 1301);
                        double jitter = (n1 - 0.5) * 0.06;
                        double dN = connN ? 1.0 : (v + jitter);
                        double dS = connS ? 1.0 : ((1.0 - v) + jitter);
                        double dW = connW ? 1.0 : (u + jitter);
                        double dE = connE ? 1.0 : ((1.0 - u) + jitter);
                        double minD = Math.Min(Math.Min(dN, dS), Math.Min(dW, dE));

                        int rr = 0, gg = 0, bb = 0, aa = 0;
                        if (minD >= 0.07) {
                            double f1, f2;
                            Worley(gu * 2.0, gv * 2.0, 6, 1409, out f1, out f2);
                            double vein = Math.Exp(-Math.Pow((f2 - f1) / 0.075, 2.0));
                            double shade = 0.72 + 0.36 * n1;
                            // Dark layered obsidian-slate mineral carapace body
                            double rC = 44.0 * shade + 18.0 * (1.0 - f1);
                            double gC = 60.0 * shade + 24.0 * (1.0 - f1);
                            double bC = 78.0 * shade + 30.0 * (1.0 - f1);

                            // South exposed cliff face (rich darker bevel with glowing mineral strata)
                            if (!connS && dS < 0.28) {
                                double cliff = 1.0 - dS / 0.28;
                                rC *= (1.0 - 0.35 * cliff);
                                gC *= (1.0 - 0.28 * cliff);
                                bC *= (1.0 - 0.18 * cliff);
                            }
                            // North/West exposed crystalline ridge highlight
                            if ((!connN && dN < 0.20) || (!connW && dW < 0.18)) {
                                double rim = Math.Max(!connN ? Math.Max(0.0, 1.0 - dN / 0.20) : 0.0, !connW ? Math.Max(0.0, 1.0 - dW / 0.18) : 0.0);
                                rC += 52.0 * rim;
                                gC += 78.0 * rim;
                                bC += 88.0 * rim;
                            }
                            // Glowing cyan nutrient veins + subtle crimson sovereign core flecks
                            double cyanGlow = vein * (0.50 + 0.50 * n1);
                            rC = rC * (1.0 - cyanGlow * 0.55) + 52.0 * cyanGlow;
                            gC = Math.Min(248.0, gC + 165.0 * cyanGlow);
                            bC = Math.Min(255.0, bC + 180.0 * cyanGlow);

                            if (f1 < 0.22 && n1 > 0.62) {
                                double crim = (0.22 - f1) / 0.22 * (n1 - 0.62) * 2.4;
                                rC = Math.Min(245.0, rC + 185.0 * crim);
                                gC = Math.Max(20.0, gC - 25.0 * crim);
                                bC = Math.Min(220.0, bC + 95.0 * crim);
                            }

                            // Crisp dark ink outer outline
                            if (minD < 0.115) {
                                rC *= 0.32; gC *= 0.36; bC *= 0.42;
                            }
                            rr = Clamp(rC); gg = Clamp(gC); bb = Clamp(bC); aa = 255;
                        }
                        int idx = ((py0 + ly) * 512 + (px0 + lx)) * 4;
                        buf[idx + 0] = (byte)bb;
                        buf[idx + 1] = (byte)gg;
                        buf[idx + 2] = (byte)rr;
                        buf[idx + 3] = (byte)aa;
                    }
                }
            }
            Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            bmp.UnlockBits(data);
            bmp.Save(wallPath, ImageFormat.Png);
        }

        // 6. Dedicated Hive Flora: Glowing Pearlescent-Cyan Crystal Spires (256x256)
        SaveAlpha(Path.Combine(texRoot, @"Things\Plant\INH_HiveCrystalSpire.png"), 256, (nx, ny, r, ang) => {
            // 3 angled faceted crystal shards sprouting from a dark mineral base around y=+0.55
            double[,] shards = new double[,] {
                {  0.00,  0.52,  0.00, 1.05, 0.20 }, // tall central spire
                { -0.22,  0.54, -0.34, 0.72, 0.16 }, // left angled spire
                {  0.22,  0.54,  0.32, 0.68, 0.15 }  // right angled spire
            };
            double bestVal = 0.0;
            bool isOutline = false;
            double bestCore = 0.0;
            double bestHeight = 0.0;
            for (int s = 0; s < 3; s++) {
                double bx = shards[s, 0], by = shards[s, 1], rot = shards[s, 2], len = shards[s, 3], halfW = shards[s, 4];
                double dx = nx - bx;
                double dy = by - ny; // upward positive
                double cs = Math.Cos(rot), sn = Math.Sin(rot);
                double lx = dx * cs - dy * sn;
                double ly = dx * sn + dy * cs;
                if (ly < -0.05 || ly > len) continue;
                double t = Math.Max(0.0, ly / len);
                double w = halfW * (t < 0.72 ? (0.65 + 0.35 * (t / 0.72)) : Math.Max(0.0, (1.0 - t) / 0.28));
                double ax = Math.Abs(lx);
                if (ax <= w) {
                    double core = 1.0 - ax / Math.Max(0.001, w);
                    bool outl = (ax > w - 0.032) || (ly < 0.02);
                    if (1.0 > bestVal) {
                        bestVal = 1.0;
                        isOutline = outl;
                        bestCore = core;
                        bestHeight = t;
                    }
                }
            }
            // Small dark mineral pedestal at base
            double baseD = Math.Sqrt(nx * nx / 0.22 + Math.Pow((ny - 0.56) / 0.18, 2.0));
            if (bestVal > 0.5) {
                if (isOutline) return new[] { 26, 46, 58, 255 };
                double tip = Math.Pow(bestHeight, 1.3);
                double rr = 125.0 + 115.0 * bestCore * tip + (bestHeight > 0.7 ? 55.0 * (bestHeight - 0.7) / 0.3 : 0.0);
                double gg = 215.0 + 40.0 * bestCore;
                double bb = 232.0 + 23.0 * bestCore;
                return new[] { Clamp(rr), Clamp(gg), Clamp(bb), 255 };
            }
            if (baseD < 1.0) {
                if (baseD > 0.82) return new[] { 24, 34, 42, 255 };
                return new[] { 58, 76, 92, 255 };
            }
            // Subtle cyan aura around crystal tips
            double auraD = Math.Sqrt(nx * nx + Math.Pow(ny + 0.05, 2.0));
            if (auraD < 0.75) {
                double g = 0.28 * Math.Exp(-auraD * auraD * 4.5);
                if (g > 0.08) return new[] { 95, 240, 245, Clamp(g * 220.0) };
            }
            return new[] { 0, 0, 0, 0 };
        });
    }
}
'@
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
[HiveBiomeTexGen]::BuildAll('C:\Inheritance\Art\Processed\Textures')
Write-Output 'HIVE_BIOME_TEX_OK count=6'
