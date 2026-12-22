using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG.Helpers.Extensions;
using YargTourMode.Core;
using YargTourMode.Domain.Bosses;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;
using YargTourMode.Localization;

namespace YargTourMode.UI.Views
{
    public sealed class SongDraftView
    {
        private TextMeshProUGUI _headerText;
        private TextMeshProUGUI _starsText;
        private RectTransform _bossBanner;
        private TextMeshProUGUI _bossText;
        private Transform _cardsContainer;
        private Transform _passivesChipsRow;
        private Transform _consumablesChipsRow;
        private Transform _preSongContainer;
        private TextMeshProUGUI _errorText;
        private Button _playButton;
        private Button _devShopButton;

        private readonly List<RectTransform> _cardRects = new List<RectTransform>();
        private readonly List<RawImage> _coverImages = new List<RawImage>();
        private readonly List<(string PedalId, RectTransform Rect, Outline Outline, PedalRarity Rarity)> _pedalChips =
            new List<(string PedalId, RectTransform Rect, Outline Outline, PedalRarity Rarity)>();
        private TourPedalTooltip _tooltip;
        private string _hoveredPedalId;
        private RectTransform _hoveredAnchor;
        private int _inspectedChipIndex = -1;
        private CancellationTokenSource _coverCts;
        private string _renderedDraftKey;
        private int _selectedCardIndex = 0;

        public GameObject Root { get; private set; }

