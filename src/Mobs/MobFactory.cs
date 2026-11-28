using System.Collections.Generic;
using UnityEngine;

namespace BlockIslandRace
{
    /// <summary>按我的世界像素体模搭生物（1 格 = 16 像素）。</summary>
    internal static class MobFactory
    {
        private static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();
        internal const float U = 0.065f;
        private static Mesh _cubeMesh;
        private static Mesh _quadMesh;

        /// <summary>开局预热内置立方体/面片网格，体模不再走 CreatePrimitive（会带碰撞体且 Destroy 要等到帧末）。</summary>
        internal static void WarmMeshes()
        {
            EnsureMesh(PrimitiveType.Cube, ref _cubeMesh);
            EnsureMesh(PrimitiveType.Quad, ref _quadMesh);
        }

        internal static Mesh SharedQuad()
        {
            return EnsureMesh(PrimitiveType.Quad, ref _quadMesh);
        }

        internal static Material EndermanFaceMat()
        {
            return FaceTex("ender.face", EndermanFace());
        }

        internal static Material UnlitColor(string key, Color32 c)
        {
            return Mat(key, Noise(c, c, c));
        }

        private static Mesh EnsureMesh(PrimitiveType type, ref Mesh cache)
        {
            if (cache != null) return cache;
            var tmp = GameObject.CreatePrimitive(type);
            cache = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
            return cache;
        }

        internal static GameObject Build(MobKind kind, int layer)
        {
            var root = new GameObject("BlockIsland_Mob_" + kind) { layer = layer };
            switch (kind)
            {
                case MobKind.Creeper: Creeper(root.transform, layer); break;
                case MobKind.Zombie: Zombie(root.transform, layer); break;
                case MobKind.Skeleton: Skeleton(root.transform, layer); break;
                case MobKind.Enderman: Enderman(root.transform, layer); break;
                case MobKind.Golem: Golem(root.transform, layer); break;
                default: Villager(root.transform, layer); break;
            }
            return root;
        }

        internal static Vector3 ColliderSize(MobKind kind)
        {
            switch (kind)
            {
                case MobKind.Creeper: return new Vector3(8 * U, 26 * U, 8 * U);
                case MobKind.Zombie: return new Vector3(8 * U, 32 * U, 6 * U);
                case MobKind.Skeleton: return new Vector3(6 * U, 32 * U, 6 * U);
                case MobKind.Enderman: return new Vector3(8 * U, 54 * U, 6 * U);
                case MobKind.Golem: return new Vector3(22 * U, 44 * U, 16 * U);
                default: return new Vector3(8 * U, 32 * U, 8 * U);
            }
        }

        private static void Creeper(Transform p, int layer)
        {
            var g = Mat("creeper", Noise(C(77, 166, 51), C(54, 122, 38), C(36, 88, 28)));
            Box(p, layer, 0, 6, 0, 8, 12, 4, g);
            Box(p, layer, 0, 18, 0, 8, 8, 8, g);
            Limb(p, "legFL", layer, -2, 6, -2, 4, 6, 4, g);
            Limb(p, "legFR", layer, 2, 6, -2, 4, 6, 4, g);
            Limb(p, "legBL", layer, -2, 6, 2, 4, 6, 4, g);
            Limb(p, "legBR", layer, 2, 6, 2, 4, 6, 4, g);
            FaceQuad(p, layer, 0, 22, 4.06f, 8, FaceTex("creeper.face", CreeperFace()));
        }

        private static void Zombie(Transform p, int layer)
        {
            var skin = Mat("zskin", Noise(C(92, 138, 58), C(70, 114, 44), C(54, 92, 34)));
            var shirt = Mat("zshirt", Noise(C(38, 172, 176), C(28, 148, 156), C(52, 196, 190)));
            var pants = Mat("zpants", Noise(C(58, 50, 158), C(44, 38, 128), C(76, 64, 186)));
            Box(p, layer, 0, 24, 0, 8, 8, 8, skin);
            Box(p, layer, 0, 12, 0, 8, 12, 4, shirt);
            var armL = Limb(p, "armL", layer, -6, 24, 0, 4, 12, 4, skin);
            var armR = Limb(p, "armR", layer, 6, 24, 0, 4, 12, 4, skin);
            armL.localEulerAngles = new Vector3(-90f, 8f, 0f);
            armR.localEulerAngles = new Vector3(-90f, -8f, 0f);
            Limb(p, "legL", layer, -2, 12, 0, 4, 12, 4, pants);
            Limb(p, "legR", layer, 2, 12, 0, 4, 12, 4, pants);
            FaceQuad(p, layer, 0, 28, 4.06f, 8, FaceTex("zombie.face", ZombieFace()));
        }

