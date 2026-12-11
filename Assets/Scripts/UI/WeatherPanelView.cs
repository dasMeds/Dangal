using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Cards;

namespace Dangal.UI
{
    /// <summary>
    /// Top-left pixel-art Weather panel with artwork thumbnail, concise bullet rules, and Ang Ilustrado Redraw button.
    /// </summary>
    public class WeatherPanelView : MonoBehaviour
    {
        private Image _weatherIcon;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _rulesText;
        private Button _redrawBtn;

        public void Build(Transform canvasTransform, Action onRedraw)
        {
            var panel = PixelUITheme.CreatePixelPanel("WeatherPanelView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -228), new Vector2(356, -52));

            var header = PixelUITheme.CreatePixelPanel("Header", panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -28), new Vector2(-2, -2));
            PixelUITheme.CreatePixelText("HdrTxt", header.transform, "<b>WEATHER</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var iconFrame = PixelUITheme.CreatePixelPanel("IconFrame", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -142), new Vector2(98, -32));
            var iconGo = new GameObject("WeatherImg");
            iconGo.transform.SetParent(iconFrame.transform, false);
            var irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3, 3);
            irt.offsetMax = new Vector2(-3, -3);
            _weatherIcon = iconGo.AddComponent<Image>();
            _weatherIcon.preserveAspect = true;

            _titleText = PixelUITheme.CreatePixelText("WeatherTitle", panel.transform, "Maaliwalas", 17f, PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _titleText.rectTransform.anchorMin = new Vector2(0, 1);
            _titleText.rectTransform.anchorMax = new Vector2(1, 1);
            _titleText.rectTransform.offsetMin = new Vector2(104, -68);
            _titleText.rectTransform.offsetMax = new Vector2(-8, -30);

            _rulesText = PixelUITheme.CreatePixelText("WeatherRules", panel.transform, "", 14f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _rulesText.rectTransform.anchorMin = new Vector2(0, 0);
            _rulesText.rectTransform.anchorMax = new Vector2(1, 1);
            _rulesText.rectTransform.offsetMin = new Vector2(104, 40);
            _rulesText.rectTransform.offsetMax = new Vector2(-8, -62);

            _redrawBtn = PixelUITheme.CreatePixelButton("RedrawWeatherBtn", panel.transform, "REDRAW WEATHER", PixelUITheme.CobaltBtn, 12f);
            var rwrt = _redrawBtn.GetComponent<RectTransform>();
            rwrt.anchorMin = new Vector2(0f, 0f);
            rwrt.anchorMax = new Vector2(1f, 0f);
            rwrt.offsetMin = new Vector2(8f, 6f);
            rwrt.offsetMax = new Vector2(-8f, 34f);
            _redrawBtn.onClick.AddListener(() => onRedraw?.Invoke());
        }

        public void Refresh(WeatherCardDefinition weather, bool canRedraw)
        {
            if (weather != null)
            {
                if (_weatherIcon != null) _weatherIcon.sprite = weather.ArtworkSprite;
                if (_titleText != null) _titleText.text = $"<b>{weather.WeatherName}</b> <size=11><color=#C8C2B4>({weather.Subtitle})</color></size>";
                if (_rulesText != null) _rulesText.text = FormatColorCodedRules(weather);
            }
            if (_redrawBtn != null) _redrawBtn.gameObject.SetActive(canRedraw);
        }

        private static string FormatColorCodedRules(WeatherCardDefinition w)
        {
            string raw = w.CombatUnitEffectsText ?? "";
            string col = w.Type switch
            {
                Core.WeatherType.Bagyo => "#FF7A70",          // Debuff / Storm hazard
                Core.WeatherType.MatindingInit => "#FFAA55",  // Heat attrition warning
                Core.WeatherType.MakapalNaHamog => "#9CCBFF", // Visibility / range shift
                Core.WeatherType.Habagat => "#FFD766",        // Wind / directional shift
                _ => "#62E28A"                                // Clear skies (no penalties)
            };
            return $"<color={col}>• {raw}</color>";
        }
    }
}
