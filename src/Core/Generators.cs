using System;

namespace BlockIslandRace.Core
{
    /// <summary>参考图：丛林岛 + 沙滩 + 瀑布 + 洞口。+Z 面朝赛道。</summary>
    public static class IslandGen
    {
        /// <summary>海平面所在的体素层（这一层的底面 = 海面）。</summary>
        public const int Sea = 3;
        public const int Width = 48;

        public static Grid Make(int seed, int maxTop)
        {
            int W = Width, D = Width;
            int H = Math.Max(Sea + 12, Math.Min(64, maxTop + 1));
            var g = new Grid(W, H, D);

            float cx = W / 2f, cz = D / 2f;
            float R = 20f + Rng.F(1, 2, 3, seed) * 5f;
            float peak = Math.Min(14f + Rng.F(4, 5, 6, seed) * 10f, maxTop - Sea - 9f);
            if (peak < 4f) peak = 4f;
            float px = cx + (Rng.F(7, 8, 9, seed) - 0.5f) * 8f;
            float pz = cz - 4f;

            var hm = new int[W, D];
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    float dx = x - cx, dz = z - cz;
                    double ang = Math.Atan2(dz, dx);
                    float rr = R * (0.8f + 0.4f * Rng.Fbm2((float)Math.Cos(ang) * 1.7f + 10f, (float)Math.Sin(ang) * 1.7f + 10f, seed + 11));
                    float d = (float)Math.Sqrt(dx * dx + dz * dz) / rr;
                    float dp = (float)Math.Sqrt((x - px) * (x - px) + (z - pz) * (z - pz)) / (rr * 1.05f);
                    float m = Math.Max(0f, 1f - dp);
                    m = m * m * (3f - 2f * m);
                    float shore = Math.Max(0f, 1f - d);
                    float h = Sea - 2.5f + Math.Min(1f, shore * 3f) * 4f
                              + peak * (float)Math.Pow(m, 1.2f) * (float)Math.Pow(shore, 0.3f)
                              + (Rng.Fbm2(x * 0.13f, z * 0.13f, seed + 23) - 0.5f) * 6f * shore;
                    hm[x, z] = (int)Math.Floor(h);
                }

            // 地形填充
            for (int z = 0; z < D; z++)
                for (int x = 0; x < W; x++)
                {
                    int h = Math.Min(hm[x, z], H - 1);
                    if (h < Sea - 2) continue;
                    bool gully = Rng.Fbm2(x * 0.2f, z * 0.2f, seed + 31) > 0.66f && h <= Sea + 10;
                    for (int y = Sea - 2; y <= h; y++)
                    {
                        int depth = h - y;
                        Block b;
                        if (h <= Sea + 1) b = depth < 3 ? Block.Sand : Block.Stone;
                        else if (gully && depth < 2) b = Block.Sand;
                        else if (depth == 0) b = Block.Grass;
                        else if (depth <= 2) b = Block.Dirt;
                        else b = Rng.F(x, y, z, seed + 41) < 0.03f ? Block.CoalOre : Block.Stone;
                        g.Set(x, y, z, b);
                    }
                }

            Waterfall(g, hm, seed, (int)px, (int)pz);
            Cave(g, hm, seed, (int)cx, D);
            Trees(g, hm, seed, maxTop, cx, cz, R);
            return g;
        }

        private static void Waterfall(Grid g, int[,] hm, int seed, int px, int pz)
        {
            int x = px + 2;
            int z = pz + 3;
            for (int step = 0; step < 60 && z < g.D; step++, z++)
            {
                if (step % 5 == 4) x += Rng.F(step, 0, 1, seed) < 0.5f ? -1 : 1;
                if (x < 1 || x >= g.W - 3) break;
                int top = hm[x, z];
                if (top <= Sea) break;
                for (int w = 0; w < 3; w++)
                {
                    int h = Math.Min(hm[x + w, z], g.H - 1);
                    if (h <= Sea) continue;
                    g.Set(x + w, h, z, Block.Water);
                    for (int y = h + 1; y < g.H; y++) g.Set(x + w, y, z, Block.Air);
                }
            }
            // 瀑布下方的浅滩
            for (int dz = -2; dz <= 2; dz++)
                for (int dx = -2; dx <= 3; dx++)
                {
                    int xx = x + dx, zz = z + dz;
                    if (!g.In(xx, Sea, zz)) continue;
                    int h = hm[xx, zz];
                    if (h >= Sea - 1 && h <= Sea + 1) g.Set(xx, h, zz, Block.Sand);
                }
        }