        private static void Skeleton(Transform p, int layer)
        {
            var bone = Mat("bone", Noise(C(186, 186, 186), C(210, 210, 210), C(158, 158, 158)));
            Box(p, layer, 0, 24, 0, 8, 8, 8, bone);
            Box(p, layer, 0, 12, 0, 8, 12, 4, bone);
            var armL = Limb(p, "armL", layer, -5, 24, 0, 2, 12, 2, bone);
            var armR = Limb(p, "armR", layer, 5, 24, 0, 2, 12, 2, bone);
            armL.localEulerAngles = new Vector3(-72f, -22f, 12f);
            armR.localEulerAngles = new Vector3(-58f, 16f, -18f);
            Limb(p, "legL", layer, -2, 12, 0, 2, 12, 2, bone);
            Limb(p, "legR", layer, 2, 12, 0, 2, 12, 2, bone);
            FaceQuad(p, layer, 0, 28, 4.06f, 8, FaceTex("skel.face", SkeletonFace()));
            Bow(p, layer);
        }

        private static void Bow(Transform p, int layer)
        {
            var wood = Mat("bow", Noise(C(96, 58, 26), C(72, 42, 16), C(124, 78, 36)));
            var gold = Mat("bowgold", Noise(C(198, 150, 48), C(168, 120, 32), C(224, 178, 68)));
            var root = new GameObject("bow") { layer = layer };
            root.transform.SetParent(p, false);
            root.transform.localPosition = new Vector3(1.6f * U, 18.5f * U, 6.2f * U);
            root.transform.localEulerAngles = new Vector3(6f, -8f, -32f);
            Cube(root.transform, layer, Vector3.zero, new Vector3(1.15f * U, 15f * U, 1.15f * U), wood);
            Cube(root.transform, layer, new Vector3(0f, 6.8f * U, 1.6f * U), new Vector3(1.05f * U, 5f * U, 1.05f * U), wood);
            Cube(root.transform, layer, new Vector3(0f, -6.8f * U, 1.6f * U), new Vector3(1.05f * U, 5f * U, 1.05f * U), wood);
            Cube(root.transform, layer, new Vector3(0f, 0f, 3.4f * U), new Vector3(0.45f * U, 13f * U, 0.45f * U), gold);
        }

        private static void Enderman(Transform p, int layer)
        {
            var blk = Mat("ender", Noise(C(8, 8, 10), C(18, 14, 22), C(4, 4, 6)));
            Box(p, layer, 0, 42, 0, 8, 8, 8, blk);
            Box(p, layer, 0, 28, 0, 8, 14, 4, blk);
            Limb(p, "armL", layer, -5, 42, 0, 2, 30, 2, blk);
            Limb(p, "armR", layer, 5, 42, 0, 2, 30, 2, blk);
            Limb(p, "legL", layer, -2, 28, 0, 2, 28, 2, blk);
            Limb(p, "legR", layer, 2, 28, 0, 2, 28, 2, blk);
            FaceQuad(p, layer, 0, 46, 4.06f, 8, FaceTex("ender.face", EndermanFace()));
        }

