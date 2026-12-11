using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Top navigation bar featuring ROUND X, Baryo count, clean segmented CP & AP pip bars,
    /// Sandbox Tools button (in Sandbox mode), Field Manual, and Menu.
    /// </summary>
    public class TopHudView : MonoBehaviour
    {
        private TextMeshProUGUI _roundBadge;
        private TextMeshProUGUI _baryoBadge;
        private TextMeshProUGUI _cpText;
        private TextMeshProUGUI _apText;
        private readonly Image[] _cpPips = new Image[10];
        private readonly Image[] _apPips = new Image[6];

        public void Build(Transform canvasTransform, Action onToggleGuide, Action onMenu, Action onSandboxTools = null)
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

            _roundBadge = AddFixedBadge(bar.transform, "RoundBadge", "ROUND 1", 102, 13.5f, PixelUITheme.GoldSoft);
            _baryoBadge = AddFixedBadge(bar.transform, "BaryoBadge", "BARYOS: 0", 104, 12.5f, new Color(0.55f, 0.92f, 0.62f));

            _cpText = AddPipPlaque(bar.transform, "CpPlaque", "CP: 8", 220, _cpPips, new Color(0.94f, 0.74f, 0.22f));
            _apText = AddPipPlaque(bar.transform, "ApPlaque", "AP: 4/4", 185, _apPips, new Color(0.24f, 0.66f, 0.96f));

            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(bar.transform, false);
            spacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

            if (GameSessionConfig.Mode == GameMode.Sandbox && onSandboxTools != null)
            {
                var sbBtn = PixelUITheme.CreatePixelButton("SandboxBtn", bar.transform, "SANDBOX TOOLS", new Color(0.22f, 0.48f, 0.26f), 11.5f);
                sbBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 134;
                sbBtn.onClick.AddListener(() => onSandboxTools?.Invoke());
            }

            var guideBtn = PixelUITheme.CreatePixelButton("GuideBtn", bar.transform, "? FIELD MANUAL", PixelUITheme.CobaltBtn, 12f);
            guideBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 130;
            guideBtn.onClick.AddListener(() => onToggleGuide?.Invoke());

            var menuBtn = PixelUITheme.CreatePixelButton("MenuBtn", bar.transform, "≡ MENU", PixelUITheme.CrimsonBtn, 12f);
            menuBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 84;
            menuBtn.onClick.AddListener(() => onMenu?.Invoke());
        }

        public void Refresh(int round, MatchPhase phase, int p1Cp, int p1Baryos, int p2Cp, int p2Baryos, int availAp)
        {
            if (_roundBadge != null) _roundBadge.text = $"<b>ROUND {round}</b>";
            if (_baryoBadge != null) _baryoBadge.text = $"BARYOS: <b>{p1Baryos}</b>";

            if (_cpText != null) _cpText.text = $"<color=#FFD766><b>CP: {p1Cp}</b></color>";
            for (int i = 0; i < _cpPips.Length; i++)
            {
                if (_cpPips[i] == null) continue;
                _cpPips[i].color = i < p1Cp ? new Color(0.95f, 0.76f, 0.24f, 1f) : new Color(0.18f, 0.16f, 0.14f, 0.9f);
            }

            int maxAp = GameSessionConfig.Mode == GameMode.Sandbox ? 12 : 4;
            if (_apText != null) _apText.text = $"<color=#7AD0FF><b>AP: {availAp}/{maxAp}</b></color>";
            int litPips = GameSessionConfig.Mode == GameMode.Sandbox ? Mathf.CeilToInt(availAp * 0.5f) : availAp;
            for (int i = 0; i < _apPips.Length; i++)
            {
                if (_apPips[i] == null) continue;
                _apPips[i].color = i < litPips ? new Color(0.24f, 0.68f, 0.98f, 1f) : new Color(0.14f, 0.16f, 0.20f, 0.9f);
            }
        }

        private static TextMeshProUGUI AddPipPlaque(Transform parent, string name, string initialText, float width, Image[] pips, Color accent)
        {
            var plaque = PixelUITheme.CreatePixelPanel(name, parent, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            plaque.AddComponent<LayoutElement>().preferredWidth = width;

            var hlg = plaque.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 5, 5);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var txt = PixelUITheme.CreatePixelText("Label", plaque.transform, initialText, 12.5f, accent, TextAlignmentOptions.MidlineLeft);
            txt.gameObject.AddComponent<LayoutElement>().preferredWidth = 68f;

            var pipRow = new GameObject("Pips");
            pipRow.transform.SetParent(plaque.transform, false);
            pipRow.AddComponent<LayoutElement>().flexibleWidth = 1f;
            var pHlg = pipRow.AddComponent<HorizontalLayoutGroup>();
            pHlg.spacing = 3;
            pHlg.padding = new RectOffset(0, 0, 3, 3);
            pHlg.childControlWidth = true;
            pHlg.childControlHeight = true;
            pHlg.childForceExpandWidth = true;
            pHlg.childForceExpandHeight = true;

            for (int i = 0; i < pips.Length; i++)
            {
                var pip = new GameObject($"Pip_{i}");
                pip.transform.SetParent(pipRow.transform, false);
                var img = pip.AddComponent<Image>();
                img.color = accent;
                pips[i] = img;
            }
            return txt;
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