        private static void Cave(Grid g, int[,] hm, int seed, int cx, int D)
        {
            int x = cx - 7 + (int)(Rng.F(3, 3, 3, seed) * 4f);
            int z = D - 1;
            while (z > 0 && hm[x, z] < Sea + 4) z--;
            for (int k = 0; k < 8; k++, z--)
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = 0; dy <= 2; dy++)
                    {
                        int y = Sea + dy;
                        if (dy == 2 && Math.Abs(dx) == 1) continue;
                        if (g.In(x + dx, y, z) && y < hm[x + dx, z]) g.Set(x + dx, y, z, Block.Air);
                    }
        }

        private static void Trees(Grid g, int[,] hm, int seed, int maxTop, float cx, float cz, float R)
        {
            const int cell = 3;
            for (int gz = 0; gz < g.D / cell; gz++)
                for (int gx = 0; gx < g.W / cell; gx++)
                {
                    int x = gx * cell + (int)(Rng.F(gx, gz, 1, seed) * cell);
                    int z = gz * cell + (int)(Rng.F(gx, gz, 2, seed) * cell);
                    if (x < 3 || z < 3 || x > g.W - 4 || z > g.D - 4) continue;
                    int h = hm[x, z];
                    if (h <= Sea + 1 || h >= g.H - 2) continue;
                    if (g.Get(x, h, z) != Block.Grass) continue;
                    float roll = Rng.F(gx, gz, 3, seed);
                    if (roll < 0.8f)
                    {
                        bool big = Rng.F(gx, gz, 4, seed) < 0.18f;
                        int th = big ? 9 + (int)(Rng.F(gx, gz, 5, seed) * 5) : 4 + (int)(Rng.F(gx, gz, 5, seed) * 4);
                        int r = big ? 4 : 2 + (Rng.F(gx, gz, 6, seed) < 0.4f ? 1 : 0);
                        if (h + th + r > maxTop) { th = maxTop - h - r; big = false; }
                        if (th < 3) continue;
                        Tree(g, x, h + 1, z, th, r, big, seed + gx * 31 + gz * 17);
                    }
                    else if (roll < 0.93f)
                    {
                        g.SetIfAir(x, h + 1, z, Block.Leaves);
                        if (Rng.F(gx, gz, 7, seed) < 0.5f) g.SetIfAir(x + 1, h + 1, z, Block.Leaves);
                        if (Rng.F(gx, gz, 8, seed) < 0.3f) g.SetIfAir(x, h + 2, z, Block.Leaves);
                    }
                }
        }

        private static void Tree(Grid g, int x, int y, int z, int th, int r, bool big, int seed)
        {
            int span = big ? 2 : 1;
            for (int k = 0; k < th; k++)
                for (int a = 0; a < span; a++)
                    for (int b = 0; b < span; b++)
                        g.Set(x + a, y + k, z + b, Block.Log);

            float ccx = x + (span - 1) * 0.5f, ccz = z + (span - 1) * 0.5f;
            int top = y + th;
            float ry = Math.Max(1.5f, r * 0.6f);
            for (int dy = -2; dy <= (int)ry + 1; dy++)
                for (int dz = -r - 1; dz <= r + 1; dz++)
                    for (int dx = -r - 1; dx <= r + 1; dx++)
                    {
                        float fx = (x + dx) - ccx, fz = (z + dz) - ccz;
                        float e = (fx * fx + fz * fz) / (r * r) + (dy * dy) / (ry * ry);
                        if (e > 1f + (Rng.F(dx, dy, dz, seed) - 0.5f) * 0.45f) continue;
                        int lx = x + dx, ly = top + dy - 1, lz = z + dz;
                        g.SetIfAir(lx, ly, lz, Block.Leaves);
                    }

            // 藤蔓：树冠外沿往下垂
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Abs(dx) < r && Math.Abs(dz) < r) continue;
                    if (Rng.F(dx, 77, dz, seed) > 0.3f) continue;
                    int lx = x + dx, lz = z + dz;
                    int ly = top - 2;
                    while (ly > 0 && g.Get(lx, ly, lz) != Block.Leaves && ly > top - 5) ly--;
                    if (g.Get(lx, ly, lz) != Block.Leaves) continue;
                    int len = 1 + (int)(Rng.F(dx, 78, dz, seed) * 4);
                    for (int k = 1; k <= len; k++)
                    {
                        if (g.Get(lx, ly - k, lz) != Block.Air) break;
                        g.Set(lx, ly - k, lz, Block.Vine);
                    }
                }
        }
    }

    /// <summary>挂在赛段下面的浮空岛块：顶层草方块，往下泥土、石头，越往中间越深。</summary>
    public static class ChunkGen
    {
        public static Grid Make(int nx, int nz, int maxDepth, int seed)
        {
            var g = new Grid(nx, maxDepth, nz);
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int e = Math.Min(Math.Min(x, nx - 1 - x), Math.Min(z, nz - 1 - z));
                    float depth = 1f + e * 1.35f + (Rng.F(x, 0, z, seed) - 0.5f) * 2.2f
                                  + (Rng.Fbm2(x * 0.3f, z * 0.3f, seed + 5) - 0.5f) * 3f;
                    int dd = Math.Max(1, Math.Min(maxDepth, (int)Math.Round(depth)));
                    for (int k = 0; k < dd; k++)
                    {
                        int y = maxDepth - 1 - k;
                        Block b;
                        if (k == 0) b = Block.Grass;
                        else if (k <= 2) b = Block.Dirt;
                        else
                        {
                            float f = Rng.F(x, y, z, seed + 9);
                            b = f < 0.05f ? Block.CoalOre : f < 0.12f ? Block.Gravel : Block.Stone;
                        }
                        g.Set(x, y, z, b);
                    }
                }
            return g;
        }
    }

    /// <summary>我的世界风格的云层：一大片扁平方块。</summary>
    public static class CloudGen
    {
        public static Grid Make(int n, int seed)
        {
            var g = new Grid(n, 1, n);
            for (int z = 0; z < n; z++)
                for (int x = 0; x < n; x++)
                    if (Rng.Fbm2(x * 0.11f, z * 0.11f, seed, 2) > 0.6f) g.Set(x, 0, z, Block.Cloud);
            return g;
        }
    }

    /// <summary>箱子和床（单位：方块）。箱子正面 +Z；床沿 +Z 方向，长 2 格，枕头在 +Z 端。</summary>
    public static class Props
    {
        public static MeshData Chest()
        {
            var md = new MeshData();
            const float a = 0.0625f, b = 0.9375f;
            md.Box(new V3(a, 0f, a), new V3(b, 0.875f, b),
                new[] { Tex.ChestSide, Tex.ChestSide, Tex.ChestTop, Tex.Planks, Tex.ChestFront, Tex.ChestSide });
            return md;
        }

        public static MeshData Bed()
        {
            var md = new MeshData();
            float legH = 0.1875f, top = 0.5625f;
            md.Box(new V3(0f, legH, 0f), new V3(1f, top, 1.45f),
                new[] { Tex.BedSide, Tex.BedSide, Tex.BedRed, Tex.Planks, Tex.BedSide, Tex.BedSide });
            md.Box(new V3(0f, legH, 1.45f), new V3(1f, top, 2f),
                new[] { Tex.BedSide, Tex.BedSide, Tex.Wool, Tex.Planks, Tex.BedSide, Tex.Wool });
            float l = 0.1875f;
            foreach (var p in new[] { new V3(0, 0, 0), new V3(1 - l, 0, 0), new V3(0, 0, 2 - l), new V3(1 - l, 0, 2 - l) })
                md.Box(p, new V3(p.x + l, legH, p.z + l), MeshData.All(Tex.Planks));
            return md;
        }

        /// <summary>
        /// ArenaKeepRacing 的跑酷块（Unity 单位立方体，-0.5..0.5）换成草方块：
        /// 顶面草、侧面最上一格草边、下面泥土。size = 世界尺寸。
        /// </summary>
        public static MeshData GrassBox(V3 size, float block)
        {
            var md = new MeshData();
            float sx = Math.Max(size.x, 0.01f), sy = Math.Max(size.y, 0.01f), sz = Math.Max(size.z, 0.01f);
            float strip = Math.Min(block, sy);
            float split = 0.5f - strip / sy; // 局部坐标里的分界线
            float ux = sx / block, uz = sz / block;
            float vTop0 = 1f - strip / block, lowV = (sy - strip) / block;

            // 顶 / 底
            md.Quad(new V3(-.5f, .5f, -.5f), new V3(-.5f, .5f, .5f), new V3(.5f, .5f, .5f), new V3(.5f, .5f, -.5f),
                new V2(0, 0), new V2(0, uz), new V2(ux, uz), new V2(ux, 0), Tex.GrassTop, new V3(0, 1, 0));
            md.Quad(new V3(-.5f, -.5f, .5f), new V3(-.5f, -.5f, -.5f), new V3(.5f, -.5f, -.5f), new V3(.5f, -.5f, .5f),
                new V2(0, uz), new V2(0, 0), new V2(ux, 0), new V2(ux, uz), Tex.Dirt, new V3(0, -1, 0));

            // 四个侧面：(起点 x,z)、(终点 x,z)、法线、宽度
            var sides = new[]
            {
                (new V3(.5f, 0, -.5f), new V3(.5f, 0, .5f), new V3(1, 0, 0), uz),
                (new V3(-.5f, 0, .5f), new V3(-.5f, 0, -.5f), new V3(-1, 0, 0), uz),
                (new V3(.5f, 0, .5f), new V3(-.5f, 0, .5f), new V3(0, 0, 1), ux),
                (new V3(-.5f, 0, -.5f), new V3(.5f, 0, -.5f), new V3(0, 0, -1), ux),
            };
            foreach (var (p0, p1, n, w) in sides)
            {
                md.Quad(new V3(p0.x, split, p0.z), new V3(p0.x, .5f, p0.z), new V3(p1.x, .5f, p1.z), new V3(p1.x, split, p1.z),
                    new V2(0, vTop0), new V2(0, 1), new V2(w, 1), new V2(w, vTop0), Tex.GrassSide, n);
                if (lowV > 0.001f)
                    md.Quad(new V3(p0.x, -.5f, p0.z), new V3(p0.x, split, p0.z), new V3(p1.x, split, p1.z), new V3(p1.x, -.5f, p1.z),
                        new V2(0, 0), new V2(0, lowV), new V2(w, lowV), new V2(w, 0), Tex.Dirt, n);
            }
            return md;
        }
    }
}
