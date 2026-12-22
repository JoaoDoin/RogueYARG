using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using YARG.Gameplay;
using YARG.Gameplay.HUD;
using YARG.Gameplay.Player;
using YARG.Gameplay.Visuals;
using YargTourMode.Core;
using YargTourMode.Domain.Bosses;

namespace YargTourMode.Patches
{
    /// <summary>
    /// Applies visual highway occlusion for Boss Songs (Stage Blackout, Spotlight Fade &amp; Headliner)
    /// using a perspective-fitted multi-band MaskableGraphic trapezoid aligned to HighwayCameraRendering.
    /// </summary>
    public static class BossHighwayVisualPatch
    {
        private static readonly FieldInfo HighwayRendererField =
            AccessTools.Field(typeof(TrackPlayer), "HighwayCameraRendering");
        private static readonly PropertyInfo TrackViewProp =
            AccessTools.Property(typeof(TrackPlayer), "TrackView");
        private static readonly FieldInfo TrackViewRendererField =
            AccessTools.Field(typeof(TrackView), "_highwayRenderer");
        private static readonly FieldInfo NotePoolField =
            AccessTools.Field(typeof(TrackPlayer), "NotePool");
        private static readonly PropertyInfo ZeroFadeProp =
            AccessTools.Property(typeof(TrackPlayer), "ZeroFadePosition");
        private static readonly MethodInfo FiveFretHideNotesMethod =
            AccessTools.Method(typeof(FiveFretGuitarNoteElement), "HideNotes");
        private static readonly MethodInfo FiveLaneKeysHideNotesMethod =
            AccessTools.Method(typeof(FiveLaneKeysNoteElement), "HideNotes");

        private static readonly Color32 SpotlightClear = new Color32(0, 0, 0, 0);
        private static readonly Color32 SpotlightDark = new Color32(0, 0, 0, 255);
        private static readonly Color32 BlackoutSolid = new Color32(0, 0, 0, 255);
        private static readonly Color32 BlackoutClear = new Color32(0, 0, 0, 0);

        private static GameObject _overlayCanvasObj;
        private static BossCurtainGraphic _curtainGraphic;
        private static TrackPlayer _activeTrackPlayer;
        private static HighwayCameraRendering _activeRenderer;
        private static BossModifierKind _activeVisualMode = BossModifierKind.None;
        private static bool _appliedForCurrentSong;
        private static readonly BossCurtainGraphic.CurtainRow[] _workRows = new BossCurtainGraphic.CurtainRow[4];

        private sealed class BossCurtainGraphic : MaskableGraphic
        {
            internal struct CurtainRow
            {
                public Vector2 Left;
                public Vector2 Right;
                public Color32 Color;
            }

            private readonly CurtainRow[] _rows = new CurtainRow[4];
            private int _rowCount;

            public void SetRows(CurtainRow[] source, int count)
            {
                int clamped = Mathf.Clamp(count, 0, _rows.Length);
                _rowCount = clamped;
                for (int i = 0; i < clamped; i++)
                    _rows[i] = source[i];
                SetVerticesDirty();
            }

            protected override void OnPopulateMesh(VertexHelper vh)
            {
                vh.Clear();
                if (_rowCount < 2)
                    return;

                for (int r = 0; r < _rowCount; r++)
                {
                    var v = UIVertex.simpleVert;
                    v.color = _rows[r].Color;
                    v.uv0 = Vector2.zero;

                    v.position = _rows[r].Left;
                    vh.AddVert(v);

                    v.position = _rows[r].Right;
                    vh.AddVert(v);
                }

                for (int r = 0; r < _rowCount - 1; r++)
                {
                    int tl = r * 2;
                    int tr = tl + 1;
                    int bl = (r + 1) * 2;
                    int br = bl + 1;

                    vh.AddTriangle(tl, tr, br);
                    vh.AddTriangle(tl, br, bl);
                }
            }
        }

        public static void ApplyIfNeeded(GameManager gameManager)
        {
            if (_appliedForCurrentSong && _overlayCanvasObj != null)
                return;

            if (!TourRunManager.IsTourGameplayActive || TourRunManager.BossTracker.ActiveBoss == null)
                return;

            if (TourRunManager.BossTracker.ModifierNeutralized)
                return;

            var mod = TourRunManager.BossTracker.ActiveBoss.ModifierKind;
            if (mod != BossModifierKind.StageBlackoutTop &&
                mod != BossModifierKind.SpotlightFadeBottom &&
                mod != BossModifierKind.HeadlinerCombined)
            {
                return;
            }

            if (gameManager == null || gameManager.Players == null || gameManager.Players.Count == 0)
                return;

            if (gameManager.Players[0] is not TrackPlayer trackPlayer)
                return;

            var renderer = ResolveRenderer(trackPlayer);
            if (renderer == null)
                return;

            Cleanup();

            _activeTrackPlayer = trackPlayer;
            _activeRenderer = renderer;
            _activeVisualMode = mod;
            _appliedForCurrentSong = true;

            CreateCurtainOverlay();
            TourPlugin.LogInfo($"Applied boss highway visual modifier: {mod}");
        }

        public static void UpdateOverlayPosition() => UpdateOverlay(null);

