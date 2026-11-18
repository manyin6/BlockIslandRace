// 离线预览：生成贴图 PNG + 场景 JSON，用 three.js 渲染截图（不需要游戏 / Unity）。
using System.IO.Compression;
using System.Text;
using BlockIslandRace.Core;

string outDir = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "out");
outDir = Path.GetFullPath(outDir);
Directory.CreateDirectory(Path.Combine(outDir, "tex"));

for (int t = 0; t < (int)Tex.Count; t++)
    Png.Write(Path.Combine(outDir, "tex", ((Tex)t) + ".png"), PixelArt.Make((Tex)t), 16, 16);

var sb = new StringBuilder("[");
bool first = true;
void Obj(string name, MeshData md, float px, float py, float pz, float rotY, float scale = 1f)
{
    if (!first) sb.Append(',');
    first = false;
    sb.Append($"{{\"name\":\"{name}\",\"pos\":[{px},{py},{pz}],\"rotY\":{rotY},\"scale\":{scale},\"subs\":[");
    for (int i = 0; i < md.TexOrder.Count; i++)
    {
        if (i > 0) sb.Append(',');
        sb.Append($"{{\"tex\":\"{md.TexOrder[i]}\",\"idx\":[{string.Join(",", md.TriLists[i])}]}}");
    }
    sb.Append("],\"pos3\":[");
    sb.Append(string.Join(",", md.Verts.Select(v => $"{v.x:0.###},{v.y:0.###},{v.z:0.###}")));
    sb.Append("],\"uv\":[");
    sb.Append(string.Join(",", md.Uvs.Select(v => $"{v.x:0.###},{v.y:0.###}")));
    sb.Append("]}");
    Console.WriteLine($"{name}: {md.QuadCount} quads");
}

float seaY = 0f, trackY = 60f, island = 2f;
int maxTop = (int)((trackY - seaY - 4f) / island);

// 岛：+Z 面朝赛道
var ig = IslandGen.Make(12345, maxTop);
Obj("island", Mesher.Build(ig, new V3(-ig.W * island / 2, seaY - IslandGen.Sea * island, -ig.D * island / 2), new V3(island, island, island)),
    -20, 0, -150, 0.35f);
var ig2 = IslandGen.Make(777, maxTop);
Obj("island2", Mesher.Build(ig2, new V3(-ig2.W * island / 2, seaY - IslandGen.Sea * island, -ig2.D * island / 2), new V3(island, island, island)),
    170, 0, -40, -1.4f);

// 模拟赛段：6 宽 x 14 长的地板 + 下面的浮空岛块
for (int i = 0; i < 5; i++)
{
    float z = -i * 14f, x = i * 2.5f;
    var piece = new MeshData();
    piece.Box(new V3(-3, -0.4f, -7), new V3(3, 0, 7), MeshData.All(Tex.GrassTop), true, 1f);
    var cg = ChunkGen.Make(6, 14, 7, 99 + i);
    Mesher.Build(cg, new V3(-3, -0.4f - 7, -7), new V3(1, 1, 1), piece);
    if (i == 2 || i == 3)
    {
        var box = Props.GrassBox(new V3(2.4f, 0.9f, 6f), 1f);
        // 平移跑酷块
        for (int k = 0; k < box.Verts.Count; k++)
        {
            var v = box.Verts[k];
            box.Verts[k] = new V3(v.x * 2.4f + (i == 2 ? -1.6f : 1.6f), v.y * 0.9f + 0.45f, v.z * 6f);
        }
        Append(piece, box);
    }
    Obj("piece" + i, piece, x, trackY, z, 0.1f * i);
}
Obj("chest", Props.Chest(), -2.6f, trackY, 2.5f, 1.5708f, 0.9f);
Obj("bed", Props.Bed(), 1.3f, trackY, 1.5f, 0f, 0.9f);

var cl = CloudGen.Make(48, 5);
Obj("clouds", Mesher.Build(cl, new V3(-48 * 12 / 2f, 0, -48 * 12 / 2f), new V3(12, 4, 12)), 0, trackY + 80, 0, 0);

sb.Append(']');
File.WriteAllText(Path.Combine(outDir, "scene.json"), sb.ToString());
Console.WriteLine("written " + outDir);

static void Append(MeshData dst, MeshData src)
{
    for (int s = 0; s < src.TexOrder.Count; s++)
    {
        var idx = src.TriLists[s];
        for (int k = 0; k < idx.Count; k += 6)
        {
            int q = idx[k];
            // 每个 quad 的 4 个顶点连续
            int b = q - (q % 4);
            dst.Quad(src.Verts[b], src.Verts[b + 1], src.Verts[b + 2], src.Verts[b + 3],
                src.Uvs[b], src.Uvs[b + 1], src.Uvs[b + 2], src.Uvs[b + 3], src.TexOrder[s],
                V3.Cross(src.Verts[idx[k + 1]] - src.Verts[idx[k]], src.Verts[idx[k + 2]] - src.Verts[idx[k]]));
        }
    }
}

static class Png
{
    public static void Write(string path, byte[] rgba, int w, int h)
    {
        using var fs = File.Create(path);
        fs.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var ihdr = new byte[13];
        BE(ihdr, 0, w); BE(ihdr, 4, h); ihdr[8] = 8; ihdr[9] = 6;
        Chunk(fs, "IHDR", ihdr);
        var raw = new MemoryStream();
        for (int y = 0; y < h; y++) { raw.WriteByte(0); raw.Write(rgba, y * w * 4, w * 4); }
        var comp = new MemoryStream();
        using (var z = new ZLibStream(comp, CompressionLevel.Optimal, true)) raw.WriteTo(z);
        Chunk(fs, "IDAT", comp.ToArray());
        Chunk(fs, "IEND", Array.Empty<byte>());
    }
    static void BE(byte[] b, int o, int v) { b[o] = (byte)(v >> 24); b[o + 1] = (byte)(v >> 16); b[o + 2] = (byte)(v >> 8); b[o + 3] = (byte)v; }
    static void Chunk(Stream s, string type, byte[] data)
    {
        var len = new byte[4]; BE(len, 0, data.Length); s.Write(len);
        var td = Encoding.ASCII.GetBytes(type).Concat(data).ToArray();
        s.Write(td);
        var crc = new byte[4]; BE(crc, 0, (int)Crc(td)); s.Write(crc);
    }
    static uint Crc(byte[] d)
    {
        uint c = 0xFFFFFFFF;
        foreach (var b in d) { c ^= b; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; }
        return c ^ 0xFFFFFFFF;
    }
}
