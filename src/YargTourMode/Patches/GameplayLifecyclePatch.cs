using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using YARG;
using YARG.Core.Engine;
using YARG.Gameplay;
using YARG.Gameplay.HUD;
using YARG.Gameplay.Player;
using YARG.Menu.Navigation;
using YARG.Menu.Persistent;
using YargTourMode.Core;
using YargTourMode.Domain.Pedals;
using YargTourMode.UI;
using YargTourMode.UI.Hud;

namespace YargTourMode.Patches
{
    /// <summary>
    /// Hooks GameManager and PauseMenuManager to manage Tour Mode gameplay lifecycle:
    /// pedal setup, boss dynamic speed, SP Medic, Emergency Medkit, HUD updates,
    /// Permadeath / Second Chance on failure, and clean state restoration.
    /// </summary>
    [HarmonyPatch]
    internal static class GameplayLifecyclePatch
    {
        private static readonly MethodInfo GainStarPowerMethod =
            AccessTools.Method(typeof(BaseEngine), "GainStarPower", new[] { typeof(uint) });
        private static readonly MethodInfo AddHappinessMethod =
            AccessTools.Method(typeof(EngineManager.EngineContainer), "AddHappiness", new[] { typeof(float) });
        private static readonly FieldInfo NavButtonOnClickField =
            AccessTools.Field(typeof(NavigatableButton), "_onClick");

        private static bool _appliedPostCreateBonuses;
        private static double _lastHealSongTime;
        private static bool _confirmedGameplayQuit;

        [HarmonyPatch(typeof(GameManager), "Start")]
        [HarmonyPostfix]
        private static void GameManagerStartPostfix(GameManager __instance)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return;

            _appliedPostCreateBonuses = false;
            _lastHealSongTime = -999.0;
            _confirmedGameplayQuit = false;

            SongPreviewPlayer.Stop();
            SongPreviewPlayer.StopMenuMusicPlayer();

            TourGameplayHud.Attach(__instance);
            BossHighwayVisualPatch.Cleanup();
            BossHighwayVisualPatch.ApplyIfNeeded(__instance);
        }

        [HarmonyPatch(typeof(GameManager), "CreatePlayers")]
        [HarmonyPostfix]
        private static void CreatePlayersPostfix(GameManager __instance)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return;

