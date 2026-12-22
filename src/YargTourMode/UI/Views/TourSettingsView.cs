using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Localization;

namespace YargTourMode.UI.Views
{
    public sealed class TourSettingsView
    {
        private TextMeshProUGUI _installedSongsText;
        private TextMeshProUGUI _statusText;
        private Button _autoStrumBtn;
        private Image _autoStrumBg;
        private Outline _autoStrumOutline;
        private TextMeshProUGUI _autoStrumLabel;
        private Button _backBtn;
        private Outline _backOutline;

        private enum FocusRow
        {
            TourLength = 0,
            AutoStrum = 1,
            Back = 2
        }

        private readonly List<OptionWidget> _optionWidgets = new List<OptionWidget>();
        private int _focusedOptionIndex = 0;
        private FocusRow _focusRow = FocusRow.TourLength;
        private bool _showSavedMessage = false;
        private int _lastSavedCount = TourSettingsRules.DefaultSongCount;

        public GameObject Root { get; private set; }

        private sealed class OptionWidget
        {
            public int SongCount;
            public Button Button;
            public Image Background;
            public Outline Outline;
            public TextMeshProUGUI Label;
            public bool Selectable;
        }

        public void Build(Transform parent)
        {
            Root = new GameObject("TourSettingsView", typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            TourUiTheme.StretchFull((RectTransform)Root.transform);

            TourUiTheme.AddVLayout(Root, 14f, new RectOffset(44, 44, 26, 24));

            var header = TourUiTheme.CreateText(
                Root.transform,
                "Header",
                TourLoc.Get("settings_header"),
                32f,
                TourUiTheme.AccentCyan,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            TourUiTheme.AddLayout(header.gameObject, minH: 42f, prefH: 42f);

            _installedSongsText = TourUiTheme.CreateText(
                Root.transform,
                "InstalledSongs",
                "",
                20f,
                TourUiTheme.TextPrimary);
            TourUiTheme.AddLayout(_installedSongsText.gameObject, minH: 30f, prefH: 30f);

            var card = TourUiTheme.CreatePanel(Root.transform, "TourLengthCard", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(card.gameObject, minH: 230f, prefH: 240f);
            TourUiTheme.AddVLayout(card.gameObject, 12f, new RectOffset(24, 24, 18, 18));
            TourUiTheme.AddOutline(card.gameObject, TourUiTheme.AccentCyan, 1.5f);

            var sectionTitle = TourUiTheme.CreateText(
                card,
                "SectionTitle",
                TourLoc.Get("settings_tour_length_title"),
                22f,
                TourUiTheme.TextPrimary,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            TourUiTheme.AddLayout(sectionTitle.gameObject, minH: 30f, prefH: 30f);

            var noteText = TourUiTheme.CreateText(
                card,
                "NextRunNote",
                TourLoc.Get("settings_next_run_note"),
                17f,
                TourUiTheme.TextMuted,
                TextAlignmentOptions.Left,
                FontStyles.Normal);
            TourUiTheme.AddLayout(noteText.gameObject, minH: 26f, prefH: 26f);

            var optionsRow = new GameObject("OptionsRow", typeof(RectTransform));
            optionsRow.transform.SetParent(card, false);
            TourUiTheme.AddHLayout(optionsRow, 16f, expandWidth: true, expandHeight: true);
            TourUiTheme.AddLayout(optionsRow, minH: 102f, prefH: 106f);

            _optionWidgets.Clear();
            foreach (int songCount in TourSettingsRules.AllowedSongCounts)
            {
                int capturedCount = songCount;
                var btn = TourUiTheme.CreateButton(
                    optionsRow.transform,
                    $"Option_{songCount}",
                    "",
                    TourUiTheme.ButtonBg,
                    () => OnOptionClicked(capturedCount),
                    19f);
                TourUiTheme.AddLayout(btn.gameObject, minH: 92f, prefH: 100f, flexW: 1f);

                var outline = TourUiTheme.AddOutline(btn.gameObject, Color.clear, 2.5f);
                var label = btn.GetComponentInChildren<TextMeshProUGUI>();
                label.richText = true;
                label.alignment = TextAlignmentOptions.Center;

                _optionWidgets.Add(new OptionWidget
                {
                    SongCount = songCount,
                    Button = btn,
                    Background = btn.GetComponent<Image>(),
                    Outline = outline,
                    Label = label,
                    Selectable = true
                });
            }

            _statusText = TourUiTheme.CreateText(
                card,
                "StatusText",
                "",
                17f,
                TourUiTheme.TextMuted,
                TextAlignmentOptions.Left,
                FontStyles.Normal);
            TourUiTheme.AddLayout(_statusText.gameObject, minH: 48f, prefH: 52f);

            var autoStrumCard = TourUiTheme.CreatePanel(Root.transform, "AutoStrumCard", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(autoStrumCard.gameObject, minH: 126f, prefH: 134f);
            var autoStrumLayout = TourUiTheme.AddHLayout(
                autoStrumCard.gameObject,
                20f,
                new RectOffset(24, 24, 18, 18),
                expandWidth: false,
                expandHeight: false);
            autoStrumLayout.childAlignment = TextAnchor.MiddleCenter;
            TourUiTheme.AddOutline(autoStrumCard.gameObject, TourUiTheme.AccentCyan, 1.5f);

            var autoStrumTextGroup = new GameObject("AutoStrumTextGroup", typeof(RectTransform));
            autoStrumTextGroup.transform.SetParent(autoStrumCard, false);
            TourUiTheme.AddVLayout(autoStrumTextGroup, 6f);
            TourUiTheme.AddLayout(autoStrumTextGroup, flexW: 1f);

            var autoStrumTitle = TourUiTheme.CreateText(
                autoStrumTextGroup.transform,
                "AutoStrumTitle",
                TourLoc.Get("settings_autostrum_title"),
                22f,
                TourUiTheme.TextPrimary,
                TextAlignmentOptions.Left,
                FontStyles.Bold);
            TourUiTheme.AddLayout(autoStrumTitle.gameObject, minH: 30f, prefH: 30f);

            var autoStrumDesc = TourUiTheme.CreateText(
                autoStrumTextGroup.transform,
                "AutoStrumDesc",
                TourLoc.Get("settings_autostrum_desc"),
                16f,
                TourUiTheme.TextMuted,
                TextAlignmentOptions.Left,
                FontStyles.Normal);
            autoStrumDesc.textWrappingMode = TextWrappingModes.Normal;
            TourUiTheme.AddLayout(autoStrumDesc.gameObject, minH: 44f, prefH: 50f);

            _autoStrumBtn = TourUiTheme.CreateButton(
                autoStrumCard,
                "AutoStrumToggleBtn",
                "",
                TourUiTheme.ButtonBg,
                OnAutoStrumToggled,
                20f);
            TourUiTheme.AddLayout(_autoStrumBtn.gameObject, minW: 210f, prefW: 220f, minH: 60f, prefH: 64f, flexW: 0f);
            _autoStrumBg = _autoStrumBtn.GetComponent<Image>();
            _autoStrumOutline = TourUiTheme.AddOutline(_autoStrumBtn.gameObject, Color.clear, 2.5f);
            _autoStrumLabel = _autoStrumBtn.GetComponentInChildren<TextMeshProUGUI>();
            _autoStrumLabel.alignment = TextAlignmentOptions.Center;

            TourUiTheme.AddFlexibleSpacer(Root.transform);

            _backBtn = TourUiTheme.CreateButton(
                Root.transform,
                "BackBtn",
                TourLoc.Get("nav_back"),
                TourUiTheme.ButtonPrimaryBg,
                OnBackClicked,
                22f);
            TourUiTheme.AddLayout(_backBtn.gameObject, minH: 54f, prefH: 54f);
            _backOutline = TourUiTheme.AddOutline(_backBtn.gameObject, Color.clear, 2.5f);
        }

        public void Show()
        {
            Root.SetActive(true);
            _showSavedMessage = false;
            _focusRow = FocusRow.TourLength;
            Refresh();
            SelectInitialFocus();
            UpdateFocusVisuals();
            BindNavigation();
        }

        public void Hide()
        {
            Root.SetActive(false);
        }

        public void Refresh()
        {
            int installed = TourRunManager.GetTotalInstalledSongs();
            int configured = TourRunManager.GetConfiguredTourSongCount();
            int effective = TourSettingsRules.GetEffectiveSongCount(configured, installed);

            _installedSongsText.text = TourLoc.Format("settings_installed_songs", $"<color=#38BDF8>{installed}</color>");

            bool anyLocked = false;
            for (int i = 0; i < _optionWidgets.Count; i++)
            {
                var w = _optionWidgets[i];
                bool selectable = TourSettingsRules.IsOptionSelectable(w.SongCount, installed);
                bool isSelected = selectable && w.SongCount == effective;
                w.Selectable = selectable;
                w.Button.interactable = selectable;
                if (!selectable) anyLocked = true;

                string title = TourLoc.Format("settings_option_songs", w.SongCount);
                string defaultTag = w.SongCount == TourSettingsRules.DefaultSongCount
                    ? $" <color=#FACC15>({TourLoc.Get("settings_option_default_tag")})</color>"
                    : "";

                if (selectable)
                {
                    int sets = TourSettingsRules.ToSetsCount(w.SongCount);
                    string detail = TourLoc.Format("settings_option_sets_detail", sets, TourSettingsRules.StandardSongsPerSet);
                    w.Label.text = $"<b>{title}</b>{defaultTag}\n<size=14><color=#CBD5E1>{detail}</color></size>";
                    w.Background.color = isSelected ? TourUiTheme.ButtonPrimaryBg : TourUiTheme.ButtonBg;
                }
                else
                {
                    string locked = TourLoc.Format("settings_option_locked", w.SongCount);
                    w.Label.text = $"<color=#94A3B8><b>{title}</b></color>\n<size=14><color=#64748B>{locked}</color></size>";
                    w.Background.color = new Color(0.10f, 0.12f, 0.16f, 0.72f);
                }
            }

            var lines = new List<string>();
            if (effective < TourSettingsRules.MinAllowedSongCount)
            {
                lines.Add($"<color=#EF4444><b>{TourLoc.Format("settings_warning_too_few", installed)}</b></color>");
            }
            else
            {
                if (_showSavedMessage)
                {
                    int savedSets = TourSettingsRules.ToSetsCount(_lastSavedCount);
                    lines.Add($"<color=#34D399><b>{TourLoc.Format("settings_saved_status", _lastSavedCount, savedSets)}</b></color>");
                }

                var activeOrSaved = TourRunManager.ActiveRun ?? TourRunManager.Persistence.LoadActiveRun();
                if (activeOrSaved != null &&
                    activeOrSaved.Phase != TourPhase.Idle &&
                    activeOrSaved.Phase != TourPhase.RunVictory &&
                    activeOrSaved.Phase != TourPhase.RunGameOver)
                {
                    lines.Add($"<color=#FACC15>{TourLoc.Format("settings_info_active_run", activeOrSaved.TotalSongsInRun, effective)}</color>");
                }

                if (anyLocked)
                {
                    lines.Add($"<color=#94A3B8>{TourLoc.Format("settings_info_some_locked", installed)}</color>");
                }
            }

            _statusText.text = string.Join("\n", lines);

            if (_autoStrumBtn != null)
            {
                bool autoStrumEnabled = TourRunManager.IsAutoStrummingEnabled;
                _autoStrumLabel.text = TourLoc.Get(autoStrumEnabled ? "settings_toggle_on" : "settings_toggle_off");
                _autoStrumBg.color = autoStrumEnabled
                    ? new Color(0.11f, 0.50f, 0.34f, 1.0f)
                    : TourUiTheme.ButtonBg;
            }

            if (_focusRow == FocusRow.TourLength &&
                (_focusedOptionIndex < 0 || _focusedOptionIndex >= _optionWidgets.Count || !_optionWidgets[_focusedOptionIndex].Selectable))
            {
                SelectInitialFocus();
            }

            UpdateFocusVisuals();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
        }

        private void SelectInitialFocus()
        {
            int effective = TourRunManager.GetEffectiveTourSongCount();
            for (int i = 0; i < _optionWidgets.Count; i++)
            {
                if (_optionWidgets[i].Selectable && _optionWidgets[i].SongCount == effective)
                {
                    _focusedOptionIndex = i;
                    _focusRow = FocusRow.TourLength;
                    return;
                }
            }

            for (int i = 0; i < _optionWidgets.Count; i++)
            {
                if (_optionWidgets[i].Selectable)
                {
                    _focusedOptionIndex = i;
                    _focusRow = FocusRow.TourLength;
                    return;
                }
            }

            _focusRow = FocusRow.AutoStrum;
        }

        private void MoveHorizontalFocus(int delta)
        {
            if (_focusRow == FocusRow.AutoStrum)
            {
                OnAutoStrumToggled();
                return;
            }

            if (_focusRow != FocusRow.TourLength)
                return;

            for (int tries = 1; tries <= _optionWidgets.Count; tries++)
            {
                int idx = (_focusedOptionIndex + (delta * tries) + (_optionWidgets.Count * 2)) % _optionWidgets.Count;
                if (_optionWidgets[idx].Selectable)
                {
                    _focusedOptionIndex = idx;
                    UpdateFocusVisuals();
                    return;
                }
            }
        }

        private void MoveVerticalFocus(int delta)
        {
            var rows = new List<FocusRow>(3);
            if (_optionWidgets.Exists(w => w.Selectable))
                rows.Add(FocusRow.TourLength);
            rows.Add(FocusRow.AutoStrum);
            rows.Add(FocusRow.Back);

            int currentIdx = rows.IndexOf(_focusRow);
            if (currentIdx < 0)
                currentIdx = 0;

            int nextIdx = (currentIdx + delta + rows.Count) % rows.Count;
            _focusRow = rows[nextIdx];
            UpdateFocusVisuals();
        }

        private void ActivateFocused()
        {
            switch (_focusRow)
            {
                case FocusRow.Back:
                    OnBackClicked();
                    break;
                case FocusRow.AutoStrum:
                    OnAutoStrumToggled();
                    break;
                case FocusRow.TourLength:
                    if (_focusedOptionIndex >= 0 && _focusedOptionIndex < _optionWidgets.Count)
                    {
                        var w = _optionWidgets[_focusedOptionIndex];
                        if (w.Selectable)
                            OnOptionClicked(w.SongCount);
                    }
                    break;
            }
        }

        private void OnAutoStrumToggled()
        {
            bool nextState = !TourRunManager.IsAutoStrummingEnabled;
            TourRunManager.SetAutoStrummingEnabled(nextState);
            Refresh();
        }

        private void OnOptionClicked(int songCount)
        {
            if (!TourRunManager.TrySetNextRunSongCount(songCount))
            {
                _showSavedMessage = false;
                Refresh();
                return;
            }

            _lastSavedCount = songCount;
            _showSavedMessage = true;
            Refresh();
        }

        private void UpdateFocusVisuals()
        {
            int effective = TourRunManager.GetEffectiveTourSongCount();
            for (int i = 0; i < _optionWidgets.Count; i++)
            {
                var w = _optionWidgets[i];
                bool isFocused = _focusRow == FocusRow.TourLength && i == _focusedOptionIndex && w.Selectable;
                bool isSelected = w.Selectable && w.SongCount == effective;

                if (isFocused)
                {
                    w.Outline.effectColor = TourUiTheme.StarGold;
                    w.Outline.effectDistance = new Vector2(3f, -3f);
                }
                else if (isSelected)
                {
                    w.Outline.effectColor = TourUiTheme.AccentCyan;
                    w.Outline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                else
                {
                    w.Outline.effectColor = Color.clear;
                }
            }

            if (_autoStrumOutline != null)
            {
                if (_focusRow == FocusRow.AutoStrum)
                {
                    _autoStrumOutline.effectColor = TourUiTheme.StarGold;
                    _autoStrumOutline.effectDistance = new Vector2(3f, -3f);
                }
                else if (TourRunManager.IsAutoStrummingEnabled)
                {
                    _autoStrumOutline.effectColor = TourUiTheme.SuccessGreen;
                    _autoStrumOutline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                else
                {
                    _autoStrumOutline.effectColor = Color.clear;
                }
            }

            _backOutline.effectColor = _focusRow == FocusRow.Back ? TourUiTheme.StarGold : Color.clear;
            _backOutline.effectDistance = _focusRow == FocusRow.Back
                ? new Vector2(3f, -3f)
                : new Vector2(2.5f, -2.5f);
        }

        private void BindNavigation()
        {
            TourNavigationHelper.SetHandlers(
                onUp: () => MoveVerticalFocus(-1),
                onDown: () => MoveVerticalFocus(1),
                onLeft: () => MoveHorizontalFocus(-1),
                onRight: () => MoveHorizontalFocus(1),
                onConfirm: ActivateFocused,
                onBack: OnBackClicked);
        }

        private void OnBackClicked()
        {
            TourUiManager.CloseSettings();
        }
    }
}
