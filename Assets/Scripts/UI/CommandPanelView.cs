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
        private PixelUITheme.PixelStatBar _apBar;
        private readonly Image[] _cardBlinkSegments = new Image[2];
        private int _blinkCardCount;
        private Image _selectedCardThumb;
        private TextMeshProUGUI _logText;
        private Button _undoBtn;
        private Button _clearBtn;
        private Button _primaryBtn;
        private TextMeshProUGUI _primaryLabel;

        public void Build(Transform canvasTransform, Action onUndoAp, Action onClearAp, Action onPrimaryAction)
        {
            var panel = PixelUITheme.CreatePixelPanel("CommandPanelView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(1, 0), new Vector2(1, 1), new Vector2(-356, 114), new Vector2(-8, -52));

            var header = PixelUITheme.CreatePixelPanel("Header", panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -28), new Vector2(-2, -2));
            PixelUITheme.CreatePixelText("HdrTxt", header.transform, "<b>COMMAND DIAL</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            // Compartment 1: Dial + Large Card Preview + Stacked Effects
            var dialBox = PixelUITheme.CreatePixelPanel("DialBox", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 0.46f), new Vector2(1, 1), new Vector2(8, 4), new Vector2(-8, -32));

            var cardFrame = PixelUITheme.CreatePixelPanel("CardThumb", dialBox.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -164), new Vector2(120, -8));
            var thumbGo = new GameObject("ThumbImg");
            thumbGo.transform.SetParent(cardFrame.transform, false);
            var trt = thumbGo.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(3, 3);
            trt.offsetMax = new Vector2(-3, -3);
            _selectedCardThumb = thumbGo.AddComponent<Image>();
            _selectedCardThumb.preserveAspect = true;
            _selectedCardThumb.color = new Color(1, 1, 1, 0.25f);

            _apBar = PixelUITheme.CreatePixelStatBar("ApBar", dialBox.transform, "AP", new Color(0.22f, 0.62f, 0.94f));
            var apRt = _apBar.Root.GetComponent<RectTransform>();
            apRt.anchorMin = new Vector2(0, 1);
            apRt.anchorMax = new Vector2(1, 1);
            apRt.offsetMin = new Vector2(126, -32);
            apRt.offsetMax = new Vector2(-8, -8);

            // Blinking overlay segments on AP bar for 1 or 2 used/stacked Diskarte cards
            Transform trackTr = _apBar.FillRt != null ? _apBar.FillRt.parent : null;
            if (trackTr != null)
            {
                for (int s = 0; s < 2; s++)
                {
                    var segGo = new GameObject($"CardBlinkSeg_{s}");
                    segGo.transform.SetParent(trackTr, false);
                    var srt = segGo.AddComponent<RectTransform>();
                    srt.anchorMin = new Vector2(s * 0.25f, 0f);
                    srt.anchorMax = new Vector2((s + 1) * 0.25f, 1f);
                    srt.offsetMin = new Vector2(3, 3);
                    srt.offsetMax = new Vector2(-3, -3);
                    var simg = segGo.AddComponent<Image>();
                    simg.color = new Color(1f, 0.85f, 0.25f, 0f);
                    segGo.SetActive(false);
                    _cardBlinkSegments[s] = simg;
                }
            }

            _dialText = PixelUITheme.CreatePixelText("DialTxt", dialBox.transform, "", 13.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _dialText.rectTransform.offsetMin = new Vector2(126, 8);
            _dialText.rectTransform.offsetMax = new Vector2(-8, -36);

            // Compartment 2: Turn Log
            var logBox = PixelUITheme.CreatePixelPanel("TurnLogBox", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 0.15f), new Vector2(1, 0.46f), new Vector2(8, 4), new Vector2(-8, -4));
            var logHdr = PixelUITheme.CreatePixelText("LogHdr", logBox.transform, "<b>TURN LOG (Recent)</b>", 12.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            logHdr.rectTransform.offsetMax = new Vector2(-6, -4);
            _logText = PixelUITheme.CreatePixelText("LogTxt", logBox.transform, "", 11.5f, new Color(0.86f, 0.82f, 0.72f), TextAlignmentOptions.TopLeft);
            _logText.rectTransform.offsetMin = new Vector2(8, 6);
            _logText.rectTransform.offsetMax = new Vector2(-8, -26);

            // Compartment 3: Undo, Clear AP, and Primary Action
            _undoBtn = PixelUITheme.CreatePixelButton("UndoApBtn", panel.transform, "UNDO", PixelUITheme.CobaltBtn, 11f);
            var urt = _undoBtn.GetComponent<RectTransform>();
            urt.anchorMin = new Vector2(0.03f, 0.02f);
            urt.anchorMax = new Vector2(0.24f, 0.13f);
            urt.offsetMin = urt.offsetMax = Vector2.zero;
            _undoBtn.onClick.AddListener(() => onUndoAp?.Invoke());

            _clearBtn = PixelUITheme.CreatePixelButton("ClearApBtn", panel.transform, "CLEAR", PixelUITheme.PlaqueDark, 11f);
            var crt = _clearBtn.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.26f, 0.02f);
            crt.anchorMax = new Vector2(0.49f, 0.13f);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            _clearBtn.onClick.AddListener(() => onClearAp?.Invoke());

            _primaryBtn = PixelUITheme.CreatePixelButton("PrimaryActionBtn", panel.transform, "PROCEED TO LOCK-IN", PixelUITheme.CrimsonBtn, 12f);
            _primaryLabel = _primaryBtn.GetComponentInChildren<TextMeshProUGUI>();
            var prt = _primaryBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.51f, 0.02f);
            prt.anchorMax = new Vector2(0.97f, 0.13f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            _primaryBtn.onClick.AddListener(() => onPrimaryAction?.Invoke());
        }

        private void Update()
        {
            if (_blinkCardCount <= 0) return;
            float pulse = 0.25f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f));
            for (int i = 0; i < _cardBlinkSegments.Length; i++)
            {
                if (_cardBlinkSegments[i] == null) continue;
                bool active = i < _blinkCardCount;
                _cardBlinkSegments[i].gameObject.SetActive(active);
                if (active)
                    _cardBlinkSegments[i].color = new Color(1f, 0.86f, 0.24f, pulse);
            }
        }

        public void RefreshDial(Faction faction, PlayerLockInPlan plan, int maxAp, MatchPhase phase, List<string> activeEffects = null)
        {
            if (_apBar != null && plan != null)
                _apBar.SetValue(plan.TotalApAllocated, maxAp, new Color(0.22f, 0.62f, 0.94f));

            _blinkCardCount = 0;
            if (plan != null && (phase == MatchPhase.CommandAndWeather || phase == MatchPhase.LockInPlayer1 || phase == MatchPhase.LockInPlayer2))
            {
                if (plan.StackedCards != null && plan.StackedCards.Count > 0)
                    _blinkCardCount = Mathf.Min(2, plan.StackedCards.Count);
                else if (plan.SelectedCard != null)
                    _blinkCardCount = 1;
            }
            if (_blinkCardCount == 0)
            {
                for (int i = 0; i < _cardBlinkSegments.Length; i++)
                    if (_cardBlinkSegments[i] != null) _cardBlinkSegments[i].gameObject.SetActive(false);
            }

            if (_dialText != null && plan != null)
            {
                var lines = new List<string>
                {
                    $"<b>{faction} Dial</b>"
                };

                if (plan.StackedCards != null && plan.StackedCards.Count > 0)
                {
                    for (int i = 0; i < plan.StackedCards.Count; i++)
                    {
                        var sc = plan.StackedCards[i];
                        string desc = sc.IsSignatureCard ? sc.CommanderSignature?.SignatureDescription : sc.DiskarteCard?.EffectDescription;
                        string tag = plan.StackedCards.Count > 1 ? $"[{i + 1}/2] " : "";
                        lines.Add($"<color=#F5C451><b>{tag}{sc.DisplayName}</b> (Init {sc.Initiative})</color>");
                        lines.Add($"<size=12><color=#EFE6D2>{desc}</color></size>");
                    }
                }
                else if (plan.SelectedCard != null)
                {
                    string desc = plan.SelectedCard.IsSignatureCard ? plan.SelectedCard.CommanderSignature?.SignatureDescription : plan.SelectedCard.DiskarteCard?.EffectDescription;
                    lines.Add($"<color=#F5C451><b>{plan.SelectedCard.DisplayName}</b> (Init {plan.SelectedCard.Initiative})</color>");
                    lines.Add($"<size=12><color=#EFE6D2>{desc}</color></size>");
                }
                else
                {
                    lines.Add("<color=#B0A898>Pick up to 2 cards below to stack effects.</color>");
                }

                if (activeEffects != null && activeEffects.Count > 0)
                {
                    lines.Add("<color=#88E098><b>Active Stacked Effects:</b></color>");
                    foreach (var ef in activeEffects)
                        lines.Add($"<size=11.5>• {ef}</size>");
                }

                if (plan.Actions.Count > 0)
                {
                    lines.Add("<b>Queued AP:</b>");
                    foreach (var a in plan.Actions)
                        lines.Add($"<size=11.5>• {a.Description}</size>");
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