        private static void Golem(Transform p, int layer)
        {
            var iron = Mat("iron", Noise(C(198, 194, 186), C(172, 168, 160), C(148, 144, 138)));
            var head = Mat("ironHead", Noise(C(222, 218, 210), C(200, 196, 188), C(178, 174, 166)));
            var vine = Mat("vineG", Noise(C(76, 148, 48), C(52, 112, 32), C(108, 172, 58)));
            var flower = Mat("gflower", Noise(C(228, 196, 42), C(196, 154, 24), C(246, 220, 70)));
            Box(p, layer, 0, 32, 0, 8, 10, 8, head);
            Box(p, layer, 0, 16, 0, 18, 16, 12, iron);
            Box(p, layer, -5, 18, 6.15f, 3, 12, 1.2f, vine);
            Box(p, layer, -2, 16, 6.15f, 2, 8, 1.2f, vine);
            Box(p, layer, 4, 24, 6.15f, 2, 6, 1.2f, vine);
            Box(p, layer, 2, 18, 6.15f, 2, 4, 1.2f, vine);
            Box(p, layer, -8, 31, 4, 3, 3, 3, flower);
            Box(p, layer, -8, 30, 5, 2, 2, 2, vine);
            var armL = Limb(p, "armL", layer, -13, 30, 0, 8, 28, 6, iron);
            Limb(p, "armR", layer, 13, 30, 0, 8, 28, 6, iron);
            Cube(armL, layer, new Vector3(0f, -10f * U, 3.3f * U), new Vector3(2.2f * U, 12f * U, 1.2f * U), vine);
            Limb(p, "legL", layer, -5, 16, 0, 6, 16, 8, iron);
            Limb(p, "legR", layer, 5, 16, 0, 6, 16, 8, iron);
            FaceQuad(p, layer, 0, 37, 4.08f, 8, FaceTex("golem.face", GolemFace()));
        }

        private static void Villager(Transform p, int layer)
        {
            var robe = Mat("robe", Noise(C(86, 58, 40), C(110, 74, 50), C(64, 42, 28)));
            var skin = Mat("vskin", Noise(C(198, 152, 116), C(176, 128, 96), C(214, 170, 132)));
            var hat = Mat("vhat", Noise(C(58, 44, 34), C(42, 32, 24), C(74, 56, 42)));
            Box(p, layer, 0, 20, 0, 8, 12, 6, robe);
            Box(p, layer, 0, 8, 0, 8, 12, 6, robe);
            Box(p, layer, 0, 32, 0, 8, 10, 8, skin);
            Box(p, layer, 0, 41, 0, 9, 2, 9, hat);
            Box(p, layer, 0, 30, 6, 2, 4, 6, skin);
            Limb(p, "legL", layer, -2, 8, 0, 4, 8, 4, robe);
            Limb(p, "legR", layer, 2, 8, 0, 4, 8, 4, robe);
            FaceQuad(p, layer, 0, 37, 4.08f, 8, FaceTex("villager.face", VillagerFace()));
        }

        private static void Box(Transform parent, int layer, float x, float y, float z, float sx, float sy, float sz, Material mat)
        {
            Cube(parent, layer, new Vector3(x * U, (y + sy * 0.5f) * U, z * U), new Vector3(sx * U, sy * U, sz * U), mat);
        }

        private static Transform Limb(Transform parent, string name, int layer, float px, float py, float pz, float sx, float sy, float sz, Material mat)
        {
            var pivot = new GameObject(name) { layer = layer };
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = new Vector3(px * U, py * U, pz * U);
            Cube(pivot.transform, layer, new Vector3(0f, -sy * 0.5f * U, 0f), new Vector3(sx * U, sy * U, sz * U), mat);
            return pivot.transform;
        }

