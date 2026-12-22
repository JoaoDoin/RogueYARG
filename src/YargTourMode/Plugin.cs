using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine.InputSystem;
using YARG;
using YargTourMode.Config;
using YargTourMode.Core;
using YargTourMode.UI;

namespace YargTourMode
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class TourPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.yargtourmode.plugin";
        public const string PluginName = "RogueYARG";
        public const string PluginVersion = "0.1.0";

        internal static ManualLogSource Log { get; private set; }
        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            TourConfig.Bind(Config);

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(TourPlugin).Assembly);

            TourUiManager.EnsureInitialized();

            LogInfo($"{PluginName} v{PluginVersion} loaded successfully.");
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb[TourConfig.ToggleMenuKey.Value].wasPressedThisFrame)
            {
                if (GlobalVariables.Instance != null &&
                    GlobalVariables.Instance.CurrentScene == SceneIndex.Menu &&
                    !TourRunManager.IsTourGameplayActive)
                {
                    TourUiManager.ToggleFromMainMenu();
                }
            }
        }

        private void OnDestroy()
        {
            SongPreviewPlayer.Stop();
            TourRunManager.RestoreYargState();
            _harmony?.UnpatchSelf();
        }

        public static void LogInfo(string msg) => Log?.LogInfo(msg);
        public static void LogWarning(string msg) => Log?.LogWarning(msg);
        public static void LogError(string msg) => Log?.LogError(msg);
        public static void LogDebug(string msg)
        {
            if (TourConfig.VerboseLogs?.Value == true)
                Log?.LogInfo("[DEBUG] " + msg);
        }
    }
}
