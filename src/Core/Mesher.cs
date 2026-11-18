namespace BlockIslandRace.Core
{
    /// <summary>体素 → 网格（相邻实心面剔除）。</summary>
    public static class Mesher
    {
        private static readonly int[,] Dir = { { 1, 0, 0 }, { -1, 0, 0 }, { 0, 1, 0 }, { 0, -1, 0 }, { 0, 0, 1 }, { 0, 0, -1 } };

        // 每个方向四个角（左下、左上、右上、右下），单位立方体坐标
        private static readonly float[][] Corner =
        {
            new float[] { 1,0,0, 1,1,0, 1,1,1, 1,0,1 },
            new float[] { 0,0,1, 0,1,1, 0,1,0, 0,0,0 },
            new float[] { 0,1,0, 0,1,1, 1,1,1, 1,1,0 },
            new float[] { 0,0,1, 0,0,0, 1,0,0, 1,0,1 },
            new float[] { 1,0,1, 1,1,1, 0,1,1, 0,0,1 },
            new float[] { 0,0,0, 0,1,0, 1,1,0, 1,0,0 },
        };

        private static readonly V2[] Uv = { new V2(0, 0), new V2(0, 1), new V2(1, 1), new V2(1, 0) };

        public static Tex FaceTex(Block b, int dir)
        {
            bool top = dir == 2, bottom = dir == 3;
            switch (b)
            {
                case Block.Grass: return top ? Tex.GrassTop : bottom ? Tex.Dirt : Tex.GrassSide;
                case Block.Dirt: return Tex.Dirt;
                case Block.Stone: return Tex.Stone;
                case Block.Sand: return Tex.Sand;
                case Block.Log: return top || bottom ? Tex.LogTop : Tex.LogSide;
                case Block.Leaves: return Tex.Leaves;
                case Block.Vine: return Tex.Vine;
                case Block.Water: return top || bottom ? Tex.Water : Tex.WaterFlow;
                case Block.Cobble: return Tex.Cobble;
                case Block.Planks: return Tex.Planks;
                case Block.Gravel: return Tex.Gravel;
                case Block.CoalOre: return Tex.CoalOre;
                case Block.Cloud: return Tex.Cloud;
                default: return Tex.Stone;
            }
        }

        private static bool Visible(Block self, Block other)
        {
            if (other == Block.Air) return true;
            if (self == Block.Water) return false;
            return other == Block.Water;
        }

        public static MeshData Build(Grid g, V3 origin, V3 block, MeshData into = null)
        {
            var md = into ?? new MeshData();
            for (int y = 0; y < g.H; y++)
                for (int z = 0; z < g.D; z++)
                    for (int x = 0; x < g.W; x++)
                    {
                        Block b = g.Get(x, y, z);
                        if (b == Block.Air) continue;
                        for (int d = 0; d < 6; d++)
                        {
                            Block n = g.Get(x + Dir[d, 0], y + Dir[d, 1], z + Dir[d, 2]);
                            if (!Visible(b, n)) continue;
                            var c = Corner[d];
                            var v = new V3[4];
                            for (int k = 0; k < 4; k++)
                                v[k] = new V3(origin.x + (x + c[k * 3]) * block.x,
                                              origin.y + (y + c[k * 3 + 1]) * block.y,
                                              origin.z + (z + c[k * 3 + 2]) * block.z);
                            md.Quad(v[0], v[1], v[2], v[3], Uv[0], Uv[1], Uv[2], Uv[3], FaceTex(b, d),
                                new V3(Dir[d, 0], Dir[d, 1], Dir[d, 2]));
                        }
                    }
            return md;
        }
    }
}