        private static void Cube(Transform parent, int layer, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = new GameObject("mesh") { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = EnsureMesh(PrimitiveType.Cube, ref _cubeMesh);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        private static void FaceQuad(Transform parent, int layer, float x, float y, float z, float size, Material mat)
        {
            var go = new GameObject("face") { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x * U, y * U, z * U);
            go.transform.localScale = new Vector3(size * U, size * U, 1f);
            go.AddComponent<MeshFilter>().sharedMesh = EnsureMesh(PrimitiveType.Quad, ref _quadMesh);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        private static Material Mat(string key, Texture2D tex)
        {
            if (Mats.TryGetValue(key, out var m) && m != null) return m;
            m = MakeMat(tex);
            m.name = "BlockIsland_Mob_" + key;
            Object.DontDestroyOnLoad(m);
            Mats[key] = m;
            return m;
        }

        private static Material FaceTex(string key, Texture2D tex)
        {
            return Mat(key, tex);
        }

        private static Material MakeMat(Texture2D tex)
        {
            Shader sh = Shader.Find("Unlit/Texture");
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Unlit");
            Material m;
            if (sh != null) m = new Material(sh);
            else
            {
                var src = BlockMats.Get(BlockIslandRace.Core.Tex.Stone);
                m = src != null ? new Material(src) : new Material(Shader.Find("Standard"));
                if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
                if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0f);
                if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            }
            m.mainTexture = tex;
            m.color = Color.white;
            return m;
        }

        private static Texture2D Noise(Color32 a, Color32 b, Color32 c)
        {
            const int n = 8;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
            };
            var px = new Color32[n * n];
            for (int i = 0; i < px.Length; i++)
            {
                int k = (i * 17 + i / n * 9) % 10;
                px[i] = k < 5 ? a : k < 8 ? b : c;
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            Object.DontDestroyOnLoad(t);
            return t;
        }

        private static Texture2D Face8(Color32 bg, System.Action<System.Action<int, int, Color32>> draw)
        {
            var t = new Texture2D(8, 8, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[64];
            for (int i = 0; i < 64; i++) px[i] = bg;
            void P(int x, int y, Color32 col)
            {
                if (x < 0 || x > 7 || y < 0 || y > 7) return;
                px[y * 8 + x] = col;
            }
            draw(P);
            t.SetPixels32(px);
            t.Apply(false, true);
            Object.DontDestroyOnLoad(t);
            return t;
        }

        private static Texture2D CreeperFace()
        {
            var g = C(77, 166, 51);
            var k = C(16, 16, 12);
            return Face8(g, P =>
            {
                P(1, 5, k); P(2, 5, k); P(5, 5, k); P(6, 5, k);
                P(1, 4, k); P(2, 4, k); P(5, 4, k); P(6, 4, k);
                P(3, 3, k); P(4, 3, k);
                P(2, 2, k); P(3, 2, k); P(4, 2, k); P(5, 2, k);
                P(2, 1, k); P(5, 1, k);
            });
        }

        private static Texture2D ZombieFace()
        {
            var g = C(92, 138, 58);
            var k = C(18, 16, 14);
            return Face8(g, P =>
            {
                P(1, 5, k); P(2, 5, k); P(5, 5, k); P(6, 5, k);
                P(1, 4, k); P(2, 4, k); P(5, 4, k); P(6, 4, k);
                P(2, 2, k); P(3, 2, k); P(4, 2, k); P(5, 2, k);
                P(3, 1, k); P(4, 1, k);
            });
        }

        private static Texture2D SkeletonFace()
        {
            var bone = C(198, 198, 198);
            var k = C(22, 22, 24);
            return Face8(bone, P =>
            {
                P(1, 5, k); P(2, 5, k); P(5, 5, k); P(6, 5, k);
                P(1, 4, k); P(2, 4, k); P(5, 4, k); P(6, 4, k);
                P(3, 3, k); P(4, 3, k);
                P(2, 1, k); P(3, 1, k); P(4, 1, k); P(5, 1, k);
            });
        }

        private static Texture2D EndermanFace()
        {
            var blk = C(8, 8, 10);
            var p = C(232, 48, 232);
            var w = C(255, 196, 255);
            return Face8(blk, P =>
            {
                P(1, 4, p); P(2, 4, w); P(5, 4, w); P(6, 4, p);
                P(1, 3, p); P(2, 3, p); P(5, 3, p); P(6, 3, p);
            });
        }

        private static Texture2D GolemFace()
        {
            var iron = C(214, 210, 202);
            var red = C(196, 28, 24);
            var k = C(48, 44, 40);
            return Face8(iron, P =>
            {
                P(1, 5, red); P(2, 5, red); P(5, 5, red); P(6, 5, red);
                P(1, 4, red); P(2, 4, k); P(5, 4, red); P(6, 4, k);
                P(3, 2, k); P(4, 2, k);
            });
        }

        private static Texture2D VillagerFace()
        {
            var skin = C(198, 152, 116);
            var k = C(40, 28, 22);
            var brow = C(58, 42, 32);
            return Face8(skin, P =>
            {
                for (int x = 1; x <= 6; x++) P(x, 6, brow);
                P(2, 4, k); P(5, 4, k);
                P(3, 2, k); P(4, 2, k);
                P(3, 1, k); P(4, 1, k);
            });
        }
    }
}
