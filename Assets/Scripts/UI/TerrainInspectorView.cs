using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;

namespace Dangal.UI
{
    /// <summary>
    /// Mid-left pixel-art Terrain & Selected Unit Inspector matching reference_ui_mockup.png.
    /// Shows hex coordinates, terrain type, owner, defense/cover, fortifications, and selected unit stats/actions.
    /// </summary>
    public class TerrainInspectorView : MonoBehaviour
    {
        private TextMeshProUGUI _headerText;
        private Image _iconImage;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _statsText;
        public Transform ActionsContainer { get; private set; }

        public void Build(Transform canvasTransform)
        {
            var panel = PixelUITheme.CreatePixelPanel("TerrainInspectorView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -490), new Vector2(356, -210));

            var header = PixelUITheme.CreatePixelPanel("Header", panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -28), new Vector2(-2, -2));
            _headerText = PixelUITheme.CreatePixelText("HdrTxt", header.transform, "<b>TERRAIN INFO</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var iconFrame = PixelUITheme.CreatePixelPanel("IconFrame", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -116), new Vector2(92, -32));
            var iconGo = new GameObject("InspectImg");
            iconGo.transform.SetParent(iconFrame.transform, false);
            var irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3, 3);
            irt.offsetMax = new Vector2(-3, -3);
            _iconImage = iconGo.AddComponent<Image>();
            _iconImage.preserveAspect = true;

            _titleText = PixelUITheme.CreatePixelText("InspectTitle", panel.transform, "Select a Hex or Unit", 16.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _titleText.rectTransform.anchorMin = new Vector2(0, 1);
            _titleText.rectTransform.anchorMax = new Vector2(1, 1);
            _titleText.rectTransform.offsetMin = new Vector2(98, -108);
            _titleText.rectTransform.offsetMax = new Vector2(-8, -32);

            _statsText = PixelUITheme.CreatePixelText("InspectStats", panel.transform,
                "Click any hex or unit token.\nWASD/Right-Drag: Pan | Scroll: Zoom", 14.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _statsText.rectTransform.anchorMin = new Vector2(0, 0);
            _statsText.rectTransform.anchorMax = new Vector2(1, 1);
            _statsText.rectTransform.offsetMin = new Vector2(10, 62);
            _statsText.rectTransform.offsetMax = new Vector2(-10, -118);

            var actGo = new GameObject("UnitActions");
            actGo.transform.SetParent(panel.transform, false);
            var acrt = actGo.AddComponent<RectTransform>();
            acrt.anchorMin = new Vector2(0, 0);
            acrt.anchorMax = new Vector2(1, 0);
            acrt.offsetMin = new Vector2(8, 6);
            acrt.offsetMax = new Vector2(-8, 58);
            var vlg = actGo.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 3;
            ActionsContainer = actGo.transform;
        }

        public void ShowSelection(HexTile tile, UnitInstance unit, string extraHint = "")
        {
            if (unit != null)
            {
                var d = unit.Definition;
                if (_headerText != null) _headerText.text = "<b>UNIT & TERRAIN INFO</b>";
                if (_iconImage != null)
                {
                    _iconImage.sprite = d.TokenSprite;
                    _iconImage.color = Color.white;
                }
                if (_titleText != null) _titleText.text = $"<b>{d.DisplayName}</b>\n<size=13>{unit.Owner} | {d.Class} ({unit.Coord})</size>";

                bool hasCover = tile != null && (tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Baryo || tile.HasTrench);
                string coverTxt = hasCover ? "-1 Ranged Cover" : "No Cover";
                if (_statsText != null)
                {
                    _statsText.text =
                        $"• HP: <b>{unit.CurrentHp}/{unit.EffectiveMaxHp}</b>  Attr: <b>{unit.AttritionTokens}</b>\n" +
                        $"• Move: <b>{d.Move}</b>  Rng: <b>{d.Range}</b>  DMG: <b>{d.BaseDamage}</b>\n" +
                        $"• Hex: <b>{tile?.Terrain}</b> ({coverTxt})\n" +
                        $"<size=13>{d.SpecialAbilityDescription}</size>{extraHint}";
                }
            }
            else if (tile != null)
            {
                if (_headerText != null) _headerText.text = "<b>TERRAIN INFO</b>";
                if (_iconImage != null)
                {
                    _iconImage.sprite = DangalDataRegistry.CircleTokenSprite;
                    _iconImage.color = GetTerrainSwatch(tile.Terrain);
                }
                if (_titleText != null) _titleText.text = $"<b>{tile.Terrain}</b>\n<size=10>Hex {tile.Coord}</size>";
                bool hasCover = tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Baryo || tile.HasTrench;
                if (_statsText != null)
                {
                    _statsText.text =
                        $"• Owner: <b>{tile.OwnerFaction}</b>\n" +
                        $"• Cover: <b>{(hasCover ? "-1 Ranged/Art" : "None")}</b>\n" +
                        $"• Trench: {tile.HasTrench}  |  Bridge: {tile.HasBridge}";
                }
            }
        }

        public void ShowForecast(string header, string forecastFormula)
        {
            if (_titleText != null) _titleText.text = $"<b>{header}</b>";
            if (_statsText != null) _statsText.text = $"<color=#FFE070>{forecastFormula}</color>";
        }

        private static Color GetTerrainSwatch(TerrainType t) => t switch
        {
            TerrainType.Kapatagan => new Color(0.45f, 0.62f, 0.30f),
            TerrainType.Burol => new Color(0.62f, 0.52f, 0.36f),
            TerrainType.Ilog => new Color(0.22f, 0.52f, 0.78f),
            TerrainType.Kasukalan => new Color(0.18f, 0.42f, 0.20f),
            TerrainType.Baryo => new Color(0.76f, 0.64f, 0.42f),
            _ => new Color(0.36f, 0.30f, 0.28f)
        };
    }
}
