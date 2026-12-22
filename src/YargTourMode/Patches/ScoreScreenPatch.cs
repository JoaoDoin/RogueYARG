using System.Collections;
using HarmonyLib;
using YARG;
using YARG.Menu.ScoreScreen;
using YargTourMode.Core;

namespace YargTourMode.Patches
{
    /// <summary>
    /// Safety net: if YARG ever enters ScoreScreen while PendingScoreScreenSkip is set,
    /// wait for LoadSceneAdditive to finish before returning cleanly to Menu.
    /// </summary>
    [HarmonyPatch(typeof(ScoreScreenMenu))]
    internal static class ScoreScreenPatch
    {
        [HarmonyPatch("OnEnable")]
        [HarmonyPrefix]
        private static bool OnEnablePrefix(ScoreScreenMenu __instance)
        {
            if (!TourRunManager.PendingScoreScreenSkip)
                return true;

            TourRunManager.PendingScoreScreenSkip = false;

            var state = GlobalVariables.State;
            state.ScoreScreenStats = null;
            GlobalVariables.State = state;

            TourPlugin.LogDebug("Redirecting from ScoreScreen back to Menu (deferred) for Tour Mode result.");
            __instance.StartCoroutine(RedirectNextFrame());
            return false;
        }

        private static IEnumerator RedirectNextFrame()
        {
            yield return null;
            yield return null;
            GlobalVariables.Instance.LoadScene(SceneIndex.Menu);
        }
    }
}
