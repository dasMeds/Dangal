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
    /// Renders Diskarte cards in a compact fanned arc on the left/center (clear of Discard & Command Dial)
    /// and a separate right-side framed Signature Card slot (grayed out when on cooldown/used).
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
                new Vector2(0, 0), new Vector2(1, 0), new Vector2(236, 6), new Vector2(-364, 214));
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
            Action<DiskarteCardDefinition, int> onSelectDiskarte,
            Action<CommanderDefinition> onSelectSignature,
            List<LockedCardSelection> stackedCards = null)
        {
            if (_container == null) return;
            foreach (Transform c in _container) Destroy(c.gameObject);
            _slots.Clear();

            int diskarteCount = hand?.Count ?? 0;
            if (hand != null)
            {
                for (int i = 0; i < diskarteCount; i++)
                {
                    var card = hand[i];
                    int capturedIdx = i;
                    bool selected = IsHandIndexSelected(capturedIdx, card, currentSelection, stackedCards);
                    CreateCardButton(capturedIdx, diskarteCount, card.CardName, card.Initiative, card.ArtworkSprite, card.EffectDescription, selected,
                        () => onSelectDiskarte?.Invoke(card, capturedIdx));
                }
            }

            if (signatureCmd != null)
            {
                bool sigSelected = (currentSelection != null && currentSelection.IsSignatureCard) ||
                                   (stackedCards != null && stackedCards.Exists(s => s != null && s.IsSignatureCard));
                CreateSignatureSlot(signatureCmd, signatureAvailable, sigSelected,
                    () => onSelectSignature?.Invoke(signatureCmd));
            }
        }

        private static bool IsHandIndexSelected(int idx, DiskarteCardDefinition card, LockedCardSelection currentSelection, List<LockedCardSelection> stackedCards)
        {
            if (currentSelection != null && !currentSelection.IsSignatureCard)
            {
                if (currentSelection.HandIndex >= 0 ? currentSelection.HandIndex == idx : currentSelection.DiskarteCard == card)
                    return true;
            }
            if (stackedCards != null)
            {
                for (int i = 0; i < stackedCards.Count; i++)
                {
                    var s = stackedCards[i];
                    if (s == null || s.IsSignatureCard) continue;
                    if (s.HandIndex >= 0 ? s.HandIndex == idx : s.DiskarteCard == card)
                        return true;
                }
            }
            return false;
        }

        private void CreateCardButton(int idx, int total, string title, int initiative, Sprite artwork, string desc, bool selected, Action onClick)
        {
            float t = total <= 1 ? 0f : (idx / (float)(total - 1)) * 2f - 1f;
            float spacing = total <= 1 ? 0f : Mathf.Min(108f, 520f / (total - 1));
            // Reserve 168px on the right for the dedicated Signature slot
            Vector2 basePos = new Vector2(-82f + t * spacing * (total - 1) * 0.5f, -Mathf.Abs(t) * 4f - 2f);
            float baseAngle = -t * 2.8f;

            var cardGo = PixelUITheme.CreatePixelPanel($"HandCard_{idx}", _container, PixelUITheme.PlaqueDark,
                selected ? PixelUITheme.GoldSoft : PixelUITheme.GoldTrim,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                basePos - new Vector2(60, 86), basePos + new Vector2(60, 86));

            var rt = cardGo.GetComponent<RectTransform>();
            rt.anchoredPosition = basePos;
            rt.localRotation = Quaternion.Euler(0, 0, baseAngle);

            var glow = PixelUITheme.CreatePixelPanel("GoldGlow", cardGo.transform, Color.clear, new Color(1f, 0.88f, 0.35f, 1f),
                Vector2.zero, Vector2.one, new Vector2(-3, -3), new Vector2(3, 3));
            glow.GetComponent<Image>().raycastTarget = false;
            glow.SetActive(selected);

            BuildCardVisuals(cardGo.transform, title, initiative, artwork, desc, enabled: true);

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

        private void CreateSignatureSlot(CommanderDefinition cmd, bool available, bool selected, Action onClick)
        {
            // Dedicated separated Signature box on the right side of the hand tray
            var outer = PixelUITheme.CreatePixelPanel("SignatureFrame", _container,
                available ? new Color(0.22f, 0.10f, 0.09f, 0.95f) : new Color(0.16f, 0.16f, 0.16f, 0.85f),
                available ? PixelUITheme.GoldSoft : new Color(0.45f, 0.45f, 0.45f, 1f),
                new Vector2(1, 0.5f), new Vector2(1, 0.5f),
                new Vector2(-152, -98), new Vector2(-8, 98));

            var hdr = PixelUITheme.CreatePixelText("SigHdr", outer.transform,
                available ? "<b>SIGNATURE</b>" : "<b>COOLDOWN</b>", 10f,
                available ? PixelUITheme.GoldSoft : new Color(0.68f, 0.68f, 0.68f), TextAlignmentOptions.Top);
            hdr.rectTransform.offsetMin = new Vector2(2, 0);
            hdr.rectTransform.offsetMax = new Vector2(-2, -2);

            var cardGo = PixelUITheme.CreatePixelPanel("SignatureCard", outer.transform,
                available ? PixelUITheme.PlaqueDark : new Color(0.20f, 0.20f, 0.20f, 0.90f),
                selected ? PixelUITheme.GoldSoft : (available ? PixelUITheme.GoldTrim : new Color(0.42f, 0.42f, 0.42f)),
                new Vector2(0.06f, 0.04f), new Vector2(0.94f, 0.89f), Vector2.zero, Vector2.zero);

            BuildCardVisuals(cardGo.transform, cmd.SignatureCardName, cmd.SignatureInitiative, cmd.ArtworkSprite, cmd.SignatureDescription, available);

            var btn = cardGo.AddComponent<Button>();
            btn.interactable = available;
            if (available)
                btn.onClick.AddListener(() => onClick?.Invoke());
        }

        private static void BuildCardVisuals(Transform parent, string title, int initiative, Sprite artwork, string desc, bool enabled)
        {
            if (artwork != null)
            {
                var artGo = new GameObject("Art");
                artGo.transform.SetParent(parent, false);
                var artRt = artGo.AddComponent<RectTransform>();
                artRt.anchorMin = new Vector2(0.06f, 0.20f);
                artRt.anchorMax = new Vector2(0.94f, 0.94f);
                artRt.offsetMin = artRt.offsetMax = Vector2.zero;
                var img = artGo.AddComponent<Image>();
                img.sprite = artwork;
                img.preserveAspect = true;
                img.color = enabled ? Color.white : new Color(0.38f, 0.38f, 0.38f, 0.72f);
            }
            else
            {
                var phTag = PixelUITheme.CreatePixelPanel("PlaceholderBanner", parent,
                    new Color(0.22f, 0.16f, 0.12f, 0.95f), PixelUITheme.GoldTrim,
                    new Vector2(0.08f, 0.62f), new Vector2(0.92f, 0.80f), Vector2.zero, Vector2.zero);
                PixelUITheme.CreatePixelText("PhTxt", phTag.transform, "<b>PLACEHOLDER</b>", 9.5f,
                    PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

                var body = PixelUITheme.CreatePixelText("Desc", parent, $"<size=8.5>{desc}</size>", 8.5f,
                    enabled ? PixelUITheme.TextLight : Color.gray, TextAlignmentOptions.Top);
                body.rectTransform.anchorMin = new Vector2(0.06f, 0.22f);
                body.rectTransform.anchorMax = new Vector2(0.94f, 0.60f);
                body.rectTransform.offsetMin = body.rectTransform.offsetMax = Vector2.zero;
            }

            var initBadge = PixelUITheme.CreatePixelPanel("InitBadge", parent,
                enabled ? PixelUITheme.CrimsonBtn : new Color(0.28f, 0.28f, 0.28f),
                enabled ? PixelUITheme.GoldTrim : Color.gray,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(3, -27), new Vector2(38, -3));
            var initTxt = PixelUITheme.CreatePixelText("Init", initBadge.transform, $"<b>{initiative}</b>", 12f,
                enabled ? PixelUITheme.GoldSoft : Color.gray, TextAlignmentOptions.Center);
            initTxt.rectTransform.offsetMin = new Vector2(2, 1);
            initTxt.rectTransform.offsetMax = new Vector2(-2, -1);
            initTxt.textWrappingMode = TextWrappingModes.NoWrap;

            var nameTxt = PixelUITheme.CreatePixelText("Name", parent, $"<b>{title}</b>", 9.5f,
                enabled ? PixelUITheme.GoldSoft : Color.gray, TextAlignmentOptions.Center);
            nameTxt.rectTransform.anchorMin = new Vector2(0, 0);
            nameTxt.rectTransform.anchorMax = new Vector2(1, 0.22f);
            nameTxt.rectTransform.offsetMin = new Vector2(3, 2);
            nameTxt.rectTransform.offsetMax = new Vector2(-3, 0);
        }

        private void Update()
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                var s = _slots[i];
                if (s.Rt == null) continue;
                bool active = s.Hovered || s.Selected;
                Vector2 targetPos = s.BasePos + (active ? new Vector2(0f, 22f) : Vector2.zero);
                float targetAngle = active ? 0f : s.BaseAngle;
                s.Rt.anchoredPosition = Vector2.Lerp(s.Rt.anchoredPosition, targetPos, Time.deltaTime * 12f);
                s.Rt.localRotation = Quaternion.Lerp(s.Rt.localRotation, Quaternion.Euler(0, 0, targetAngle), Time.deltaTime * 12f);
            }
        }
    }
}
