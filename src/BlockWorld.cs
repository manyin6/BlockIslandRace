using System.Collections.Generic;
using System.Reflection;
using BlockIslandRace.Core;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlockIslandRace
{
    /// <summary>
    /// 「方块岛」：在败者赛车里搭出我的世界风格的场景。
    /// 岛 / 海 / 云是无碰撞视觉；生物是 trigger。房间名做种子，联机时每个人看到的一样。
    /// 岛/云/第二座岛不在 ArenaRace.Start 同一帧生成，避免开局主线程卡死。
    /// </summary>
    internal static class BlockWorld
    {
        internal const string PieceMarker = "BlockIsland_Piece";
        private const string KeepRacingRoot = "KeepRacingParkour";

        private static readonly FieldInfo PieceIndexField = AccessTools.Field(typeof(ArenaRaceTrackPiece), "pieceIndex");
        private static readonly FieldInfo MainCameraField = AccessTools.Field(typeof(EnvironmentDirector), "MainCamera");
        internal static readonly Color FogColor = new Color(0.62f, 0.73f, 0.79f);
        internal static int Seed => _seed;

        private static bool _active;
        private static ArenaRace _race;
        private static GameObject _root;
        private static Transform _clouds;
        private static int _seed;
        private static float _seaY;
        private static bool _startDecorDone;
        private static bool _pendingIntroIslands;
        private static bool _worldReady;
        private static int _gen;
        private static int _buildStep; // 0 idle, 1 sea, 2 clouds, 3 islandA, 4 islandB, 5 done
        private static int _beginFrame;
        private static Vector3 _origin;
        private static Vector3 _originFwd;

        private static readonly List<GameObject> IslandObjs = new List<GameObject>();
        private static readonly List<Vector3> TrackPoints = new List<Vector3>();
        private static readonly Dictionary<string, Mesh> BoxMeshes = new Dictionary<string, Mesh>();
        private static readonly RaycastHit[] GroundHits = new RaycastHit[32];

        private static Camera _cam;
        private static float _camFar;
        private static Color _camBg;
        private static CameraClearFlags _camFlags;

        // ───────────────────────── 生命周期 ─────────────────────────

        internal static void Begin(ArenaRace race)
        {
            if (!BlockIslandPlugin.Enabled.Value || race == null) return;
            if (_active && _race == race && _root != null) return;
            End();

            _race = race;
            _active = true;
            _startDecorDone = false;
            _worldReady = false;
            _gen++;
            _beginFrame = Time.frameCount;
            Transform origin = race.trackSpawnOrigin != null ? race.trackSpawnOrigin : race.transform;
            _origin = origin.position;
            _originFwd = Flat(origin.forward);
            _seaY = _origin.y - BlockIslandPlugin.SeaDepth.Value;
            _seed = RoomSeed();

            _root = new GameObject("BlockIsland_World");
            _root.transform.position = Vector3.zero;
            MobFactory.WarmMeshes();

            BlockMats.EnsureShader(FirstMaterial(race.transform));

            if (BlockIslandPlugin.Atmosphere.Value) BuildSun();
            if (!BlockMats.Ready)
            {
                _pendingIntroIslands = true;
                _buildStep = 0;
                BlockIslandPlugin.Warn("[BlockIsland] no shader yet, world deferred to first track piece.");
                return;
            }
            _pendingIntroIslands = false;
            _buildStep = 1;
        }

        internal static void End()
        {
            _gen++;
            _buildStep = 0;
            _worldReady = false;
            _pendingIntroIslands = false;
            if (_cam != null)
            {
                _cam.farClipPlane = _camFar;
                _cam.backgroundColor = _camBg;
                _cam.clearFlags = _camFlags;
            }
            _cam = null;
            if (_root != null) Object.Destroy(_root);
            _root = null;
            _clouds = null;
            _race = null;
            _active = false;
            IslandObjs.Clear();
            TrackPoints.Clear();
            MobDirector.End();
        }

        internal static void Tick()
        {
            if (!_active) return;
            // 只用自己的 race 引用：ArenaRace.instance 在 Start 里可能还没挂上，误 End 会把刚建的世界拆掉再重建。
            if (_race == null || _root == null)
            {
                End();
                return;
            }
            if (_buildStep > 0 && _buildStep < 5 && Time.frameCount > _beginFrame)
                AdvanceWorld();
            BlockMats.Animate(Time.time);
            if (_clouds != null) _clouds.position += new Vector3(1.6f, 0f, 0.6f) * Time.deltaTime;
            MobDirector.Tick();
        }

        private static void AdvanceWorld()
        {
            int token = _gen;
            switch (_buildStep)
            {
                case 1:
                    if (BlockIslandPlugin.Sea.Value) BuildSea();
                    _buildStep = 2;
                    break;
                case 2:
                    if (BlockIslandPlugin.Clouds.Value) BuildClouds();
                    _buildStep = 3;
                    break;
                case 3:
                    if (BlockIslandPlugin.Islands.Value)
                    {
                        Vector3 right = Vector3.Cross(Vector3.up, _originFwd);
                        float d = BlockIslandPlugin.IslandDistance.Value;
                        SpawnIsland(_origin + _originFwd * (d * 1.1f) + right * (d * 0.85f), _origin, _seed ^ 0x51);
                        _buildStep = 4;
                    }
                    else FinishWorld();
                    break;
                case 4:
                    if (BlockIslandPlugin.Islands.Value)
                    {
                        Vector3 right = Vector3.Cross(Vector3.up, _originFwd);
                        float d = BlockIslandPlugin.IslandDistance.Value;
                        SpawnIsland(_origin + _originFwd * (d * 0.3f) - right * (d * 1.25f), _origin, _seed ^ 0x77);
                    }
                    FinishWorld();
                    break;
            }
            if (token != _gen) return;
        }

        private static void FinishWorld()
        {
            _buildStep = 5;
            _worldReady = true;
            BlockIslandPlugin.Log($"[BlockIsland] world built. seed={_seed} seaY={_seaY:0.0}");
        }

        // ───────────────────────── 赛段 ─────────────────────────

        internal static void OnPiece(ArenaRace race, ArenaRaceTrackPiece piece)
        {
            if (!BlockIslandPlugin.Enabled.Value || piece == null) return;
            if (!_active) Begin(race != null ? race : ArenaRace.instance);
            if (!_active) return;
            if (piece.transform.Find(PieceMarker) != null) return;

            BlockMats.EnsureShader(FirstMaterial(piece.transform));
            if (!BlockMats.Ready) return;
            if (_pendingIntroIslands)
            {
                _pendingIntroIslands = false;
                if (_buildStep == 0) _buildStep = 1;
            }

            int index = PieceIndexField != null ? (int)PieceIndexField.GetValue(piece) : 0;
            Bounds lb = LocalBounds(piece.transform); // 必须在加任何东西之前算
            int layer = piece.gameObject.layer;

            var marker = new GameObject(PieceMarker) { layer = layer };
            marker.transform.SetParent(piece.transform, false);

            if (BlockIslandPlugin.RetextureTrack.Value) RetextureTrack(piece.transform);
            if (BlockIslandPlugin.ParkourBlocks.Value) ParkourToGrass(piece.transform);
            // 起点赛段同帧不造浮空岛网格；后面的赛段再挂。
            if (BlockIslandPlugin.FloatingChunks.Value && index > 0)
                BuildChunk(marker.transform, lb, index, layer);
            if (BlockIslandPlugin.StartDecor.Value && !_startDecorDone)
            {
                _startDecorDone = true;
                StartProps(piece.transform, marker.transform, lb, layer);
            }
            if (BlockIslandPlugin.MobsEnabled.Value)
                MobDirector.SpawnOnPiece(piece.transform, marker.transform, lb, index, layer, _seed);

            TrackPoints.Add(piece.transform.position);
            if (BlockIslandPlugin.Islands.Value && _worldReady && index > 1)
                MaybeIsland(piece.transform, index);
        }

        private static void RetextureTrack(Transform piece)
        {
            var renderers = piece.GetComponentsInChildren<MeshRenderer>(true);
            int changed = 0;
            foreach (var r in renderers)
            {
                if (r == null || IsOurs(r.transform, piece) || UnderKeepRacing(r.transform, piece) || IsDynamic(r.transform, piece)) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                Bounds b = r.bounds;
                if (b.size.x < 0.8f && b.size.y < 0.8f && b.size.z < 0.8f) continue; // 灯、箭头之类的小件
                if (LooksSpecial(r)) continue;

                bool wall = b.size.y > 1.2f && b.size.y > 1.5f * Mathf.Min(b.size.x, b.size.z);
                Tex t = wall ? Tex.Planks : Tex.GrassTop;
                float tiling = Tiling(r.transform, mf.sharedMesh);

                var src = r.sharedMaterials;
                var dst = new Material[src.Length];
                for (int i = 0; i < src.Length; i++) dst[i] = src[i] == null ? null : BlockMats.Retexture(src[i], t, tiling);
                r.sharedMaterials = dst;
                changed++;
            }
            if (changed == 0) BlockIslandPlugin.Log($"[BlockIsland] piece {piece.name}: nothing to retexture.");
        }

        /// <summary>ArenaKeepRacing 的 ParkourBox（Unity 立方体）→ 草方块网格，碰撞体不动。</summary>
        private static void ParkourToGrass(Transform piece)
        {
            var root = piece.Find(KeepRacingRoot);
            if (root == null) return;
            float block = BlockIslandPlugin.BlockSize.Value;
            foreach (Transform box in root)
            {
                var mf = box.GetComponent<MeshFilter>();
                var mr = box.GetComponent<MeshRenderer>();
                if (mf == null || mr == null) continue;
                Vector3 s = box.lossyScale;
                s = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z));
                string key = $"{s.x:0.00}|{s.y:0.00}|{s.z:0.00}|{block:0.00}";
                if (!BoxMeshes.TryGetValue(key, out var mesh) || mesh == null)
                {
                    var md = Props.GrassBox(new V3(s.x, s.y, s.z), block);
                    mesh = MeshUtil.ToMesh(md, "BlockIsland_GrassBox");
                    Object.DontDestroyOnLoad(mesh);
                    BoxMeshes[key] = mesh;
                }
                // GrassBox 子网格顺序固定：GrassTop, Dirt, GrassSide
                var mats = new[] { BlockMats.Get(Tex.GrassTop), BlockMats.Get(Tex.Dirt), BlockMats.Get(Tex.GrassSide) };
                if (mats[0] == null) return;
                mf.sharedMesh = mesh;
                mr.sharedMaterials = mats;
            }
        }

        private static void BuildChunk(Transform marker, Bounds lb, int index, int layer)
        {
            float block = BlockIslandPlugin.BlockSize.Value;
            int nx = Mathf.Clamp(Mathf.RoundToInt(lb.size.x / block), 1, 20);
            int nz = Mathf.Clamp(Mathf.RoundToInt(lb.size.z / block), 1, 28);
            float bx = lb.size.x / nx, bz = lb.size.z / nz;
            int depth = Mathf.Clamp(Mathf.RoundToInt(Mathf.Min(nx, nz) * 0.8f), 3, 5);
            var grid = ChunkGen.Make(nx, nz, depth, _seed ^ (index * 7919 + 13));
            var origin = new V3(lb.min.x, lb.min.y - depth * block - 0.02f, lb.min.z);
            var md = Mesher.Build(grid, origin, new V3(bx, block, bz));
            MeshUtil.Spawn("BlockIsland_Chunk", md, marker, layer, true);
        }

        private static void StartProps(Transform piece, Transform marker, Bounds lb, int layer)
        {
            const float scale = 0.9f;
            // 箱子在左边、面朝赛道中间；床在右边、顺着赛道
            if (TopPoint(piece, new Vector3(lb.min.x + lb.size.x * 0.14f, 0f, lb.min.z + lb.size.z * 0.3f), lb, out var chestPos))
            {
                var chest = MeshUtil.Spawn("BlockIsland_Chest", Props.Chest(), marker, layer, true);
                if (chest != null)
                {
                    chest.transform.localPosition = chestPos + new Vector3(-0.5f * scale, 0f, 0.5f * scale);
                    chest.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    chest.transform.localScale = Vector3.one * scale;
                }
            }
            if (TopPoint(piece, new Vector3(lb.max.x - lb.size.x * 0.14f, 0f, lb.min.z + lb.size.z * 0.25f), lb, out var bedPos))
            {
                var bed = MeshUtil.Spawn("BlockIsland_Bed", Props.Bed(), marker, layer, true);
                if (bed != null)
                {
                    bed.transform.localPosition = bedPos + new Vector3(-0.5f * scale, 0f, -1f * scale);
                    bed.transform.localScale = Vector3.one * scale;
                }
            }
        }

        // ───────────────────────── 远景 ─────────────────────────

        private static void MaybeIsland(Transform piece, int index)
        {
            Vector3 p = piece.position;
            float spacing = BlockIslandPlugin.IslandSpacing.Value;
            foreach (var go in IslandObjs)
                if (go != null && FlatDist(go.transform.position, p) < spacing) return;

            Vector3 fwd = Flat(piece.forward);
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            float d = BlockIslandPlugin.IslandDistance.Value;
            float side = Rng.F(index, 1, 2, _seed) < 0.5f ? -1f : 1f;
            for (int attempt = 0; attempt < 2; attempt++, side = -side)
            {
                Vector3 at = p + right * side * (d + Rng.F(index, 3, 4, _seed) * 50f) + fwd * ((Rng.F(index, 5, 6, _seed) - 0.2f) * 60f);
                if (NearTrack(at, d * 0.6f)) continue;
                SpawnIsland(at, p, _seed ^ (index * 104729 + 7));
                return;
            }
        }

        private static void SpawnIsland(Vector3 at, Vector3 faceTowards, int seed)
        {
            float b = BlockIslandPlugin.IslandBlockSize.Value;
            // 岛的最高点（含树）要比赛道低
            int maxTop = Mathf.Max(IslandGen.Sea + 12, Mathf.FloorToInt((BlockIslandPlugin.SeaDepth.Value - 4f) / b) + IslandGen.Sea);
            var grid = IslandGen.Make(seed, maxTop);
            var md = Mesher.Build(grid, new V3(-grid.W * b / 2f, -IslandGen.Sea * b, -grid.D * b / 2f), new V3(b, b, b));
            var go = MeshUtil.Spawn("BlockIsland_Island", md, _root.transform, 0, false);
            if (go == null) return;
            go.transform.position = new Vector3(at.x, _seaY, at.z);
            Vector3 look = Flat(faceTowards - at);
            go.transform.rotation = Quaternion.LookRotation(look, Vector3.up); // 瀑布和洞口（+Z）朝向赛道
            IslandObjs.Add(go);

            int max = BlockIslandPlugin.MaxIslands.Value;
            while (IslandObjs.Count > max)
            {
                if (IslandObjs[0] != null) Object.Destroy(IslandObjs[0]);
                IslandObjs.RemoveAt(0);
            }
        }

        private static void BuildSea()
        {
            const float size = 4000f, tile = 4f;
            var md = new MeshData();
            float h = size / 2f, u = size / tile;
            md.Quad(new V3(-h, 0, -h), new V3(-h, 0, h), new V3(h, 0, h), new V3(h, 0, -h),
                new V2(0, 0), new V2(0, u), new V2(u, u), new V2(u, 0), Tex.Water, new V3(0, 1, 0));
            var sea = MeshUtil.Spawn("BlockIsland_Sea", md, _root.transform, 0, false);
            if (sea != null) sea.transform.position = new Vector3(_origin.x, _seaY, _origin.z);
        }

        private static void BuildClouds()
        {
            const int n = 64;
            const float cell = 12f;
            var grid = CloudGen.Make(n, _seed ^ 0x33);
            var md = Mesher.Build(grid, new V3(-n * cell / 2f, 0, -n * cell / 2f), new V3(cell, 4f, cell));
            var go = MeshUtil.Spawn("BlockIsland_Clouds", md, _root.transform, 0, false);
            if (go == null) return;
            go.transform.position = new Vector3(_origin.x, _origin.y + 80f, _origin.z);
            _clouds = go.transform;
        }

        private static void BuildSun()
        {
            var go = new GameObject("BlockIsland_Sun");
            go.transform.SetParent(_root.transform, false);
            go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            var sun = go.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.15f;
            sun.shadows = BlockIslandPlugin.SunShadows.Value ? LightShadows.Soft : LightShadows.None;
            sun.shadowStrength = 0.55f;
        }

        // ───────────────────────── 大气 ─────────────────────────

        internal static void ApplyAtmosphere(EnvironmentDirector env)
        {
            if (!_active || _root == null || !BlockIslandPlugin.Atmosphere.Value) return;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogStartDistance = BlockIslandPlugin.FogStart.Value;
            RenderSettings.fogEndDistance = BlockIslandPlugin.FogEnd.Value;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.6f, 0.64f, 0.68f);

            Camera cam = null;
            if (env != null && MainCameraField != null)
                cam = MainCameraField.GetValue(env) as Camera;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (cam != _cam)
            {
                if (_cam != null)
                {
                    _cam.farClipPlane = _camFar;
                    _cam.backgroundColor = _camBg;
                    _cam.clearFlags = _camFlags;
                }
                _cam = cam;
                _camFar = cam.farClipPlane;
                _camBg = cam.backgroundColor;
                _camFlags = cam.clearFlags;
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = FogColor;
            cam.farClipPlane = Mathf.Max(_camFar, BlockIslandPlugin.FogEnd.Value + 40f);
        }

        // ───────────────────────── 工具 ─────────────────────────

        private static int RoomSeed()
        {
            try
            {
                if (Photon.Pun.PhotonNetwork.InRoom && Photon.Pun.PhotonNetwork.CurrentRoom != null)
                    return Photon.Pun.PhotonNetwork.CurrentRoom.Name.GetHashCode();
            }
            catch { }
            return 20261118;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-4f ? Vector3.forward : v.normalized;
        }

        private static float FlatDist(Vector3 a, Vector3 b)
        {
            a.y = 0f; b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private static bool NearTrack(Vector3 at, float radius)
        {
            foreach (var p in TrackPoints)
                if (FlatDist(p, at) < radius) return true;
            return false;
        }

        private static bool IsOurs(Transform t, Transform stop)
        {
            for (var c = t; c != null && c != stop; c = c.parent)
                if (c.name.StartsWith("BlockIsland_")) return true;
            return false;
        }

        private static bool UnderKeepRacing(Transform t, Transform stop)
        {
            for (var c = t; c != null && c != stop; c = c.parent)
                if (c.name == KeepRacingRoot) return true;
            return false;
        }

        /// <summary>赛段上可抓的物体（有自己的刚体）不碰。</summary>
        private static bool IsDynamic(Transform t, Transform stop)
        {
            for (var c = t; c != null && c != stop; c = c.parent)
                if (c.GetComponent<Rigidbody>() != null) return true;
            return false;
        }

        private static readonly string[] SpecialWords = { "arrow", "light", "lamp", "glow", "emis", "warn", "sign", "crown", "neon", "screen", "text" };

        private static bool LooksSpecial(Renderer r)
        {
            string n = r.gameObject.name.ToLowerInvariant();
            foreach (var w in SpecialWords) if (n.Contains(w)) return true;
            foreach (var m in r.sharedMaterials)
            {
                if (m == null) continue;
                string mn = m.name.ToLowerInvariant();
                foreach (var w in SpecialWords) if (mn.Contains(w)) return true;
                if (m.IsKeywordEnabled("_EMISSION")) return true;
            }
            return false;
        }

        private static Material FirstMaterial(Transform t)
        {
            if (t == null) return null;
            foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true))
                if (r != null && r.sharedMaterial != null) return r.sharedMaterial;
            return null;
        }

        /// <summary>赛段原始模型在赛段局部坐标下的包围盒（不含 ArenaKeepRacing 和本模组加的东西）。</summary>
        private static Bounds LocalBounds(Transform piece)
        {
            bool any = false;
            Vector3 min = Vector3.zero, max = Vector3.zero;
            foreach (var r in piece.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r == null || IsOurs(r.transform, piece) || UnderKeepRacing(r.transform, piece) || IsDynamic(r.transform, piece)) continue;
                Bounds b = r.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
                    Vector3 lp = piece.InverseTransformPoint(c);
                    if (!any) { min = max = lp; any = true; }
                    else { min = Vector3.Min(min, lp); max = Vector3.Max(max, lp); }
                }
            }
            if (!any) return new Bounds(new Vector3(0f, -0.25f, 0f), new Vector3(6f, 0.5f, 12f));
            var result = new Bounds();
            result.SetMinMax(min, max);
            return result;
        }

        /// <summary>从上往下打射线，找赛段自己的碰撞体表面（局部坐标）。</summary>
        internal static bool TopPoint(Transform piece, Vector3 local, Bounds lb, out Vector3 hitLocal)
        {
            hitLocal = Vector3.zero;
            Vector3 from = piece.TransformPoint(new Vector3(local.x, lb.max.y + 3f, local.z));
            var hits = Physics.RaycastAll(from, -piece.up, lb.size.y + 8f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            foreach (var h in hits)
            {
                if (h.collider == null || !h.collider.transform.IsChildOf(piece)) continue;
                if (UnderKeepRacing(h.collider.transform, piece)) continue;
                if (IsOurs(h.collider.transform, piece)) continue;
                if (h.distance < best) { best = h.distance; hitLocal = piece.InverseTransformPoint(h.point); found = true; }
            }
            return found;
        }

        /// <summary>生物贴地：可以站在跑酷块上。生物是 trigger，Ignore 会自动跳过。</summary>
        internal static bool GroundPoint(Transform piece, Vector3 local, Bounds lb, out Vector3 hitLocal)
        {
            hitLocal = Vector3.zero;
            if (piece == null) return false;
            float top = lb.max.y + 4f;
            Vector3 from = piece.TransformPoint(new Vector3(local.x, top, local.z));
            int hits = Physics.RaycastNonAlloc(from, -piece.up, GroundHits, lb.size.y + 12f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < hits; i++)
            {
                var h = GroundHits[i];
                if (h.collider == null || !h.collider.transform.IsChildOf(piece)) continue;
                if (h.distance < best) { best = h.distance; hitLocal = piece.InverseTransformPoint(h.point); found = true; }
            }
            return found;
        }

        /// <summary>
        /// 估算贴图平铺：模型可读时用「世界面积 / UV 面积」算出 1 个 UV = 多少米，
        /// 让一格草正好是 Block Size 米；不可读就用配置里的倍数。
        /// </summary>
        private static float Tiling(Transform t, Mesh mesh)
        {
            float block = BlockIslandPlugin.BlockSize.Value;
            if (mesh != null && mesh.isReadable)
            {
                var v = mesh.vertices;
                var uv = mesh.uv;
                var tris = mesh.triangles;
                if (uv != null && uv.Length == v.Length && tris.Length >= 3)
                {
                    double wa = 0, ua = 0;
                    int step = Mathf.Max(1, tris.Length / 3 / 400);
                    for (int i = 0; i + 2 < tris.Length; i += 3 * step)
                    {
                        Vector3 a = t.TransformPoint(v[tris[i]]), b = t.TransformPoint(v[tris[i + 1]]), c = t.TransformPoint(v[tris[i + 2]]);
                        wa += Vector3.Cross(b - a, c - a).magnitude * 0.5;
                        Vector2 p = uv[tris[i]], q = uv[tris[i + 1]], r = uv[tris[i + 2]];
                        ua += Mathf.Abs((q.x - p.x) * (r.y - p.y) - (r.x - p.x) * (q.y - p.y)) * 0.5;
                    }
                    if (ua > 1e-6 && wa > 1e-6)
                        return Mathf.Clamp((float)System.Math.Sqrt(wa / ua) / block, 0.1f, 400f);
                }
            }
            return Mathf.Clamp(BlockIslandPlugin.TrackTilingFallback.Value / block, 0.05f, 400f);
        }
    }
}
