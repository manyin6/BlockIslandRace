using UnityEngine;
using UnityEngine.UI;

namespace BlockIslandRace
{
    /// <summary>末影人 jumpscare：本机屏幕上突然铺一张巨大像素脸（UI Overlay，不是 3D 贴脸）。</summary>
    internal sealed class MobJumpscare : MonoBehaviour
    {
        private static MobJumpscare Live;
        private static float LastAt = -99f;
        private static Texture2D FaceTex;
        private static Texture2D BlackTex;

        private RectTransform _faceRt;
        private RawImage _black;
        private RawImage _face;
        private float _age;
        private const float Dur = 1.2f;

        internal static void TryShow(PlayerAvatar avatar)
        {
            if (Live != null) return;
            if (Time.unscaledTime - LastAt < 3.2f) return;
            var local = SemiFunc.PlayerGetLocal();
            if (local == null || avatar == null || avatar != local) return;

            LastAt = Time.unscaledTime;
            var root = new GameObject("BlockIsland_Jumpscare");
            var js = root.AddComponent<MobJumpscare>();
            js.Build();
        }

        private void Build()
        {
            Live = this;
            EnsureTex();

            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.overrideSorting = true;
            canvas.sortingOrder = 32767;

            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            _black = MakeRaw("Black", transform, BlackTex, stretch: true);
            _black.color = new Color(0.02f, 0.01f, 0.03f, 1f);

            _face = MakeRaw("Face", transform, FaceTex, stretch: false);
            _faceRt = _face.rectTransform;
            _faceRt.anchorMin = new Vector2(0.5f, 0.5f);
            _faceRt.anchorMax = new Vector2(0.5f, 0.5f);
            _faceRt.pivot = new Vector2(0.5f, 0.5f);
            _faceRt.anchoredPosition = Vector2.zero;
            ApplySize(0.42f);

            var src = gameObject.AddComponent<AudioSource>();
            src.spatialBlend = 0f;
            src.playOnAwake = false;
            src.loop = false;
            MobSfx.Play(src, "enderman.scare");
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age >= Dur)
            {
                Destroy(gameObject);
                return;
            }

            float slam = Mathf.Clamp01(_age / 0.1f);
            slam = slam * slam;
            float k = Mathf.Lerp(0.42f, 1.32f, slam);
            ApplySize(k);

            float remain = 1f - Mathf.Clamp01(_age / Dur);
            float shake = remain * 36f;
            if (_faceRt != null)
            {
                _faceRt.anchoredPosition = new Vector2(
                    (Mathf.PerlinNoise(Time.unscaledTime * 52f, 0.1f) - 0.5f) * shake,
                    (Mathf.PerlinNoise(0.3f, Time.unscaledTime * 46f) - 0.5f) * shake);
            }

            float fade = 1f;
            if (_age > Dur - 0.28f)
                fade = 1f - (_age - (Dur - 0.28f)) / 0.28f;
            if (_black != null)
                _black.color = new Color(0.02f, 0.01f, 0.03f, fade);
            if (_face != null)
                _face.color = new Color(1f, 1f, 1f, fade);
        }

        private void OnDestroy()
        {
            if (Live == this) Live = null;
        }

        private void ApplySize(float k)
        {
            if (_faceRt == null) return;
            float side = Mathf.Max(Screen.width, Screen.height) * k;
            _faceRt.sizeDelta = new Vector2(side, side);
        }

        private static RawImage MakeRaw(string name, Transform parent, Texture tex, bool stretch)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            if (stretch)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }
            var img = go.AddComponent<RawImage>();
            img.texture = tex;
            img.raycastTarget = false;
            return img;
        }

        private static void EnsureTex()
        {
            if (FaceTex != null) return;

            BlackTex = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            BlackTex.SetPixel(0, 0, Color.white);
            BlackTex.Apply(false, true);
            Object.DontDestroyOnLoad(BlackTex);

            const int s = 64;
            const int cell = 8;
            FaceTex = new Texture2D(s, s, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
            };
            var blk = new Color32(8, 8, 10, 255);
            var p = new Color32(232, 48, 232, 255);
            var w = new Color32(255, 196, 255, 255);
            var px = new Color32[s * s];
            for (int i = 0; i < px.Length; i++) px[i] = blk;
            Fill(px, s, cell, 1, 4, p);
            Fill(px, s, cell, 2, 4, w);
            Fill(px, s, cell, 5, 4, w);
            Fill(px, s, cell, 6, 4, p);
            Fill(px, s, cell, 1, 3, p);
            Fill(px, s, cell, 2, 3, p);
            Fill(px, s, cell, 5, 3, p);
            Fill(px, s, cell, 6, 3, p);
            FaceTex.SetPixels32(px);
            FaceTex.Apply(false, true);
            Object.DontDestroyOnLoad(FaceTex);
        }

        private static void Fill(Color32[] px, int s, int cell, int sx, int sy, Color32 c)
        {
            int x0 = sx * cell;
            int y0 = sy * cell;
            for (int y = 0; y < cell; y++)
            {
                int row = (y0 + y) * s;
                for (int x = 0; x < cell; x++)
                    px[row + x0 + x] = c;
            }
        }
    }
}
