using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Units;

namespace Dangal.UI
{
    /// <summary>
    /// Mid-left pixel-art Terrain & Selected Unit Inspector with colored pixel-art stat bars
    /// (HP, Attrition, Move, Range, Damage) inspired by Simple Pixel GUI #1.
    /// </summary>
    public class TerrainInspectorView : MonoBehaviour
    {
        private TextMeshProUGUI _headerText;
        private Image _iconImage;
        private TextMeshProUGUI _titleText;
        private GameObject _barsRoot;
        private PixelUITheme.PixelStatBar _hpBar;
        private PixelUITheme.PixelStatBar _attrBar;
        private PixelUITheme.PixelStatBar _moveBar;
        private PixelUITheme.PixelStatBar _rngBar;
        private PixelUITheme.PixelStatBar _dmgBar;
        private TextMeshProUGUI _statsText;
        public Transform ActionsContainer { get; private set; }

        public void Build(Transform canvasTransform)
        {
            var panel = PixelUITheme.CreatePixelPanel("TerrainInspectorView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -552), new Vector2(356, -210));

            var header = PixelUITheme.CreatePixelPanel("Header", panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -28), new Vector2(-2, -2));
            _headerText = PixelUITheme.CreatePixelText("HdrTxt", header.transform, "<b>TERRAIN INFO</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var iconFrame = PixelUITheme.CreatePixelPanel("IconFrame", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -112), new Vector2(90, -32));
            var iconGo = new GameObject("InspectImg");
            iconGo.transform.SetParent(iconFrame.transform, false);
            var irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3, 3);
            irt.offsetMax = new Vector2(-3, -3);
            _iconImage = iconGo.AddComponent<Image>();
            _iconImage.preserveAspect = true;

            _titleText = PixelUITheme.CreatePixelText("InspectTitle", panel.transform, "Select a Hex or Unit", 16f, PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _titleText.rectTransform.anchorMin = new Vector2(0, 1);
            _titleText.rectTransform.anchorMax = new Vector2(1, 1);
            _titleText.rectTransform.offsetMin = new Vector2(96, -106);
            _titleText.rectTransform.offsetMax = new Vector2(-8, -32);

            // Colored Pixel Stat Bars Container
            _barsRoot = new GameObject("StatBars");
            _barsRoot.transform.SetParent(panel.transform, false);
            var brt = _barsRoot.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 1);
            brt.anchorMax = new Vector2(1, 1);
            brt.offsetMin = new Vector2(10, -214);
            brt.offsetMax = new Vector2(-10, -114);
            var barVlg = _barsRoot.AddComponent<VerticalLayoutGroup>();
            barVlg.spacing = 3;
            barVlg.childControlWidth = true;
            barVlg.childControlHeight = true;
            barVlg.childForceExpandWidth = true;
            barVlg.childForceExpandHeight = true;

            _hpBar = PixelUITheme.CreatePixelStatBar("HpBar", _barsRoot.transform, "HP", new Color(0.24f, 0.78f, 0.30f));
            _attrBar = PixelUITheme.CreatePixelStatBar("AttrBar", _barsRoot.transform, "ATTR", new Color(0.90f, 0.30f, 0.18f));
            _moveBar = PixelUITheme.CreatePixelStatBar("MoveBar", _barsRoot.transform, "MOV", new Color(0.22f, 0.62f, 0.94f));
            _rngBar = PixelUITheme.CreatePixelStatBar("RngBar", _barsRoot.transform, "RNG", new Color(0.94f, 0.74f, 0.20f));
            _dmgBar = PixelUITheme.CreatePixelStatBar("DmgBar", _barsRoot.transform, "DMG", new Color(0.84f, 0.22f, 0.28f));
            _barsRoot.SetActive(false);

            _statsText = PixelUITheme.CreatePixelText("InspectStats", panel.transform,
                "Click any hex or unit token.\nWASD/Right-Drag: Pan | Scroll: Zoom", 13.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _statsText.rectTransform.anchorMin = new Vector2(0, 0);
            _statsText.rectTransform.anchorMax = new Vector2(1, 1);
            _statsText.rectTransform.offsetMin = new Vector2(10, 56);
            _statsText.rectTransform.offsetMax = new Vector2(-10, -218);

            var actGo = new GameObject("UnitActions");
            actContainerSetup(actGo, panel.transform);
        }

        private void actContainerSetup(GameObject actGo, Transform parent)
        {
            actGo.transform.SetParent(parent, false);
            var acrt = actGo.AddComponent<RectTransform>();
            acrt.anchorMin = new Vector2(0, 0);
            acrt.anchorMax = new Vector2(1, 0);
            acrt.offsetMin = new Vector2(8, 6);
            acrt.offsetMax = new Vector2(-8, 54);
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
                    _iconImage.sprite = DangalDataRegistry.GetTeamUnitSprite(d.Type, unit.Owner) ?? d.TokenSprite;
                    _iconImage.color = Color.white;
                }
                if (_titleText != null) _titleText.text = $"<b>{d.DisplayName}</b>\n<size=13>{unit.Owner} | {d.Class} ({unit.Coord})</size>";

                if (_barsRoot != null) _barsRoot.SetActive(true);
                float hpRatio = unit.EffectiveMaxHp > 0 ? unit.CurrentHp / (float)unit.EffectiveMaxHp : 0f;
                Color hpCol = hpRatio > 0.5f ? new Color(0.24f, 0.78f, 0.30f) : (hpRatio > 0.25f ? new Color(0.92f, 0.68f, 0.18f) : new Color(0.88f, 0.22f, 0.18f));
                _hpBar?.SetValue(unit.CurrentHp, unit.EffectiveMaxHp, hpCol);
                _attrBar?.SetValue(unit.AttritionTokens, 2, new Color(0.90f, 0.30f, 0.18f));
                _moveBar?.SetValue(d.Move, 4, new Color(0.22f, 0.62f, 0.94f), d.Move.ToString());
                _rngBar?.SetValue(d.Range, 4, new Color(0.94f, 0.74f, 0.20f), d.Range.ToString());
                _dmgBar?.SetValue(d.BaseDamage, 4, new Color(0.84f, 0.22f, 0.28f), d.BaseDamage.ToString());

                bool hasCover = tile != null && (tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Baryo || tile.HasTrench);
                string coverTxt = hasCover ? "-1 Ranged Cover" : "No Cover";
                if (_statsText != null)
                {
                    _statsText.rectTransform.offsetMax = new Vector2(-10, -218);
                    _statsText.text =
                        $"• Hex: <b>{tile?.Terrain}</b> ({coverTxt})\n" +
                        $"<size=12.5>{d.SpecialAbilityDescription}</size>{extraHint}";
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
                if (_titleText != null) _titleText.text = $"<b>{tile.Terrain}</b>\n<size=12>Hex {tile.Coord}</size>";
                if (_barsRoot != null) _barsRoot.SetActive(false);

                bool hasCover = tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Baryo || tile.HasTrench;
                if (_statsText != null)
                {
                    _statsText.rectTransform.offsetMax = new Vector2(-10, -118);
                    _statsText.text =
                        $"• Owner: <b>{tile.OwnerFaction}</b>\n" +
                        $"• Cover: <b>{(hasCover ? "-1 Ranged/Art" : "None")}</b>\n" +
                        $"• Trench: {tile.HasTrench}  |  Bridge: {tile.HasBridge}";
                }
            }
            else
            {
                if (_barsRoot != null) _barsRoot.SetActive(false);
                if (_statsText != null)
                {
                    _statsText.rectTransform.offsetMax = new Vector2(-10, -118);
                    _statsText.text = "Click any hex or unit token to inspect.\nWASD/Right-Drag: Pan | Scroll: Zoom";
                }
            }
        }

