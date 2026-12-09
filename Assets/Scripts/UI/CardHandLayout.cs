using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Dangal.Cards;

namespace Dangal.UI
{
    /// <summary>
    /// Renders Diskarte & Commander Signature cards in a natural, slightly tilted fanned arc above the recruitment bar.
    /// Hovering or selecting a card smoothly lifts it, straightens its tilt, brings it to front, and shows a golden pixel glow.
    /// </summary>
    public class CardHandLayout : MonoBehaviour
    {
        private RectTransform _container;
        private readonly List<CardSlot> _slots = new List<CardSlot>();

        private sealed class CardSlot
        {
            public RectTransform Rt;
            public GameObject GlowFrame;
            public Vector2 BasePos;
            public float BaseAngle;
            public int BaseSibling;
            public bool Selected;
            public bool Hovered;
        }

        public void Build(Transform canvasTransform)
        {
            var bar = PixelUITheme.CreatePixelPanel("CardHandTray", canvasTransform, new Color(0.08f, 0.06f, 0.05f, 0.80f), PixelUITheme.GoldTrim,
                new Vector2(0.14f, 0), new Vector2(1f, 0), new Vector2(0, 6), new Vector2(-364, 214));
            _container = bar.GetComponent<RectTransform>();
            bar.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            if (_container != null)
            {
                _container.gameObject.SetActive(visible);
                if (visible) _container.SetAsLastSibling();
            }
        }

        public void Refresh(
            List<DiskarteCardDefinition> hand,
            CommanderDefinition signatureCmd,
            bool signatureAvailable,
            LockedCardSelection currentSelection,
            Action<DiskarteCardDefinition> onSelectDiskarte,
            Action<CommanderDefinition> onSelectSignature,
            List<LockedCardSelection> stackedCards = null)
        {
            if (_container == null) return;
            foreach (Transform c in _container) Destroy(c.gameObject);
            _slots.Clear();

            int total = (hand?.Count ?? 0) + (signatureAvailable && signatureCmd != null ? 1 : 0);
            if (total == 0) return;

            int index = 0;
            if (hand != null)
            {
                foreach (var card in hand)
                {
                    bool selected = (currentSelection != null && !currentSelection.IsSignatureCard && currentSelection.DiskarteCard == card) ||
                                    (stackedCards != null && stackedCards.Exists(s => s != null && !s.IsSignatureCard && s.DiskarteCard == card));
                    CreateCardButton(index++, total, card.CardName, card.Initiative, card.ArtworkSprite, card.EffectDescription, selected,
                        () => onSelectDiskarte?.Invoke(card));
                }
            }

            if (signatureAvailable && signatureCmd != null)
            {
                bool selected = (currentSelection != null && currentSelection.IsSignatureCard) ||
                                (stackedCards != null && stackedCards.Exists(s => s != null && s.IsSignatureCard));
                CreateCardButton(index++, total, $"SIG: {signatureCmd.SignatureCardName}", signatureCmd.SignatureInitiative,
                    signatureCmd.ArtworkSprite, signatureCmd.SignatureDescription, selected,
                    () => onSelectSignature?.Invoke(signatureCmd));
            }
        }

