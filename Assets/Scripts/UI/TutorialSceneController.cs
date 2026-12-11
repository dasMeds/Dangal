using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;

namespace Dangal.UI
{
    /// <summary>
    /// Visual Field Manual & Integrated Tutorial with live 3D rotating diorama background
    /// and illustrated reference cards for every Troop, Diskarte Card, Commander, Weather, and Terrain.
    /// </summary>
    public class TutorialSceneController : MonoBehaviour
    {
        private Transform _camRig;
        private TextMeshProUGUI _headerTitle;
        private Transform _contentRoot;
        private ScrollRect _scrollRect;
        private readonly Button[] _tabButtons = new Button[6];
        private int _activeTab;
        private bool _isOverlay;
        private Action _onCloseOverlay;

        public static GameObject CreateFieldManualOverlay(Transform canvasRoot, Action onClose)
        {
            var host = new GameObject("InGameFieldManualOverlay");
            host.transform.SetParent(canvasRoot, false);
            var rt = host.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            host.AddComponent<Image>().color = new Color(0.02f, 0.03f, 0.04f, 0.50f);

            var ctrl = host.AddComponent<TutorialSceneController>();
            ctrl._isOverlay = true;
            ctrl._onCloseOverlay = onClose;
            ctrl.BuildManualPanel(host.transform, isOverlay: true);
            ctrl.SelectTab(0);
            return host;
        }

        private static readonly string[] TabNames =
        {
            "OVERVIEW & CP",
            "TROOPS (10)",
            "DISKARTE (24)",
            "COMMANDERS (4)",
            "WEATHER & TERRAIN",
            "GUIDED TUTORIAL"
        };

        private void Start()
        {
            if (_isOverlay) return;
            DangalDataRegistry.EnsureInitialized();

            // Ensure scene has warm directional light so the 3D diorama is clearly visible
            var light = FindAnyObjectByType<Light>();
            if (light == null)
            {
                var lGo = new GameObject("DioramaSun");
                light = lGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1.0f, 0.94f, 0.84f);
                light.intensity = 1.4f;
                lGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.60f);

            // Live 3D Rotating Diorama Background (matching MainMenu & CommanderSelection)
            var gridGo = new GameObject("FieldManualDioramaGrid");
            var grid = gridGo.AddComponent<GridManager>();
            grid.GenerateMap(MapMode.Skirmish37, 1898);

            var camGo = new GameObject("FieldManualCameraRig");
            _camRig = camGo.transform;
            _camRig.rotation = Quaternion.Euler(32f, 35f, 0f);
            var cam = UnityEngine.Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<UnityEngine.Camera>();
                cam.tag = "MainCamera";
                cam.gameObject.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(_camRig, false);
            cam.transform.localPosition = new Vector3(0, 0, -14f);
            cam.transform.localRotation = Quaternion.identity;
            cam.orthographic = true;
            cam.orthographicSize = 4.9f;

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.85f, 0.56f, 0.36f);
            RenderSettings.fogDensity = 0.015f;

