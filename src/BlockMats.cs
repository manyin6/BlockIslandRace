using System.Collections.Generic;
using BlockIslandRace.Core;
using UnityEngine;

namespace BlockIslandRace
{
    /// <summary>运行时生成的像素贴图与材质（不依赖 AssetBundle / Unity 编辑器）。</summary>
    internal static class BlockMats
    {
        private static readonly Dictionary<Tex, Texture2D> Textures = new Dictionary<Tex, Texture2D>();
        private static readonly Dictionary<Tex, Material> Materials = new Dictionary<Tex, Material>();
        private static readonly Dictionary<string, Material> Retextured = new Dictionary<string, Material>();
        private static Shader _shader;
        private static Material _template;
        private static bool _logged;

        internal static bool Ready => _shader != null || _template != null;

        /// <summary>优先用内置 Standard；找不到就克隆游戏里现成的材质换贴图。</summary>
        internal static void EnsureShader(Material fallback)
        {
            if (_shader == null) _shader = Shader.Find("Standard");
            if (_shader == null && _template == null && fallback != null) _template = fallback;
            if (!_logged && Ready)
            {
                _logged = true;
                BlockIslandPlugin.Log(_shader != null
                    ? "[BlockIsland] using Standard shader."
                    : "[BlockIsland] Standard shader missing, cloning game material: " + _template.shader.name);
            }
        }

        internal static Texture2D Texture(Tex t)
        {
            if (Textures.TryGetValue(t, out var tex) && tex != null) return tex;
            byte[] rgba = PixelArt.Make(t);
            int n = PixelArt.Size;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int i = (y * n + x) * 4;
                    // PixelArt 第 0 行在上，Unity 第 0 行在下
                    px[(n - 1 - y) * n + x] = new Color32(rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]);
                }
            tex = new Texture2D(n, n, TextureFormat.RGBA32, true)
            {
                name = "BlockIsland_" + t,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 0,
            };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            Object.DontDestroyOnLoad(tex);
            Textures[t] = tex;
            return tex;
        }

        internal static Material Get(Tex t)
        {
            if (Materials.TryGetValue(t, out var m) && m != null) return m;
            if (!Ready) return null;
            m = _shader != null ? new Material(_shader) : new Material(_template);
            m.name = "BlockIsland_" + t;
            Setup(m, Texture(t), t);
            Object.DontDestroyOnLoad(m);
            Materials[t] = m;
            return m;
        }

        internal static Material[] Get(List<Tex> order)
        {
            var arr = new Material[order.Count];
            for (int i = 0; i < arr.Length; i++) arr[i] = Get(order[i]);
            return arr;
        }

        /// <summary>赛段原材质 → 方块贴图材质（按平铺倍数缓存）。</summary>
        internal static Material Retexture(Material src, Tex t, float tiling)
        {
            if (src == null) return null;
            string key = src.GetInstanceID() + "|" + (int)t + "|" + Mathf.RoundToInt(tiling * 8f);
            if (Retextured.TryGetValue(key, out var m) && m != null) return m;
            EnsureShader(src);
            m = _shader != null ? new Material(Get(t)) : new Material(src);
            m.name = "BlockIsland_" + t + "_" + src.name;
            Setup(m, Texture(t), t);
            m.mainTextureScale = new Vector2(tiling, tiling);
            Object.DontDestroyOnLoad(m);
            Retextured[key] = m;
            return m;
        }

        private static void Setup(Material m, Texture2D tex, Tex t)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
            if (m.HasProperty("_DetailAlbedoMap")) m.SetTexture("_DetailAlbedoMap", null);
            if (m.HasProperty("_MetallicGlossMap")) m.SetTexture("_MetallicGlossMap", null);
            if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", null);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
            bool water = t == Tex.Water || t == Tex.WaterFlow;
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", water ? 0.82f : 0.04f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", water ? 0.82f : 0.04f);
            m.DisableKeyword("_NORMALMAP");
            m.DisableKeyword("_DETAIL_MULX2");
            m.DisableKeyword("_METALLICGLOSSMAP");

            // 云和瀑布稍微自发光，避免背光面发黑（我的世界的云本来就是亮的）
            Color glow = t == Tex.Cloud ? new Color(0.55f, 0.57f, 0.6f)
                : t == Tex.WaterFlow ? new Color(0.12f, 0.18f, 0.28f)
                : Color.black;
            if (m.HasProperty("_EmissionColor"))
            {
                m.SetColor("_EmissionColor", glow);
                if (m.HasProperty("_EmissionMap")) m.SetTexture("_EmissionMap", glow == Color.black ? null : tex);
                if (glow == Color.black) m.DisableKeyword("_EMISSION");
                else
                {
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }
        }

        /// <summary>水面和瀑布贴图流动。</summary>
        internal static void Animate(float time)
        {
            if (Materials.TryGetValue(Tex.WaterFlow, out var flow) && flow != null)
                flow.mainTextureOffset = new Vector2(0f, time * 0.9f);
            if (Materials.TryGetValue(Tex.Water, out var water) && water != null)
                water.mainTextureOffset = new Vector2(time * 0.03f, time * 0.015f);
        }
    }
}
