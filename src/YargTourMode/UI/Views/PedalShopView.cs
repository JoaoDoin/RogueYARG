using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YargTourMode.Config;
using YargTourMode.Core;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;
using YargTourMode.Localization;

namespace YargTourMode.UI.Views
{
    public sealed class PedalShopView
    {
        private TextMeshProUGUI _headerText;
        private TextMeshProUGUI _cashText;
        private TextMeshProUGUI _statusBanner;
        private Transform _offersPanel;
        private Outline _ownedPanelOutline;
        private Transform _ownedPassivesList;
        private Transform _ownedConsumablesList;
        private Button _rerollBtn;
        private TextMeshProUGUI _rerollLabel;
        private Button _devCashBtn;
        private Button _cancelReplaceBtn;
        private Button _nextBtn;

        private int _focusedOfferIndex = 0;
        private bool _focusOnPedalboard = false;
        private int _focusedPedalboardFlatIndex = 0;
        private int? _pendingReplaceOfferIndex = null;
        private PedalKind? _pendingReplaceKind = null;

        private TourPedalTooltip _tooltip;
        private string _hoveredPedalId;
        private RectTransform _hoveredSlotAnchor;
        private string _focusedSlotPedalId;
        private RectTransform _focusedSlotAnchor;

        public GameObject Root { get; private set; }

