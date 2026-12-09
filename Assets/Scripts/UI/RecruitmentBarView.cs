using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Units;

namespace Dangal.UI
{
    /// <summary>
    /// Compact bottom illustrated pixel-art Recruitment Bar displaying all 9 unit types with
    /// team-colored Red/Blue sprites, icon stats (♥HP ⚡M ◎R ⚔D), and cap/CP disable reasons.
    /// </summary>
    public class RecruitmentBarView : MonoBehaviour
    {
        private GameObject _barObj;
        private Transform _container;

        public void Build(Transform canvasTransform)
        {
            _barObj = PixelUITheme.CreatePixelPanel("RecruitmentBarView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.16f, 0), new Vector2(0.99f, 0), new Vector2(0, 6), new Vector2(0, 74));

            var hlg = _barObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 4;
            hlg.padding = new RectOffset(6, 6, 4, 4);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            _container = _barObj.transform;
        }

        public void SetVisible(bool visible)
        {
            if (_barObj != null) _barObj.SetActive(visible);
        }

        public void Refresh(List<UnitDefinition> units, int currentCp, UnitDefinition pendingSelected, Action<UnitDefinition> onClick,
            Faction activeFaction = Faction.Player1, int currentTroops = 0, int currentCap = 8)
        {
            if (_container == null) return;
            foreach (Transform c in _container) Destroy(c.gameObject);

            bool atCap = currentTroops >= currentCap;
            foreach (var def in units)
            {
                bool affordable = currentCp >= def.CpCost && !atCap;
                bool isSelected = pendingSelected == def;

                Color fill = isSelected
                    ? new Color(0.55f, 0.40f, 0.14f, 1f)
                    : (affordable ? PixelUITheme.PlaqueDark : new Color(0.14f, 0.12f, 0.12f, 0.65f));

                string reason = atCap ? $"<color=#FF7070>Cap {currentTroops}/{currentCap}</color>"
                              : (currentCp < def.CpCost ? $"<color=#FF7070>Need {def.CpCost} CP</color>" : $"{def.CpCost} CP");

                string label = $"<b>{def.DisplayName}</b>\n<size=9>{reason} | ♥{def.MaxHp} ⚡{def.Move} ◎{def.Range} ⚔{def.BaseDamage}</size>";
                var btn = PixelUITheme.CreatePixelButton($"Recruit_{def.Type}", _container, label, fill, 10f);
                btn.interactable = affordable;

                var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    txt.alignment = TextAlignmentOptions.Left;
                    txt.rectTransform.offsetMin = new Vector2(36, 2);
                    txt.rectTransform.offsetMax = new Vector2(-4, -2);
                }

                var sprite = DangalDataRegistry.GetTeamUnitSprite(def.Type, activeFaction) ?? def.TokenSprite;
                if (sprite != null)
                {
                    var iconGo = new GameObject("Icon");
                    iconGo.transform.SetParent(btn.transform, false);
                    var irt = iconGo.AddComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0, 0.14f);
                    irt.anchorMax = new Vector2(0, 0.86f);
                    irt.offsetMin = new Vector2(4, 0);
                    irt.offsetMax = new Vector2(34, 0);
                    var img = iconGo.AddComponent<Image>();
                    img.sprite = sprite;
                    img.preserveAspect = true;
                }

                var captured = def;
                btn.onClick.AddListener(() => onClick?.Invoke(captured));
            }
        }
    }
}
