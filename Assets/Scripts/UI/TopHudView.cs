using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Top navigation bar featuring individual pixel-art badge plaques (uncapped ROUND X, Phase, CP, AP, Guide, Menu).
    /// </summary>
    public class TopHudView : MonoBehaviour
    {
        private TextMeshProUGUI _roundBadge;
        private TextMeshProUGUI _phaseBadge;
        private TextMeshProUGUI _p1CpBadge;
        private TextMeshProUGUI _p2CpBadge;
        private TextMeshProUGUI _apBadge;

        public void Build(Transform canvasTransform, Action onToggleGuide, Action onMenu)
        {
            var bar = PixelUITheme.CreatePixelPanel("TopHudBar", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -46), new Vector2(-8, -4));

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.padding = new RectOffset(6, 6, 4, 4);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            AddFixedBadge(bar.transform, "TitleBadge", "<b>KAMPAMENTO</b>", 130, 13f, PixelUITheme.GoldSoft);
            _roundBadge = AddFixedBadge(bar.transform, "RoundBadge", "ROUND 1", 95, 13f, PixelUITheme.TextLight);
            _phaseBadge = AddFlexBadge(bar.transform, "PhaseBadge", "PHASE: CommandAndWeather", 230, 12.5f);
            _p1CpBadge = AddFixedBadge(bar.transform, "P1CpBadge", "P1 CP: 4 (B:0)", 140, 12.5f, PixelUITheme.TextLight);
            _p2CpBadge = AddFixedBadge(bar.transform, "P2CpBadge", "P2 CP: 4 (B:0)", 140, 12.5f, PixelUITheme.TextLight);
            _apBadge = AddFixedBadge(bar.transform, "ApBadge", "AP Left: 4", 110, 12.5f, PixelUITheme.GoldSoft);

            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(bar.transform, false);
            var spLe = spacer.AddComponent<LayoutElement>();
            spLe.flexibleWidth = 1f;

            var guideBtn = PixelUITheme.CreatePixelButton("GuideBtn", bar.transform, "? GUIDE", PixelUITheme.CobaltBtn, 12f);
            var gle = guideBtn.gameObject.AddComponent<LayoutElement>();
            gle.preferredWidth = 88;
            guideBtn.onClick.AddListener(() => onToggleGuide?.Invoke());

            var menuBtn = PixelUITheme.CreatePixelButton("MenuBtn", bar.transform, "≡ MENU", PixelUITheme.CrimsonBtn, 12f);
            var mle = menuBtn.gameObject.AddComponent<LayoutElement>();
            mle.preferredWidth = 80;
            menuBtn.onClick.AddListener(() => onMenu?.Invoke());
        }

        public void Refresh(int round, MatchPhase phase, int p1Cp, int p1Baryos, int p2Cp, int p2Baryos, int availAp)
        {
            if (_roundBadge != null) _roundBadge.text = $"<b>ROUND {round}</b>";
            if (_phaseBadge != null) _phaseBadge.text = $"PHASE: <color=#F5C451>{phase}</color>";
            if (_p1CpBadge != null) _p1CpBadge.text = $"P1 CP: <b>{p1Cp}</b> (B:{p1Baryos})";
            if (_p2CpBadge != null) _p2CpBadge.text = $"P2 CP: <b>{p2Cp}</b> (B:{p2Baryos})";
            if (_apBadge != null) _apBadge.text = $"AP Left: <b>{availAp}</b>";
        }

        private static TextMeshProUGUI AddFixedBadge(Transform parent, string name, string text, float width, float fontSize, Color color)
        {
            var tmp = PixelUITheme.CreatePixelBadge(name, parent, text, fontSize);
            tmp.color = color;
            var le = tmp.transform.parent.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            return tmp;
        }

        private static TextMeshProUGUI AddFlexBadge(Transform parent, string name, string text, float minWidth, float fontSize)
        {
            var tmp = PixelUITheme.CreatePixelBadge(name, parent, text, fontSize);
            var le = tmp.transform.parent.gameObject.AddComponent<LayoutElement>();
            le.minWidth = minWidth;
            le.preferredWidth = minWidth + 40;
            return tmp;
        }
    }
}
