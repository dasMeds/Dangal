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
    /// Enlarged bottom Recruitment Bar displaying all 9 unit types with larger team-colored icons,
    /// crisp CP/HP/M/R/D stats, and click-to-inspect + deploy arming.
    /// </summary>
    public class RecruitmentBarView : MonoBehaviour
    {
        private GameObject _barObj;
        private Transform _container;

        public void Build(Transform canvasTransform)
        {
            _barObj = PixelUITheme.CreatePixelPanel("RecruitmentBarView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.14f, 0), new Vector2(0.99f, 0), new Vector2(0, 6), new Vector2(0, 108));

            var hlg = _barObj.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 5;
            hlg.padding = new RectOffset(6, 6, 6, 6);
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
                bool hasCp = currentCp >= def.CpCost;
                bool affordable = hasCp && !atCap;
                bool isSelected = pendingSelected == def;

                Color fill = isSelected
                    ? new Color(0.55f, 0.40f, 0.14f, 1f)
                    : (affordable ? PixelUITheme.PlaqueDark : new Color(0.14f, 0.12f, 0.12f, 0.72f));

                string costStr = affordable ? $"<color=#F5C451><b>{def.CpCost} CP</b></color>"
                    : (hasCp && atCap ? $"<color=#FFAA55><b>{def.CpCost} CP (CAP {currentTroops}/{currentCap})</b></color>"
                    : $"<color=#FF7070><b>{def.CpCost} CP</b></color>");
                string label = $"<b>{def.DisplayName}</b>\n{costStr}\n<size=10>HP:{def.MaxHp} M:{def.Move} R:{def.Range} D:{def.BaseDamage}</size>";
                var btn = PixelUITheme.CreatePixelButton($"Recruit_{def.Type}", _container, label, fill, 11.5f);
                // Keep clickable even if unaffordable/at cap so players can inspect troop details!
                btn.interactable = true;

                var txt = btn.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                {
                    txt.alignment = TextAlignmentOptions.Left;
                    txt.rectTransform.offsetMin = new Vector2(52, 4);
                    txt.rectTransform.offsetMax = new Vector2(-4, -4);
                }

                var sprite = DangalDataRegistry.GetTeamUnitSprite(def.Type, activeFaction) ?? def.TokenSprite;
                if (sprite != null)
                {
                    var iconGo = new GameObject("Icon");
                    iconGo.transform.SetParent(btn.transform, false);
                    var irt = iconGo.AddComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0, 0.12f);
                    irt.anchorMax = new Vector2(0, 0.88f);
                    irt.offsetMin = new Vector2(5, 0);
                    irt.offsetMax = new Vector2(49, 0);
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
