using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;

namespace Dangal.UI
{
    /// <summary>
    /// Comprehensive Field Manual & Integrated Tutorial with live 3D rotating diorama background
    /// (matching CommanderSelection), covering every Troop, Diskarte Card, Commander, Weather,
    /// Terrain, Attribute, Command Point, and Victory rule, plus Guided Tutorial launch.
    /// </summary>
    public class TutorialSceneController : MonoBehaviour
    {
        private Transform _camRig;
        private TextMeshProUGUI _headerTitle;
        private TextMeshProUGUI _bodyText;
        private ScrollRect _scrollRect;
        private readonly Button[] _tabButtons = new Button[6];
        private int _activeTab;

        private static readonly string[] TabNames =
        {
            "OVERVIEW & CP",
            "TROOPS (ALL 10)",
            "DISKARTE (ALL 24)",
            "COMMANDERS (4)",
            "WEATHER & TERRAIN",
            "GUIDED TUTORIAL"
        };

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();

            // Live 3D Rotating Diorama Background (same logic as CommanderSelection & MainMenu)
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
            cam.orthographicSize = 4.6f;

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

            // Translucent glass panel over the live 3D diorama
            var panel = PixelUITheme.CreatePixelPanel(
                "FieldManualPanel", canvas.transform,
                new Color(0.08f, 0.10f, 0.12f, 0.80f), PixelUITheme.GoldTrim,
                new Vector2(0.06f, 0.05f), new Vector2(0.94f, 0.95f),
                Vector2.zero, Vector2.zero);

            // Header
            var header = PixelUITheme.CreatePixelPanel(
                "Header", panel.transform,
                new Color(0.14f, 0.16f, 0.20f, 0.94f), PixelUITheme.GoldTrim,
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
                var btn = PixelUITheme.CreatePixelButton($"Tab_{i}", tabBar.transform, TabNames[i], PixelUITheme.PlaqueDark, 12.5f);
                btn.onClick.AddListener(() => SelectTab(idx));
                _tabButtons[i] = btn;
            }

