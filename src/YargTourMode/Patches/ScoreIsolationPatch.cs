using HarmonyLib;
using YARG.Core.Replays;
using YARG.Gameplay;
using YargTourMode.Core;

namespace YargTourMode.Patches
{
    /// <summary>
    /// Isolates YARG's normal high-score database and replay history from modified Tour Mode runs.
    /// </summary>
    [HarmonyPatch(typeof(GameManager))]
    internal static class ScoreIsolationPatch
    {
        [HarmonyPatch("RecordScores")]
        [HarmonyPrefix]
        private static bool RecordScoresPrefix()
        {
            if (TourRunManager.IsTourGameplayActive)
            {
                TourPlugin.LogDebug("Suppressed GameManager.RecordScores during Tour Mode.");
                return false;
            }
            return true;
        }

        [HarmonyPatch("SaveReplay")]
        [HarmonyPrefix]
        private static bool SaveReplayPrefix(ref ReplayInfo __result)
        {
            if (TourRunManager.IsTourGameplayActive)
            {
                TourPlugin.LogDebug("Suppressed GameManager.SaveReplay during Tour Mode.");
                __result = null;
                return false;
            }
            return true;
        }
    }
}
