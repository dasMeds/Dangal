using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Top navigation bar featuring individual pixel-art badge plaques, Phase Stepper,
    /// Troop Cap readout ("Troops X/Y (max 8)"), Minimap/Panel collapse buttons, Guide, and Menu.
    /// </summary>
    public class TopHudView : MonoBehaviour
    {
        private TextMeshProUGUI _roundBadge;
        private TextMeshProUGUI _phaseStepperBadge;
        private TextMeshProUGUI _p1CpBadge;
        private TextMeshProUGUI _p2CpBadge;
        private TextMeshProUGUI _apBadge;
        private TextMeshProUGUI _troopCapBadge;
        private TextMeshProUGUI _tideBadge;
        private GameObject _tideBadgeObj;

        public void Build(Transform canvasTransform, Action onToggleGuide, Action onToggleMinimap, Action onTogglePanels, Action onMenu)
        {
            var bar = PixelUITheme.CreatePixelPanel("TopHudBar", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -46), new Vector2(-8, -4));

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 5;
            hlg.padding = new RectOffset(6, 6, 4, 4);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            AddFixedBadge(bar.transform, "TitleBadge", "<b>DANGAL</b>", 86, 13f, PixelUITheme.GoldSoft);
            _roundBadge = AddFixedBadge(bar.transform, "RoundBadge", "ROUND 1", 88, 12.5f, PixelUITheme.TextLight);
            _phaseStepperBadge = AddFlexBadge(bar.transform, "PhaseStepper", "Deploy → Cmd → Lock → Resolve", 275, 11f);
            _p1CpBadge = AddFixedBadge(bar.transform, "P1CpBadge", "P1: 4 CP (B:0)", 125, 11.5f, PixelUITheme.TextLight);
            _p2CpBadge = AddFixedBadge(bar.transform, "P2CpBadge", "P2: 4 CP (B:0)", 125, 11.5f, PixelUITheme.TextLight);
            _apBadge = AddFixedBadge(bar.transform, "ApBadge", "AP: 4", 78, 12f, PixelUITheme.GoldSoft);
            _troopCapBadge = AddFixedBadge(bar.transform, "TroopCapBadge", "Troops 3/4 (max 8)", 142, 11.5f, PixelUITheme.TextLight);
            _tideBadge = AddFixedBadge(bar.transform, "TideBadge", "TIDE 0%", 88, 11.5f, new Color(0.95f, 0.38f, 0.30f));
            _tideBadgeObj = _tideBadge.transform.parent.gameObject;
            _tideBadgeObj.SetActive(false);

            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(bar.transform, false);
            spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var mapBtn = PixelUITheme.CreatePixelButton("MapBtn", bar.transform, "MAP", PixelUITheme.PlaqueDark, 11f);
            mapBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 56;
            mapBtn.onClick.AddListener(() => onToggleMinimap?.Invoke());

            var hideBtn = PixelUITheme.CreatePixelButton("CollapseBtn", bar.transform, "HUD", PixelUITheme.PlaqueDark, 11f);
            hideBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 56;
            hideBtn.onClick.AddListener(() => onTogglePanels?.Invoke());

            var guideBtn = PixelUITheme.CreatePixelButton("GuideBtn", bar.transform, "? GUIDE", PixelUITheme.CobaltBtn, 11.5f);
            guideBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 78;
            guideBtn.onClick.AddListener(() => onToggleGuide?.Invoke());

            var menuBtn = PixelUITheme.CreatePixelButton("MenuBtn", bar.transform, "MENU", PixelUITheme.CrimsonBtn, 11.5f);
            menuBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 68;
            menuBtn.onClick.AddListener(() => onMenu?.Invoke());
        }

        public void Refresh(int round, MatchPhase phase, int p1Cp, int p1Baryos, int p2Cp, int p2Baryos, int availAp, int troops = 3, int troopCap = 4)
        {
            if (_roundBadge != null) _roundBadge.text = $"<b>ROUND {round}</b>";
            if (_phaseStepperBadge != null)
            {
                string s1 = phase == MatchPhase.InitialDeployment ? "<color=#F5C451><b>1.Deploy</b></color>" : "1.Deploy";
                string s2 = phase == MatchPhase.CommandAndWeather ? "<color=#F5C451><b>2.Cmd</b></color>" : "2.Cmd";
                string s3 = (phase == MatchPhase.LockInPlayer1 || phase == MatchPhase.LockInPlayer2) ? "<color=#F5C451><b>3.Lock</b></color>" : "3.Lock";
                string s4 = phase == MatchPhase.RevealAndResolve ? "<color=#F5C451><b>4.Resolve</b></color>" : "4.Resolve";
                _phaseStepperBadge.text = $"{s1} → {s2} → {s3} → {s4}";
            }
            if (_p1CpBadge != null) _p1CpBadge.text = $"P1: <b>{p1Cp}</b> CP (B:{p1Baryos})";
            if (_p2CpBadge != null) _p2CpBadge.text = $"P2: <b>{p2Cp}</b> CP (B:{p2Baryos})";
            if (_apBadge != null) _apBadge.text = $"AP: <b>{availAp}</b>";
            if (_troopCapBadge != null) _troopCapBadge.text = $"Troops <b>{troops}/{troopCap}</b> (max 8)";
        }

        public void SetTideState(bool active, int tidePercent)
        {
            if (_tideBadgeObj != null) _tideBadgeObj.SetActive(active);
            if (_tideBadge != null && active)
                _tideBadge.text = $"<b>TIDE {tidePercent}%</b>";
        }

        private static TextMeshProUGUI AddFixedBadge(Transform parent, string name, string text, float width, float fontSize, Color color)
        {
            var tmp = PixelUITheme.CreatePixelBadge(name, parent, text, fontSize);
            tmp.color = color;
            tmp.transform.parent.gameObject.AddComponent<LayoutElement>().preferredWidth = width;
            return tmp;
        }

        private static TextMeshProUGUI AddFlexBadge(Transform parent, string name, string text, float minWidth, float fontSize)
        {
            var tmp = PixelUITheme.CreatePixelBadge(name, parent, text, fontSize);
            var le = tmp.transform.parent.gameObject.AddComponent<LayoutElement>();
            le.minWidth = minWidth;
            le.preferredWidth = minWidth + 30;
            return tmp;
        }
    }
}