        public void Build(Transform parent)
        {
            Root = new GameObject("PedalShopView", typeof(RectTransform));
            Root.transform.SetParent(parent, false);
            TourUiTheme.StretchFull((RectTransform)Root.transform);

            TourUiTheme.AddVLayout(Root, 12f, new RectOffset(34, 34, 24, 20));

            // Header
            var topBar = new GameObject("TopBar", typeof(RectTransform));
            topBar.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(topBar, 12f);
            TourUiTheme.AddLayout(topBar, minH: 40f, prefH: 40f);

            _headerText = TourUiTheme.CreateText(topBar.transform, "Header", TourLoc.Get("shop_header"), 28f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            _cashText = TourUiTheme.CreateText(topBar.transform, "Cash", "", 28f, TourUiTheme.SuccessGreen, TextAlignmentOptions.Right, FontStyles.Bold);

            _statusBanner = TourUiTheme.CreateText(Root.transform, "Status", "", 17f, TourUiTheme.StarGold, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(_statusBanner.gameObject, minH: 24f, prefH: 24f);

            // Split Main Area: Left Offers (58%) | Right Owned Pedalboard (42%)
            var body = new GameObject("Body", typeof(RectTransform));
            body.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(body, 22f);
            TourUiTheme.AddLayout(body, minH: 360f, flexH: 1f);

            // Left: Offers container (2 rows of 2 cards for clean responsive sizing)
            var leftCol = new GameObject("OffersPanel", typeof(RectTransform));
            leftCol.transform.SetParent(body.transform, false);
            TourUiTheme.AddVLayout(leftCol, 14f, expandHeight: true);
            TourUiTheme.AddLayout(leftCol, flexW: 1.45f, flexH: 1f);
            _offersPanel = leftCol.transform;

            // Right: Owned Pedalboard
            var rightCol = TourUiTheme.CreatePanel(body.transform, "OwnedPanel", TourUiTheme.CardBg);
            TourUiTheme.AddVLayout(rightCol.gameObject, 8f, new RectOffset(14, 14, 12, 12));
            TourUiTheme.AddLayout(rightCol.gameObject, flexW: 1.0f, flexH: 1f);
            _ownedPanelOutline = TourUiTheme.AddOutline(rightCol.gameObject, Color.clear, 2.5f);

            var passTitle = TourUiTheme.CreateText(rightCol, "PassTitle", "", 17f, TourUiTheme.AccentCyan, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(passTitle.gameObject, minH: 24f, prefH: 24f);

            var passContainer = new GameObject("OwnedPassives", typeof(RectTransform));
            passContainer.transform.SetParent(rightCol, false);
            TourUiTheme.AddVLayout(passContainer, 6f, expandHeight: true);
            TourUiTheme.AddLayout(passContainer, minH: 180f, flexH: 5f);
            _ownedPassivesList = passContainer.transform;

            var consTitle = TourUiTheme.CreateText(rightCol, "ConsTitle", "", 17f, TourUiTheme.StarGold, TextAlignmentOptions.Left, FontStyles.Bold);
            TourUiTheme.AddLayout(consTitle.gameObject, minH: 24f, prefH: 24f);

            var consContainer = new GameObject("OwnedConsumables", typeof(RectTransform));
            consContainer.transform.SetParent(rightCol, false);
            TourUiTheme.AddVLayout(consContainer, 6f, expandHeight: true);
            TourUiTheme.AddLayout(consContainer, minH: 80f, flexH: 2f);
            _ownedConsumablesList = consContainer.transform;

            // Bottom Actions
            var footer = new GameObject("Footer", typeof(RectTransform));
            footer.transform.SetParent(Root.transform, false);
            TourUiTheme.AddHLayout(footer, 16f);
            TourUiTheme.AddLayout(footer, minH: 54f, prefH: 54f);

            _rerollBtn = TourUiTheme.CreateButton(footer.transform, "RerollBtn", "", TourUiTheme.ButtonBg, OnRerollClicked, 20f);
            _rerollLabel = _rerollBtn.GetComponentInChildren<TextMeshProUGUI>();

            _devCashBtn = TourUiTheme.CreateButton(footer.transform, "DevCashBtn", "[DEV] +$1,000", new Color(0.45f, 0.20f, 0.68f, 1f), OnDevCashClicked, 18f);
            _devCashBtn.gameObject.SetActive(false);

            _cancelReplaceBtn = TourUiTheme.CreateButton(footer.transform, "CancelReplace", TourLoc.Get("shop_replace_cancel"), TourUiTheme.ButtonDangerBg, CancelReplace, 18f);
            _cancelReplaceBtn.gameObject.SetActive(false);

            _nextBtn = TourUiTheme.CreateButton(footer.transform, "NextBtn", TourLoc.Get("shop_next_song"), TourUiTheme.ButtonPrimaryBg, OnNextClicked, 22f);

            _tooltip = new TourPedalTooltip();
            _tooltip.Build(Root.transform);
        }

        public void Show()
        {
            Root.SetActive(true);
            _pendingReplaceOfferIndex = null;
            _pendingReplaceKind = null;
            _focusedOfferIndex = 0;
            _focusOnPedalboard = false;
            _focusedPedalboardFlatIndex = 0;
            ClearTooltipState();
            _statusBanner.text = string.Empty;
            Refresh();
            BindNavigation();
        }

        public void Hide()
        {
            ClearTooltipState();
            Root.SetActive(false);
        }

        private void ClearTooltipState()
        {
            _hoveredPedalId = null;
            _hoveredSlotAnchor = null;
            _focusedSlotPedalId = null;
            _focusedSlotAnchor = null;
            _tooltip?.Hide();
        }

        public void Refresh()
        {
            var run = TourRunManager.ActiveRun;
            if (run == null) return;

            _cashText.text = TourLoc.Format("shop_cash", run.Cash);

            bool dev = TourRunManager.IsDevMode;
            _devCashBtn.gameObject.SetActive(dev);

            if (dev)
            {
                _rerollLabel.text = "REROLL (FREE)";
                _rerollBtn.interactable = true;
            }
            else
            {
                bool hasRecordLabel = run.OwnedPassives.Contains(PedalIds.RecordLabelDeal);
                int rerollCost = StarEconomyService.GetRerollCost(TourConfig.BaseRerollCost.Value, run.ShopRerollCount, hasRecordLabel);
                _rerollLabel.text = TourLoc.Format("shop_reroll", rerollCost);
                _rerollBtn.interactable = run.Cash >= rerollCost;
            }
            _cancelReplaceBtn.gameObject.SetActive(_pendingReplaceOfferIndex.HasValue);

            if (_focusOnPedalboard)
            {
                var slots = GetNavigablePedalboardSlots(run);
                if (slots.Count == 0)
                    _focusOnPedalboard = false;
                else
                    _focusedPedalboardFlatIndex = Mathf.Clamp(_focusedPedalboardFlatIndex, 0, slots.Count - 1);
            }

            if (_ownedPanelOutline != null)
                _ownedPanelOutline.effectColor = _focusOnPedalboard ? TourUiTheme.AccentCyan : Color.clear;

            BuildOffers(run);
            BuildOwnedPedalboard(run);
            LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)Root.transform);
            UpdateTooltip();
        }

        private void UpdateTooltip()
        {
            if (_tooltip == null) return;

            if (_hoveredSlotAnchor != null && !string.IsNullOrEmpty(_hoveredPedalId))
            {
                _tooltip.ShowFor(PedalRegistry.GetById(_hoveredPedalId), _hoveredSlotAnchor, TooltipPlacement.LeftOfAnchor, showSellValue: true);
                return;
            }

            if (_focusOnPedalboard && _focusedSlotAnchor != null && !string.IsNullOrEmpty(_focusedSlotPedalId))
            {
                _tooltip.ShowFor(PedalRegistry.GetById(_focusedSlotPedalId), _focusedSlotAnchor, TooltipPlacement.LeftOfAnchor, showSellValue: true);
                return;
            }

            _tooltip.Hide();
        }

        private List<(PedalKind Kind, int SlotIndex)> GetNavigablePedalboardSlots(TourRunState run)
        {
            var slots = new List<(PedalKind Kind, int SlotIndex)>();
            if (run == null) return slots;

            if (_pendingReplaceOfferIndex.HasValue && _pendingReplaceKind.HasValue)
            {
                var target = _pendingReplaceKind.Value == PedalKind.Passive ? run.OwnedPassives : run.OwnedConsumables;
                for (int i = 0; i < target.Count; i++)
                    slots.Add((_pendingReplaceKind.Value, i));
                return slots;
            }

            for (int i = 0; i < run.OwnedPassives.Count; i++)
                slots.Add((PedalKind.Passive, i));
            for (int i = 0; i < run.OwnedConsumables.Count; i++)
                slots.Add((PedalKind.Consumable, i));

            return slots;
        }

        private void BuildOffers(TourRunState run)
        {
            foreach (Transform child in _offersPanel)
                UnityEngine.Object.Destroy(child.gameObject);

            var offers = run.CurrentShopOffers;
            if (offers == null || offers.Count == 0) return;

            int cols = 2;
            int rows = (offers.Count + cols - 1) / cols;

            for (int r = 0; r < rows; r++)
            {
                var rowObj = new GameObject($"OfferRow_{r}", typeof(RectTransform));
                rowObj.transform.SetParent(_offersPanel, false);
                TourUiTheme.AddHLayout(rowObj, 14f);
                TourUiTheme.AddLayout(rowObj, flexH: 1f);

                for (int c = 0; c < cols; c++)
                {
                    int idx = r * cols + c;
                    if (idx >= offers.Count)
                    {
                        var spacer = new GameObject("EmptyCell", typeof(RectTransform));
                        spacer.transform.SetParent(rowObj.transform, false);
                        TourUiTheme.AddLayout(spacer, flexW: 1f);
                        continue;
                    }

                    var offer = offers[idx];
                    var def = PedalRegistry.GetById(offer.PedalId);
                    if (def == null) continue;

                    bool focused = !_focusOnPedalboard && idx == _focusedOfferIndex;
                    bool onSale = offer.IsOnSale && !offer.Purchased;
                    var card = TourUiTheme.CreatePanel(rowObj.transform, $"Offer_{idx}", focused ? TourUiTheme.CardSelectedBg : TourUiTheme.CardBg);
                    TourUiTheme.AddLayout(card.gameObject, flexW: 1f, flexH: 1f);
                    Color outlineColor = focused
                        ? TourUiTheme.AccentCyan
                        : (onSale ? TourUiTheme.StarGold : TourUiTheme.GetRarityColor(def.Rarity));
                    TourUiTheme.AddOutline(card.gameObject, outlineColor, focused ? 3f : (onSale ? 2.5f : 1.5f));
                    TourUiTheme.AddVLayout(card.gameObject, 6f, new RectOffset(14, 14, 12, 12));

                    string rarityKey = def.Rarity switch
                    {
                        PedalRarity.Common => "rarity_common",
                        PedalRarity.Rare => "rarity_rare",
                        _ => "rarity_epic"
                    };
                    string typeKey = def.Kind == PedalKind.Passive ? "shop_passive_type" : "shop_consumable_type";
                    string colorHex = ColorUtility.ToHtmlStringRGB(TourUiTheme.GetRarityColor(def.Rarity));
                    string saleTag = onSale
                        ? $"  <color=#34D399><b>[{TourLoc.Format("shop_sale_badge", offer.OriginalCostCash)}]</b></color>"
                        : string.Empty;

                    var tag = TourUiTheme.CreateText(card, "Tag", $"<color=#{colorHex}>{TourLoc.Get(rarityKey)}</color> • {TourLoc.Get(typeKey)}{saleTag}", 13f, TourUiTheme.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
                    TourUiTheme.AddLayout(tag.gameObject, minH: 20f, prefH: 20f);

                    var name = TourUiTheme.CreateText(card, "Name", TourLoc.Get(def.NameKey), 20f, TourUiTheme.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
                    TourUiTheme.AddLayout(name.gameObject, minH: 28f, prefH: 28f);

                    var desc = TourUiTheme.CreateText(card, "Desc", TourLoc.Get(def.DescKey), 15f, TourUiTheme.TextMuted);
                    TourUiTheme.AddLayout(desc.gameObject, minH: 48f, flexH: 1f);

                    string btnText = offer.Purchased ? TourLoc.Get("shop_sold") : TourLoc.Format("shop_buy", offer.CostCash);
                    Color btnBg = offer.Purchased ? TourUiTheme.PanelBg : (run.Cash >= offer.CostCash ? TourUiTheme.ButtonPrimaryBg : TourUiTheme.ButtonBg);
                    var buyBtn = TourUiTheme.CreateButton(card, "BuyBtn", btnText, btnBg, () => TryBuy(idx), 17f);
                    buyBtn.interactable = !offer.Purchased && run.Cash >= offer.CostCash;
                    TourUiTheme.AddLayout(buyBtn.gameObject, minH: 40f, prefH: 40f);
                }
            }
        }

        private void BuildOwnedPedalboard(TourRunState run)
        {
            ClearTooltipState();

            var rightPanel = _ownedPassivesList.parent;
            var passHeader = rightPanel.Find("PassTitle")?.GetComponent<TextMeshProUGUI>();
            if (passHeader != null) passHeader.text = TourLoc.Format("pedalboard_passives", run.OwnedPassives.Count, run.MaxPassiveSlots);

            var consHeader = rightPanel.Find("ConsTitle")?.GetComponent<TextMeshProUGUI>();
            if (consHeader != null) consHeader.text = TourLoc.Format("pedalboard_consumables", run.OwnedConsumables.Count, run.MaxConsumableSlots);

            (PedalKind Kind, int SlotIndex)? focusedSlot = null;
            if (_focusOnPedalboard)
            {
                var slots = GetNavigablePedalboardSlots(run);
                if (slots.Count > 0)
                {
                    int idx = Mathf.Clamp(_focusedPedalboardFlatIndex, 0, slots.Count - 1);
                    focusedSlot = slots[idx];
                }
            }

            BuildSlotList(_ownedPassivesList, run.OwnedPassives, PedalKind.Passive, run.MaxPassiveSlots, focusedSlot);
            BuildSlotList(_ownedConsumablesList, run.OwnedConsumables, PedalKind.Consumable, run.MaxConsumableSlots, focusedSlot);
        }

        private void BuildSlotList(
            Transform container,
            List<string> ownedIds,
            PedalKind kind,
            int maxSlots,
            (PedalKind Kind, int SlotIndex)? focusedSlot)
        {
            foreach (Transform child in container)
                UnityEngine.Object.Destroy(child.gameObject);

            bool highlightReplace = _pendingReplaceOfferIndex.HasValue && _pendingReplaceKind == kind;

            for (int i = 0; i < maxSlots; i++)
            {
                if (i >= ownedIds.Count)
                {
                    var empty = TourUiTheme.CreatePanel(container, $"Empty_{i}", new Color(0.07f, 0.09f, 0.14f, 0.7f));
                    TourUiTheme.AddLayout(empty.gameObject, minH: 34f, flexH: 1f);
                    var txt = TourUiTheme.CreateText(empty, "Txt", TourLoc.Get("pedalboard_empty"), 14f, TourUiTheme.TextMuted, TextAlignmentOptions.Center);
                    TourUiTheme.StretchFull(txt.rectTransform, 4f);
                    continue;
                }

                int slotIdx = i;
                string capturedId = ownedIds[i];
                bool isFocused = focusedSlot.HasValue && focusedSlot.Value.Kind == kind && focusedSlot.Value.SlotIndex == slotIdx;
                var def = PedalRegistry.GetById(capturedId);
                int sellVal = StarEconomyService.GetPedalSellValue(def);

                Color rowBg;
                if (isFocused)
                    rowBg = highlightReplace ? new Color(0.45f, 0.20f, 0.24f, 1f) : TourUiTheme.CardSelectedBg;
                else
                    rowBg = highlightReplace ? new Color(0.30f, 0.14f, 0.18f, 1f) : TourUiTheme.PanelBg;

                var row = TourUiTheme.CreatePanel(container, $"Slot_{i}", rowBg);
                row.GetComponent<Image>().raycastTarget = true;
                TourUiTheme.AddLayout(row.gameObject, minH: 36f, flexH: 1f);
                if (isFocused)
                    TourUiTheme.AddOutline(row.gameObject, highlightReplace ? TourUiTheme.StarGold : TourUiTheme.AccentCyan, 3f);
                else if (highlightReplace)
                    TourUiTheme.AddOutline(row.gameObject, TourUiTheme.StarGold, 2f);

                RectTransform capturedRow = row;
                var hover = row.gameObject.AddComponent<TourHoverTrigger>();
                hover.OnEnter = () =>
                {
                    _hoveredPedalId = capturedId;
                    _hoveredSlotAnchor = capturedRow;
                    UpdateTooltip();
                };
                hover.OnExit = () =>
                {
                    if (_hoveredSlotAnchor == capturedRow)
                    {
                        _hoveredPedalId = null;
                        _hoveredSlotAnchor = null;
                        UpdateTooltip();
                    }
                };

                if (isFocused)
                {
                    _focusedSlotPedalId = capturedId;
                    _focusedSlotAnchor = capturedRow;
                }

                TourUiTheme.AddHLayout(row.gameObject, 8f, new RectOffset(10, 6, 4, 4), expandWidth: false, expandHeight: true);

                var lbl = TourUiTheme.CreateText(row, "Name", def != null ? TourLoc.Get(def.NameKey) : ownedIds[i], 15f, TourUiTheme.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
                TourUiTheme.AddLayout(lbl.gameObject, minW: 120f, flexW: 1f);

                string actionLabel = TourLoc.Format("shop_sell", sellVal);
                var sellBtn = TourUiTheme.CreateButton(row, "Sell", actionLabel, TourUiTheme.ButtonDangerBg, () => OnOwnedSlotClicked(kind, slotIdx), 13f);
                TourUiTheme.AddLayout(sellBtn.gameObject, minW: 110f, prefW: 120f);
            }
        }

        private void TryBuy(int offerIdx)
        {
            var run = TourRunManager.ActiveRun;
            if (run == null || offerIdx < 0 || offerIdx >= run.CurrentShopOffers.Count)
                return;

            _focusedOfferIndex = offerIdx;
            var res = TourRunManager.BuyShopOffer(offerIdx);
            if (res == PurchaseResult.SlotsFull)
            {
                var def = PedalRegistry.GetById(run.CurrentShopOffers[offerIdx].PedalId);
                _pendingReplaceOfferIndex = offerIdx;
                _pendingReplaceKind = def?.Kind;
                _focusOnPedalboard = true;
                _focusedPedalboardFlatIndex = 0;
                string typeWord = def?.Kind == PedalKind.Passive ? TourLoc.Get("shop_passive_type") : TourLoc.Get("shop_consumable_type");
                _statusBanner.text = TourLoc.Format("shop_replace_prompt", typeWord);
            }
            else if (res == PurchaseResult.Success)
            {
                _pendingReplaceOfferIndex = null;
                _pendingReplaceKind = null;
                _statusBanner.text = string.Empty;
            }
            Refresh();
        }

        private void OnOwnedSlotClicked(PedalKind kind, int slotIdx)
        {
            if (_pendingReplaceOfferIndex.HasValue && _pendingReplaceKind == kind)
            {
                var res = TourRunManager.BuyShopOffer(_pendingReplaceOfferIndex.Value, slotIdx);
                _pendingReplaceOfferIndex = null;
                _pendingReplaceKind = null;
                _statusBanner.text = string.Empty;
                if (res == PurchaseResult.Success)
                {
                    _focusOnPedalboard = false;
                    Refresh();
                    return;
                }
            }
            else
            {
                TourRunManager.SellOwnedPedal(kind, slotIdx);
            }
            Refresh();
        }

        private void CancelReplace()
        {
            _pendingReplaceOfferIndex = null;
            _pendingReplaceKind = null;
            _focusOnPedalboard = false;
            _statusBanner.text = string.Empty;
            Refresh();
        }

        private void OnDevCashClicked()
        {
            TourRunManager.DevAddCash(1000);
            Refresh();
        }

        private void OnRerollClicked()
        {
            _pendingReplaceOfferIndex = null;
            _pendingReplaceKind = null;
            _focusOnPedalboard = false;
            _statusBanner.text = string.Empty;
            if (TourRunManager.RerollShop())
            {
                _focusedOfferIndex = 0;
                Refresh();
            }
        }

        private void OnNextClicked()
        {
            TourRunManager.ProceedFromShopToDraft();
            TourUiManager.OpenForCurrentPhase();
        }

        private void BindNavigation()
        {
            TourNavigationHelper.SetHandlers(
                onUp: () => MoveFocus(-1),
                onDown: () => MoveFocus(1),
                onLeft: () => MoveFocus(-1),
                onRight: () => MoveFocus(1),
                onConfirm: OnConfirmPressed,
                onBack: OnBackPressed,
                onYellow: OnRerollClicked,
                onBlue: OnBluePressed);
        }

        private void OnBluePressed()
        {
            if (_pendingReplaceOfferIndex.HasValue)
            {
                CancelReplace();
                return;
            }

            if (_focusOnPedalboard)
            {
                _focusOnPedalboard = false;
                Refresh();
                return;
            }

            var run = TourRunManager.ActiveRun;
            if (GetNavigablePedalboardSlots(run).Count > 0)
            {
                _focusOnPedalboard = true;
                _focusedPedalboardFlatIndex = 0;
                Refresh();
            }
        }

        private void OnConfirmPressed()
        {
            if (_focusOnPedalboard)
            {
                var run = TourRunManager.ActiveRun;
                var slots = GetNavigablePedalboardSlots(run);
                if (slots.Count > 0)
                {
                    int idx = Mathf.Clamp(_focusedPedalboardFlatIndex, 0, slots.Count - 1);
                    var slot = slots[idx];
                    OnOwnedSlotClicked(slot.Kind, slot.SlotIndex);
                }
                return;
            }

            TryBuy(_focusedOfferIndex);
        }

        private void OnBackPressed()
        {
            if (_pendingReplaceOfferIndex.HasValue)
            {
                CancelReplace();
                return;
            }

            if (_focusOnPedalboard)
            {
                _focusOnPedalboard = false;
                Refresh();
                return;
            }

            OnNextClicked();
        }

        private void MoveFocus(int delta)
        {
            var run = TourRunManager.ActiveRun;
            if (run == null) return;

            if (_focusOnPedalboard)
            {
                var slots = GetNavigablePedalboardSlots(run);
                if (slots.Count == 0)
                {
                    _focusOnPedalboard = false;
                }
                else
                {
                    _focusedPedalboardFlatIndex = (_focusedPedalboardFlatIndex + delta + slots.Count) % slots.Count;
                    Refresh();
                    return;
                }
            }

            if (run.CurrentShopOffers.Count == 0) return;
            _focusedOfferIndex = (_focusedOfferIndex + delta + run.CurrentShopOffers.Count) % run.CurrentShopOffers.Count;
            Refresh();
        }
    }
}