        public static void UpdateOverlay(GameManager gameManager)
        {
            if (!TourRunManager.IsTourGameplayActive)
                return;

            if (!_appliedForCurrentSong && gameManager != null)
                ApplyIfNeeded(gameManager);

            if (_overlayCanvasObj == null || _curtainGraphic == null || _activeTrackPlayer == null || _activeRenderer == null)
                return;

            bool shouldShow = gameManager == null || (!gameManager.Paused && !gameManager.PlayerHasFailed);
            if (_overlayCanvasObj.activeSelf != shouldShow)
                _overlayCanvasObj.SetActive(shouldShow);

            if (!shouldShow)
                return;

            try
            {
                const float leftX = 0.015f;
                const float rightX = 0.985f;

                if (_activeVisualMode == BossModifierKind.SpotlightFadeBottom)
                {
                    bool ok =
                        TrySampleRow(0, leftX, rightX, 0.54f, SpotlightClear) &&
                        TrySampleRow(1, leftX, rightX, 0.36f, SpotlightDark) &&
                        TrySampleRow(2, leftX, rightX, 0.07f, SpotlightDark) &&
                        TrySampleRow(3, leftX, rightX, 0.02f, SpotlightClear);

                    _curtainGraphic.SetRows(_workRows, ok ? 4 : 0);
                    HideSpotlightNotes();
                }
                else if (_activeVisualMode == BossModifierKind.StageBlackoutTop ||
                         _activeVisualMode == BossModifierKind.HeadlinerCombined)
                {
                    bool ok =
                        TrySampleRow(0, leftX, rightX, 1.05f, BlackoutSolid) &&
                        TrySampleRow(1, leftX, rightX, 0.52f, BlackoutSolid) &&
                        TrySampleRow(2, leftX, rightX, 0.40f, BlackoutClear);

                    _curtainGraphic.SetRows(_workRows, ok ? 3 : 0);
                }
            }
            catch
            {
                // Ignore transient camera initialization frames
            }
        }

        private static void HideSpotlightNotes()
        {
            if (_activeTrackPlayer == null)
                return;

            var pool = NotePoolField?.GetValue(_activeTrackPlayer) as Pool;
            var spawned = pool?.AllSpawned;
            if (spawned == null || spawned.Count == 0)
                return;

            float zeroFade = ZeroFadeProp?.GetValue(_activeTrackPlayer) is float zf && zf > TrackPlayer.STRIKE_LINE_POS
                ? zf
                : TrackPlayer.DEFAULT_ZERO_FADE_POS;
            float hideThresholdZ = Mathf.Lerp(TrackPlayer.STRIKE_LINE_POS, zeroFade, 0.36f);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] is MonoBehaviour mb && mb != null && mb.transform.localPosition.z <= hideThresholdZ)
                {
                    if (mb is FiveFretGuitarNoteElement)
                        FiveFretHideNotesMethod?.Invoke(mb, null);
                    else if (mb is FiveLaneKeysNoteElement)
                        FiveLaneKeysHideNotesMethod?.Invoke(mb, null);
                }
            }
        }

        public static void Cleanup()
        {
            if (_overlayCanvasObj != null)
            {
                UnityEngine.Object.Destroy(_overlayCanvasObj);
                _overlayCanvasObj = null;
            }

            _curtainGraphic = null;
            _activeTrackPlayer = null;
            _activeRenderer = null;
            _activeVisualMode = BossModifierKind.None;
            _appliedForCurrentSong = false;
        }

        private static HighwayCameraRendering ResolveRenderer(TrackPlayer trackPlayer)
        {
            if (HighwayRendererField?.GetValue(trackPlayer) is HighwayCameraRendering direct && direct != null)
                return direct;

            if (TrackViewProp?.GetValue(trackPlayer) is TrackView trackView &&
                TrackViewRendererField?.GetValue(trackView) is HighwayCameraRendering viewRenderer &&
                viewRenderer != null)
            {
                return viewRenderer;
            }

            return UnityEngine.Object.FindFirstObjectByType<HighwayCameraRendering>();
        }

        private static bool TrySampleRow(int rowIndex, float leftX, float rightX, float yNorm, Color32 color)
        {
            var leftNullable = _activeRenderer.GetTrackPositionScreenSpace(_activeTrackPlayer.HighwayIndex, leftX, yNorm, null);
            var rightNullable = _activeRenderer.GetTrackPositionScreenSpace(_activeTrackPlayer.HighwayIndex, rightX, yNorm, null);
            if (!leftNullable.HasValue || !rightNullable.HasValue)
                return false;

            var rect = _curtainGraphic.rectTransform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, leftNullable.Value, null, out Vector2 leftLocal) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, rightNullable.Value, null, out Vector2 rightLocal))
            {
                return false;
            }

            _workRows[rowIndex] = new BossCurtainGraphic.CurtainRow
            {
                Left = leftLocal,
                Right = rightLocal,
                Color = color
            };
            return true;
        }

        private static void CreateCurtainOverlay()
        {
            _overlayCanvasObj = new GameObject("YargTourMode_BossCurtain");
            var canvas = _overlayCanvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;

            var panel = new GameObject("Curtain");
            panel.transform.SetParent(_overlayCanvasObj.transform, false);

            var rect = panel.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.pivot = Vector2.zero;

            _curtainGraphic = panel.AddComponent<BossCurtainGraphic>();
            _curtainGraphic.raycastTarget = false;
        }
    }
}
