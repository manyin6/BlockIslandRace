using System;
using System.Collections.Generic;

namespace BlockIslandRace.Core
{
    /// <summary>方块种类（与 Unity 无关，方便离线预览）。</summary>
    public enum Block : byte
    {
        Air, Grass, Dirt, Stone, Sand, Log, Leaves, Water, Cobble, Planks, Gravel, CoalOre, Vine, Cloud
    }

    /// <summary>16x16 像素贴图编号。</summary>
    public enum Tex
    {
        GrassTop, GrassSide, Dirt, Stone, Sand, LogSide, LogTop, Leaves, Water, WaterFlow,
        Cobble, Planks, Gravel, CoalOre, Vine, Cloud, ChestFront, ChestSide, ChestTop,
        BedRed, BedSide, Wool, Count
    }

    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static V3 Cross(V3 a, V3 b) => new V3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static float Dot(V3 a, V3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
    }

    public struct V2
    {
        public float x, y;
        public V2(float x, float y) { this.x = x; this.y = y; }
    }

    public sealed class Grid
    {
        public readonly int W, H, D;
        private readonly Block[] _cells;

        public Grid(int w, int h, int d)
        {
            W = w; H = h; D = d;
            _cells = new Block[w * h * d];
        }

        public bool In(int x, int y, int z) => x >= 0 && y >= 0 && z >= 0 && x < W && y < H && z < D;

        public Block Get(int x, int y, int z) => In(x, y, z) ? _cells[(y * D + z) * W + x] : Block.Air;

        public void Set(int x, int y, int z, Block b)
        {
            if (In(x, y, z)) _cells[(y * D + z) * W + x] = b;
        }

        public void SetIfAir(int x, int y, int z, Block b)
        {
            if (In(x, y, z) && Get(x, y, z) == Block.Air) Set(x, y, z, b);
        }
    }

    /// <summary>确定性哈希随机数：联机时每个客户端算出同一张地图。</summary>
    public static class Rng
    {
        public static uint Hash(int x, int y, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)x * 0x85EBCA77u; h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE3Du; h = (h << 11) | (h >> 21);
                h ^= (uint)z * 0x27D4EB2Fu;
                h ^= h >> 15; h *= 0x2C1B3C6Du;
                h ^= h >> 12; h *= 0x297A2D39u;
                h ^= h >> 15;
                return h;
            }
        }

        public static float F(int x, int y, int z, int seed) => (Hash(x, y, z, seed) & 0xFFFFFF) / 16777216f;

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        public static float Noise2(float x, float z, int seed)
        {
            int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
            float tx = Smooth(x - x0), tz = Smooth(z - z0);
            float a = F(x0, 0, z0, seed), b = F(x0 + 1, 0, z0, seed);
            float c = F(x0, 0, z0 + 1, seed), d = F(x0 + 1, 0, z0 + 1, seed);
            float ab = a + (b - a) * tx, cd = c + (d - c) * tx;
            return ab + (cd - ab) * tz;
        }

        public static float Fbm2(float x, float z, int seed, int octaves = 3)
        {
            float sum = 0f, amp = 1f, norm = 0f, f = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Noise2(x * f, z * f, seed + i * 101) * amp;
                norm += amp;
                amp *= 0.5f;
                f *= 2f;
            }
            return sum / norm;
        }
    }

    /// <summary>与引擎无关的网格数据，按贴图分子网格。</summary>
    public sealed class MeshData
    {
        public readonly List<V3> Verts = new List<V3>();
        public readonly List<V2> Uvs = new List<V2>();
        public readonly List<Tex> TexOrder = new List<Tex>();
        public readonly List<List<int>> TriLists = new List<List<int>>();
        private readonly Dictionary<Tex, int> _index = new Dictionary<Tex, int>();

        public int QuadCount => Verts.Count / 4;

        private List<int> List(Tex t)
        {
            if (!_index.TryGetValue(t, out int i))
            {
                i = TexOrder.Count;
                _index[t] = i;
                TexOrder.Add(t);
                TriLists.Add(new List<int>());
            }
            return TriLists[i];
        }

        /// <summary>a,b,c,d 依次为 左下、左上、右上、右下（从正面看）。</summary>
        public void Quad(V3 a, V3 b, V3 c, V3 d, V2 ua, V2 ub, V2 uc, V2 ud, Tex t, V3 normal)
        {
            int i = Verts.Count;
            Verts.Add(a); Verts.Add(b); Verts.Add(c); Verts.Add(d);
            Uvs.Add(ua); Uvs.Add(ub); Uvs.Add(uc); Uvs.Add(ud);
            var l = List(t);
            // Unity：正面法线 = Cross(b-a, c-a)
            if (V3.Dot(V3.Cross(b - a, c - a), normal) >= 0f)
            {
                l.Add(i); l.Add(i + 1); l.Add(i + 2);
                l.Add(i); l.Add(i + 2); l.Add(i + 3);
            }
            else
            {
                l.Add(i); l.Add(i + 2); l.Add(i + 1);
                l.Add(i); l.Add(i + 3); l.Add(i + 2);
            }
        }

        /// <summary>
        /// 盒子。faces 顺序：+X, -X, +Y, -Y, +Z, -Z。
        /// metric=true 时 UV 按尺寸/方块大小平铺；否则每面 0..1。
        /// </summary>
        public void Box(V3 min, V3 max, Tex[] faces, bool metric = false, float block = 1f)
        {
            float sx = max.x - min.x, sy = max.y - min.y, sz = max.z - min.z;
            float ux = metric ? sx / block : 1f, uy = metric ? sy / block : 1f, uz = metric ? sz / block : 1f;
            float x0 = min.x, y0 = min.y, z0 = min.z, x1 = max.x, y1 = max.y, z1 = max.z;
            // +X
            Quad(new V3(x1, y0, z0), new V3(x1, y1, z0), new V3(x1, y1, z1), new V3(x1, y0, z1),
                new V2(0, 0), new V2(0, uy), new V2(uz, uy), new V2(uz, 0), faces[0], new V3(1, 0, 0));
            // -X
            Quad(new V3(x0, y0, z1), new V3(x0, y1, z1), new V3(x0, y1, z0), new V3(x0, y0, z0),
                new V2(0, 0), new V2(0, uy), new V2(uz, uy), new V2(uz, 0), faces[1], new V3(-1, 0, 0));
            // +Y
            Quad(new V3(x0, y1, z0), new V3(x0, y1, z1), new V3(x1, y1, z1), new V3(x1, y1, z0),
                new V2(0, 0), new V2(0, uz), new V2(ux, uz), new V2(ux, 0), faces[2], new V3(0, 1, 0));
            // -Y
            Quad(new V3(x0, y0, z1), new V3(x0, y0, z0), new V3(x1, y0, z0), new V3(x1, y0, z1),
                new V2(0, uz), new V2(0, 0), new V2(ux, 0), new V2(ux, uz), faces[3], new V3(0, -1, 0));
            // +Z
            Quad(new V3(x1, y0, z1), new V3(x1, y1, z1), new V3(x0, y1, z1), new V3(x0, y0, z1),
                new V2(0, 0), new V2(0, uy), new V2(ux, uy), new V2(ux, 0), faces[4], new V3(0, 0, 1));
            // -Z
            Quad(new V3(x0, y0, z0), new V3(x0, y1, z0), new V3(x1, y1, z0), new V3(x1, y0, z0),
                new V2(0, 0), new V2(0, uy), new V2(ux, uy), new V2(ux, 0), faces[5], new V3(0, 0, -1));
        }

        public static Tex[] All(Tex t) => new[] { t, t, t, t, t, t };
    }
}
