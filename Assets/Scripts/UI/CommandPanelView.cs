using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Commands;

namespace Dangal.UI
{
    /// <summary>
    /// Right-side Command Panel divided into Command Dial compartment, Turn Log compartment,
    /// and prominent crimson-and-gold Primary Action + Clear AP buttons.
    /// </summary>
    public class CommandPanelView : MonoBehaviour
    {
        private TextMeshProUGUI _dialText;
        private Image _selectedCardThumb;
        private TextMeshProUGUI _logText;
        private Button _clearBtn;
        private Button _primaryBtn;
        private TextMeshProUGUI _primaryLabel;

        public void Build(Transform canvasTransform, Action onClearAp, Action onPrimaryAction)
        {
            var panel = PixelUITheme.CreatePixelPanel("CommandPanelView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(1, 0), new Vector2(1, 1), new Vector2(-316, 76), new Vector2(-8, -52));

            var header = PixelUITheme.CreatePixelPanel("Header", panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -26), new Vector2(-2, -2));
            PixelUITheme.CreatePixelText("HdrTxt", header.transform, "<b>COMMAND DIAL</b>", 12.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            // Compartment 1: Dial + Full Card Details
            var dialBox = PixelUITheme.CreatePixelPanel("DialBox", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 0.50f), new Vector2(1, 1), new Vector2(8, 4), new Vector2(-8, -30));

            var cardFrame = PixelUITheme.CreatePixelPanel("CardThumb", dialBox.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(6, -102), new Vector2(74, -6));
            var thumbGo = new GameObject("ThumbImg");
            thumbGo.transform.SetParent(cardFrame.transform, false);
            var trt = thumbGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(2, 2);
            trt.offsetMax = new Vector2(-2, -2);
            _selectedCardThumb = thumbGo.AddComponent<Image>();
            _selectedCardThumb.preserveAspect = true;
            _selectedCardThumb.color = new Color(1, 1, 1, 0.25f);

            _dialText = PixelUITheme.CreatePixelText("DialTxt", dialBox.transform, "", 12.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _dialText.rectTransform.offsetMin = new Vector2(80, 6);
            _dialText.rectTransform.offsetMax = new Vector2(-6, -6);

            // Compartment 2: Turn Log
            var logBox = PixelUITheme.CreatePixelPanel("TurnLogBox", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 0.16f), new Vector2(1, 0.50f), new Vector2(8, 4), new Vector2(-8, -4));
            var logHdr = PixelUITheme.CreatePixelText("LogHdr", logBox.transform, "<b>TURN LOG (Recent)</b>", 11.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            logHdr.rectTransform.offsetMax = new Vector2(-6, -4);
            _logText = PixelUITheme.CreatePixelText("LogTxt", logBox.transform, "", 11f, new Color(0.86f, 0.82f, 0.72f), TextAlignmentOptions.TopLeft);
            _logText.rectTransform.offsetMin = new Vector2(6, 4);
            _logText.rectTransform.offsetMax = new Vector2(-6, -24);

            // Compartment 3: Primary Action & Clear AP
            _clearBtn = PixelUITheme.CreatePixelButton("ClearApBtn", panel.transform, "CLEAR AP", PixelUITheme.PlaqueDark, 11f);
            var crt = _clearBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.04f, 0.02f);
            crt.anchorMax = new Vector2(0.38f, 0.13f);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            _clearBtn.onClick.AddListener(() => onClearAp?.Invoke());

            _primaryBtn = PixelUITheme.CreatePixelButton("PrimaryActionBtn", panel.transform, "PROCEED TO LOCK-IN", PixelUITheme.CrimsonBtn, 12.5f);
            _primaryLabel = _primaryBtn.GetComponentInChildren<TextMeshProUGUI>();
            var prt = _primaryBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.41f, 0.02f);
            prt.anchorMax = new Vector2(0.96f, 0.13f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            _primaryBtn.onClick.AddListener(() => onPrimaryAction?.Invoke());
        }

        public void RefreshDial(Faction faction, PlayerLockInPlan plan, int maxAp, MatchPhase phase)
        {
            if (_dialText != null && plan != null)
            {
                string cardDesc = plan.SelectedCard == null
                    ? "<color=#B0A898>Pick a Diskarte card from your hand below.</color>"
                    : (plan.SelectedCard.IsSignatureCard
                        ? $"<size=11><color=#EFE6D2>[Init {plan.SelectedCard.Initiative}] {plan.SelectedCard.CommanderSignature?.SignatureDescription}</color></size>"
                        : $"<size=11><color=#EFE6D2>[Init {plan.SelectedCard.Initiative}] {plan.SelectedCard.DiskarteCard?.EffectDescription}</color></size>");

                var lines = new List<string>
                {
                    $"<b>{faction} Dial</b>  |  AP: <b>{plan.TotalApAllocated}/{maxAp}</b>",
                    $"<color=#F5C451><b>{plan.SelectedCard?.DisplayName ?? "No Card Selected"}</b></color>",
                    cardDesc
                };
                if (plan.Actions.Count > 0)
                {
                    lines.Add("<b>Queued:</b>");
                    foreach (var a in plan.Actions)
                        lines.Add($"• {a.Description}");
                }
                _dialText.text = string.Join("\n", lines);
            }

            if (_selectedCardThumb != null)
            {
                Sprite sp = plan?.SelectedCard?.IsSignatureCard == true
                    ? plan.SelectedCard.CommanderSignature?.ArtworkSprite
                    : plan?.SelectedCard?.DiskarteCard?.ArtworkSprite;
                _selectedCardThumb.sprite = sp;
                _selectedCardThumb.color = sp != null ? Color.white : new Color(1, 1, 1, 0.2f);
            }

            if (_primaryLabel != null)
            {
                _primaryLabel.text = phase switch
                {
                    MatchPhase.InitialDeployment => "FINISH DEPLOYMENT",
                    MatchPhase.CommandAndWeather => "PROCEED TO LOCK-IN >>",
                    MatchPhase.LockInPlayer1 => "LOCK IN (P1) >>",
                    MatchPhase.LockInPlayer2 => "LOCK IN (P2) >>",
                    MatchPhase.RevealAndResolve => "RESOLVING...",
                    _ => "CONTINUE"
                };
            }
            if (_primaryBtn != null)
                _primaryBtn.interactable = phase != MatchPhase.RevealAndResolve;
        }

        public void RefreshLog(IReadOnlyList<string> combatLog)
        {
            if (_logText == null || combatLog == null) return;
            int count = combatLog.Count;
            int start = Mathf.Max(0, count - 7);
            var recent = new List<string>();
            for (int i = start; i < count; i++) recent.Add(combatLog[i]);
            _logText.text = string.Join("\n", recent);
        }
    }
}
