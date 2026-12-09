using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Interactive 5-step V1.1 Tutorial & Field Manual with guided practice launch.
    /// </summary>
    public class TutorialSceneController : MonoBehaviour
    {
        private int _pageIndex;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _bodyText;
        private TextMeshProUGUI _pageText;
        private Button _prevBtn;
        private Button _nextBtn;

        private readonly (string title, string body)[] _pages =
        {
            (
                "STEP 1 / 5 — VICTORY & THE 14x13 BATTLEFIELD",
                "• <b>12-Round Tactical Duel (182 Hexes):</b> Fight across Kapatagan (Plains), Burol (Hills), Ilog (Rivers), Kasukalan (Jungle), and 28 Baryos (Villages).\n\n" +
                "• <b>4 Ways to Win:</b>\n" +
                "  1. <b>Supremacy:</b> Destroy the enemy Kampamento (10 HP).\n" +
                "  2. <b>Decapitation:</b> Eliminate the enemy Heneral (6 HP).\n" +
                "  3. <b>Dominance:</b> Control <b>18 of 28 Baryos</b> at the end of any round.\n" +
                "  4. <b>Territorial Control:</b> Control the most Baryos at the end of Round 12."
            ),
            (
                "STEP 2 / 5 — ROUND LOOP, CP & ACTION POINTS",
                "• <b>Phase 1 (Income & Weather):</b> Collect <b>+1 CP per controlled Baryo</b> (including Round 1). Weather is Clear Skies in Rounds 1–2, then flips to the revealed Forecast on Rounds 3, 5, 7, 9, and 11.\n\n" +
                "• <b>Phase 2 (Command & Lock-In):</b> Draft new units with CP (8-unit cap), assign <b>4 AP</b> total (max 2 AP per unit: 1 Move + 1 Attack/Special), and lock in 1 Diskarte card.\n\n" +
                "• <b>Persistent Move Arrows:</b> When you queue a Move, a glowing arrow points to the destination and stays visible until the unit actually moves!"
            ),
            (
                "STEP 3 / 5 — FLAT DAMAGE, COVER & SPECIAL UNITS",
                "• <b>100% Deterministic Combat (No Dice):</b>\n" +
                "  <color=#F5C451>Final Damage = max(1, Base + Bonuses - Cover - Ironclad - Attrition)</color>\n\n" +
                "• <b>Cover (-1 DMG):</b> Kasukalan, Baryo, Trench, and Kampamento reduce Ranged & Artillery damage by 1 (never stacks; ignored by Melee & Mangangaso Sharpshooter).\n" +
                "• <b>Lantaka (Artillery):</b> Deploy at Kampamento only; spend 1 AP to Setup, then fire Range 2–3 for 3 DMG + 1 splash DMG to adjacent enemies only (no friendly fire)."
            ),
            (
                "STEP 4 / 5 — SUPPLY, ATTRITION & DANGAL METER",
                "• <b>Supply:</b> Units within 3 unblocked hexes of your Kampamento or a controlled Baryo are Supplied.\n\n" +
                "• <b>Attrition:</b> Each Attrition token reduces damage dealt by 1 (min 1). Reaching <b>2+ Attrition</b> makes a unit <b>Broken</b> next round (0 AP; Guwardiya Sibil and allies adjacent to Heneral are immune).\n\n" +
                "• <b>Dangal Meter (0–5):</b> Gain +1 Dangal when capturing a Baryo, killing an enemy, or losing a unit. Spend 5 Dangal to unleash your Commander's Signature Card!"
            ),
            (
                "STEP 5 / 5 — CAMERA & HOTKEYS",
                "• <b>Left Click:</b> Select Unit / Deploy Hex / Move or Attack Target\n" +
                "• <b>Right Click:</b> Cancel current deployment selection\n" +
                "• <b>Hover Enemy (with unit selected):</b> View live Damage Forecast formula\n" +
                "• <b>WASD / Arrow Keys / Right-Drag:</b> Pan Camera\n" +
                "• <b>Mouse Wheel:</b> Zoom  |  <b>Q / E:</b> Rotate  |  <b>R:</b> Reset Camera\n\n" +
                "<color=#80E890>Tip: Click <b>START PRACTICE MATCH</b> below to jump straight into battle with the live step-by-step coachmark guide!</color>"
            )
        };

        private void Start()
        {
            var cGo = new GameObject("TutCanvas");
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

            UITheme.CreatePanel("BG", canvas.transform, new Color(0.08f, 0.07f, 0.06f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = UITheme.CreatePanel("Guide", canvas.transform, UITheme.PanelDark, new Vector2(0.10f, 0.16f), new Vector2(0.90f, 0.90f), Vector2.zero, Vector2.zero);

            var titleBox = UITheme.CreatePanel("TitleBox", panel.transform, new Color(0.16f, 0.12f, 0.08f, 0.9f), new Vector2(0.03f, 0.84f), new Vector2(0.97f, 0.96f), Vector2.zero, Vector2.zero);
            _titleText = UITheme.CreateText("TitleTxt", titleBox.transform, "", 24, UITheme.AccentGold, TextAlignmentOptions.Center);

            var bodyBox = UITheme.CreatePanel("BodyBox", panel.transform, new Color(0.10f, 0.09f, 0.08f, 0.7f), new Vector2(0.03f, 0.16f), new Vector2(0.97f, 0.82f), Vector2.zero, Vector2.zero);
            _bodyText = UITheme.CreateText("BodyTxt", bodyBox.transform, "", 19, UITheme.TextLight, TextAlignmentOptions.TopLeft);
            var brt = _bodyText.rectTransform;
            brt.offsetMin = new Vector2(20, 16);
            brt.offsetMax = new Vector2(-20, -16);

            _prevBtn = UITheme.CreateStyledButton("PrevBtn", panel.transform, "< PREV", UITheme.AccentCobalt, 16);
            var prt = _prevBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.03f, 0.03f);
            prt.anchorMax = new Vector2(0.20f, 0.13f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            _prevBtn.onClick.AddListener(() => { _pageIndex = Mathf.Max(0, _pageIndex - 1); RefreshPage(); });

            _pageText = UITheme.CreateText("PageTxt", panel.transform, "", 16, UITheme.AccentGold, TextAlignmentOptions.Center);
            var pgrt = _pageText.rectTransform;
            pgrt.anchorMin = new Vector2(0.35f, 0.03f);
            pgrt.anchorMax = new Vector2(0.65f, 0.13f);
            pgrt.offsetMin = pgrt.offsetMax = Vector2.zero;

            _nextBtn = UITheme.CreateStyledButton("NextBtn", panel.transform, "NEXT >", UITheme.AccentGold, 16);
            var nrt = _nextBtn.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.80f, 0.03f);
            nrt.anchorMax = new Vector2(0.97f, 0.13f);
            nrt.offsetMin = nrt.offsetMax = Vector2.zero;
            _nextBtn.onClick.AddListener(() => { _pageIndex = Mathf.Min(_pages.Length - 1, _pageIndex + 1); RefreshPage(); });

            var practiceBtn = UITheme.CreateStyledButton("PracticeBtn", canvas.transform, "START GUIDED TUTORIAL MATCH", new Color(0.18f, 0.52f, 0.28f), 17);
            var pracRt = practiceBtn.GetComponent<RectTransform>();
            pracRt.anchorMin = new Vector2(0.14f, 0.04f);
            pracRt.anchorMax = new Vector2(0.54f, 0.12f);
            pracRt.offsetMin = pracRt.offsetMax = Vector2.zero;
            practiceBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.Mode = GameMode.SinglePlayerAI;
                GameSessionConfig.Player1Commander = CommanderType.AngSupremo;
                GameSessionConfig.Player2Commander = CommanderType.AngHeneral;
                GameSessionConfig.ShowTutorialGuide = true;
                GameSessionConfig.StoryTutorialMode = true;
                SceneManager.LoadScene("Battlefield");
            });

            var backBtn = UITheme.CreateStyledButton("BackBtn", canvas.transform, "BACK TO MAIN MENU", UITheme.AccentCrimson, 17);
            var backRt = backBtn.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(0.58f, 0.04f);
            backRt.anchorMax = new Vector2(0.86f, 0.12f);
            backRt.offsetMin = backRt.offsetMax = Vector2.zero;
            backBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

            RefreshPage();
        }

        private void RefreshPage()
        {
            _titleText.text = $"<b>{_pages[_pageIndex].title}</b>";
            _bodyText.text = _pages[_pageIndex].body;
            _pageText.text = $"Page {_pageIndex + 1} / {_pages.Length}";
            _prevBtn.interactable = _pageIndex > 0;
            _nextBtn.interactable = _pageIndex < _pages.Length - 1;
        }
    }
}
