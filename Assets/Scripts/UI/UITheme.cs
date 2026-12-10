using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dangal.UI
{
    /// <summary>
    /// Ornate slate-iron, aged parchment, and tarnished brass UI theme inspired by Master of Command.
    /// </summary>
    public static class UITheme
    {
        public static readonly Color PanelDark = new Color(0.10f, 0.12f, 0.14f, 0.94f);       // Slate-iron
        public static readonly Color PanelParchment = new Color(0.87f, 0.82f, 0.71f, 0.96f);  // Aged parchment
        public static readonly Color AccentGold = new Color(0.78f, 0.63f, 0.29f, 1f);         // Tarnished brass
        public static readonly Color AccentCrimson = new Color(0.62f, 0.16f, 0.15f, 1f);      // Revolutionary crimson
        public static readonly Color AccentCobalt = new Color(0.18f, 0.34f, 0.54f, 1f);       // Tactical slate-blue
        public static readonly Color TextLight = new Color(0.94f, 0.90f, 0.81f, 1f);
        public static readonly Color TextDark = new Color(0.13f, 0.11f, 0.09f, 1f);

        private static TMP_FontAsset _displayFont;
        private static TMP_FontAsset _bodyFont;
        private static TMP_FontAsset _uiBoldFont;

        // 3 cohesive readable fonts max: Oswald Bold (Display/Title), LiberationSans (Body), Roboto-Bold (Buttons/Stats)
        public static TMP_FontAsset DisplayFont => _displayFont ??= Resources.Load<TMP_FontAsset>("Fonts & Materials/Oswald Bold SDF") ?? BodyFont;
        public static TMP_FontAsset BodyFont => _bodyFont ??= Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        public static TMP_FontAsset UiBoldFont => _uiBoldFont ??= Resources.Load<TMP_FontAsset>("Fonts & Materials/Roboto-Bold SDF") ?? BodyFont;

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
            outline.effectDistance = new Vector2(1.8f, -1.8f);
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
            if (BodyFont != null) tmp.font = BodyFont;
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
            outline.effectDistance = new Vector2(1.6f, -1.6f);

            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.18f, 1.14f, 1.02f, 1f);
            colors.pressedColor = new Color(0.78f, 0.74f, 0.68f, 1f);
            btn.colors = colors;

            var txt = CreateText("Label", go.transform, label, fontSize, TextLight, TextAlignmentOptions.Center);
            if (UiBoldFont != null) txt.font = UiBoldFont;
            txt.fontStyle = FontStyles.Bold;
            return btn;
        }
    }
}
