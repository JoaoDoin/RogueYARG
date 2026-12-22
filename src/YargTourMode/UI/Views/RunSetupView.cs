using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Localization;

namespace YargTourMode.UI.Views
{
    public sealed class RunSetupView
    {
        private TourInstrument _selectedInstrument = TourInstrument.FiveFretGuitar;
        private TourDifficulty _selectedDifficulty = TourDifficulty.Hard;
        private int _focusedIndex = 0;

        private TextMeshProUGUI _profileText;
        private TextMeshProUGUI _instValueText;
        private TextMeshProUGUI _diffValueText;
        private TextMeshProUGUI _songCountText;
        private TextMeshProUGUI _tourLengthText;
        private TextMeshProUGUI _errorText;
        private Button _continueBtn;
        private TextMeshProUGUI _continueBtnLabel;
        private Button _abandonBtn;
        private Button _startBtn;
        private Button _historyBtn;
        private Button _settingsBtn;
        private Button _closeBtn;
        private readonly List<RectTransform> _focusRows = new List<RectTransform>();

        public GameObject Root { get; private set; }

        public void Build(Transform parent)
        {
            Root = new GameObject("RunSetupView", typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            TourUiTheme.StretchFull((RectTransform)Root.transform);

            TourUiTheme.AddVLayout(Root, 14f, new RectOffset(44, 44, 30, 26));

            var header = TourUiTheme.CreateText(Root.transform, "Header", TourLoc.Get("setup_header"), 32f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(header.gameObject, minH: 42f, prefH: 42f);

            _profileText = TourUiTheme.CreateText(Root.transform, "Profile", "", 20f, TourUiTheme.TextPrimary);
            TourUiTheme.AddLayout(_profileText.gameObject, minH: 30f, prefH: 30f);

            var instRow = CreateSelectorRow(Root.transform, TourLoc.Get("setup_instrument"), out _instValueText,
                () => CycleInstrument(-1), () => CycleInstrument(1));
            _focusRows.Add(instRow);

            var diffRow = CreateSelectorRow(Root.transform, TourLoc.Get("setup_difficulty"), out _diffValueText,
                () => CycleDifficulty(-1), () => CycleDifficulty(1));
            _focusRows.Add(diffRow);

            _songCountText = TourUiTheme.CreateText(Root.transform, "SongCount", "", 18f, TourUiTheme.TextMuted);
            TourUiTheme.AddLayout(_songCountText.gameObject, minH: 26f, prefH: 26f);

            _tourLengthText = TourUiTheme.CreateText(Root.transform, "TourLength", "", 18f, TourUiTheme.AccentCyan);
            TourUiTheme.AddLayout(_tourLengthText.gameObject, minH: 26f, prefH: 26f);

            _errorText = TourUiTheme.CreateText(Root.transform, "Error", "", 18f, TourUiTheme.BossRed, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(_errorText.gameObject, minH: 26f, prefH: 26f);

            _continueBtn = TourUiTheme.CreateButton(Root.transform, "ContinueBtn", "", TourUiTheme.SuccessGreen, OnContinueClicked, 22f);
            TourUiTheme.AddLayout(_continueBtn.gameObject, minH: 54f, prefH: 54f);
            _continueBtnLabel = _continueBtn.GetComponentInChildren<TextMeshProUGUI>();
            _focusRows.Add(_continueBtn.GetComponent<RectTransform>());

            _startBtn = TourUiTheme.CreateButton(Root.transform, "StartBtn", TourLoc.Get("setup_start_run"), TourUiTheme.ButtonPrimaryBg, OnStartClicked, 24f);
            TourUiTheme.AddLayout(_startBtn.gameObject, minH: 58f, prefH: 58f);
            _focusRows.Add(_startBtn.GetComponent<RectTransform>());

            _abandonBtn = TourUiTheme.CreateButton(Root.transform, "AbandonBtn", TourLoc.Get("setup_abandon_run"), TourUiTheme.ButtonDangerBg, OnAbandonClicked, 18f);
            TourUiTheme.AddLayout(_abandonBtn.gameObject, minH: 46f, prefH: 46f);
            _focusRows.Add(_abandonBtn.GetComponent<RectTransform>());

            TourUiTheme.AddFlexibleSpacer(Root.transform);

            var bottomRow = new GameObject("BottomRow", typeof(RectTransform));
            bottomRow.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(bottomRow, 16f);
            TourUiTheme.AddLayout(bottomRow, minH: 50f, prefH: 50f);

            _historyBtn = TourUiTheme.CreateButton(bottomRow.transform, "HistoryBtn", TourLoc.Get("setup_history"), TourUiTheme.ButtonBg, () => TourUiManager.ShowPhase(TourPhase.RunHistory), 20f);
            _focusRows.Add(_historyBtn.GetComponent<RectTransform>());

            _settingsBtn = TourUiTheme.CreateButton(bottomRow.transform, "SettingsBtn", TourLoc.Get("setup_settings"), TourUiTheme.ButtonBg, () => TourUiManager.OpenSettings(TourPhase.RunSetup), 20f);
            _focusRows.Add(_settingsBtn.GetComponent<RectTransform>());

            _closeBtn = TourUiTheme.CreateButton(bottomRow.transform, "CloseBtn", TourLoc.Get("setup_close"), TourUiTheme.ButtonBg, TourUiManager.CloseMenu, 20f);
            _focusRows.Add(_closeBtn.GetComponent<RectTransform>());
        }

        private static RectTransform CreateSelectorRow(Transform parent, string label, out TextMeshProUGUI valueText, Action onPrev, Action onNext)
        {
            var row = TourUiTheme.CreatePanel(parent, label + "Row", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(row.gameObject, minH: 54f, prefH: 54f);

            var hlg = TourUiTheme.AddHLayout(row.gameObject, 12f, new RectOffset(16, 16, 6, 6), expandWidth: false, expandHeight: true);
            hlg.childAlignment = TextAnchor.MiddleLeft;

            var lbl = TourUiTheme.CreateText(row, "Label", label, 20f, TourUiTheme.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(lbl.gameObject, minW: 260f, prefW: 260f);

            var prevBtn = TourUiTheme.CreateButton(row, "Prev", "<", TourUiTheme.ButtonBg, onPrev, 22f);
            TourUiTheme.AddLayout(prevBtn.gameObject, minW: 54f, prefW: 54f);

            valueText = TourUiTheme.CreateText(row, "Value", "", 22f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            TourUiTheme.AddLayout(valueText.gameObject, minW: 200f, prefW: 260f, flexW: 1f);

            var nextBtn = TourUiTheme.CreateButton(row, "Next", ">", TourUiTheme.ButtonBg, onNext, 22f);
            TourUiTheme.AddLayout(nextBtn.gameObject, minW: 54f, prefW: 54f);

            return row;
        }

        public void Show()
        {
            Root.SetActive(true);
            _errorText.text = string.Empty;
            Refresh();
            BindNavigation();
        }

        public void Hide()
        {
            Root.SetActive(false);
        }

        public void Refresh()
        {
            var player = TourRunManager.GetPrimaryPlayer();
            _profileText.text = player?.Profile != null
                ? $"{TourLoc.Get("setup_profile")}: <color=#38BDF8>{player.Profile.Name}</color>"
                : $"<color=#EF4444>{TourLoc.Get("setup_no_profile")}</color>";

            _instValueText.text = _selectedInstrument.ToString();
            _diffValueText.text = _selectedDifficulty.ToString();

            int matching = TourRunManager.BuildSongPool(_selectedInstrument, _selectedDifficulty).Count;
            _songCountText.text = TourLoc.Format("setup_songs_available", matching);

            int installed = TourRunManager.GetTotalInstalledSongs();
            int effectiveSongs = TourSettingsRules.GetEffectiveSongCount(TourRunManager.GetConfiguredTourSongCount(), installed);
            if (effectiveSongs >= TourSettingsRules.MinAllowedSongCount)
            {
                int sets = TourSettingsRules.ToSetsCount(effectiveSongs);
                _tourLengthText.text = TourLoc.Format("setup_tour_length", effectiveSongs, sets, TourSettingsRules.StandardSongsPerSet);
                _tourLengthText.color = TourUiTheme.AccentCyan;
            }
            else
            {
                _tourLengthText.text = TourLoc.Format("settings_warning_too_few", installed);
                _tourLengthText.color = TourUiTheme.BossRed;
            }

            bool hasSaved = TourRunManager.HasSavedRun();
            _continueBtn.gameObject.SetActive(hasSaved);
            _abandonBtn.gameObject.SetActive(hasSaved);

            if (hasSaved)
            {
                var saved = TourRunManager.Persistence.LoadActiveRun();
                if (saved != null)
                {
                    _continueBtnLabel.text = TourLoc.Format(
                        "setup_continue_run",
                        saved.CurrentSetIndex + 1,
                        saved.TotalSets,
                        saved.CurrentSongIndex + 1,
                        saved.SongsPerSet,
                        saved.Cash);
                }
                else
                {
                    _continueBtn.gameObject.SetActive(false);
                    _abandonBtn.gameObject.SetActive(false);
                }
            }

            UpdateFocusVisuals();
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
        }

        private void CycleInstrument(int delta)
        {
            var values = (TourInstrument[])Enum.GetValues(typeof(TourInstrument));
            int idx = Array.IndexOf(values, _selectedInstrument);
            idx = (idx + delta + values.Length) % values.Length;
            _selectedInstrument = values[idx];
            _errorText.text = string.Empty;
            Refresh();
        }

        private void CycleDifficulty(int delta)
        {
            var values = (TourDifficulty[])Enum.GetValues(typeof(TourDifficulty));
            int idx = Array.IndexOf(values, _selectedDifficulty);
            idx = (idx + delta + values.Length) % values.Length;
            _selectedDifficulty = values[idx];
            _errorText.text = string.Empty;
            Refresh();
        }

        private void OnContinueClicked()
        {
            if (TourRunManager.ContinueSavedRun())
                TourUiManager.OpenForCurrentPhase();
        }

        private void OnStartClicked()
        {
            if (TourRunManager.StartNewRun(_selectedInstrument, _selectedDifficulty, out string errorKey))
            {
                TourUiManager.OpenForCurrentPhase();
            }
            else if (!string.IsNullOrEmpty(errorKey))
            {
                _errorText.text = TourLoc.Get(errorKey);
            }
        }

        private void OnAbandonClicked()
        {
            TourUiManager.RequestAbandonTour();
        }

        private void BindNavigation()
        {
            TourNavigationHelper.SetHandlers(
                onUp: () => MoveFocus(-1),
                onDown: () => MoveFocus(1),
                onLeft: () => HandleHorizontal(-1),
                onRight: () => HandleHorizontal(1),
                onConfirm: ActivateFocused,
                onBack: TourUiManager.CloseMenu,
                onYellow: () => TourUiManager.ShowPhase(TourPhase.RunHistory),
                onBlue: () => TourUiManager.OpenSettings(TourPhase.RunSetup));
        }

        private void MoveFocus(int delta)
        {
            for (int tries = 0; tries < _focusRows.Count; tries++)
            {
                _focusedIndex = (_focusedIndex + delta + _focusRows.Count) % _focusRows.Count;
                if (_focusRows[_focusedIndex].gameObject.activeSelf)
                    break;
            }
            UpdateFocusVisuals();
        }

        private void HandleHorizontal(int delta)
        {
            if (_focusedIndex == 0) CycleInstrument(delta);
            else if (_focusedIndex == 1) CycleDifficulty(delta);
        }

        private void ActivateFocused()
        {
            switch (_focusedIndex)
            {
                case 0: CycleInstrument(1); break;
                case 1: CycleDifficulty(1); break;
                case 2: if (_continueBtn.gameObject.activeSelf) OnContinueClicked(); break;
                case 3: OnStartClicked(); break;
                case 4: if (_abandonBtn.gameObject.activeSelf) OnAbandonClicked(); break;
                case 5: TourUiManager.ShowPhase(TourPhase.RunHistory); break;
                case 6: TourUiManager.OpenSettings(TourPhase.RunSetup); break;
                case 7: TourUiManager.CloseMenu(); break;
            }
        }

        private void UpdateFocusVisuals()
        {
            for (int i = 0; i < _focusRows.Count; i++)
            {
                var ol = _focusRows[i].GetComponent<Outline>();
                if (i == _focusedIndex)
                    TourUiTheme.AddOutline(_focusRows[i].gameObject, TourUiTheme.AccentCyan, 2.5f);
                else if (ol != null)
                    UnityEngine.Object.Destroy(ol);
            }
        }
    }
}