            // Scrollable Body
            var bodyFrame = PixelUITheme.CreatePixelPanel(
                "BodyFrame", panel.transform,
                new Color(0.10f, 0.12f, 0.15f, 0.78f), PixelUITheme.GoldTrim,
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
            _scrollRect.scrollSensitivity = 36f;

            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(scrollGo.transform, false);
            var cRt = contentGo.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.offsetMin = Vector2.zero;
            cRt.offsetMax = Vector2.zero;

            var cVlg = contentGo.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(8, 8, 6, 12);
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;
            contentGo.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _bodyText = PixelUITheme.CreatePixelText("BodyTxt", contentGo.transform, "", 15f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _bodyText.textWrappingMode = TextWrappingModes.Normal;
            _bodyText.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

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

            var backBtn = PixelUITheme.CreatePixelButton("BackBtn", footer.transform,
                "BACK TO MAIN MENU", PixelUITheme.CrimsonBtn, 15f);
            backBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        }

        private void SelectTab(int index)
        {
            _activeTab = Mathf.Clamp(index, 0, TabNames.Length - 1);
            for (int i = 0; i < _tabButtons.Length; i++)
            {
                var img = _tabButtons[i]?.GetComponent<Image>();
                if (img != null) img.color = (i == _activeTab) ? PixelUITheme.CobaltBtn : new Color(0.20f, 0.22f, 0.26f, 1f);
            }

            if (_headerTitle != null)
                _headerTitle.text = $"<b>FIELD MANUAL — {TabNames[_activeTab]}</b>";

            if (_bodyText != null)
            {
                _bodyText.text = _activeTab switch
                {
                    0 => BuildOverviewText(),
                    1 => BuildTroopsText(),
                    2 => BuildDiskarteText(),
                    3 => BuildCommandersText(),
                    4 => BuildWeatherAndTerrainText(),
                    _ => BuildGuidedTutorialText()
                };
            }

            if (_scrollRect != null)
                _scrollRect.verticalNormalizedPosition = 1f;
        }

        private static string BuildOverviewText()
        {
            return
                "<color=#FFD766><b>1. CORE GAMEPLAY & UNCAPPED ROUNDS</b></color>\n" +
                "• <b>Simultaneous Turn-Based Tactics:</b> Both sides plan moves, attacks, and Diskarte cards in secret during the Lock-In phase, then resolve simultaneously!\n" +
                "• <b>Uncapped Rounds:</b> Matches continue dynamically until one side achieves Victory — there is no artificial round cap.\n\n" +

                "<color=#FFD766><b>2. COMMAND POINTS (CP) & ACTION POINTS (AP)</b></color>\n" +
                "• <b>Command Points (CP):</b> Used to recruit new troops around your Kampamento (deploy within 1 hex of Kampamento, or anywhere in Sandbox). Starting CP is <b>4 CP</b> (99 CP in Sandbox). Each controlled <b>Baryo</b> grants <b>+1 CP</b> income every round.\n" +
                "• <b>Action Points (AP):</b> You receive <b>4 AP per round</b> (12 AP in Sandbox). Each unit can spend at most <b>2 AP per round</b> (e.g. 1 Move + 1 Attack/Setup).\n" +
                "• <b>Troop Cap:</b> Starts at 4 units in Round 1 and scales up to <b>8 active combat units</b>.\n\n" +

                "<color=#FFD766><b>3. UNIT ATTRIBUTES</b></color>\n" +
                "• <b>HP:</b> Health Points. Unit is eliminated at 0 HP.\n" +
                "• <b>MOV:</b> Hex movement allowance per Move order (Hills/Jungle/Rivers cost 2 MOV unless bridged).\n" +
                "• <b>RNG:</b> Attack range in hexes (1 = Melee, 2–3 = Ranged / Artillery).\n" +
                "• <b>DMG:</b> Base damage. Combat is 100% deterministic: <color=#8BE8A5><b>Final DMG = max(1, Base + Bonuses - Cover - Ironclad - Attrition)</b></color>.\n" +
                "• <b>ATTR (Attrition):</b> Unsupplied or card-afflicted units gain Attrition tokens (-1 DMG dealt per token). At <b>2 ATTR</b>, a unit becomes <b>Broken</b> next round (0 AP).\n" +
                "• <b>Dangal Meter (0–5):</b> Gain +1 Dangal when capturing a Baryo, eliminating an enemy, or losing a unit. At 5 Dangal, unleash your Commander's Signature Card!\n\n" +

                "<color=#FFD766><b>4. VICTORY CONDITIONS</b></color>\n" +
                "• <b>Supremacy:</b> Destroy the enemy Kampamento (10 HP).\n" +
                "• <b>Decapitation:</b> Eliminate the enemy Heneral (Command Unit, 6 HP).\n" +
                "• <b>Dominance:</b> Control the majority threshold of Baryos at the end of a round.\n\n" +

                "<color=#FFD766><b>5. GAME MODES (INCLUDING SANDBOX)</b></color>\n" +
                "• <b>Single Player vs AI:</b> Tactical duel against Easy, Normal, or Hard AI.\n" +
                "• <b>Local Hotseat 1v1 & 2v2:</b> Pass-and-play or 4-player team command.\n" +
                "• <b>Sandbox Mode:</b> Free-play testing mode with <b>99 CP</b>, <b>12 AP/round</b>, 10-card starting hand, and full manual control of both Player 1 and Player 2.";
        }

        private static string BuildTroopsText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=#FFD766><b>ALL TROOPS & STRUCTURES (10 TOTAL)</b></color>");
            sb.AppendLine("Click any unit card at the bottom bar during a match to inspect its stats before deploying.\n");

            foreach (var u in DangalDataRegistry.Units)
            {
                sb.AppendLine($"<color=#FFD766><b>{u.DisplayName}</b></color>  <color=#8BE8A5>[{u.CpCost} CP]</color>  •  <color=#C8C2B4>{u.Class}</color>");
                sb.AppendLine($"  <b>HP:</b> {u.MaxHp}   |   <b>MOV:</b> {u.Move}   |   <b>RNG:</b> {u.Range}   |   <b>DMG:</b> {u.BaseDamage}");
                sb.AppendLine($"  <i>{u.SpecialAbilityDescription}</i>\n");
            }
            return sb.ToString();
        }

        private static string BuildDiskarteText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=#FFD766><b>ALL DISKARTE CARDS (24 TOTAL)</b></color>");
            sb.AppendLine("Click a Diskarte card in your hand to inspect its Initiative and effect, then click <b>USE THIS CARD</b> to lock it in (stack up to 2 cards per round).\n");

            foreach (var c in DangalDataRegistry.DiskarteCards)
            {
                string catCol = c.Category.ToString() switch
                {
                    "Movement" or "Tactical" or "Utility" => "#6CB6FF",
                    "Attack" or "Combat" or "Buff" => "#FF7A70",
                    "Sabotage" or "Trap" => "#FFAA55",
                    _ => "#8BE8A5"
                };
                sb.AppendLine($"<color=#FFD766><b>{c.CardName}</b></color>  <color={catCol}>[{c.Category} | Init {c.Initiative}]</color>");
                sb.AppendLine($"  {c.EffectDescription}\n");
            }
            return sb.ToString();
        }