            BuildUI();
            SelectTab(0);
        }

        private void Update()
        {
            if (_camRig != null)
                _camRig.Rotate(Vector3.up, 3.5f * Time.deltaTime, Space.World);
        }

        private void BuildUI()
        {
            var cGo = new GameObject("FieldManualCanvas");
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            cGo.AddComponent<GraphicRaycaster>();

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // Translucent glass panel so the live 3D rotating island remains clearly visible
            BuildManualPanel(canvas.transform, isOverlay: false);
        }

        private void BuildManualPanel(Transform parentTransform, bool isOverlay)
        {
            var panel = PixelUITheme.CreatePixelPanel(
                "FieldManualPanel", parentTransform,
                new Color(0.06f, 0.08f, 0.11f, isOverlay ? 0.84f : 0.54f), PixelUITheme.GoldTrim,
                new Vector2(0.08f, 0.06f), new Vector2(0.92f, 0.94f),
                Vector2.zero, Vector2.zero);

            // Header
            var header = PixelUITheme.CreatePixelPanel(
                "Header", panel.transform,
                new Color(0.12f, 0.15f, 0.20f, 0.88f), PixelUITheme.GoldTrim,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -54f), new Vector2(-12f, -10f));

            _headerTitle = PixelUITheme.CreatePixelText("HeaderTitle", header.transform,
                "<b>FIELD MANUAL & INTEGRATED TUTORIAL</b>", 18f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            _headerTitle.rectTransform.offsetMin = new Vector2(16f, 2f);

            // Tab Bar
            var tabBar = new GameObject("TabBar");
            tabBar.transform.SetParent(panel.transform, false);
            var tbRt = tabBar.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.offsetMin = new Vector2(12f, -98f);
            tbRt.offsetMax = new Vector2(-12f, -60f);
            var tbHlg = tabBar.AddComponent<HorizontalLayoutGroup>();
            tbHlg.spacing = 6f;
            tbHlg.childControlWidth = true;
            tbHlg.childControlHeight = true;
            tbHlg.childForceExpandWidth = true;
            tbHlg.childForceExpandHeight = true;

            for (int i = 0; i < TabNames.Length; i++)
            {
                int idx = i;
                var btn = PixelUITheme.CreatePixelButton($"Tab_{i}", tabBar.transform, TabNames[i], PixelUITheme.PlaqueDark, 13f);
                btn.onClick.AddListener(() => SelectTab(idx));
                _tabButtons[i] = btn;
            }

            // Scrollable Body (see-through container holding clean high-contrast cards)
            var bodyFrame = PixelUITheme.CreatePixelPanel(
                "BodyFrame", panel.transform,
                new Color(0.05f, 0.07f, 0.09f, 0.36f), PixelUITheme.GoldTrim,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(12f, 68f), new Vector2(-12f, -106f));

            var scrollGo = new GameObject("Scroll");
            scrollGo.transform.SetParent(bodyFrame.transform, false);
            var sRt = scrollGo.AddComponent<RectTransform>();
            sRt.anchorMin = Vector2.zero;
            sRt.anchorMax = Vector2.one;
            sRt.offsetMin = new Vector2(12f, 10f);
            sRt.offsetMax = new Vector2(-12f, -10f);
            scrollGo.AddComponent<RectMask2D>();
            _scrollRect = scrollGo.AddComponent<ScrollRect>();
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.scrollSensitivity = 40f;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollGo.transform, false);
            var cRt = contentGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            var cVlg = contentGo.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(6, 6, 8, 16);
            cVlg.spacing = 12f;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _contentRoot = contentGo.transform;
            _scrollRect.viewport = sRt;
            _scrollRect.content = cRt;

            // Footer
            var footer = new GameObject("Footer");
            footer.transform.SetParent(panel.transform, false);
            var fRt = footer.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.offsetMin = new Vector2(12f, 12f);
            fRt.offsetMax = new Vector2(-12f, 58f);
            var fHlg = footer.AddComponent<HorizontalLayoutGroup>();
            fHlg.spacing = 14f;
            fHlg.childControlWidth = true;
            fHlg.childControlHeight = true;
            fHlg.childForceExpandWidth = true;
            fHlg.childForceExpandHeight = true;

            if (!isOverlay)
            {
                var tutBtn = PixelUITheme.CreatePixelButton("StartTutBtn", footer.transform,
                    "START GUIDED TUTORIAL MATCH", new Color(0.18f, 0.48f, 0.28f), 15f);
                tutBtn.onClick.AddListener(() =>
                {
                    GameSessionConfig.Mode = GameMode.SinglePlayerAI;
                    GameSessionConfig.Map = MapMode.Skirmish37;
                    GameSessionConfig.Player1Commander = CommanderType.AngSupremo;
                    GameSessionConfig.Player2Commander = CommanderType.AngHeneral;
                    GameSessionConfig.ShowTutorialGuide = true;
                    GameSessionConfig.StoryTutorialMode = true;
                    SceneManager.LoadScene("Battlefield");
                });
            }

            var backBtn = PixelUITheme.CreatePixelButton("BackBtn", footer.transform,
                isOverlay ? "CLOSE FIELD MANUAL" : "BACK TO MAIN MENU", PixelUITheme.CrimsonBtn, 15f);
            backBtn.onClick.AddListener(() =>
            {
                if (isOverlay) _onCloseOverlay?.Invoke();
                else SceneManager.LoadScene("MainMenu");
            });
        }

        private void SelectTab(int index)
        {
            _activeTab = Mathf.Clamp(index, 0, TabNames.Length - 1);
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                var img = _tabButtons[i]?.GetComponent<Image>();
                if (img != null) img.color = (i == _activeTab) ? PixelUITheme.CobaltBtn : new Color(0.18f, 0.21f, 0.26f, 0.94f);
            }

            if (_headerTitle != null)
                _headerTitle.text = $"<b>FIELD MANUAL — {TabNames[_activeTab]}</b>";

            for (int i = _contentRoot.childCount - 1; i >= 0; i--)
                Destroy(_contentRoot.GetChild(i).gameObject);

            switch (_activeTab)
            {
                case 0: PopulateOverviewCards(); break;
                case 1: PopulateTroopCards(); break;
                case 2: PopulateDiskarteCards(); break;
                case 3: PopulateCommanderCards(); break;
                case 4: PopulateWeatherAndTerrainCards(); break;
                default: PopulateGuidedTutorialCards(); break;
            }

            if (_scrollRect != null)
                _scrollRect.verticalNormalizedPosition = 1f;
        }

        private void AddSectionBanner(string title, string subtitle = null)
        {
            var card = CreateEntryCard(null, 0f, 0f,
                $"<color=#FFD766><b>{title}</b></color>" + (string.IsNullOrEmpty(subtitle) ? "" : $"\n<size=14><color=#E2DDD0>{subtitle}</color></size>"),
                new Color(0.16f, 0.20f, 0.26f, 0.92f));
        }

        private void CreateEntryCard(Sprite icon, float iconW, float iconH, string richText, Color? bgColor = null)
        {
            var cardGo = new GameObject("EntryCard");
            cardGo.transform.SetParent(_contentRoot, false);
            var bg = cardGo.AddComponent<Image>();
            bg.color = bgColor ?? new Color(0.11f, 0.14f, 0.18f, 0.88f);
            var outl = cardGo.AddComponent<Outline>();
            outl.effectColor = new Color(0.86f, 0.67f, 0.28f, 0.65f);
            outl.effectDistance = new Vector2(1f, -1f);

            var hlg = cardGo.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(14, 14, 12, 12);
            hlg.spacing = 16f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.childAlignment = TextAnchor.MiddleLeft;

            if (icon != null && iconW > 0f && iconH > 0f)
            {
                var frameGo = new GameObject("IconFrame");
                frameGo.transform.SetParent(cardGo.transform, false);
                var fLe = frameGo.AddComponent<LayoutElement>();
                fLe.preferredWidth = iconW;
                fLe.preferredHeight = iconH;
                fLe.minWidth = iconW;
                fLe.minHeight = iconH;

                var fBg = frameGo.AddComponent<Image>();
                fBg.color = new Color(0.06f, 0.08f, 0.10f, 0.92f);
                var fOut = frameGo.AddComponent<Outline>();
                fOut.effectColor = PixelUITheme.GoldTrim;
                fOut.effectDistance = new Vector2(1f, -1f);

                var imgGo = new GameObject("Icon");
                imgGo.transform.SetParent(frameGo.transform, false);
                var irt = imgGo.AddComponent<RectTransform>();
                irt.anchorMin = Vector2.zero;
                irt.anchorMax = Vector2.one;
                irt.offsetMin = new Vector2(4f, 4f);
                irt.offsetMax = new Vector2(-4f, -4f);
                var img = imgGo.AddComponent<Image>();
                img.sprite = icon;
                img.preserveAspect = true;
                img.color = Color.white;
            }

            var txt = PixelUITheme.CreatePixelText("Text", cardGo.transform, richText, 15.5f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
            txt.textWrappingMode = TextWrappingModes.Normal;
            var tLe = txt.gameObject.AddComponent<LayoutElement>();
            tLe.flexibleWidth = 1f;
            txt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private GameObject CreateEntryCard(Sprite icon, float w, float h, string text, Color bg)
        {
            CreateEntryCard(icon, w, h, text, (Color?)bg);
            return _contentRoot.GetChild(_contentRoot.childCount - 1).gameObject;
        }

        private void PopulateOverviewCards()
        {
            AddSectionBanner("CORE GAMEPLAY & UNCAPPED ROUNDS", "Simultaneous turn-based tactics — matches run until a Victory Condition is met.");
            CreateEntryCard(null, 0f, 0f,
                "<color=#FFD766><b>COMMAND POINTS (CP) & ACTION POINTS (AP)</b></color>\n" +
                "• <b>Command Points (CP):</b> Used to recruit troops around your Kampamento (start with <b>4 CP</b>; <b>99 CP</b> in Sandbox). Each controlled <b>Baryo</b> grants <b>+1 CP</b> every round.\n" +
                "• <b>Action Points (AP):</b> You have <b>4 AP per round</b> (<b>12 AP</b> in Sandbox). Each unit can spend up to <b>2 AP per round</b> (e.g., 1 Move + 1 Attack/Setup).\n" +
                "• <b>Troop Cap:</b> Starts at 4 units in Round 1 and grows up to <b>8 active combat units</b>.");

            CreateEntryCard(null, 0f, 0f,
                "<color=#FFD766><b>UNIT ATTRIBUTES & DETERMINISTIC COMBAT</b></color>\n" +
                "• <b>HP:</b> Health Points (0 HP = eliminated)   |   <b>MOV:</b> Hexes moved per order   |   <b>RNG:</b> Attack range   |   <b>DMG:</b> Base damage.\n" +
                "• <b>Deterministic Formula:</b> <color=#8BE8A5><b>Final DMG = max(1, Base + Bonuses - Cover - Ironclad - Attrition)</b></color>.\n" +
                "• <b>ATTR (Attrition):</b> Reduces damage dealt by 1 per token. At <b>2 ATTR</b>, a unit becomes <b>Broken</b> next round (0 AP).\n" +
                "• <b>Dangal Meter (0–5):</b> Gain +1 Dangal per Baryo capture, enemy kill, or unit loss. Spend 5 Dangal for your Commander's Signature Card!");

            CreateEntryCard(null, 0f, 0f,
                "<color=#FFD766><b>VICTORY CONDITIONS & GAME MODES</b></color>\n" +
                "• <b>Supremacy:</b> Destroy the enemy Kampamento (10 HP).   • <b>Decapitation:</b> Eliminate the enemy Heneral (6 HP).\n" +
                "• <b>Dominance:</b> Control the majority Baryo threshold at the end of a round.\n" +
                "• <b>Game Modes:</b> Play <b>1v1 vs AI</b>, <b>Local Hotseat 1v1</b>, <b>Campaign 2v2</b>, or <b>Sandbox Mode</b> (99 CP, 12 AP, control both sides).");
        }

        private void PopulateTroopCards()
        {
            AddSectionBanner("ALL TROOPS & STRUCTURES (10 TOTAL)", "Visual unit tokens, CP cost, combat stats, and special battlefield traits.");
            foreach (var u in DangalDataRegistry.Units)
            {
                var spr = DangalDataRegistry.GetTeamUnitSprite(u.Type, Faction.Player1) ?? u.TokenSprite;
                string body =
                    $"<color=#FFD766><b>{u.DisplayName}</b></color>   <color=#8BE8A5><b>[{u.CpCost} CP]</b></color>   <color=#C8C2B4>• {u.Class}</color>\n" +
                    $"<color=#62E28A><b>HP:</b> {u.MaxHp}</color>   |   <color=#6CB6FF><b>MOV:</b> {u.Move}</color>   |   <color=#FFD766><b>RNG:</b> {u.Range}</color>   |   <color=#FF7A70><b>DMG:</b> {u.BaseDamage}</color>\n" +
                    $"<size=14><color=#EFE7D6>{u.SpecialAbilityDescription}</color></size>";
                CreateEntryCard(spr, 88f, 88f, body);
            }
        }

        private void PopulateDiskarteCards()
        {
            AddSectionBanner("ALL DISKARTE CARDS (24 TOTAL)", "Click a card in your hand to inspect it, then click USE THIS CARD (stack up to 2 per round).");
            foreach (var c in DangalDataRegistry.DiskarteCards)
            {
                string catCol = c.Category.ToString() switch
                {
                    "Movement" or "Tactical" or "Utility" => "#6CB6FF",
                    "Attack" or "Combat" or "Buff" => "#FF7A70",
                    "Sabotage" or "Trap" => "#FFAA55",
                    _ => "#8BE8A5"
                };
                string body =
                    $"<color=#FFD766><b>{c.CardName}</b></color>   <color={catCol}><b>[{c.Category} • Init {c.Initiative}]</b></color>\n" +
                    $"<size=14.5><color=#EFE7D6>{c.EffectDescription}</color></size>";
                CreateEntryCard(c.ArtworkSprite, 74f, 102f, body);
            }
        }

        private void PopulateCommanderCards()
        {
            AddSectionBanner("ALL COMMANDERS (4 TOTAL)", "Each Commander provides a permanent Passive aura and a 5-Dangal Signature Card.");
            foreach (var cmd in DangalDataRegistry.Commanders)
            {
                string body =
                    $"<color=#FFD766><b>{cmd.CommanderName}</b></color>   <color=#8BE8A5>({cmd.RoleFocus})</color>\n" +
                    $"• <b>Passive:</b> <color=#EFE7D6>{cmd.PassiveDescription}</color>\n" +
                    $"• <b>Signature [{cmd.SignatureInitiative}]: <color=#7AD0FF>{cmd.SignatureCardName}</color></b> — <color=#EFE7D6>{cmd.SignatureDescription}</color>";
                CreateEntryCard(cmd.ArtworkSprite, 92f, 114f, body);
            }
        }

        private void PopulateWeatherAndTerrainCards()
        {
            AddSectionBanner("WEATHER SYSTEM (5 STATES)", "Matches begin in Maaliwalas for at least 10 rounds, then shift at intervals of 8+ rounds.");
            foreach (var w in DangalDataRegistry.WeatherCards)
            {
                string body =
                    $"<color=#7AD0FF><b>{w.WeatherName}</b></color>  <color=#C8C2B4><i>({w.Subtitle})</i></color>\n" +
                    $"• <b>Terrain:</b> {w.TerrainModifiersText}\n" +
                    $"• <b>Combat:</b> {w.CombatUnitEffectsText}";
                CreateEntryCard(w.ArtworkSprite, 74f, 102f, body);
            }

            AddSectionBanner("TERRAIN & ENVIRONMENT (6 TYPES)", "Click any hex on the battlefield to inspect its live cover and movement cost.");
            (TerrainType type, string name, string rules)[] terrains =
            {
                (TerrainType.Kapatagan, "Kapatagan (Plains)", "<b>Move Cost:</b> 1 MOV   |   <b>Cover:</b> None\nOpen terraced rice fields ideal for fast maneuvers and cavalry charges."),
                (TerrainType.Burol, "Burol (Hills)", "<b>Move Cost:</b> 2 MOV   |   <b>Cover:</b> High Ground\nElevated limestone ridges; grants Mangangaso sharpshooters cover-piercing sightlines."),
                (TerrainType.Kasukalan, "Kasukalan (Dense Jungle)", "<b>Move Cost:</b> 2 MOV   |   <b>Cover:</b> <color=#62E28A>-1 Ranged / Artillery</color>\nDense tropical foliage that conceals Macabebe Scouts and empowers Sandatahan."),
                (TerrainType.Ilog, "Ilog (River)", "<b>Move Cost:</b> 2 MOV (1 if Bridged)   |   <b>Cover:</b> None\nFlowing river channel. Build a Bridge with Inhinyero for rapid crossings."),
                (TerrainType.Baryo, "Baryo (Village)", "<b>Move Cost:</b> 1 MOV   |   <b>Cover:</b> <color=#62E28A>-1 Ranged / Artillery</color>\nFortified settlements granting <b>+1 CP/round</b> income while your flag flies above them."),
                (TerrainType.Wasteland, "Wasteland (Scorched Earth)", "<b>Move Cost:</b> 1 MOV   |   <b>Cover:</b> None\nCharred ground left behind by the Alas ng Lupa card.")
            };

            foreach (var (type, name, rules) in terrains)
            {
                var spr = TerrainInspectorView.GetTerrainIconSprite(type);
                CreateEntryCard(spr, 86f, 86f, $"<color=#FFD766><b>{name}</b></color>\n<size=14.5><color=#EFE7D6>{rules}</color></size>");
            }
        }

        private void PopulateGuidedTutorialCards()
        {
            AddSectionBanner("INTEGRATED HISTORICAL GUIDED TUTORIAL", "Click START GUIDED TUTORIAL MATCH below to play the interactive step-by-step campaign.");
            CreateEntryCard(null, 0f, 0f,
                "<color=#8BE8A5><b>WHAT YOU WILL LEARN IN THE GUIDED MATCH:</b></color>\n" +
                "  1. <b>Story Briefing (3-Character Cast):</b> Follow The Supremo, The Recruit, and The Garrison Colonel across 7 campaign beats.\n" +
                "  2. <b>Command Bar & Economy:</b> Track Round, CP (+1/Baryo), and 4 AP/turn (max 2 AP per unit).\n" +
                "  3. <b>Weather & Cover:</b> Read 8–12 round weather shifts and Kasukalan/Baryo/Trench cover.\n" +
                "  4. <b>Vanguard & Recruitment:</b> Deploy reinforcements on GREEN hexes around your Kampamento.\n" +
                "  5. <b>Diskarte & Signature:</b> Stack up to 2 cards (higher Initiative resolves first) or Burn for +1 AP.\n" +
                "  6. <b>Move + Attack & Victory:</b> Chain BLUE Move → RED Attack, fire Lantaka at Range 2–3, and win by Kampamento, Heneral, or 10/12 Baryos!");

            CreateEntryCard(null, 0f, 0f,
                "<color=#FFD766><b>CAMERA & CONTROLS QUICK REFERENCE</b></color>\n" +
                "• <b>Left Click:</b> Select Unit / Hex / Target   |   <b>Right Click:</b> Cancel Deployment\n" +
                "• <b>WASD / Arrow Keys / Right-Drag:</b> Pan   |   <b>Scroll Wheel:</b> Zoom   |   <b>Q / E:</b> Rotate   |   <b>R:</b> Reset");
        }
    }
}