        public void ShowForecast(string header, string forecastFormula)
        {
            if (_titleText != null) _titleText.text = $"<b>{header}</b>";
            if (_statsText != null) _statsText.text = $"<color=#FFE070>{forecastFormula}</color>";
        }

        public void ShowRecruitDetails(UnitDefinition def, Faction owner)
        {
            if (def == null) return;
            if (_headerText != null) _headerText.text = "<b>TROOP DETAILS</b>";
            if (_iconImage != null)
            {
                _iconImage.sprite = DangalDataRegistry.GetTeamUnitSprite(def.Type, owner) ?? def.TokenSprite;
                _iconImage.color = Color.white;
            }
            if (_titleText != null)
                _titleText.text = $"<b>{def.DisplayName}</b>\n<size=12.5>{def.CpCost} CP | {def.Class}</size>";

            if (_barsRoot != null) _barsRoot.SetActive(true);
            _hpBar?.SetValue(def.MaxHp, def.MaxHp, new Color(0.24f, 0.78f, 0.30f));
            _attrBar?.SetValue(0, 2, new Color(0.90f, 0.30f, 0.18f));
            _moveBar?.SetValue(def.Move, 4, new Color(0.22f, 0.62f, 0.94f), def.Move.ToString());
            _rngBar?.SetValue(def.Range, 4, new Color(0.94f, 0.74f, 0.20f), def.Range.ToString());
            _dmgBar?.SetValue(def.BaseDamage, 4, new Color(0.84f, 0.22f, 0.28f), def.BaseDamage.ToString());

            if (_statsText != null)
            {
                _statsText.rectTransform.offsetMax = new Vector2(-10, -218);
                _statsText.text = $"<size=12.5>{def.SpecialAbilityDescription}</size>\n<color=#55EE77>Click a GREEN hex to deploy (right-click to cancel).</color>";
            }
        }

        public void ShowDiskarteDetails(Dangal.Cards.DiskarteCardDefinition card)
        {
            if (card == null) return;
            if (_headerText != null) _headerText.text = "<b>DISKARTE CARD DETAILS</b>";
            if (_iconImage != null)
            {
                _iconImage.sprite = card.ArtworkSprite;
                _iconImage.color = Color.white;
            }
            if (_titleText != null)
                _titleText.text = $"<b>{card.CardName}</b>\n<size=12.5>Init {card.Initiative} | {card.Category}</size>";
            if (_barsRoot != null) _barsRoot.SetActive(false);
            if (_statsText != null)
            {
                _statsText.rectTransform.offsetMax = new Vector2(-10, -118);
                _statsText.text = $"{card.EffectDescription}\n\n<color=#F5C451>Click USE THIS CARD below (or click the card again) to lock it in.</color>";
            }
        }

        public void ShowSignatureDetails(Dangal.Cards.CommanderDefinition cmd)
        {
            if (cmd == null) return;
            if (_headerText != null) _headerText.text = "<b>SIGNATURE CARD DETAILS</b>";
            if (_iconImage != null)
            {
                _iconImage.sprite = cmd.ArtworkSprite;
                _iconImage.color = Color.white;
            }
            if (_titleText != null)
                _titleText.text = $"<b>{cmd.SignatureCardName}</b>\n<size=12.5>Init {cmd.SignatureInitiative} | {cmd.CommanderName}</size>";
            if (_barsRoot != null) _barsRoot.SetActive(false);
            if (_statsText != null)
            {
                _statsText.rectTransform.offsetMax = new Vector2(-10, -118);
                _statsText.text = $"{cmd.SignatureDescription}\n\n<color=#F5C451>Click USE THIS CARD below (or click the card again) to lock it in.</color>";
            }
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