        private static string BuildCommandersText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=#FFD766><b>ALL COMMANDERS (4 TOTAL)</b></color>");
            sb.AppendLine("Choose your Commander before battle. Each grants a permanent Passive aura and a 5-Dangal Signature Card.\n");

            foreach (var cmd in DangalDataRegistry.Commanders)
            {
                sb.AppendLine($"<color=#FFD766><b>{cmd.CommanderName}</b></color>  <color=#8BE8A5>({cmd.RoleFocus})</color>");
                sb.AppendLine($"  • <b>Passive:</b> {cmd.PassiveDescription}");
                sb.AppendLine($"  • <b>Signature Card [{cmd.SignatureInitiative}]: {cmd.SignatureCardName}</b> — {cmd.SignatureDescription}\n");
            }
            return sb.ToString();
        }

        private static string BuildWeatherAndTerrainText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("<color=#FFD766><b>WEATHER SYSTEM (5 STATES)</b></color>");
            sb.AppendLine("Matches start in <b>Maaliwalas (Clear Skies)</b> for at least 10 rounds, then shift at intervals of 8+ rounds:\n");

            foreach (var w in DangalDataRegistry.WeatherCards)
            {
                sb.AppendLine($"<color=#7AD0FF><b>{w.WeatherName}</b></color> <i>({w.Subtitle})</i>");
                sb.AppendLine($"  • <b>Terrain:</b> {w.TerrainModifiersText}");
                sb.AppendLine($"  • <b>Combat:</b> {w.CombatUnitEffectsText}\n");
            }

            sb.AppendLine("\n<color=#FFD766><b>TERRAIN & ENVIRONMENT (6 TYPES)</b></color>");
            sb.AppendLine("• <b>Kapatagan (Plains):</b> 1 MOV, no cover. Open ground for cavalry charges.");
            sb.AppendLine("• <b>Burol (Hills):</b> 2 MOV, +1 range/high-ground advantage for ranged units.");
            sb.AppendLine("• <b>Kasukalan (Dense Jungle):</b> 2 MOV, <b>-1 Ranged/Artillery Cover</b>. Conceals ambushes.");
            sb.AppendLine("• <b>Ilog (River):</b> 2 MOV (1 MOV if bridged by Inhinyero). Flowing current slows heavy advances.");
            sb.AppendLine("• <b>Baryo (Village):</b> 1 MOV, <b>-1 Ranged/Artillery Cover</b>, grants <b>+1 CP/round</b> when controlled.");
            sb.AppendLine("• <b>Wasteland (Scorched Earth):</b> 1 MOV, no cover, scorched by Alas ng Lupa.");
            sb.AppendLine("• <b>Trintsera (Trench) & Bridge:</b> Built by Inhinyero for -1 Cover or fast river crossings.");
            return sb.ToString();
        }

        private static string BuildGuidedTutorialText()
        {
            return
                "<color=#8BE8A5><b>INTEGRATED HISTORICAL GUIDED TUTORIAL</b></color>\n\n" +
                "Ready to experience the 1896–1898 battlefield first-hand? Click <b>START GUIDED TUTORIAL MATCH</b> below!\n\n" +
                "<color=#FFD766><b>What the Guided Tutorial Covers Step-by-Step:</b></color>\n" +
                "  1. <b>Opening Story Briefing:</b> Sets the historical stage of the valley defense with pre-deployed forces.\n" +
                "  2. <b>Top HUD & Economy:</b> Explains Round counter, Phase, CP, and AP Left.\n" +
                "  3. <b>Weather Panel:</b> Shows how active weather modifies movement and ranged combat.\n" +
                "  4. <b>Deployment & Kampamento:</b> Hands-on troop recruitment around your Kampamento.\n" +
                "  5. <b>Command Dial & Diskarte Cards:</b> Inspecting card details, stacking up to 2 cards, and using Signature Skills.\n" +
                "  6. <b>Move (Blue) & Attack (Red) Orders:</b> Queueing persistent arrows and locking in your turn to win!\n\n" +
                "<color=#FFD766><b>Camera & Controls Quick Reference:</b></color>\n" +
                "• <b>Left Click:</b> Select Unit / Hex / Target  |  <b>Right Click:</b> Cancel Selection\n" +
                "• <b>WASD / Arrow Keys / Right-Drag:</b> Pan  |  <b>Scroll Wheel:</b> Zoom  |  <b>Q / E:</b> Rotate  |  <b>R:</b> Reset";
        }
    }
}