        public void Build(Transform parent)
        {
            Root = new GameObject("SongDraftView", typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            TourUiTheme.StretchFull((RectTransform)Root.transform);

            TourUiTheme.AddVLayout(Root, 12f, new RectOffset(36, 36, 22, 20));

            // Top bar
            var topBar = new GameObject("TopBar", typeof(RectTransform));
            topBar.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(topBar, 12f);
            TourUiTheme.AddLayout(topBar, minH: 40f, prefH: 40f);

            _headerText = TourUiTheme.CreateText(topBar.transform, "Header", "", 28f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            _starsText = TourUiTheme.CreateText(topBar.transform, "Stars", "", 26f, TourUiTheme.StarGold, TextAlignmentOptions.Right, FontStyles.Bold);

            // Boss Banner
            _bossBanner = TourUiTheme.CreatePanel(Root.transform, "BossBanner", new Color(0.28f, 0.08f, 0.11f, 0.96f));
            TourUiTheme.AddLayout(_bossBanner.gameObject, minH: 68f, prefH: 68f);
            TourUiTheme.AddOutline(_bossBanner.gameObject, TourUiTheme.BossRed, 2f);
            _bossText = TourUiTheme.CreateText(_bossBanner, "BossText", "", 18f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            TourUiTheme.StretchFull(_bossText.rectTransform, 10f);

            var prompt = TourUiTheme.CreateText(Root.transform, "Prompt", TourLoc.Get("draft_select_song"), 19f, TourUiTheme.TextMuted);
            TourUiTheme.AddLayout(prompt.gameObject, minH: 24f, prefH: 24f);

            // 3 Song cards row
            var cardsRow = new GameObject("CardsRow", typeof(RectTransform));
            cardsRow.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(cardsRow, 18f);
            TourUiTheme.AddLayout(cardsRow, minH: 240f, prefH: 300f, flexH: 1f);
            _cardsContainer = cardsRow.transform;

            // Pre-song consumables toggle row
            var preSongLabel = TourUiTheme.CreateText(Root.transform, "PreSongLabel", TourLoc.Get("draft_presong_consumables"), 17f, TourUiTheme.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(preSongLabel.gameObject, minH: 24f, prefH: 24f);

            var preSongRow = new GameObject("PreSongRow", typeof(RectTransform));
            preSongRow.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(preSongRow, 12f, expandWidth: false, expandHeight: true);
            TourUiTheme.AddLayout(preSongRow, minH: 42f, prefH: 42f);
            _preSongContainer = preSongRow.transform;

            // Pedalboard summary (interactive chips with hover / Yellow-button tooltip)
            var pbPanel = TourUiTheme.CreatePanel(Root.transform, "PedalboardSummary", TourUiTheme.CardBg);
            TourUiTheme.AddLayout(pbPanel.gameObject, minH: 80f, prefH: 82f);
            TourUiTheme.AddVLayout(pbPanel.gameObject, 6f, new RectOffset(12, 12, 8, 8));

            var passRow = new GameObject("PassivesChipsRow", typeof(RectTransform));
            passRow.transform.SetParent(pbPanel, false);
            var passHlg = TourUiTheme.AddHLayout(passRow, 8f, expandWidth: false, expandHeight: true);
            passHlg.childAlignment = TextAnchor.MiddleLeft;
            TourUiTheme.AddLayout(passRow, minH: 30f, prefH: 30f);
            _passivesChipsRow = passRow.transform;

            var consRow = new GameObject("ConsumablesChipsRow", typeof(RectTransform));
            consRow.transform.SetParent(pbPanel, false);
            var consHlg = TourUiTheme.AddHLayout(consRow, 8f, expandWidth: false, expandHeight: true);
            consHlg.childAlignment = TextAnchor.MiddleLeft;
            TourUiTheme.AddLayout(consRow, minH: 30f, prefH: 30f);
            _consumablesChipsRow = consRow.transform;

            _errorText = TourUiTheme.CreateText(Root.transform, "Error", "", 17f, TourUiTheme.BossRed, TextAlignmentOptions.Center, FontStyles.Bold);
            TourUiTheme.AddLayout(_errorText.gameObject, minH: 22f, prefH: 22f);

            // Bottom action buttons
            var btnRow = new GameObject("BtnRow", typeof(RectTransform));
            btnRow.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(btnRow, 16f);
            TourUiTheme.AddLayout(btnRow, minH: 54f, prefH: 54f);

            _playButton = TourUiTheme.CreateButton(btnRow.transform, "PlayBtn", TourLoc.Get("draft_play_song"), TourUiTheme.ButtonPrimaryBg, LaunchSelected, 22f);
            _devShopButton = TourUiTheme.CreateButton(btnRow.transform, "DevShopBtn", "[DEV] SHOP", new Color(0.45f, 0.20f, 0.68f, 1f), OnDevShopClicked, 20f);
            _devShopButton.gameObject.SetActive(false);
            TourUiTheme.CreateButton(btnRow.transform, "SettingsBtn", TourLoc.Get("setup_settings"), TourUiTheme.ButtonBg, OnSettingsClicked, 20f);
            TourUiTheme.CreateButton(btnRow.transform, "BackBtn", TourLoc.Get("nav_back"), TourUiTheme.ButtonBg, TourUiManager.CloseMenu, 20f);

            _tooltip = new TourPedalTooltip();
            _tooltip.Build(Root.transform);
        }

        public void Show()
        {
            Root.SetActive(true);
            _errorText.text = string.Empty;
            _renderedDraftKey = null;
            ClearTooltipState();
            Refresh();
            BindNavigation();
        }

        public void Hide()
        {
            SongPreviewPlayer.Stop();
            ClearCoverRequests();
            ClearTooltipState();
            _renderedDraftKey = null;
            Root.SetActive(false);
        }

        private void ClearTooltipState()
        {
            _hoveredPedalId = null;
            _hoveredAnchor = null;
            _inspectedChipIndex = -1;
            _tooltip?.Hide();
        }

        public void Refresh()
        {
            var run = TourRunManager.ActiveRun;
            if (run == null) return;

            string devTag = TourRunManager.IsDevMode ? "  <color=#A855F7>[DEV]</color>" : "";
            _headerText.text = TourLoc.Format("draft_header", run.CurrentSetIndex + 1, run.TotalSets, run.CurrentSongIndex + 1, run.SongsPerSet) + devTag;
            _starsText.text = $"<color=#34D399>${run.Cash:N0}</color>";
            _devShopButton.gameObject.SetActive(TourRunManager.IsDevMode);

            if (run.IsBossSong)
            {
                var boss = BossRegistry.GetById(run.CurrentBossId);
                _bossBanner.gameObject.SetActive(boss != null);
                if (boss != null)
                    _bossText.text = $"<color=#EF4444>[{TourLoc.Get("draft_boss_badge")}] {TourLoc.Get(boss.NameKey)}</color>\n{TourLoc.Get(boss.DescKey)}";
            }
            else
            {
                _bossBanner.gameObject.SetActive(false);
            }

            string draftKey = ComputeDraftKey(run.CurrentDraft);
            if (_renderedDraftKey != draftKey || _cardRects.Count == 0)
            {
                BuildSongCards(run);
                _renderedDraftKey = draftKey;
            }
            else
            {
                _selectedCardIndex = Math.Max(0, run.CurrentDraft.FindIndex(s => s.HashBase64 == run.SelectedSongHash));
                UpdateCardSelectionVisuals();
            }

            BuildPreSongConsumables(run);
            BuildPedalboardSummary(run);
            TriggerSelectedSongPreview(run);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
            UpdateTooltip();
        }

        private static string ComputeDraftKey(List<SongCandidate> draft)
        {
            if (draft == null || draft.Count == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < draft.Count; i++)
            {
                if (i > 0) sb.Append('|');
                sb.Append(draft[i].HashBase64);
            }
            return sb.ToString();
        }

        private void BuildSongCards(TourRunState run)
        {
            ClearCoverRequests();
            foreach (Transform child in _cardsContainer)
                UnityEngine.Object.Destroy(child.gameObject);
            _cardRects.Clear();

            var draft = run.CurrentDraft;
            if (draft == null || draft.Count == 0)
            {
                _errorText.text = TourLoc.Get("setup_no_songs");
                return;
            }

            _coverCts = new CancellationTokenSource();
            _selectedCardIndex = Math.Max(0, draft.FindIndex(s => s.HashBase64 == run.SelectedSongHash));

            for (int i = 0; i < draft.Count; i++)
            {
                int idx = i;
                var song = draft[i];

                var card = TourUiTheme.CreatePanel(_cardsContainer, $"SongCard_{i}", TourUiTheme.CardBg);
                TourUiTheme.AddLayout(card.gameObject, minW: 0f, prefW: 0f, flexW: 1f, flexH: 1f);
                var btn = card.gameObject.AddComponent<Button>();
                btn.targetGraphic = card.GetComponent<Image>();
                btn.onClick.AddListener(() => SelectCard(idx));

                var vlg = TourUiTheme.AddVLayout(card.gameObject, 8f, new RectOffset(16, 16, 14, 14));
                vlg.childAlignment = TextAnchor.UpperCenter;

                // Album cover container centered in a non-expanding row so it stays strictly 1:1 square
                var coverRow = new GameObject("CoverRow", typeof(RectTransform));
                coverRow.transform.SetParent(card, false);
                var coverHlg = TourUiTheme.AddHLayout(coverRow, 0f, expandWidth: false, expandHeight: false);
                coverHlg.childAlignment = TextAnchor.MiddleCenter;
                TourUiTheme.AddLayout(coverRow, minH: 170f, prefH: 170f);

                var coverFrame = TourUiTheme.CreatePanel(coverRow.transform, "CoverFrame", new Color(0.05f, 0.07f, 0.11f, 1f));
                TourUiTheme.AddLayout(coverFrame.gameObject, minW: 170f, minH: 170f, prefW: 170f, prefH: 170f, flexW: 0f, flexH: 0f);
                TourUiTheme.AddOutline(coverFrame.gameObject, new Color(0.24f, 0.30f, 0.42f, 1f), 1.5f);

                var coverGo = new GameObject("AlbumCover", typeof(RectTransform), typeof(RawImage));
                coverGo.transform.SetParent(coverFrame, false);
                var coverRt = (RectTransform)coverGo.transform;
                TourUiTheme.StretchFull(coverRt, 2f);

                var rawImg = coverGo.GetComponent<RawImage>();
                rawImg.raycastTarget = false;
                rawImg.color = Color.white;
                _coverImages.Add(rawImg);

                var songEntry = TourRunManager.FindSongEntryByHash(song.HashBase64);
                if (songEntry != null)
                {
                    rawImg.LoadAlbumCover(songEntry, _coverCts.Token, 1f);
                }

                var title = TourUiTheme.CreateText(card, "Title", song.Name, 21f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                TourUiTheme.AddLayout(title.gameObject, minW: 0f, minH: 48f, prefH: 52f);

                var artist = TourUiTheme.CreateText(card, "Artist", song.Artist, 17f, TourUiTheme.TextMuted, TextAlignmentOptions.Center);
                TourUiTheme.AddLayout(artist.gameObject, minW: 0f, minH: 24f, prefH: 26f);

                TourUiTheme.AddFlexibleSpacer(card);

                string tierStr = song.Intensity >= 0 ? TourLoc.Format("draft_intensity", song.Intensity) : TourLoc.Get("draft_intensity_unrated");
                var ts = TimeSpan.FromSeconds(Math.Max(0, song.LengthSeconds));
                string durStr = $"{(int)ts.TotalMinutes}:{ts.Seconds:00}";

                var meta = TourUiTheme.CreateText(card, "Meta", $"<color=#FACC15>{tierStr}</color>   •   {durStr}", 17f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                TourUiTheme.AddLayout(meta.gameObject, minW: 0f, minH: 26f, prefH: 26f);

                _cardRects.Add(card);
            }

            UpdateCardSelectionVisuals();
        }

        private void UpdateCardSelectionVisuals()
        {
            for (int i = 0; i < _cardRects.Count; i++)
            {
                var card = _cardRects[i];
                if (card == null) continue;

                bool selected = i == _selectedCardIndex;
                var img = card.GetComponent<Image>();
                if (img != null)
                    img.color = selected ? TourUiTheme.CardSelectedBg : TourUiTheme.CardBg;

                var ol = card.GetComponent<Outline>();
                if (selected)
                {
                    TourUiTheme.AddOutline(card.gameObject, TourUiTheme.AccentCyan, 3f);
                }
                else if (ol != null)
                {
                    UnityEngine.Object.Destroy(ol);
                }
            }
        }

        private void ClearCoverRequests()
        {
            if (_coverCts != null)
            {
                try
                {
                    _coverCts.Cancel();
                    _coverCts.Dispose();
                }
                catch
                {
                    // Ignore
                }
                _coverCts = null;
            }

            _coverImages.Clear();
        }

        private void TriggerSelectedSongPreview(TourRunState run)
        {
            if (run == null || string.IsNullOrEmpty(run.SelectedSongHash))
            {
                SongPreviewPlayer.Stop();
                return;
            }

            var entry = TourRunManager.FindSongEntryByHash(run.SelectedSongHash);
            SongPreviewPlayer.PlayPreview(entry, 1.0f);
        }

        private void BuildPreSongConsumables(TourRunState run)
        {
            foreach (Transform child in _preSongContainer)
                UnityEngine.Object.Destroy(child.gameObject);

            bool anyPreSong = false;
            foreach (var id in run.OwnedConsumables)
            {
                var def = PedalRegistry.GetById(id);
                if (def == null || def.Trigger != ConsumableTrigger.PreSong) continue;

                anyPreSong = true;
                bool armed = run.ArmedConsumables.Contains(id);
                bool lockedNonBoss = def.BossOnlyPreSong && !run.IsBossSong;

                string status = lockedNonBoss
                    ? TourLoc.Get("draft_boss_only")
                    : (armed ? TourLoc.Get("draft_armed") : TourLoc.Get("draft_ready"));

                Color bg = lockedNonBoss ? TourUiTheme.CardBg : (armed ? TourUiTheme.SuccessGreen : TourUiTheme.ButtonBg);
                var btn = TourUiTheme.CreateButton(
                    _preSongContainer,
                    "Pre_" + id,
                    $"{TourLoc.Get(def.NameKey)} [{status}]",
                    bg,
                    () =>
                    {
                        if (!lockedNonBoss)
                        {
                            TourRunManager.TogglePreSongConsumable(id);
                            Refresh();
                        }
                    },
                    16f);

                btn.interactable = !lockedNonBoss;
                TourUiTheme.AddLayout(btn.gameObject, minW: 280f, prefW: 320f, minH: 42f, prefH: 42f);

                string capturedId = id;
                RectTransform capturedBtnRt = btn.GetComponent<RectTransform>();
                var hover = btn.gameObject.AddComponent<TourHoverTrigger>();
                hover.OnEnter = () =>
                {
                    _hoveredPedalId = capturedId;
                    _hoveredAnchor = capturedBtnRt;
                    UpdateTooltip();
                };
                hover.OnExit = () =>
                {
                    if (_hoveredAnchor == capturedBtnRt)
                    {
                        _hoveredPedalId = null;
                        _hoveredAnchor = null;
                        UpdateTooltip();
                    }
                };
            }

            if (!anyPreSong)
            {
                var none = TourUiTheme.CreateText(_preSongContainer, "None", TourLoc.Get("draft_none_presong"), 16f, TourUiTheme.TextMuted);
                TourUiTheme.AddLayout(none.gameObject, minW: 400f, prefW: 500f);
            }
        }

        private void BuildPedalboardSummary(TourRunState run)
        {
            foreach (Transform child in _passivesChipsRow)
                UnityEngine.Object.Destroy(child.gameObject);
            foreach (Transform child in _consumablesChipsRow)
                UnityEngine.Object.Destroy(child.gameObject);

            _pedalChips.Clear();
            _hoveredPedalId = null;
            _hoveredAnchor = null;

            BuildChipRow(
                _passivesChipsRow,
                TourLoc.Format("pedalboard_passives", run.OwnedPassives.Count, run.MaxPassiveSlots) + ":",
                run.OwnedPassives);

            BuildChipRow(
                _consumablesChipsRow,
                TourLoc.Format("pedalboard_consumables", run.OwnedConsumables.Count, run.MaxConsumableSlots) + ":",
                run.OwnedConsumables);

            if (_inspectedChipIndex >= _pedalChips.Count)
                _inspectedChipIndex = -1;

            UpdateChipOutlines();
        }

        private void BuildChipRow(Transform row, string headerLabel, List<string> pedalIds)
        {
            var header = TourUiTheme.CreateText(row, "Label", headerLabel, 14f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            float headerW = Mathf.Clamp(headerLabel.Length * 8.2f + 10f, 150f, 240f);
            TourUiTheme.AddLayout(header.gameObject, minW: headerW, prefW: headerW, minH: 28f, prefH: 28f);

            if (pedalIds == null || pedalIds.Count == 0)
            {
                var empty = TourUiTheme.CreateText(row, "Empty", TourLoc.Get("pedalboard_empty"), 14f, TourUiTheme.TextMuted, TextAlignmentOptions.Left);
                TourUiTheme.AddLayout(empty.gameObject, minW: 120f, prefW: 160f, minH: 28f, prefH: 28f);
                return;
            }

            foreach (var id in pedalIds)
            {
                var def = PedalRegistry.GetById(id);
                if (def == null) continue;

                string displayName = TourLoc.Get(def.NameKey);
                var chip = TourUiTheme.CreatePanel(row, "Chip_" + id, TourUiTheme.PanelBg);
                chip.GetComponent<Image>().raycastTarget = true;

                float chipW = Mathf.Clamp(displayName.Length * 8.5f + 22f, 90f, 260f);
                TourUiTheme.AddLayout(chip.gameObject, minW: chipW, prefW: chipW, minH: 28f, prefH: 28f);
                var outline = TourUiTheme.AddOutline(chip.gameObject, TourUiTheme.GetRarityColor(def.Rarity), 1.5f);

                var txt = TourUiTheme.CreateText(chip, "Text", displayName, 14f, TourUiTheme.TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
                txt.overflowMode = TextOverflowModes.Ellipsis;
                TourUiTheme.StretchFull(txt.rectTransform, 4f);

                string capturedId = id;
                RectTransform capturedChip = chip;
                var hover = chip.gameObject.AddComponent<TourHoverTrigger>();
                hover.OnEnter = () =>
                {
                    _hoveredPedalId = capturedId;
                    _hoveredAnchor = capturedChip;
                    UpdateTooltip();
                };
                hover.OnExit = () =>
                {
                    if (_hoveredAnchor == capturedChip)
                    {
                        _hoveredPedalId = null;
                        _hoveredAnchor = null;
                        UpdateTooltip();
                    }
                };

                _pedalChips.Add((capturedId, capturedChip, outline, def.Rarity));
            }
        }

        private void UpdateChipOutlines()
        {
            for (int i = 0; i < _pedalChips.Count; i++)
            {
                var chip = _pedalChips[i];
                if (chip.Outline == null) continue;

                if (i == _inspectedChipIndex)
                {
                    chip.Outline.effectColor = TourUiTheme.AccentCyan;
                    chip.Outline.effectDistance = new Vector2(2.5f, -2.5f);
                }
                else
                {
                    chip.Outline.effectColor = TourUiTheme.GetRarityColor(chip.Rarity);
                    chip.Outline.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }
        }

        private void UpdateTooltip()
        {
            if (_tooltip == null) return;

            if (_hoveredAnchor != null && !string.IsNullOrEmpty(_hoveredPedalId))
            {
                _tooltip.ShowFor(PedalRegistry.GetById(_hoveredPedalId), _hoveredAnchor, TooltipPlacement.AboveAnchor, showSellValue: false);
                return;
            }

            if (_inspectedChipIndex >= 0 && _inspectedChipIndex < _pedalChips.Count)
            {
                var chip = _pedalChips[_inspectedChipIndex];
                _tooltip.ShowFor(PedalRegistry.GetById(chip.PedalId), chip.Rect, TooltipPlacement.AboveAnchor, showSellValue: false);
                return;
            }

            _tooltip.Hide();
        }

        private void CycleInspectPedal()
        {
            if (_pedalChips.Count == 0)
            {
                _inspectedChipIndex = -1;
                UpdateTooltip();
                return;
            }

            _inspectedChipIndex++;
            if (_inspectedChipIndex >= _pedalChips.Count)
                _inspectedChipIndex = -1;

            UpdateChipOutlines();
            UpdateTooltip();
        }

        private void SelectCard(int idx)
        {
            var run = TourRunManager.ActiveRun;
            if (run == null || run.CurrentDraft == null || idx < 0 || idx >= run.CurrentDraft.Count)
                return;

            _selectedCardIndex = idx;
            _inspectedChipIndex = -1;
            UpdateChipOutlines();
            _tooltip?.Hide();
            TourRunManager.SelectDraftSong(run.CurrentDraft[idx].HashBase64);
            UpdateCardSelectionVisuals();
            TriggerSelectedSongPreview(run);
        }

        private void OnDevShopClicked()
        {
            SongPreviewPlayer.Stop();
            ClearCoverRequests();
            TourRunManager.DevOpenShopNow();
            TourUiManager.OpenForCurrentPhase();
        }

        private void OnSettingsClicked()
        {
            SongPreviewPlayer.Stop();
            ClearCoverRequests();
            TourUiManager.OpenSettings(TourPhase.SongDraft);
        }

        private void LaunchSelected()
        {
            SongPreviewPlayer.Stop();
            SongPreviewPlayer.StopMenuMusicPlayer();
            ClearCoverRequests();
            if (!TourRunManager.LaunchSelectedSong(out string err))
            {
                TourUiManager.OpenForCurrentPhase();
                _errorText.text = err ?? "Error launching song.";
                return;
            }

            TourNavigationHelper.PopIfPushed();
            SongPreviewPlayer.StopMenuMusicPlayer();
            TourUiManager.HideOverlayOnly();
        }

        private void ToggleFirstAvailablePreSong()
        {
            var run = TourRunManager.ActiveRun;
            if (run == null) return;
            foreach (var id in run.OwnedConsumables)
            {
                var def = PedalRegistry.GetById(id);
                if (def != null && def.Trigger == ConsumableTrigger.PreSong && (!def.BossOnlyPreSong || run.IsBossSong))
                {
                    TourRunManager.TogglePreSongConsumable(id);
                    Refresh();
                    return;
                }
            }

            CycleInspectPedal();
        }

        private void BindNavigation()
        {
            TourNavigationHelper.SetHandlers(
                onLeft: () => MoveCard(-1),
                onRight: () => MoveCard(1),
                onUp: () => MoveCard(-1),
                onDown: () => MoveCard(1),
                onConfirm: LaunchSelected,
                onBack: TourUiManager.CloseMenu,
                onYellow: CycleInspectPedal,
                onBlue: ToggleFirstAvailablePreSong);
        }

        private void MoveCard(int delta)
        {
            var run = TourRunManager.ActiveRun;
            if (run == null || run.CurrentDraft == null || run.CurrentDraft.Count == 0)
                return;

            int next = (_selectedCardIndex + delta + run.CurrentDraft.Count) % run.CurrentDraft.Count;
            SelectCard(next);
        }
    }
}
