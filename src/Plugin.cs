using System.Collections;
using BepInEx;
using BepInEx.Configuration;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;

namespace BlockIslandRace
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("yue.ArenaKeepRacing", BepInDependency.DependencyFlags.SoftDependency)]
    public class BlockIslandPlugin : BaseUnityPlugin, IOnEventCallback
    {
        public const string PluginGuid = "yue.BlockIslandRace";
        public const string PluginName = "方块岛";
        public const string PluginVersion = "1.3.1";

        internal static BlockIslandPlugin Instance;

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<bool> Atmosphere;
        internal static ConfigEntry<bool> Sea;
        internal static ConfigEntry<bool> Islands;
        internal static ConfigEntry<bool> Clouds;
        internal static ConfigEntry<bool> FloatingChunks;
        internal static ConfigEntry<bool> RetextureTrack;
        internal static ConfigEntry<bool> ParkourBlocks;
        internal static ConfigEntry<bool> StartDecor;
        internal static ConfigEntry<bool> SunShadows;
        internal static ConfigEntry<float> SeaDepth;
        internal static ConfigEntry<float> IslandDistance;
        internal static ConfigEntry<float> IslandSpacing;
        internal static ConfigEntry<float> IslandBlockSize;
        internal static ConfigEntry<int> MaxIslands;
        internal static ConfigEntry<float> BlockSize;
        internal static ConfigEntry<float> TrackTilingFallback;
        internal static ConfigEntry<float> FogStart;
        internal static ConfigEntry<float> FogEnd;
        internal static ConfigEntry<bool> MobsEnabled;
        internal static ConfigEntry<bool> MobSfxOn;
        internal static ConfigEntry<bool> HurtPlayers;
        internal static ConfigEntry<string> MobDensity;

        private void Awake()
        {
            Instance = this;
            Enabled = Config.Bind("通用", "启用", TakeOld("General", "Enabled", true),
                "败者赛车换成「方块岛」我的世界主题。岛海云是视觉，生物不挡路，会追车打人。");

            Atmosphere = Config.Bind("世界", "白天天空", TakeOld("World", "Daylight Sky", true),
                "白天天空色雾气 + 太阳光，替换赛车场原本的暗色环境。");
            Sea = Config.Bind("世界", "大海", TakeOld("World", "Sea", true), "赛道下方的大海。");
            Islands = Config.Bind("世界", "丛林岛", TakeOld("World", "Jungle Islands", true),
                "赛道两侧远处的丛林岛（沙滩、瀑布、洞口、丛林树）。");
            Clouds = Config.Bind("世界", "云层", TakeOld("World", "Clouds", true), "方块云层。");
            SunShadows = Config.Bind("世界", "太阳投影", TakeOld("World", "Sun Shadows", true), "太阳投影。低配可关。");
            SeaDepth = Config.Bind("世界", "海面深度", TakeOld("World", "Sea Depth", 60f),
                new ConfigDescription("海面在赛道起点下方多少米。岛的最高点会低于赛道。", new AcceptableValueRange<float>(20f, 200f)));
            IslandDistance = Config.Bind("世界", "岛屿距离", TakeOld("World", "Island Distance", 120f),
                new ConfigDescription("岛离赛道的横向距离（米）。", new AcceptableValueRange<float>(60f, 400f)));
            IslandSpacing = Config.Bind("世界", "岛屿间距", TakeOld("World", "Island Spacing", 170f),
                new ConfigDescription("两座岛之间最少相隔多少米。", new AcceptableValueRange<float>(80f, 600f)));
            IslandBlockSize = Config.Bind("世界", "岛方块大小", TakeOld("World", "Island Block Size", 2f),
                new ConfigDescription("远处岛的方块边长（米）。", new AcceptableValueRange<float>(1f, 4f)));
            MaxIslands = Config.Bind("世界", "最多岛屿", TakeOld("World", "Max Islands", 10),
                new ConfigDescription("同时存在的岛最多几座，超出会删掉最早的。", new AcceptableValueRange<int>(1, 30)));
            FogStart = Config.Bind("世界", "雾起始", TakeOld("World", "Fog Start", 60f), "雾起始距离。");
            FogEnd = Config.Bind("世界", "雾结束", TakeOld("World", "Fog End", 520f), "雾结束距离（也是可视距离）。");

            FloatingChunks = Config.Bind("赛道", "赛段下浮空岛", TakeOld("Track", "Floating Island Under Track", true),
                "每个赛段下面挂一块浮空岛（草、泥土、石头、煤矿）。");
            RetextureTrack = Config.Bind("赛道", "赛道换贴图", TakeOld("Track", "Retexture Track", true),
                "赛段地面换成草方块贴图，墙换成木板。");
            ParkourBlocks = Config.Bind("赛道", "跑酷草方块", TakeOld("Track", "Parkour Grass Blocks", true),
                "败者赛车的跑酷块换成草方块（顶草、侧草边、下泥土）。");
            StartDecor = Config.Bind("赛道", "起点箱子和床", TakeOld("Track", "Start Chest And Bed", true),
                "起点放箱子和床。");
            BlockSize = Config.Bind("赛道", "方块大小", TakeOld("Track", "Block Size", 1f),
                new ConfigDescription("赛段上方块的边长（米）。", new AcceptableValueRange<float>(0.25f, 4f)));
            TrackTilingFallback = Config.Bind("赛道", "贴图平铺", TakeOld("Track", "Track Tiling Fallback", 1f),
                new ConfigDescription("赛段模型不可读时的贴图平铺倍数。草方块看起来太大就调大，太碎就调小。",
                    new AcceptableValueRange<float>(0.05f, 50f)));

            MobsEnabled = Config.Bind("生物", "启用生物", true,
                "赛道上刷苦力怕 / 僵尸 / 骷髅 / 末影人 / 铁傀儡 / 村民。触发器不挡路；高速撞击可撞死。苦力怕爆炸会推车并扣血。");
            MobSfxOn = Config.Bind("生物", "音效", true, "生物的嘶声、爆炸、呻吟等（原创合成，不是 Minecraft 原版音效）。");
            HurtPlayers = Config.Bind("生物", "生物伤人", true, "打中赛车时扣玩家血。关掉就只推车。");
            MobDensity = Config.Bind("生物", "密度", "中",
                new ConfigDescription("每个赛段刷多少生物。", new AcceptableValueList<string>("少", "中", "多", "超多")));

            new Harmony(PluginGuid).PatchAll();
            Logger.LogInfo($"{PluginName} {PluginVersion} loaded.");
        }

        private void Start()
        {
            try { PhotonNetwork.AddCallbackTarget(this); } catch { }
            StartCoroutine(MobSfx.Preload());
        }

        private void OnDestroy()
        {
            try { PhotonNetwork.RemoveCallbackTarget(this); } catch { }
        }

        public void OnEvent(EventData photonEvent)
        {
            MobNet.OnEvent(photonEvent);
        }

        private void Update()
        {
            BlockWorld.Tick();
        }

        internal static void Log(string m)
        {
            if (Instance != null) Instance.Logger.LogInfo(m);
        }

        internal static void Warn(string m)
        {
            if (Instance != null) Instance.Logger.LogWarning(m);
        }

        private T TakeOld<T>(string section, string key, T fallback)
        {
            var def = new ConfigDefinition(section, key);
            if (!Config.ContainsKey(def)) return fallback;
            ConfigEntry<T> entry = Config.Bind(section, key, fallback);
            T value = entry.Value;
            Config.Remove(def);
            return value;
        }
    }
}
