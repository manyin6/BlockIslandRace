using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace BlockIslandRace
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("yue.ArenaKeepRacing", BepInDependency.DependencyFlags.SoftDependency)]
    public class BlockIslandPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "yue.BlockIslandRace";
        public const string PluginName = "BlockIslandRace";
        public const string PluginVersion = "1.0.0";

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

        private void Awake()
        {
            Instance = this;
            Enabled = Config.Bind("General", "Enabled", true, "败者赛车换成「方块岛」我的世界主题。纯本地视觉，不改比赛逻辑。");

            Atmosphere = Config.Bind("World", "Daylight Sky", true, "白天天空色雾气 + 太阳光，替换赛车场原本的暗色环境。");
            Sea = Config.Bind("World", "Sea", true, "赛道下方的大海。");
            Islands = Config.Bind("World", "Jungle Islands", true, "赛道两侧远处的丛林岛（沙滩、瀑布、洞口、丛林树）。");
            Clouds = Config.Bind("World", "Clouds", true, "方块云层。");
            SunShadows = Config.Bind("World", "Sun Shadows", true, "太阳投影。低配可关。");
            SeaDepth = Config.Bind("World", "Sea Depth", 60f,
                new ConfigDescription("海面在赛道起点下方多少米。岛的最高点会低于赛道。", new AcceptableValueRange<float>(20f, 200f)));
            IslandDistance = Config.Bind("World", "Island Distance", 120f,
                new ConfigDescription("岛离赛道的横向距离（米）。", new AcceptableValueRange<float>(60f, 400f)));
            IslandSpacing = Config.Bind("World", "Island Spacing", 170f,
                new ConfigDescription("两座岛之间最少相隔多少米。", new AcceptableValueRange<float>(80f, 600f)));
            IslandBlockSize = Config.Bind("World", "Island Block Size", 2f,
                new ConfigDescription("远处岛的方块边长（米）。", new AcceptableValueRange<float>(1f, 4f)));
            MaxIslands = Config.Bind("World", "Max Islands", 10,
                new ConfigDescription("同时存在的岛最多几座，超出会删掉最早的。", new AcceptableValueRange<int>(1, 30)));
            FogStart = Config.Bind("World", "Fog Start", 60f, "雾起始距离。");
            FogEnd = Config.Bind("World", "Fog End", 520f, "雾结束距离（也是可视距离）。");

            FloatingChunks = Config.Bind("Track", "Floating Island Under Track", true, "每个赛段下面挂一块浮空岛（草、泥土、石头、煤矿）。");
            RetextureTrack = Config.Bind("Track", "Retexture Track", true, "赛段地面换成草方块贴图，墙换成木板。");
            ParkourBlocks = Config.Bind("Track", "Parkour Grass Blocks", true, "ArenaKeepRacing 的跑酷块换成草方块（顶草、侧草边、下泥土）。");
            StartDecor = Config.Bind("Track", "Start Chest And Bed", true, "起点放箱子和床。");
            BlockSize = Config.Bind("Track", "Block Size", 1f,
                new ConfigDescription("赛段上方块的边长（米）。", new AcceptableValueRange<float>(0.25f, 4f)));
            TrackTilingFallback = Config.Bind("Track", "Track Tiling Fallback", 1f,
                new ConfigDescription("赛段模型不可读时的贴图平铺倍数。草方块看起来太大就调大，太碎就调小。",
                    new AcceptableValueRange<float>(0.05f, 50f)));

            new Harmony(PluginGuid).PatchAll();
            Logger.LogInfo($"{PluginName} {PluginVersion} loaded.");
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
    }
}
