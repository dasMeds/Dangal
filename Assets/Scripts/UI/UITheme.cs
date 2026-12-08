using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dangal.UI
{
    /// <summary>
    /// Shared historical tabletop UI styling helper (parchment, mahogany, brass gold, revolutionary crimson).
    /// </summary>
    public static class UITheme
    {
        public static readonly Color PanelDark = new Color(0.11f, 0.09f, 0.08f, 0.92f);
        public static readonly Color PanelParchment = new Color(0.90f, 0.84f, 0.72f, 0.96f);
        public static readonly Color AccentGold = new Color(0.84f, 0.66f, 0.28f, 1f);
        public static readonly Color AccentCrimson = new Color(0.68f, 0.16f, 0.15f, 1f);
        public static readonly Color AccentCobalt = new Color(0.18f, 0.36f, 0.62f, 1f);
        public static readonly Color TextLight = new Color(0.96f, 0.93f, 0.85f, 1f);
        public static readonly Color TextDark = new Color(0.16f, 0.12f, 0.09f, 1f);

        public static GameObject CreatePanel(string name, Transform parent, Color bgColor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = AccentGold;
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return go;
        }

        public static TextMeshProUGUI CreateText(string name, Transform parent, string text, int fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8, 4);
            rt.offsetMax = new Vector2(-8, -4);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        public static Button CreateStyledButton(string name, Transform parent, string label, Color bgColor, int fontSize = 16)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();

            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = AccentGold;
            outline.effectDistance = new Vector2(1.5f, -1.5f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.12f, 1.0f, 1f);
            colors.pressedColor = new Color(0.8f, 0.78f, 0.72f, 1f);
            btn.colors = colors;

            var txt = CreateText("Label", go.transform, label, fontSize, TextLight, TextAlignmentOptions.Center);
            txt.fontStyle = FontStyles.Bold;
            return btn;
        }
    }
}
