using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Top navigation bar focused on the player: ROUND X, visual CP bar, visual AP bar, Guide (Field Manual), and Menu.
    /// </summary>
    public class TopHudView : MonoBehaviour
    {
        private TextMeshProUGUI _roundBadge;
        private TextMeshProUGUI _baryoBadge;
        private PixelUITheme.PixelStatBar _cpBar;
        private PixelUITheme.PixelStatBar _apBar;

        public void Build(Transform canvasTransform, Action onToggleGuide, Action onMenu)
        {
            var bar = PixelUITheme.CreatePixelPanel("TopHudBar", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(8, -46), new Vector2(-8, -4));

            var hlg = bar.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.padding = new RectOffset(8, 8, 4, 4);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;

            _roundBadge = AddFixedBadge(bar.transform, "RoundBadge", "ROUND 1", 105, 13.5f, PixelUITheme.GoldSoft);
            _baryoBadge = AddFixedBadge(bar.transform, "BaryoBadge", "BARYOS: 0", 110, 12.5f, new Color(0.55f, 0.92f, 0.62f));

            _cpBar = AddHudBar(bar.transform, "TopCpBar", "CP", new Color(0.92f, 0.72f, 0.22f), 210);
            _apBar = AddHudBar(bar.transform, "TopApBar", "AP", new Color(0.22f, 0.62f, 0.94f), 210);

            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(bar.transform, false);
            var spLe = spacer.AddComponent<LayoutElement>();
            spLe.flexibleWidth = 1f;

            var guideBtn = PixelUITheme.CreatePixelButton("GuideBtn", bar.transform, "? FIELD MANUAL", PixelUITheme.CobaltBtn, 12f);
            var gle = guideBtn.gameObject.AddComponent<LayoutElement>();
            gle.preferredWidth = 130;
            guideBtn.onClick.AddListener(() => onToggleGuide?.Invoke());

            var menuBtn = PixelUITheme.CreatePixelButton("MenuBtn", bar.transform, "≡ MENU", PixelUITheme.CrimsonBtn, 12f);
            var mle = menuBtn.gameObject.AddComponent<LayoutElement>();
            mle.preferredWidth = 84;
            menuBtn.onClick.AddListener(() => onMenu?.Invoke());
        }

        public void Refresh(int round, MatchPhase phase, int p1Cp, int p1Baryos, int p2Cp, int p2Baryos, int availAp)
        {
            if (_roundBadge != null) _roundBadge.text = $"<b>ROUND {round}</b>";
            if (_baryoBadge != null) _baryoBadge.text = $"BARYOS: <b>{p1Baryos}</b>";

            int maxCpDisplay = Mathf.Max(10, p1Cp);
            _cpBar?.SetValue(p1Cp, maxCpDisplay, new Color(0.92f, 0.72f, 0.22f), $"{p1Cp} CP");

            int maxApDisplay = GameSessionConfig.Mode == GameMode.Sandbox ? 12 : 4;
            _apBar?.SetValue(availAp, maxApDisplay, new Color(0.22f, 0.62f, 0.94f), $"{availAp}/{maxApDisplay}");
        }

        private static PixelUITheme.PixelStatBar AddHudBar(Transform parent, string name, string label, Color col, float width)
        {
            var holder = PixelUITheme.CreatePixelPanel(name + "_Plaque", parent, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            holder.AddComponent<LayoutElement>().preferredWidth = width;
            var bar = PixelUITheme.CreatePixelStatBar(name, holder.transform, label, col);
            var rt = bar.Root.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(6, 3);
            rt.offsetMax = new Vector2(-6, -3);
            return bar;
        }

        private static TextMeshProUGUI AddFixedBadge(Transform parent, string name, string text, float width, float fontSize, Color color)
        {
            var tmp = PixelUITheme.CreatePixelBadge(name, parent, text, fontSize);
            tmp.color = color;
            var le = tmp.transform.parent.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            return tmp;
        }
    }
}
