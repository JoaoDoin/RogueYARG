using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YargTourMode.Domain.Core;
using YargTourMode.Domain.Pedals;
using YargTourMode.Localization;

namespace YargTourMode.UI
{
    public enum TooltipPlacement
    {
        LeftOfAnchor = 0,
        AboveAnchor = 1
    }

    public sealed class TourHoverTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public Action OnEnter;
        public Action OnExit;

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnEnter?.Invoke();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnExit?.Invoke();
        }
    }

    /// <summary>
    /// Reusable Balatro-style floating tooltip displaying pedal/consumable rarity,
    /// type, optional sell value, name, and full description. Ignores parent layout
    /// groups and never blocks pointer raycasts.
    /// </summary>
    public sealed class TourPedalTooltip
    {
        private const float FixedWidth = 440f;
        private const float EdgePadding = 10f;

        private GameObject _root;
        private RectTransform _rect;
        private RectTransform _parentRect;
        private Outline _outline;
        private TextMeshProUGUI _tagText;
        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _descText;

        private readonly Vector3[] _corners = new Vector3[4];

        public void Build(Transform parent)
        {
            _parentRect = parent as RectTransform;

            var panel = TourUiTheme.CreatePanel(parent, "PedalTooltip", new Color(0.05f, 0.07f, 0.12f, 0.98f));
            _root = panel.gameObject;
            _rect = panel;

            var bg = _root.GetComponent<Image>();
            bg.raycastTarget = false;

            // Keep floating tooltip outside parent VerticalLayoutGroup/HorizontalLayoutGroup control
            var le = _root.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            _rect.anchorMin = new Vector2(0.5f, 0.5f);
            _rect.anchorMax = new Vector2(0.5f, 0.5f);
            _rect.pivot = new Vector2(0.5f, 0.5f);
            _rect.sizeDelta = new Vector2(FixedWidth, 120f);

            var vlg = TourUiTheme.AddVLayout(_root, 5f, new RectOffset(16, 16, 12, 12));
            vlg.childForceExpandHeight = false;

            var fitter = _root.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _outline = TourUiTheme.AddOutline(_root, TourUiTheme.AccentCyan, 2.5f);

            _tagText = TourUiTheme.CreateText(_rect, "Tag", "", 13f, TourUiTheme.TextMuted, TextAlignmentOptions.Left, FontStyles.Bold);
            _nameText = TourUiTheme.CreateText(_rect, "Name", "", 20f, TourUiTheme.TextPrimary, TextAlignmentOptions.Left, FontStyles.Bold);
            _descText = TourUiTheme.CreateText(_rect, "Desc", "", 16f, TourUiTheme.TextMuted, TextAlignmentOptions.Left, FontStyles.Normal);
            _descText.textWrappingMode = TextWrappingModes.Normal;

            _root.SetActive(false);
        }

        public void ShowFor(
            PedalDefinition def,
            RectTransform anchor,
            TooltipPlacement placement,
            bool showSellValue)
        {
            if (def == null || anchor == null || _root == null || _rect == null || _parentRect == null)
            {
                Hide();
                return;
            }

            string rarityKey = def.Rarity switch
            {
                PedalRarity.Common => "rarity_common",
                PedalRarity.Rare => "rarity_rare",
                _ => "rarity_epic"
            };
            string typeKey = def.Kind == PedalKind.Passive ? "shop_passive_type" : "shop_consumable_type";
            Color rarityColor = TourUiTheme.GetRarityColor(def.Rarity);
            string colorHex = ColorUtility.ToHtmlStringRGB(rarityColor);

            string tag = $"<color=#{colorHex}>{TourLoc.Get(rarityKey)}</color> • {TourLoc.Get(typeKey)}";
            if (showSellValue)
            {
                int sellVal = StarEconomyService.GetPedalSellValue(def);
                tag += $"  •  <color=#FACC15>{TourLoc.Format("shop_sell", sellVal)}</color>";
            }

            _tagText.text = tag;
            _nameText.text = TourLoc.Get(def.NameKey);
            _descText.text = TourLoc.Get(def.DescKey);
            _outline.effectColor = rarityColor;

            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(_rect);

            anchor.GetWorldCorners(_corners);
            Vector3 localBL = _parentRect.InverseTransformPoint(_corners[0]);
            Vector3 localTR = _parentRect.InverseTransformPoint(_corners[2]);

            float halfW = _rect.rect.width * 0.5f;
            float halfH = _rect.rect.height * 0.5f;

            float x;
            float y;
            if (placement == TooltipPlacement.LeftOfAnchor)
            {
                x = localBL.x - 14f - halfW;
                y = (localBL.y + localTR.y) * 0.5f;
            }
            else
            {
                x = (localBL.x + localTR.x) * 0.5f;
                y = localTR.y + 10f + halfH;
            }

            Rect pr = _parentRect.rect;
            float minX = pr.xMin + EdgePadding + halfW;
            float maxX = pr.xMax - EdgePadding - halfW;
            float minY = pr.yMin + EdgePadding + halfH;
            float maxY = pr.yMax - EdgePadding - halfH;

            if (minX <= maxX) x = Mathf.Clamp(x, minX, maxX);
            if (minY <= maxY) y = Mathf.Clamp(y, minY, maxY);

            _rect.localPosition = new Vector3(x, y, 0f);
        }

        public void Hide()
        {
            if (_root != null && _root.activeSelf)
                _root.SetActive(false);
        }
    }
}