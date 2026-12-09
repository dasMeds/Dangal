using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Cards;

namespace Dangal.UI
{
    /// <summary>
    /// Bottom-left tabletop Diskarte Deck and Discard Pile slots with pixel-art stacked framing.
    /// </summary>
    public class DeckDiscardView : MonoBehaviour
    {
        private TextMeshProUGUI _deckText;
        private TextMeshProUGUI _discardText;
        private Image _discardImg;

        public void Build(Transform canvasTransform, Action onDrawClick)
        {
            var panel = PixelUITheme.CreatePixelPanel("DeckDiscardView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 0), new Vector2(0, 0), new Vector2(8, 6), new Vector2(238, 122));

            var deckBtn = PixelUITheme.CreatePixelButton("DrawDeckBtn", panel.transform, "", PixelUITheme.CrimsonBtn, 10.5f);
            var dbrt = deckBtn.GetComponent<RectTransform>();
            dbrt.anchorMin = new Vector2(0.04f, 0.08f);
            dbrt.anchorMax = new Vector2(0.50f, 0.92f);
            dbrt.offsetMin = dbrt.offsetMax = Vector2.zero;
            _deckText = deckBtn.GetComponentInChildren<TextMeshProUGUI>();
            deckBtn.onClick.AddListener(() => onDrawClick?.Invoke());

            var discardSlot = PixelUITheme.CreatePixelPanel("DiscardSlot", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0.54f, 0.08f), new Vector2(0.96f, 0.92f), Vector2.zero, Vector2.zero);
            var artGo = new GameObject("DiscardImg");
            artGo.transform.SetParent(discardSlot.transform, false);
            var artRt = artGo.AddComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = new Vector2(4, 4);
            artRt.offsetMax = new Vector2(-4, -4);
            _discardImg = artGo.AddComponent<Image>();
            _discardImg.preserveAspect = true;
            _discardImg.color = new Color(1, 1, 1, 0.35f);

            _discardText = PixelUITheme.CreatePixelText("DiscardTxt", discardSlot.transform, "DISCARD\n(0)", 10.5f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
        }

        public void Refresh(int deckCount, int discardCount, DiskarteCardDefinition topDiscard)
        {
            if (_deckText != null)
                _deckText.text = $"<b>DISKARTE\nDECK</b>\nCards: <b>{deckCount}</b>\n<size=8.5>(Click Draw)</size>";
            if (_discardText != null)
                _discardText.text = $"<b>DISCARD</b>\n({discardCount})";
            if (_discardImg != null)
            {
                _discardImg.sprite = topDiscard?.ArtworkSprite;
                _discardImg.color = topDiscard?.ArtworkSprite != null ? new Color(1, 1, 1, 0.72f) : new Color(1, 1, 1, 0.12f);
            }
        }
    }
}
