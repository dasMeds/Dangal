using System.Collections.Generic;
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
        private static readonly Dictionary<TerrainType, Sprite> _terrainIcons = new Dictionary<TerrainType, Sprite>();

        public void Build(Transform canvasTransform)
        {
            var panel = PixelUITheme.CreatePixelPanel("TerrainInspectorView", canvasTransform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -578), new Vector2(356, -236));

            var header = PixelUITheme.CreatePixelPanel("Header", panel.transform, PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -28), new Vector2(-2, -2));
            _headerText = PixelUITheme.CreatePixelText("HdrTxt", header.transform, "<b>TERRAIN INFO</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var iconFrame = PixelUITheme.CreatePixelPanel("IconFrame", panel.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -128), new Vector2(104, -32));
            var iconGo = new GameObject("InspectImg");
            iconGo.transform.SetParent(iconFrame.transform, false);
            var irt = iconGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(3, 3);
            irt.offsetMax = new Vector2(-3, -3);
            _iconImage = iconGo.AddComponent<Image>();
            _iconImage.preserveAspect = true;
            _iconImage.enabled = false;

            _titleText = PixelUITheme.CreatePixelText("InspectTitle", panel.transform, "Select a Hex or Unit", 17f, PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _titleText.rectTransform.anchorMin = new Vector2(0, 1);
            _titleText.rectTransform.anchorMax = new Vector2(1, 1);
            _titleText.rectTransform.offsetMin = new Vector2(112, -122);
            _titleText.rectTransform.offsetMax = new Vector2(-8, -32);

            // Colored Pixel Stat Bars Container
            _barsRoot = new GameObject("StatBars");
            _barsRoot.transform.SetParent(panel.transform, false);
            var brt = _barsRoot.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0, 1);
            brt.anchorMax = new Vector2(1, 1);
            brt.offsetMin = new Vector2(10, -230);
            brt.offsetMax = new Vector2(-10, -130);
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
                    _iconImage.enabled = _iconImage.sprite != null;
                    _iconImage.color = Color.white;
                }
                if (_titleText != null)
                {
                    string fCol = unit.Owner == Faction.Player1 ? "#FF7A70" : "#6CB6FF";
                    _titleText.text = $"<color=#FFD766><b>{d.DisplayName}</b></color>\n" +
                                      $"<size=13.5><color={fCol}><b>{unit.Owner}</b></color> • <color=#E8DEC8>{d.Class}</color></size>\n" +
                                      $"<size=12.5><color=#9FD4A8>Cost: {d.CpCost} CP</color> | Hex {unit.Coord}</size>";
                }

                if (_barsRoot != null) _barsRoot.SetActive(true);
                float hpRatio = unit.EffectiveMaxHp > 0 ? unit.CurrentHp / (float)unit.EffectiveMaxHp : 0f;
                Color hpCol = hpRatio > 0.5f ? new Color(0.24f, 0.78f, 0.30f) : (hpRatio > 0.25f ? new Color(0.92f, 0.68f, 0.18f) : new Color(0.88f, 0.22f, 0.18f));
                _hpBar?.SetValue(unit.CurrentHp, unit.EffectiveMaxHp, hpCol);
                _attrBar?.SetValue(unit.AttritionTokens, 2, new Color(0.90f, 0.30f, 0.18f));
                _moveBar?.SetValue(d.Move, 4, new Color(0.22f, 0.62f, 0.94f), d.Move.ToString());
                _rngBar?.SetValue(d.Range, 4, new Color(0.94f, 0.74f, 0.20f), d.Range.ToString());
                _dmgBar?.SetValue(d.BaseDamage, 4, new Color(0.84f, 0.22f, 0.28f), d.BaseDamage.ToString());

                bool hasCover = tile != null && (tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Baryo || tile.HasTrench);
                string coverTxt = hasCover ? "<color=#62E28A><b>-1 Ranged Cover</b></color>" : "<color=#B8B0A0>No Cover</color>";
                if (_statsText != null)
                {
                    _statsText.rectTransform.offsetMax = new Vector2(-10, -234);
                    _statsText.text =
                        $"• Hex: <color=#FFD766><b>{tile?.Terrain}</b></color> ({coverTxt})\n" +
                        $"• Trait: <color=#F4ECD8><size=13>{d.SpecialAbilityDescription}</size></color>{extraHint}";
                }
            }
            else if (tile != null)
            {
                if (_headerText != null) _headerText.text = "<b>TERRAIN INFO</b>";
                if (_iconImage != null)
                {
                    _iconImage.sprite = GetTerrainIconSprite(tile.Terrain);
                    _iconImage.enabled = _iconImage.sprite != null;
                    _iconImage.color = Color.white;
                }
                if (_titleText != null)
                {
                    string ownerCol = tile.OwnerFaction == Faction.Player1 ? "#FF7A70" : (tile.OwnerFaction == Faction.Player2 ? "#6CB6FF" : "#C8C2B4");
                    _titleText.text = $"<color=#FFD766><b>{tile.Terrain}</b></color>\n" +
                                      $"<size=13>Hex {tile.Coord}</size>\n" +
                                      $"<size=12.5>Owner: <color={ownerCol}><b>{tile.OwnerFaction}</b></color></size>";
                }
                if (_barsRoot != null) _barsRoot.SetActive(false);

                bool hasCover = tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Baryo || tile.HasTrench;
                int moveCost = tile.Terrain == TerrainType.Burol || tile.Terrain == TerrainType.Kasukalan || tile.Terrain == TerrainType.Ilog ? 2 : 1;
                string moveCol = moveCost > 1 ? "#FFAA55" : "#62E28A";
                if (_statsText != null)
                {
                    _statsText.rectTransform.offsetMax = new Vector2(-10, -132);
                    _statsText.text =
                        $"• Move Cost: <color={moveCol}><b>{moveCost} MOV</b></color>\n" +
                        $"• Cover: {(hasCover ? "<color=#62E28A><b>-1 Ranged / Art</b></color>" : "<color=#B8B0A0>None</color>")}\n" +
                        $"• Trench: <b>{(tile.HasTrench ? "<color=#FFD766>Yes</color>" : "No")}</b>  |  Bridge: <b>{(tile.HasBridge ? "<color=#7AD0FF>Yes</color>" : "No")}</b>";
                }
            }
            else
            {
                if (_iconImage != null) { _iconImage.sprite = null; _iconImage.enabled = false; }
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
                _iconImage.enabled = _iconImage.sprite != null;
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
                _statsText.rectTransform.offsetMin = new Vector2(10, 8);
                _statsText.rectTransform.offsetMax = new Vector2(-10, -234);
                _statsText.text = $"<size=12>{def.SpecialAbilityDescription}</size>\n<color=#55EE77><size=11.5>Click a GREEN hex to deploy (right-click to cancel).</size></color>";
            }
        }

        public void ShowDiskarteDetails(Dangal.Cards.DiskarteCardDefinition card)
        {
            if (card == null) return;
            if (_headerText != null) _headerText.text = "<b>DISKARTE CARD DETAILS</b>";
            if (_iconImage != null)
            {
                _iconImage.sprite = card.ArtworkSprite;
                _iconImage.enabled = _iconImage.sprite != null;
                _iconImage.color = Color.white;
            }
            if (_titleText != null)
                _titleText.text = $"<b>{card.CardName}</b>\n<size=12.5>Init {card.Initiative} | {card.Category}</size>";
            if (_barsRoot != null) _barsRoot.SetActive(false);
            if (_statsText != null)
            {
                _statsText.rectTransform.offsetMax = new Vector2(-10, -134);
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
                _statsText.rectTransform.offsetMax = new Vector2(-10, -134);
                _statsText.text = $"{cmd.SignatureDescription}\n\n<color=#F5C451>Click USE THIS CARD below (or click the card again) to lock it in.</color>";
            }
        }

        public static Sprite GetTerrainIconSprite(TerrainType t)
        {
            if (_terrainIcons.TryGetValue(t, out var cached) && cached != null)
                return cached;

            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int y = 0; y < sz; y++)
            {
                float fy = y / (float)(sz - 1);
                for (int x = 0; x < sz; x++)
                {
                    float fx = x / (float)(sz - 1);
                    float n = Mathf.PerlinNoise(fx * 5f + (int)t * 3.1f, fy * 5f + 1.7f);
                    float nFine = Mathf.PerlinNoise(fx * 14f + 2.3f, fy * 14f + 4.1f);

                    // Painterly warm vintage sky gradient
                    Color skyTop = t switch
                    {
                        TerrainType.Wasteland => new Color(0.24f, 0.16f, 0.15f),
                        TerrainType.Kasukalan => new Color(0.20f, 0.36f, 0.30f),
                        TerrainType.Ilog => new Color(0.24f, 0.56f, 0.80f),
                        TerrainType.Baryo => new Color(0.36f, 0.54f, 0.76f),
                        _ => new Color(0.30f, 0.60f, 0.84f)
                    };
                    Color skyBot = t switch
                    {
                        TerrainType.Wasteland => new Color(0.48f, 0.26f, 0.18f),
                        TerrainType.Baryo => new Color(0.92f, 0.74f, 0.48f),
                        _ => new Color(0.76f, 0.88f, 0.92f)
                    };
                    Color c = Color.Lerp(skyBot, skyTop, Mathf.Clamp01((fy - 0.35f) / 0.65f));

                    switch (t)
                    {
                        case TerrainType.Kapatagan:
                        {
                            // Distant Sierra Madre ridge
                            float ridge = 0.48f + Mathf.Sin(fx * 4.5f) * 0.06f + n * 0.05f;
                            if (fy < ridge) c = new Color(0.28f, 0.44f, 0.36f);
                            // Sunlit terraced rice valley
                            float ground = 0.42f + Mathf.Sin(fx * 3.2f) * 0.03f;
                            if (fy < ground)
                            {
                                float stripe = Mathf.Sin((fy * 18f + fx * 3f)) * 0.08f;
                                c = new Color(0.28f + n * 0.14f + stripe, 0.50f + nFine * 0.14f + stripe, 0.18f + n * 0.06f);
                            }
                            break;
                        }
                        case TerrainType.Burol:
                        {
                            // Layered grassy highland peaks with rocky cliff facets
                            float backHill = 0.60f + Mathf.Sin(fx * 5.2f + 0.8f) * 0.12f;
                            if (fy < backHill) c = new Color(0.32f, 0.42f, 0.28f);
                            float frontHill = 0.48f + Mathf.Sin(fx * 4.0f - 0.6f) * 0.14f + n * 0.04f;
                            if (fy < frontHill)
                            {
                                bool sunlit = fx < 0.55f && fy > frontHill - 0.12f;
                                c = sunlit
                                    ? new Color(0.46f + nFine * 0.10f, 0.58f + n * 0.08f, 0.26f)
                                    : new Color(0.34f + n * 0.10f, 0.36f + nFine * 0.08f, 0.24f);
                                if (fy < 0.20f) c = new Color(0.42f + nFine * 0.12f, 0.38f + nFine * 0.10f, 0.32f);
                            }
                            break;
                        }
                        case TerrainType.Ilog:
                        {
                            // Lush green riverbanks framing a winding turquoise river
                            if (fy < 0.56f)
                            {
                                float riverCenter = 0.50f + Mathf.Sin(fy * 6.5f) * 0.16f;
                                float riverHalfW = Mathf.Lerp(0.34f, 0.12f, fy / 0.56f);
                                float dist = Mathf.Abs(fx - riverCenter);
                                if (dist < riverHalfW)
                                {
                                    float shimmer = Mathf.Pow(Mathf.Sin((fx * 18f + fy * 28f + n * 4f)) * 0.5f + 0.5f, 3f);
                                    c = Color.Lerp(new Color(0.10f, 0.44f, 0.68f), new Color(0.48f, 0.84f, 0.94f), shimmer * 0.65f + (1f - dist / riverHalfW) * 0.25f);
                                }
                                else if (dist < riverHalfW + 0.05f)
                                {
                                    c = new Color(0.56f + n * 0.1f, 0.48f + n * 0.08f, 0.34f); // Sandy bank
                                }
                                else
                                {
                                    c = new Color(0.22f + n * 0.12f, 0.46f + nFine * 0.14f, 0.20f); // Lush riverbank
                                }
                            }
                            break;
                        }
                        case TerrainType.Kasukalan:
                        {
                            // Layered emerald jungle canopy silhouettes
                            float backCanopy = 0.72f + Mathf.Sin(fx * 9f) * 0.10f + n * 0.08f;
                            if (fy < backCanopy) c = new Color(0.10f, 0.28f + n * 0.10f, 0.14f);
                            float midCanopy = 0.54f + Mathf.Cos(fx * 11f + 1.2f) * 0.11f + nFine * 0.08f;
                            if (fy < midCanopy) c = new Color(0.14f + n * 0.08f, 0.38f + nFine * 0.14f, 0.16f);
                            if (fy < 0.20f) c = new Color(0.12f, 0.22f + n * 0.08f, 0.10f);
                            break;
                        }
                        case TerrainType.Baryo:
                        {
                            // Warm sunset village: Bahay Kubo silhouette + thatched roof + glowing window + courtyard
                            if (fy < 0.32f) c = new Color(0.58f + n * 0.10f, 0.44f + nFine * 0.08f, 0.28f);
                            // Stilts & bamboo hut walls
                            if (fx >= 0.24f && fx <= 0.68f && fy >= 0.26f && fy <= 0.48f)
                                c = new Color(0.66f + nFine * 0.08f, 0.50f + nFine * 0.06f, 0.30f);
                            // Warm glowing lantern window
                            if (fx >= 0.40f && fx <= 0.52f && fy >= 0.34f && fy <= 0.43f)
                                c = new Color(0.98f, 0.80f, 0.32f);
                            // Pitched nipa roof
                            if (fy >= 0.48f && fy <= 0.72f)
                            {
                                float halfRoof = (0.72f - fy) * 1.15f;
                                if (Mathf.Abs(fx - 0.46f) <= halfRoof)
                                    c = new Color(0.42f + nFine * 0.08f, 0.25f + n * 0.06f, 0.13f);
                            }
                            // Flagpole & crimson banner
                            if (Mathf.Abs(fx - 0.80f) < 0.02f && fy >= 0.28f && fy <= 0.78f) c = new Color(0.26f, 0.18f, 0.12f);
                            if (fx >= 0.81f && fx <= 0.94f && fy >= 0.65f && fy <= 0.76f) c = new Color(0.82f, 0.18f, 0.18f);
                            break;
                        }
                        case TerrainType.Wasteland:
                        {
                            if (fy < 0.48f + n * 0.08f)
                            {
                                bool ember = nFine > 0.78f && fy < 0.35f;
                                c = ember ? new Color(0.92f, 0.40f, 0.12f) : new Color(0.22f + n * 0.10f, 0.18f + n * 0.08f, 0.17f);
                            }
                            break;
                        }
                    }

                    // Subtle dark vignette frame edge
                    if (x == 0 || y == 0 || x == sz - 1 || y == sz - 1)
                        c = new Color(0.14f, 0.11f, 0.08f, 1f);
                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
            _terrainIcons[t] = sp;
            return sp;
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
