using System;

namespace BlockIslandRace.Core
{
    /// <summary>
    /// 程序化 16x16 像素贴图（我的世界风格）。返回 RGBA，第 0 行在最上面。
    /// </summary>
    public static class PixelArt
    {
        public const int Size = 16;

        private struct C
        {
            public byte r, g, b, a;
            public C(int r, int g, int b, int a = 255) { this.r = (byte)r; this.g = (byte)g; this.b = (byte)b; this.a = (byte)a; }
            public C Shade(float k) => new C(Clamp(r * k), Clamp(g * k), Clamp(b * k), a);
            private static int Clamp(float v) => v < 0 ? 0 : v > 255 ? 255 : (int)v;
        }

        private static readonly C[] GrassPal = { new C(66, 118, 40), new C(80, 138, 47), new C(94, 154, 55), new C(108, 168, 63), new C(122, 180, 72) };
        private static readonly C[] DirtPal = { new C(104, 73, 50), new C(121, 85, 58), new C(134, 96, 67), new C(150, 108, 75), new C(160, 120, 88) };
        private static readonly C[] StonePal = { new C(100, 100, 100), new C(112, 112, 112), new C(125, 125, 125), new C(138, 138, 138) };
        private static readonly C[] SandPal = { new C(212, 202, 158), new C(222, 213, 170), new C(232, 224, 182), new C(240, 233, 196) };
        private static readonly C[] LeafPal = { new C(36, 84, 24), new C(50, 108, 30), new C(62, 128, 36), new C(76, 146, 44), new C(92, 162, 52) };
        private static readonly C[] WaterPal = { new C(40, 84, 170), new C(47, 95, 188), new C(56, 108, 205), new C(66, 120, 214) };
        private static readonly C[] WoolPal = { new C(218, 221, 222), new C(228, 231, 232), new C(236, 238, 239), new C(244, 245, 245) };
        private static readonly C[] RedPal = { new C(134, 30, 26), new C(150, 35, 30), new C(163, 40, 34), new C(178, 48, 40) };
        private static readonly C[] ChestPal = { new C(150, 100, 36), new C(165, 113, 43), new C(178, 125, 50), new C(190, 138, 58) };
        private static readonly C[] PlankPal = { new C(150, 118, 68), new C(160, 128, 76), new C(170, 137, 83), new C(180, 146, 90) };

        public static byte[] Make(Tex t)
        {
            var p = new C[Size, Size];
            int s = 1000 + (int)t * 37;
            switch (t)
            {
                case Tex.GrassTop: Noise(p, GrassPal, s, 0.45f); break;
                case Tex.Dirt: Dirt(p, s); break;
                case Tex.GrassSide: GrassSide(p, s); break;
                case Tex.Stone: Stone(p, s); break;
                case Tex.Sand: Noise(p, SandPal, s, 0.3f); break;
                case Tex.Gravel: Gravel(p, s); break;
                case Tex.LogSide: LogSide(p, s); break;
                case Tex.LogTop: LogTop(p, s); break;
                case Tex.Leaves: Leaves(p, s, 1f); break;
                case Tex.Vine: Leaves(p, s, 0.78f); break;
                case Tex.Water: Water(p, s); break;
                case Tex.WaterFlow: WaterFlow(p, s); break;
                case Tex.Cobble: Cobble(p, s); break;
                case Tex.Planks: Planks(p, s, PlankPal, new C(112, 86, 50)); break;
                case Tex.CoalOre: Stone(p, s); Ore(p, s, new C(36, 36, 36), new C(58, 58, 58)); break;
                case Tex.Cloud: Noise(p, new[] { new C(236, 240, 244), new C(242, 245, 248), new C(248, 250, 252) }, s, 0f); break;
                case Tex.ChestFront: Chest(p, s, true, false); break;
                case Tex.ChestSide: Chest(p, s, false, false); break;
                case Tex.ChestTop: Chest(p, s, false, true); break;
                case Tex.BedRed: Noise(p, RedPal, s, 0.3f); break;
                case Tex.Wool: Noise(p, WoolPal, s, 0.3f); break;
                case Tex.BedSide: BedSide(p, s); break;
                default: Noise(p, StonePal, s, 0f); break;
            }

            var bytes = new byte[Size * Size * 4];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int i = (y * Size + x) * 4;
                    var c = p[x, y];
                    bytes[i] = c.r; bytes[i + 1] = c.g; bytes[i + 2] = c.b; bytes[i + 3] = c.a;
                }
            return bytes;
        }

