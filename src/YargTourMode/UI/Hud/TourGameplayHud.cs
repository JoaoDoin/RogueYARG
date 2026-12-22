using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Gameplay;
using YargTourMode.Core;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Pedals;
using YargTourMode.Localization;

namespace YargTourMode.UI.Hud
{
    /// <summary>
    /// Compact non-intrusive gameplay HUD showing Tour set progress, Boss goal status in real time,
    /// and active passive/consumable pedal badges.
    /// </summary>
    public static class TourGameplayHud
    {
        private static GameObject _canvasObj;
        private static RectTransform _panelRect;
        private static TextMeshProUGUI _headerText;
        private static TextMeshProUGUI _bossText;
        private static TextMeshProUGUI _pedalsText;
        private static float _lastRefreshTime;
        private static string _lastPedalsSnapshot;

        public static void Attach(GameManager gm)
        {
            Detach();
            if (!TourRunManager.IsTourGameplayActive || TourRunManager.ActiveRun == null)
                return;

            _canvasObj = new GameObject("YargTourMode_GameplayHud");
            var canvas = _canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;

            var scaler = _canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var panel = TourUiTheme.CreatePanel(_canvasObj.transform, "HudPanel", new Color(0.05f, 0.07f, 0.12f, 0.85f));
            _panelRect = panel;
            panel.anchorMin = new Vector2(1f, 1f);
            panel.anchorMax = new Vector2(1f, 1f);
            panel.pivot = new Vector2(1f, 1f);
            panel.anchoredPosition = new Vector2(-24f, -315f);
            panel.sizeDelta = new Vector2(420f, 175f);
            TourUiTheme.AddOutline(panel.gameObject, TourRunManager.ActiveRun.IsBossSong ? TourUiTheme.BossRed : TourUiTheme.AccentCyan, 1.5f);

            TourUiTheme.AddVLayout(panel.gameObject, 6f, new RectOffset(14, 14, 10, 10));
            var fitter = panel.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _headerText = TourUiTheme.CreateText(panel, "Header", "", 18f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(_headerText.gameObject, minH: 24f, prefH: 24f);

            _bossText = TourUiTheme.CreateText(panel, "BossGoal", "", 16f, TourUiTheme.TextPrimary, TextAlignmentOptions.Left, FontStyles.Normal);
            TourUiTheme.AddLayout(_bossText.gameObject, minH: 24f);

            _pedalsText = TourUiTheme.CreateText(panel, "Pedals", "", 15f, TourUiTheme.TextMuted, TextAlignmentOptions.Left, FontStyles.Normal);
            TourUiTheme.AddLayout(_pedalsText.gameObject, minH: 20f);

            _lastRefreshTime = -1f;
            _lastPedalsSnapshot = null;
            Refresh(gm);
        }

        public static void Refresh(GameManager gm)
        {
            if (_canvasObj == null || TourRunManager.ActiveRun == null)
                return;

            if (Time.unscaledTime - _lastRefreshTime < 0.15f)
                return;
            _lastRefreshTime = Time.unscaledTime;

            var run = TourRunManager.ActiveRun;
            string bossTag = run.IsBossSong ? $" • <color=#EF4444>{TourLoc.Get("draft_boss_badge")}</color>" : "";
            _headerText.text = TourLoc.Format("draft_header", run.CurrentSetIndex + 1, run.TotalSets, run.CurrentSongIndex + 1, run.SongsPerSet) + bossTag;

            var player = gm?.Players != null && gm.Players.Count > 0 ? gm.Players[0] : null;
            float stars = player?.Stars ?? 0f;
            int maxCombo = player?.BaseStats?.MaxCombo ?? (player?.Combo ?? 0);
            int hit = player?.NotesHit ?? 0;
            int total = player?.TotalNotes ?? 0;
            float acc = total > 0 ? (hit * 100f) / total : 100f;

            var tracker = TourRunManager.BossTracker;
            if (tracker.ActiveBoss != null)
            {
                var boss = tracker.ActiveBoss;
                bool passing = tracker.EvaluateGoal(stars, maxCombo, acc);
                string colorHex = passing ? "#34D399" : "#FBBF24";
                string goalLine = boss.GoalKind switch
                {
                    BossGoalKind.MinStars => TourLoc.Format("hud_boss_goal_stars", tracker.EffectivePrimaryGoal, stars),
                    BossGoalKind.MinMaxCombo => TourLoc.Format("hud_boss_goal_combo", (int)tracker.EffectivePrimaryGoal, maxCombo),
                    BossGoalKind.MinAccuracyPercent => TourLoc.Format("hud_boss_goal_acc", tracker.EffectivePrimaryGoal, acc),
                    BossGoalKind.MinStarsAndAccuracy => TourLoc.Format("hud_boss_goal_dual", tracker.EffectivePrimaryGoal, tracker.EffectiveSecondaryGoal, stars, acc),
                    _ => ""
                };

                string modLine = tracker.ModifierNeutralized
                    ? $"<color=#38BDF8>{TourLoc.Get("hud_neutralized")}</color>"
                    : TourLoc.Get(boss.NameKey);

                _bossText.text = $"{modLine}\n<color={colorHex}>{goalLine}</color>";
                _bossText.gameObject.SetActive(true);
            }
            else
            {
                _bossText.text = $"<color=#34D399>${run.Cash:N0}</color>  |  +{TourRunManager.PedalRuntime.BonusPointsEarnedThisSong:N0} bonus pts";
                _bossText.gameObject.SetActive(true);
            }

            var sb = new StringBuilder();
            foreach (var id in run.OwnedPassives)
            {
                var def = PedalRegistry.GetById(id);
                if (def == null) continue;
                string rarityHex = ColorUtility.ToHtmlStringRGB(TourUiTheme.GetRarityColor(def.Rarity));
                if (sb.Length > 0) sb.Append('\n');
                sb.Append($"<color=#{rarityHex}>•</color> {TourLoc.Get(def.NameKey)}");
            }

            var pr = TourRunManager.PedalRuntime;
            if (pr.ComboShieldRemaining > 0 || pr.ComboShieldTriggered)
                AppendConsumableLine(sb, PedalIds.ComboShield, "#38BDF8", $"({pr.ComboShieldRemaining}/{PedalRuntimeContext.ComboShieldMaxCharges})");
            if (pr.SecondChanceAvailable)
                AppendConsumableLine(sb, PedalIds.SecondChanceEncore, "#A855F7", null);
            if (pr.EmergencyMedkitAvailable)
                AppendConsumableLine(sb, PedalIds.EmergencyMedkit, "#34D399", null);
            else if (pr.EmergencyMedkitUsed)
                AppendConsumableLine(sb, PedalIds.EmergencyMedkit, "#FBBF24", $"({TourLoc.Get("hud_medkit_used")})");
            if (pr.StartWithFullStarPower)
                AppendConsumableLine(sb, PedalIds.OverchargeBattery, "#38BDF8", null);
            if (pr.BossModifierNeutralized)
                AppendConsumableLine(sb, PedalIds.NoiseGate, "#38BDF8", null);

            string pedalsStr = sb.Length > 0 ? sb.ToString() : TourLoc.Get("pedalboard_empty");
            if (pedalsStr != _lastPedalsSnapshot)
            {
                _lastPedalsSnapshot = pedalsStr;
                _pedalsText.text = pedalsStr;
                if (_panelRect != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(_panelRect);
            }
        }

        private static void AppendConsumableLine(StringBuilder sb, string pedalId, string colorHex, string suffix)
        {
            var def = PedalRegistry.GetById(pedalId);
            if (def == null) return;
            if (sb.Length > 0) sb.Append('\n');
            string name = TourLoc.Get(def.NameKey);
            if (string.IsNullOrEmpty(suffix))
                sb.Append($"<color={colorHex}>• {name}</color>");
            else
                sb.Append($"<color={colorHex}>• {name} {suffix}</color>");
        }

        public static void Detach()
        {
            if (_canvasObj != null)
            {
                Object.Destroy(_canvasObj);
                _canvasObj = null;
            }
            _panelRect = null;
            _headerText = null;
            _bossText = null;
            _pedalsText = null;
            _lastPedalsSnapshot = null;
        }
    }
}