        private void CreateCardButton(int idx, int total, string title, int initiative, Sprite artwork, string desc, bool selected, Action onClick)
        {
            float t = total == 1 ? 0f : (idx / (float)(total - 1)) * 2f - 1f;
            float spacing = total <= 1 ? 0f : Mathf.Min(112f, 650f / (total - 1));
            Vector2 basePos = new Vector2(t * spacing * (total - 1) * 0.5f, -Mathf.Abs(t) * 5f - 2f);
            float baseAngle = -t * 3.0f;

            var cardGo = PixelUITheme.CreatePixelPanel($"HandCard_{idx}", _container, PixelUITheme.PlaqueDark,
                selected ? PixelUITheme.GoldSoft : PixelUITheme.GoldTrim,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                basePos - new Vector2(64, 88), basePos + new Vector2(64, 88));

            var rt = cardGo.GetComponent<RectTransform>();
            rt.anchoredPosition = basePos;
            rt.localRotation = Quaternion.Euler(0, 0, baseAngle);

            var glow = PixelUITheme.CreatePixelPanel("GoldGlow", cardGo.transform, Color.clear, new Color(1f, 0.88f, 0.35f, 1f),
                Vector2.zero, Vector2.one, new Vector2(-3, -3), new Vector2(3, 3));
            glow.GetComponent<Image>().raycastTarget = false;
            glow.SetActive(selected);

            if (artwork != null)
            {
                var artGo = new GameObject("Art");
                artGo.transform.SetParent(cardGo.transform, false);
                var artRt = artGo.AddComponent<RectTransform>();
                artRt.anchorMin = new Vector2(0.06f, 0.20f);
                artRt.anchorMax = new Vector2(0.94f, 0.94f);
                artRt.offsetMin = artRt.offsetMax = Vector2.zero;
                var img = artGo.AddComponent<Image>();
                img.sprite = artwork;
                img.preserveAspect = true;
            }
            else
            {
                var body = PixelUITheme.CreatePixelText("Desc", cardGo.transform, $"<b>{title}</b>\n<size=9>{desc}</size>", 10f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
                body.rectTransform.anchorMin = new Vector2(0.05f, 0.18f);
                body.rectTransform.anchorMax = new Vector2(0.95f, 0.85f);
            }

            var initBadge = PixelUITheme.CreatePixelPanel("InitBadge", cardGo.transform, PixelUITheme.CrimsonBtn, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -27), new Vector2(38, -3));
            var initTxt = PixelUITheme.CreatePixelText("Init", initBadge.transform, $"<b>{initiative}</b>", 12f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);
            initTxt.rectTransform.offsetMin = new Vector2(2, 1);
            initTxt.rectTransform.offsetMax = new Vector2(-2, -1);
            initTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var nameTxt = PixelUITheme.CreatePixelText("Name", cardGo.transform, $"<b>{title}</b>", 9.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);
            nameTxt.rectTransform.anchorMin = new Vector2(0, 0);
            nameTxt.rectTransform.anchorMax = new Vector2(1, 0.22f);
            nameTxt.rectTransform.offsetMin = new Vector2(3, 2);
            nameTxt.rectTransform.offsetMax = new Vector2(-3, 0);

            var btn = cardGo.AddComponent<Button>();
            btn.onClick.AddListener(() => onClick?.Invoke());

            var slot = new CardSlot
            {
                Rt = rt,
                GlowFrame = glow,
                BasePos = basePos,
                BaseAngle = baseAngle,
                BaseSibling = idx,
                Selected = selected
            };
            _slots.Add(slot);

            var trigger = cardGo.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                slot.Hovered = true;
                slot.Rt.SetAsLastSibling();
                slot.GlowFrame.SetActive(true);
            });
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                slot.Hovered = false;
                if (!slot.Selected) slot.GlowFrame.SetActive(false);
                slot.Rt.SetSiblingIndex(Mathf.Min(slot.BaseSibling, _container.childCount - 1));
            });
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);
        }

        private void Update()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (s.Rt == null) continue;
                bool active = s.Hovered || s.Selected;
                Vector2 targetPos = s.BasePos + (active ? new Vector2(0f, 24f) : Vector2.zero);
                float targetAngle = active ? 0f : s.BaseAngle;
                s.Rt.anchoredPosition = Vector2.Lerp(s.Rt.anchoredPosition, targetPos, Time.deltaTime * 12f);
                s.Rt.localRotation = Quaternion.Lerp(s.Rt.localRotation, Quaternion.Euler(0, 0, targetAngle), Time.deltaTime * 12f);
            }
        }
    }
}
