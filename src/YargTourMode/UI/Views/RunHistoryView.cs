using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;
using YargTourMode.Localization;

namespace YargTourMode.UI.Views
{
    public sealed class RunHistoryView
    {
        private Transform _listContainer;
        private Button _backBtn;

        public GameObject Root { get; private set; }

        public void Build(Transform parent)
        {
            Root = new GameObject("RunHistoryView", typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            TourUiTheme.StretchFull((RectTransform)Root.transform);

            TourUiTheme.AddVLayout(Root, 14f, new RectOffset(36, 36, 26, 24));

            var header = TourUiTheme.CreateText(Root.transform, "Header", TourLoc.Get("history_header"), 30f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(header.gameObject, minH: 40f, prefH: 40f);

            var listPanel = TourUiTheme.CreatePanel(Root.transform, "ListPanel", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(listPanel.gameObject, minH: 360f, flexH: 1f);
            TourUiTheme.AddVLayout(listPanel.gameObject, 8f, new RectOffset(14, 14, 14, 14));
            _listContainer = listPanel;

            _backBtn = TourUiTheme.CreateButton(Root.transform, "BackBtn", TourLoc.Get("nav_back"), TourUiTheme.ButtonPrimaryBg, OnBackClicked, 20f);
            TourUiTheme.AddLayout(_backBtn.gameObject, minH: 52f, prefH: 52f);
        }

        public void Show()
        {
            Root.SetActive(true);
            Refresh();
            TourNavigationHelper.SetHandlers(
                onConfirm: OnBackClicked,
                onBack: OnBackClicked);
        }

        public void Hide()
        {
            Root.SetActive(false);
        }

        public void Refresh()
        {
            foreach (Transform child in _listContainer)
                UnityEngine.Object.Destroy(child.gameObject);

            List<RunHistoryEntry> entries = TourRunManager.GetHistory();
            if (entries.Count == 0)
            {
                var empty = TourUiTheme.CreateText(_listContainer, "Empty", TourLoc.Get("history_empty"), 20f, TourUiTheme.TextMuted, TextAlignmentOptions.Center);
                TourUiTheme.AddLayout(empty.gameObject, minH: 60f, prefH: 60f);
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
                return;
            }

            int shown = Math.Min(entries.Count, 8);
            for (int i = 0; i < shown; i++)
            {
                var e = entries[i];
                var row = TourUiTheme.CreatePanel(_listContainer, $"Row_{i}", TourUiTheme.PanelBg);
                TourUiTheme.AddLayout(row.gameObject, minH: 48f, prefH: 48f);

                string badge = e.Victory
                    ? $"<color=#34D399>[{TourLoc.Get("history_win")}]</color>"
                    : $"<color=#EF4444>[{TourLoc.Get("history_loss")}]</color>";

                var dt = new DateTime(e.FinishedUtcTicks, DateTimeKind.Utc).ToLocalTime();
                var sb = new StringBuilder();
                sb.Append($"{badge}  <b>{e.ProfileName}</b> ({e.Instrument} / {e.Difficulty})  •  ");
                sb.Append($"Set {e.ReachedSet}/{e.TotalSets}  •  ");
                sb.Append($"<color=#FACC15>{e.TotalStarsEarned}*</color>  •  ");
                sb.Append($"{e.TotalScore:N0} pts  •  {dt:yyyy-MM-dd HH:mm}");

                if (e.FinalPassives != null && e.FinalPassives.Count > 0)
                {
                    sb.Append("  |  ");
                    for (int p = 0; p < e.FinalPassives.Count; p++)
                    {
                        var def = PedalRegistry.GetById(e.FinalPassives[p]);
                        if (p > 0) sb.Append(", ");
                        sb.Append(def != null ? def.ShortBadge : e.FinalPassives[p]);
                    }
                }

                var txt = TourUiTheme.CreateText(row, "Info", sb.ToString(), 15f, TourUiTheme.TextPrimary, TextAlignmentOptions.Left);
                TourUiTheme.StretchFull(txt.rectTransform, 10f);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
        }

        private void OnBackClicked()
        {
            TourUiManager.ShowPhase(TourPhase.RunSetup);
        }
    }
}
