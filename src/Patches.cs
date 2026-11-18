using System;
using HarmonyLib;

namespace BlockIslandRace
{
    [HarmonyPatch(typeof(ArenaRace), "Start")]
    internal static class RaceStartPatch
    {
        private static void Postfix(ArenaRace __instance)
        {
            try { BlockWorld.Begin(__instance); }
            catch (Exception e) { BlockIslandPlugin.Warn("[BlockIsland] Begin failed: " + e); }
        }
    }

    /// <summary>
    /// 必须排在 ArenaKeepRacing 之后：它先在赛段上加跑酷块（并按原始材质/包围盒布局），
    /// 我们再换贴图、加浮空岛，不影响它的计算。
    /// </summary>
    [HarmonyPatch(typeof(ArenaRace), "RegisterTrackPiece")]
    [HarmonyAfter("yue.ArenaKeepRacing")]
    [HarmonyPriority(Priority.Last)]
    internal static class RegisterTrackPiecePatch
    {
        private static void Postfix(ArenaRace __instance, ArenaRaceTrackPiece _trackPiece)
        {
            try { BlockWorld.OnPiece(__instance, _trackPiece); }
            catch (Exception e) { BlockIslandPlugin.Warn("[BlockIsland] piece failed: " + e); }
        }
    }

    /// <summary>EnvironmentDirector 每帧会改雾和环境光，所以在它之后覆盖。</summary>
    [HarmonyPatch(typeof(EnvironmentDirector), "Update")]
    internal static class EnvironmentPatch
    {
        private static void Postfix(EnvironmentDirector __instance)
        {
            try { BlockWorld.ApplyAtmosphere(__instance); }
            catch (Exception e) { BlockIslandPlugin.Warn("[BlockIsland] atmosphere failed: " + e.Message); }
        }
    }
}
