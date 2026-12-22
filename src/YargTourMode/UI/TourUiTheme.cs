using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YargTourMode.Domain.Pedals;

namespace YargTourMode.UI
{
    /// <summary>
    /// Shared uGUI construction helpers and YARG-inspired dark theme palette.
    /// </summary>
    public static class TourUiTheme
    {
        public static readonly Color Backdrop = new Color(0.03f, 0.04f, 0.07f, 0.96f);
        public static readonly Color PanelBg = new Color(0.08f, 0.10f, 0.16f, 0.99f);
        public static readonly Color CardBg = new Color(0.12f, 0.15f, 0.23f, 1.0f);
        public static readonly Color CardSelectedBg = new Color(0.16f, 0.26f, 0.40f, 1.0f);
        public static readonly Color ButtonBg = new Color(0.16f, 0.21f, 0.32f, 1.0f);
        public static readonly Color ButtonPrimaryBg = new Color(0.13f, 0.45f, 0.72f, 1.0f);
        public static readonly Color ButtonDangerBg = new Color(0.58f, 0.16f, 0.20f, 1.0f);
        public static readonly Color AccentCyan = new Color(0.22f, 0.74f, 0.97f, 1.0f);
        public static readonly Color StarGold = new Color(0.98f, 0.80f, 0.08f, 1.0f);
        public static readonly Color BossRed = new Color(0.94f, 0.27f, 0.27f, 1.0f);
        public static readonly Color SuccessGreen = new Color(0.20f, 0.83f, 0.52f, 1.0f);
        public static readonly Color TextPrimary = new Color(0.95f, 0.97f, 1.00f, 1.0f);
        public static readonly Color TextMuted = new Color(0.65f, 0.72f, 0.84f, 1.0f);

        private static TMP_FontAsset _cachedFont;

        public static TMP_FontAsset GetFont()
        {
            if (_cachedFont != null) return _cachedFont;

            var anyTmp = UnityEngine.Object.FindFirstObjectByType<TMP_Text>();
            if (anyTmp != null && anyTmp.font != null)
            {
                _cachedFont = anyTmp.font;
                return _cachedFont;
            }

            if (TMP_Settings.defaultFontAsset != null)
                _cachedFont = TMP_Settings.defaultFontAsset;

            return _cachedFont;
        }

        public static Color GetRarityColor(PedalRarity rarity) => rarity switch
        {
            PedalRarity.Common => new Color(0.58f, 0.64f, 0.72f, 1f),
            PedalRarity.Rare => new Color(0.23f, 0.51f, 0.96f, 1f),
            PedalRarity.Epic => new Color(0.66f, 0.33f, 0.97f, 1f),
            _ => TextMuted
        };

        public static RectTransform CreatePanel(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            return go.GetComponent<RectTransform>();
        }

        public static void StretchFull(RectTransform rt, float padding = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padding, padding);
            rt.offsetMax = new Vector2(-padding, -padding);
        }

        public static TextMeshProUGUI CreateText(
            Transform parent,
            string name,
            string text,
            float fontSize,
            Color color,
            TextAlignmentOptions align = TextAlignmentOptions.Left,
            FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            var font = GetFont();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.fontStyle = style;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button CreateButton(
            Transform parent,
            string name,
            string label,
            Color bgColor,
            Action onClick,
            float fontSize = 20f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            var img = go.GetComponent<Image>();
            img.color = bgColor;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.18f, 1.18f, 1f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
            btn.colors = colors;

            if (onClick != null)
                btn.onClick.AddListener(() => onClick());

            var txt = CreateText(go.transform, "Label", label, fontSize, TextPrimary, TextAlignmentOptions.Center, FontStyles.Bold);
            StretchFull(txt.rectTransform, 8f);
            return btn;
        }

        public static VerticalLayoutGroup AddVLayout(
            GameObject go,
            float spacing,
            RectOffset padding = null,
            bool expandHeight = false)
        {
            var vlg = go.GetComponent<VerticalLayoutGroup>() ?? go.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = spacing;
            if (padding != null) vlg.padding = padding;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = expandHeight;
            return vlg;
        }

        public static HorizontalLayoutGroup AddHLayout(
            GameObject go,
            float spacing,
            RectOffset padding = null,
            bool expandWidth = true,
            bool expandHeight = true)
        {
            var hlg = go.GetComponent<HorizontalLayoutGroup>() ?? go.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = spacing;
            if (padding != null) hlg.padding = padding;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = expandWidth;
            hlg.childForceExpandHeight = expandHeight;
            return hlg;
        }

        public static GameObject AddFlexibleSpacer(Transform parent, string name = "Spacer")
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.flexibleHeight = 1f;
            le.minHeight = 0f;
            return go;
        }

        public static LayoutElement AddLayout(GameObject go, float minW = -1, float minH = -1, float prefW = -1, float prefH = -1, float flexW = -1, float flexH = -1)
        {
            var le = go.GetComponent<LayoutElement>() ?? go.AddComponent<LayoutElement>();
            if (minW >= 0) le.minWidth = minW;
            if (minH >= 0) le.minHeight = minH;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (prefH >= 0) le.preferredHeight = prefH;
            if (flexW >= 0) le.flexibleWidth = flexW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            return le;
        }

        public static Outline AddOutline(GameObject go, Color color, float thickness = 2f)
        {
            var outline = go.GetComponent<Outline>() ?? go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(thickness, -thickness);
            return outline;
        }
    }
}