            ApplyPlayerStartPedals(__instance);
        }

        private static void ApplyPlayerStartPedals(GameManager gm)
        {
            if (_appliedPostCreateBonuses || gm == null || gm.Players == null || gm.Players.Count == 0)
                return;

            var player = gm.Players[0];
            if (player?.BaseEngine == null)
                return;

            BossHighwayVisualPatch.ApplyIfNeeded(gm);
            _appliedPostCreateBonuses = true;

            // Overcharge Battery (start with 100% Star Power ready via GainStarPower so SP Ready event fires)
            if (TourRunManager.PedalRuntime.StartWithFullStarPower && player.BaseStats != null)
            {
                if (GainStarPowerMethod != null)
                    GainStarPowerMethod.Invoke(player.BaseEngine, new object[] { player.BaseEngine.TicksPerFullSpBar });
                else
                    player.BaseStats.StarPowerTickAmount = player.BaseEngine.TicksPerFullSpBar;

                TourPlugin.LogDebug($"Applied Overcharge Battery: StarPowerTickAmount -> {player.BaseStats.StarPowerTickAmount}");
            }
        }

        [HarmonyPatch(typeof(GameManager), "Update")]
        [HarmonyPostfix]
        private static void GameManagerUpdatePostfix(GameManager __instance)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance == null)
                return;

            if (!_appliedPostCreateBonuses)
                ApplyPlayerStartPedals(__instance);

            BossHighwayVisualPatch.UpdateOverlay(__instance);

            if (!__instance.IsSongStarted || __instance.Paused)
                return;

            // Dynamic Speed for Accelerando Boss
            if (TourRunManager.BossTracker.TryComputeDynamicSpeed(__instance.SongTime, __instance.SongLength, out float newSpeed))
            {
                __instance.SetSongSpeed(newSpeed);
                TourPlugin.LogDebug($"Accelerando speed updated to {newSpeed:0.00}x");
            }

            // EngineContainer Happiness effects (Emergency Medkit & SP Medic)
            var engines = __instance.EngineManager?.Engines;
            if (engines != null && engines.Count > 0)
            {
                var container = engines[0];

                // Emergency Medkit: auto-heal +40% when Happiness drops below 0.25
                if (container.Happiness < 0.25f &&
                    container.Happiness > 0.0f &&
                    TourRunManager.PedalRuntime.TryTriggerEmergencyMedkit())
                {
                    AddHappinessMethod?.Invoke(container, new object[] { 0.40f });
                    TourPlugin.LogInfo("Emergency Amp triggered! Restored +40% Rock Meter.");
                }

                // SP Vital Compressor (SP Medic): heal Rock Meter while Star Power is active
                var player = __instance.Players.Count > 0 ? __instance.Players[0] : null;
                if (TourRunManager.PedalRuntime.HasPassive(PedalIds.SpMedic) &&
                    player?.BaseStats != null &&
                    player.BaseStats.IsStarPowerActive)
                {
                    if (__instance.SongTime - _lastHealSongTime >= 0.25)
                    {
                        _lastHealSongTime = __instance.SongTime;
                        AddHappinessMethod?.Invoke(container, new object[] { 0.015f });
                    }
                }
            }

            TourGameplayHud.Refresh(__instance);
        }

        [HarmonyPatch(typeof(GameManager), "OnSongFailed")]
        [HarmonyPrefix]
        private static bool OnSongFailedPrefix(GameManager __instance)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return true;

            CaptureAndExitToMenu(__instance, failedRockMeter: true);
            return false;
        }

        [HarmonyPatch(typeof(GameManager), "EndSong")]
        [HarmonyPrefix]
        private static bool EndSongPrefix(GameManager __instance, ref bool __result)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return true;

            if (__instance.SongTime < __instance.SongLength + GameManager.SONG_END_DELAY)
                return true;

            __instance.CrowdEventHandler?.Dispose();
            CaptureAndExitToMenu(__instance, failedRockMeter: false);
            __result = true;
            return false;
        }

        [HarmonyPatch(typeof(PauseMenuManager), "Quit")]
        [HarmonyPrefix]
        private static bool PauseQuitPrefix(PauseMenuManager __instance)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return true;

            if (_confirmedGameplayQuit)
            {
                _confirmedGameplayQuit = false;
                TourRunManager.HandleManualQuitFromSong();
                return true;
            }

            var manager = __instance;
            TourUiManager.ShowGameplayQuitConfirm(() =>
            {
                _confirmedGameplayQuit = true;
                if (manager != null)
                    manager.Quit();
                else
                    TourRunManager.HandleManualQuitFromSong();
            });
            return false;
        }

        [HarmonyPatch(typeof(PauseMenuManager), "Restart")]
        [HarmonyPrefix]
        private static bool PauseManagerRestartPrefix()
        {
            return !TourRunManager.IsTourGameplayActive;
        }

        [HarmonyPatch(typeof(GenericPause), "Restart")]
        [HarmonyPrefix]
        private static bool GenericPauseRestartPrefix()
        {
            return !TourRunManager.IsTourGameplayActive;
        }

        [HarmonyPatch(typeof(GenericPause), "TogglePractice")]
        [HarmonyPrefix]
        private static bool GenericPauseTogglePracticePrefix()
        {
            return !TourRunManager.IsTourGameplayActive;
        }

        [HarmonyPatch(typeof(GenericPause), "OnEnable")]
        [HarmonyPostfix]
        private static void GenericPauseOnEnablePostfix(GenericPause __instance)
        {
            if (!TourRunManager.IsTourGameplayActive || __instance == null)
                return;

            var touchedGroups = new HashSet<NavigationGroup>();
            var buttons = __instance.GetComponentsInChildren<NavigatableButton>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                var navBtn = buttons[i];
                if (navBtn == null || !ShouldHidePauseButton(navBtn))
                    continue;

                var navGroup = navBtn.NavigationGroup ?? navBtn.GetComponentInParent<NavigationGroup>();
                if (navGroup != null)
                {
                    navGroup.RemoveNavigatable(navBtn);
                    touchedGroups.Add(navGroup);
                }

                if (navBtn.gameObject.activeSelf)
                    navBtn.gameObject.SetActive(false);
            }

            foreach (var group in touchedGroups)
            {
                if (group != null && group.SelectedBehaviour == null)
                    group.SelectFirst();
            }
        }

        private static bool ShouldHidePauseButton(NavigatableButton navBtn)
        {
            if (HasBlockedPersistentListener(NavButtonOnClickField?.GetValue(navBtn) as UnityEventBase))
                return true;

            var unityBtn = navBtn.GetComponent<Button>();
            if (unityBtn != null && HasBlockedPersistentListener(unityBtn.onClick))
                return true;

            return navBtn.name.IndexOf("Restart", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool HasBlockedPersistentListener(UnityEventBase unityEvent)
        {
            if (unityEvent == null)
                return false;

            int count = unityEvent.GetPersistentEventCount();
            for (int i = 0; i < count; i++)
            {
                string method = unityEvent.GetPersistentMethodName(i);
                if (string.Equals(method, "Restart", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(method, "TogglePractice", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        [HarmonyPatch(typeof(GameManager), "OnDestroy")]
        [HarmonyPostfix]
        private static void GameManagerDestroyPostfix()
        {
            _confirmedGameplayQuit = false;
            TourUiManager.CloseGameplayQuitConfirm();
            BossHighwayVisualPatch.Cleanup();
            TourGameplayHud.Detach();

            if (TourRunManager.IsTourGameplayActive && !TourRunManager.HasHandledCurrentSongEnd)
            {
                // Safety fallback if scene unloaded unexpectedly
                TourRunManager.HandleManualQuitFromSong();
            }
        }

        private static void CaptureAndExitToMenu(GameManager gm, bool failedRockMeter)
        {
            CaptureOutcome(gm, failedRockMeter);
            BossHighwayVisualPatch.Cleanup();
            TourGameplayHud.Detach();
            GlobalVariables.Instance.LoadScene(SceneIndex.Menu);
        }

        private static void CaptureOutcome(GameManager gm, bool failedRockMeter)
        {
            if (gm == null || TourRunManager.HasHandledCurrentSongEnd)
                return;

            var player = gm.Players != null && gm.Players.Count > 0 ? gm.Players[0] : null;
            int score = player?.Score ?? gm.BandScore;
            float stars = player?.Stars ?? gm.BandStars;
            int notesHit = player?.NotesHit ?? 0;
            int totalNotes = player?.TotalNotes ?? 0;
            int maxCombo = player?.BaseStats?.MaxCombo ?? (player?.Combo ?? 0);
            bool isFc = player?.IsFc ?? false;
            int spActivations = player?.BaseStats?.StarPowerActivationCount ?? 0;

            TourRunManager.CompleteSongOutcome(
                gm.Song,
                score,
                stars,
                notesHit,
                totalNotes,
                maxCombo,
                isFc,
                failedRockMeter,
                spActivations);
        }

        [HarmonyPatch(typeof(MusicPlayer), "OnEnable")]
        [HarmonyPrefix]
        private static bool MusicPlayerOnEnablePrefix(MusicPlayer __instance)
        {
            if (!TourRunManager.IsTourGameplayActive && !TourUiManager.IsOpen)
                return true;

            if (__instance != null && __instance.gameObject.activeSelf)
                __instance.gameObject.SetActive(false);

            return false;
        }

        [HarmonyPatch(typeof(HelpBar), "SetInfoFromScheme")]
        [HarmonyPostfix]
        private static void HelpBarSetInfoFromSchemePostfix(HelpBar __instance)
        {
            if (!TourRunManager.IsTourGameplayActive && !TourUiManager.IsOpen)
                return;

            if (__instance?.MusicPlayer != null && __instance.MusicPlayer.gameObject.activeSelf)
                __instance.MusicPlayer.gameObject.SetActive(false);
        }
    }
}
