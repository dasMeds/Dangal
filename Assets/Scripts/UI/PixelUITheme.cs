using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dangal.UI
{
    /// <summary>
    /// Procedural 9-sliced pixel-art UI frame generator (FilterMode.Point, 16x16 beveled borders)
    /// matching the vintage Filipino-Revolution wargame palette in reference_ui_mockup.png.
    /// </summary>
    public static class PixelUITheme
    {
        public static readonly Color PanelSlate = new Color(0.11f, 0.09f, 0.08f, 0.94f);
        public static readonly Color HeaderBar = new Color(0.26f, 0.14f, 0.11f, 0.98f);
        public static readonly Color PlaqueDark = new Color(0.15f, 0.12f, 0.10f, 0.96f);
        public static readonly Color GoldTrim = new Color(0.86f, 0.67f, 0.28f, 1f);
        public static readonly Color GoldSoft = new Color(0.95f, 0.80f, 0.42f, 1f);
        public static readonly Color CrimsonBtn = new Color(0.58f, 0.14f, 0.12f, 1f);
        public static readonly Color CobaltBtn = new Color(0.17f, 0.34f, 0.56f, 1f);
        public static readonly Color TextLight = new Color(0.95f, 0.91f, 0.82f, 1f);
        public static readonly Color TextMuted = new Color(0.74f, 0.69f, 0.58f, 1f);

        private static readonly Dictionary<int, Sprite> _frameCache = new Dictionary<int, Sprite>();

        public static Sprite GetNineSliceFrame(Color borderCol, Color innerCol)
        {
            int key = borderCol.GetHashCode() ^ (innerCol.GetHashCode() * 397);
            if (_frameCache.TryGetValue(key, out var cached) && cached != null)
                return cached;

            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color darkEdge = new Color(borderCol.r * 0.28f, borderCol.g * 0.28f, borderCol.b * 0.28f, 1f);
            Color hiEdge = new Color(Mathf.Min(1f, borderCol.r * 1.18f), Mathf.Min(1f, borderCol.g * 1.15f), Mathf.Min(1f, borderCol.b * 1.08f), 1f);
            Color shadowEdge = new Color(borderCol.r * 0.65f, borderCol.g * 0.62f, borderCol.b * 0.55f, 1f);

            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool isCornerCut = (x == 0 || x == sz - 1) && (y == 0 || y == sz - 1);
                    if (isCornerCut)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool isOuter = x == 0 || x == sz - 1 || y == 0 || y == sz - 1;
                    bool isBorder = x == 1 || x == 2 || x == sz - 2 || x == sz - 3 || y == 1 || y == 2 || y == sz - 2 || y == sz - 3;
                    bool isInnerBevel = x == 3 || x == sz - 4 || y == 3 || y == sz - 4;
                    bool isRivet = (x == 3 || x == sz - 4) && (y == 3 || y == sz - 4);

                    if (isOuter)
                    {
                        tex.SetPixel(x, y, darkEdge);
                    }
                    else if (isRivet)
                    {
                        tex.SetPixel(x, y, hiEdge);
                    }
                    else if (isBorder)
                    {
                        bool topOrLeft = y >= sz - 3 || x <= 2;
                        tex.SetPixel(x, y, topOrLeft ? hiEdge : shadowEdge);
                    }
                    else if (isInnerBevel)
                    {
                        tex.SetPixel(x, y, new Color(innerCol.r * 0.68f, innerCol.g * 0.68f, innerCol.b * 0.68f, innerCol.a));
                    }
                    else
                    {
                        // Subtle woven parchment / slate micro-grain
                        float grain = (((x + y) & 1) == 0 ? 0.03f : -0.02f) + ((x % 4 == 0 && y % 4 == 0) ? 0.025f : 0f);
                        float topSheen = y > sz - 9 ? 0.04f : (y < 8 ? -0.03f : 0f);
                        float mult = 1f + grain + topSheen;
                        tex.SetPixel(x, y, new Color(
                            Mathf.Clamp01(innerCol.r * mult),
                            Mathf.Clamp01(innerCol.g * mult),
                            Mathf.Clamp01(innerCol.b * mult),
                            innerCol.a));
                    }
                }
            }
            tex.Apply();

            var sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(6, 6, 6, 6));
            _frameCache[key] = sp;
            return sp;
        }

        public static GameObject CreatePixelPanel(string name, Transform parent, Color fill, Color border, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;

            var img = go.AddComponent<Image>();
            img.sprite = GetNineSliceFrame(border, fill);
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            return go;
        }

        public static TextMeshProUGUI CreatePixelBadge(string name, Transform parent, string initialText, float fontSize = 13f)
        {
            var badge = CreatePixelPanel(name, parent, PlaqueDark, GoldTrim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var tmp = CreatePixelText("Txt", badge.transform, initialText, fontSize, TextLight, TextAlignmentOptions.Center);
            if (UITheme.UiBoldFont != null) tmp.font = UITheme.UiBoldFont;
            tmp.rectTransform.offsetMin = new Vector2(6, 2);
            tmp.rectTransform.offsetMax = new Vector2(-6, -2);
            return tmp;
        }

        public static Button CreatePixelButton(string name, Transform parent, string label, Color fill, float fontSize = 13f)
        {
            var go = CreatePixelPanel(name, parent, fill, GoldTrim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.16f, 1.12f, 0.96f, 1f);
            colors.pressedColor = new Color(0.76f, 0.72f, 0.65f, 1f);
            colors.disabledColor = new Color(0.50f, 0.48f, 0.45f, 0.7f);
            btn.colors = colors;

            var txt = CreatePixelText("Label", go.transform, label, fontSize, TextLight, TextAlignmentOptions.Center);
            if (UITheme.UiBoldFont != null) txt.font = UITheme.UiBoldFont;
            txt.fontStyle = FontStyles.Bold;
            return btn;
        }

        public static TextMeshProUGUI CreatePixelText(string name, Transform parent, string text, float fontSize, Color color, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(8, 6);
            rt.offsetMax = new Vector2(-8, -6);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (UITheme.BodyFont != null) tmp.font = UITheme.BodyFont;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = align;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        public sealed class PixelStatBar
        {
            public GameObject Root;
            public RectTransform FillRt;
            public Image FillImg;
            public TextMeshProUGUI ValueText;

            public void SetValue(int current, int max, Color barColor, string suffix = "")
            {
                float ratio = max > 0 ? Mathf.Clamp01(current / (float)max) : 0f;
                if (FillRt != null) FillRt.anchorMax = new Vector2(ratio, 1f);
                if (FillImg != null) FillImg.color = barColor;
                if (ValueText != null) ValueText.text = string.IsNullOrEmpty(suffix) ? $"{current}/{max}" : suffix;
            }
        }

        public static PixelStatBar CreatePixelStatBar(string name, Transform parent, string label, Color initialColor)
        {
            var row = new GameObject(name);
            row.transform.SetParent(parent, false);
            row.AddComponent<RectTransform>();

            var lbl = CreatePixelText("Lbl", row.transform, $"<b>{label}</b>", 11.5f, GoldSoft, TextAlignmentOptions.Left);
            lbl.rectTransform.anchorMin = new Vector2(0, 0);
            lbl.rectTransform.anchorMax = new Vector2(0.22f, 1);
            lbl.rectTransform.offsetMin = new Vector2(2, 0);
            lbl.rectTransform.offsetMax = new Vector2(-2, 0);

            var track = CreatePixelPanel("Track", row.transform, new Color(0.08f, 0.07f, 0.06f, 1f), GoldTrim,
                new Vector2(0.22f, 0.12f), new Vector2(0.78f, 0.88f), Vector2.zero, Vector2.zero);

            var fillGo = new GameObject("Fill");
            fillGo.transform.SetParent(track.transform, false);
            var fillRt = fillGo.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(3, 3);
            fillRt.offsetMax = new Vector2(-3, -3);
            var fillImg = fillGo.AddComponent<Image>();
            fillImg.color = initialColor;

            // Gloss highlight strip on top pixel row of bar
            var glossGo = new GameObject("Gloss");
            glossGo.transform.SetParent(fillGo.transform, false);
            var grt = glossGo.AddComponent<RectTransform>();
            grt.anchorMin = new Vector2(0, 0.68f);
            grt.anchorMax = new Vector2(1, 0.92f);
            grt.offsetMin = grt.offsetMax = Vector2.zero;
            var gImg = glossGo.AddComponent<Image>();
            gImg.color = new Color(1f, 1f, 1f, 0.28f);

            // Segmented pixel tick dividers (3 segments like Simple Pixel GUI #1)
            for (int seg = 1; seg <= 3; seg++)
            {
                var tick = new GameObject($"Tick_{seg}");
                tick.transform.SetParent(track.transform, false);
                var trt = tick.AddComponent<RectTransform>();
                float x = seg * 0.25f;
                trt.anchorMin = new Vector2(x, 0.12f);
                trt.anchorMax = new Vector2(x, 0.88f);
                trt.offsetMin = new Vector2(-1, 0);
                trt.offsetMax = new Vector2(1, 0);
                var tImg = tick.AddComponent<Image>();
                tImg.color = new Color(0.12f, 0.09f, 0.07f, 0.72f);
            }

            var valTxt = CreatePixelText("Val", row.transform, "0/0", 11.5f, TextLight, TextAlignmentOptions.Right);
            valTxt.rectTransform.anchorMin = new Vector2(0.79f, 0);
            valTxt.rectTransform.anchorMax = new Vector2(1f, 1);
            valTxt.rectTransform.offsetMin = new Vector2(2, 0);
            valTxt.rectTransform.offsetMax = new Vector2(-2, 0);

            return new PixelStatBar
            {
                Root = row,
                FillRt = fillRt,
                FillImg = fillImg,
                ValueText = valTxt
            };
        }
    }
}