        private static C Pick(C[] pal, float v)
        {
            int i = (int)(v * pal.Length);
            if (i < 0) i = 0;
            if (i >= pal.Length) i = pal.Length - 1;
            return pal[i];
        }

        /// <summary>块状噪声：cluster 越大，色块越成团。</summary>
        private static void Noise(C[,] p, C[] pal, int s, float cluster)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = Rng.F(x, y, 0, s) * (1f - cluster) + Rng.F(x / 2, y / 2, 1, s) * cluster;
                    p[x, y] = Pick(pal, v);
                }
        }

        private static void Dirt(C[,] p, int s)
        {
            Noise(p, DirtPal, s, 0.35f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float f = Rng.F(x, y, 9, s);
                    if (f > 0.95f) p[x, y] = new C(118, 112, 104);
                    else if (f < 0.05f) p[x, y] = new C(88, 60, 41);
                }
        }

        private static void GrassSide(C[,] p, int s)
        {
            Dirt(p, s);
            for (int x = 0; x < Size; x++)
            {
                int depth = 3;
                if (Rng.F(x, 0, 7, s) > 0.45f) depth++;
                if (Rng.F(x, 0, 8, s) > 0.78f) depth += 2;
                for (int y = 0; y < depth; y++)
                {
                    var c = Pick(GrassPal, Rng.F(x, y, 3, s));
                    if (y == depth - 1) c = c.Shade(0.82f);
                    p[x, y] = c;
                }
            }
        }

        private static void Stone(C[,] p, int s)
        {
            Noise(p, StonePal, s, 0.4f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (Rng.F(x / 3, y, 4, s) > 0.86f) p[x, y] = p[x, y].Shade(0.85f);
                    if (Rng.F(x, y, 5, s) > 0.96f) p[x, y] = new C(150, 150, 150);
                }
        }

        private static void Gravel(C[,] p, int s)
        {
            var pal = new[] { new C(96, 90, 88), new C(120, 114, 110), new C(140, 132, 126), new C(110, 96, 86), new C(156, 150, 146) };
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                    p[x, y] = Pick(pal, Rng.F(x / 2 + (y % 2), y / 2, 0, s) * 0.7f + Rng.F(x, y, 1, s) * 0.3f);
        }

        private static void LogSide(C[,] p, int s)
        {
            var pal = new[] { new C(70, 54, 30), new C(86, 67, 38), new C(102, 81, 49), new C(118, 94, 57) };
            for (int x = 0; x < Size; x++)
            {
                float col = Rng.F(x, 0, 2, s);
                for (int y = 0; y < Size; y++)
                {
                    float v = col * 0.7f + Rng.F(x, y, 3, s) * 0.3f;
                    var c = Pick(pal, v);
                    if (Rng.F(x, y / 4, 6, s) > 0.88f) c = c.Shade(0.75f);
                    p[x, y] = c;
                }
            }
        }

        private static void LogTop(C[,] p, int s)
        {
            var bark = new C(86, 67, 38);
            var ringA = new C(176, 142, 88);
            var ringB = new C(150, 118, 70);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d = Math.Max(Math.Abs(x - 7.5f), Math.Abs(y - 7.5f));
                    C c;
                    if (d > 6.6f) c = bark.Shade(0.85f + Rng.F(x, y, 1, s) * 0.3f);
                    else c = ((int)d % 2 == 0 ? ringA : ringB).Shade(0.93f + Rng.F(x, y, 2, s) * 0.12f);
                    p[x, y] = c;
                }
        }

        private static void Leaves(C[,] p, int s, float k)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float v = Rng.F(x, y, 0, s) * 0.6f + Rng.F(x / 2, y / 2, 1, s) * 0.4f;
                    var c = Pick(LeafPal, v);
                    if (Rng.F(x, y, 4, s) > 0.9f) c = new C(20, 46, 14);
                    p[x, y] = c.Shade(k);
                }
        }

        private static void Water(C[,] p, int s)
        {
            Noise(p, WaterPal, s, 0.5f);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    int wave = (int)(Rng.F(x / 4, 0, 6, s) * 3f);
                    if ((y + wave) % 5 == 0 && Rng.F(x, y, 7, s) > 0.3f) p[x, y] = new C(112, 160, 230);
                }
        }

        private static void WaterFlow(C[,] p, int s)
        {
            var pal = new[] { new C(60, 112, 205), new C(78, 132, 220), new C(96, 150, 230), new C(122, 172, 238) };
            for (int x = 0; x < Size; x++)
            {
                float col = Rng.F(x, 0, 1, s);
                for (int y = 0; y < Size; y++)
                {
                    var c = Pick(pal, col * 0.6f + Rng.F(x, y / 3, 2, s) * 0.4f);
                    if (Rng.F(x, y, 3, s) > 0.93f) c = new C(222, 236, 250);
                    p[x, y] = c;
                }
            }
        }

        private static void Cobble(C[,] p, int s)
        {
            const int n = 9;
            var px = new float[n]; var py = new float[n]; var shade = new float[n];
            for (int i = 0; i < n; i++)
            {
                px[i] = Rng.F(i, 0, 1, s) * Size;
                py[i] = Rng.F(i, 1, 1, s) * Size;
                shade[i] = 0.85f + Rng.F(i, 2, 1, s) * 0.3f;
            }
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float d1 = 999, d2 = 999; int best = 0;
                    for (int i = 0; i < n; i++)
                        for (int ox = -1; ox <= 1; ox++)
                            for (int oy = -1; oy <= 1; oy++)
                            {
                                float dx = x + 0.5f - (px[i] + ox * Size), dy = y + 0.5f - (py[i] + oy * Size);
                                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                                if (d < d1) { d2 = d1; d1 = d; best = i; }
                                else if (d < d2) d2 = d;
                            }
                    if (d2 - d1 < 1.1f) p[x, y] = new C(72, 72, 72);
                    else p[x, y] = Pick(StonePal, Rng.F(x, y, 3, s)).Shade(shade[best] + (d1 < 2f ? 0.08f : 0f));
                }
        }

        private static void Planks(C[,] p, int s, C[] pal, C line)
        {
            for (int y = 0; y < Size; y++)
            {
                int board = y / 4;
                int seam = (int)(Rng.F(board, 0, 5, s) * Size);
                for (int x = 0; x < Size; x++)
                {
                    C c = Pick(pal, Rng.F(x / 3, y, 1, s) * 0.5f + Rng.F(x, y, 2, s) * 0.5f);
                    if (y % 4 == 3 || x == seam) c = line;
                    p[x, y] = c;
                }
            }
        }

        private static void Ore(C[,] p, int s, C a, C b)
        {
            for (int k = 0; k < 5; k++)
            {
                int cx = 2 + (int)(Rng.F(k, 0, 9, s) * 12), cy = 2 + (int)(Rng.F(k, 1, 9, s) * 12);
                for (int i = 0; i < 4; i++)
                {
                    int x = cx + (int)(Rng.F(k, i, 10, s) * 3) - 1, y = cy + (int)(Rng.F(k, i, 11, s) * 3) - 1;
                    if (x >= 0 && y >= 0 && x < Size && y < Size) p[x, y] = i % 2 == 0 ? a : b;
                }
            }
        }

        private static void Chest(C[,] p, int s, bool latch, bool top)
        {
            var edge = new C(58, 38, 14);
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    C c = Pick(ChestPal, Rng.F(x / 3, y, 1, s) * 0.5f + Rng.F(x, y, 2, s) * 0.5f);
                    bool border = x == 0 || y == 0 || x == Size - 1 || y == Size - 1;
                    if (border) c = edge;
                    else if (top && (x == 1 || y == 1 || x == Size - 2 || y == Size - 2)) c = c.Shade(0.8f);
                    else if (!top && y == 5) c = edge;
                    p[x, y] = c;
                }
            if (!latch) return;
            for (int y = 3; y <= 8; y++)
                for (int x = 6; x <= 9; x++)
                {
                    bool o = x == 6 || x == 9 || y == 3 || y == 8;
                    p[x, y] = o ? new C(36, 36, 36) : (y < 6 ? new C(214, 214, 220) : new C(176, 176, 184));
                }
        }

        private static void BedSide(C[,] p, int s)
        {
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    if (y < 6) p[x, y] = Pick(RedPal, Rng.F(x, y, 1, s));
                    else if (y < 10) p[x, y] = Pick(WoolPal, Rng.F(x, y, 2, s));
                    else p[x, y] = y == 10 ? new C(112, 86, 50) : Pick(PlankPal, Rng.F(x / 3, y, 3, s));
                }
        }
    }
}
