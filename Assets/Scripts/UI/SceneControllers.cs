using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;
using Dangal.Gameplay;
using Dangal.SaveSystem;

namespace Dangal.UI
{
    public class BootSceneController : MonoBehaviour
    {
        private float _timer;
        private TextMeshProUGUI _titleText;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();
            var canvas = CreateOverlayCanvas();
            UITheme.CreatePanel("Backdrop", canvas.transform, new Color(0.07f, 0.05f, 0.04f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _titleText = UITheme.CreateText("Splash", canvas.transform,
                "<b>LIKHA STUDIO</b>\n<size=24>presents</size>\n\n<color=#E0A840><size=56>DANGAL</size></color>\n<size=26>POR FUEGO Y DISKARTE</size>\n\n<size=14><color=#B5A890>Press any key or click to continue...</color></size>",
                30, UITheme.TextLight, TextAlignmentOptions.Center);
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            bool skip = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
                        (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
            if (_timer > 2.6f || (skip && _timer > 0.25f))
                SceneManager.LoadScene("MainMenu");
        }

        private static Canvas CreateOverlayCanvas()
        {
            var go = new GameObject("Canvas");
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            var s = go.AddComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1600, 900);
            go.AddComponent<GraphicRaycaster>();
            return c;
        }
    }

    public class MainMenuController : MonoBehaviour
    {
        private Transform _camRig;
        private GameObject _settingsPanel;
        private GameObject _creditsPanel;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();

            // 3D Tropical Sunset Diorama Background
            var gridGo = new GameObject("MenuDioramaGrid");
            var grid = gridGo.AddComponent<GridManager>();
            grid.GenerateMap(MapMode.Skirmish37, 1898);

            var camGo = new GameObject("MenuCameraRig");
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
            cam.orthographicSize = 5.4f;

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.85f, 0.56f, 0.36f);
            RenderSettings.fogDensity = 0.02f;

            BuildMenuUI();
        }

        private void Update()
        {
            if (_camRig != null)
                _camRig.Rotate(Vector3.up, 3.5f * Time.deltaTime, Space.World);
        }

        private void BuildMenuUI()
        {
            var cGo = new GameObject("MainMenuCanvas");
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            cGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            var panel = UITheme.CreatePanel("MenuPanel", canvas.transform, UITheme.PanelDark, new Vector2(0.05f, 0.1f), new Vector2(0.36f, 0.9f), Vector2.zero, Vector2.zero);
            var title = UITheme.CreateText("Logo", panel.transform,
                "<color=#E0A840><b>DANGAL</b></color>\n<size=18>POR FUEGO Y DISKARTE</size>\n<size=12><color=#C0B090>LIKHA STUDIO • 2.5D Tactical Tabletop</color></size>",
                40, UITheme.TextLight, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0, 0.74f);
            title.rectTransform.anchorMax = new Vector2(1, 0.98f);

            var btnBox = new GameObject("Buttons");
            btnBox.transform.SetParent(panel.transform, false);
            var brt = btnBox.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.1f, 0.06f);
            brt.anchorMax = new Vector2(0.9f, 0.72f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var vlg = btnBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childForceExpandHeight = true;

            AddMenuButton(btnBox.transform, "PLAY (1v1 SKIRMISH vs AI)", UITheme.AccentCrimson, () =>
            {
                GameSessionConfig.Mode = GameMode.SinglePlayerAI;
                GameSessionConfig.Map = MapMode.Skirmish37;
                SceneManager.LoadScene("CommanderSelection");
            });

            if (SaveManager.HasSaveFile())
            {
                AddMenuButton(btnBox.transform, "CONTINUE SAVED MATCH", UITheme.AccentGold, () =>
                {
                    var save = SaveManager.Load();
                    if (save != null)
                    {
                        GameSessionConfig.Mode = save.Mode;
                        GameSessionConfig.Map = save.Map;
                        GameSessionConfig.Difficulty = save.Difficulty;
                        GameSessionConfig.Player1Commander = save.P1Commander;
                        GameSessionConfig.Player2Commander = save.P2Commander;
                        GameSessionConfig.MapSeed = save.MapSeed;
                        SceneManager.LoadScene("Battlefield");
                    }
                });
            }

            AddMenuButton(btnBox.transform, "GAME MODES (HOTSEAT / 2v2)", UITheme.PanelDark, () =>
            {
                GameSessionConfig.Mode = GameMode.LocalHotseat1v1;
                SceneManager.LoadScene("CommanderSelection");
            });

            AddMenuButton(btnBox.transform, "TUTORIAL & RULES", UITheme.PanelDark, () => SceneManager.LoadScene("Tutorial"));
            AddMenuButton(btnBox.transform, "SETTINGS", UITheme.PanelDark, () => _settingsPanel.SetActive(!_settingsPanel.activeSelf));
            AddMenuButton(btnBox.transform, "CREDITS", UITheme.PanelDark, () => _creditsPanel.SetActive(!_creditsPanel.activeSelf));
            AddMenuButton(btnBox.transform, "EXIT", UITheme.PanelDark, Application.Quit);

            // Settings Modal
            _settingsPanel = UITheme.CreatePanel("SettingsModal", canvas.transform, UITheme.PanelDark, new Vector2(0.42f, 0.3f), new Vector2(0.88f, 0.75f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("SetTxt", _settingsPanel.transform,
                "<b>SETTINGS</b>\n\n• Controls: WASD / Middle-Drag to Pan | Scroll to Zoom | Q/E to Rotate | R to Reset Camera\n• Resolution & URP Quality: Desktop Optimized\n• Optional Baryo Cap can be toggled in Commander Selection.",
                18, UITheme.TextLight, TextAlignmentOptions.TopLeft);
            _settingsPanel.SetActive(false);

            // Credits Modal
            _creditsPanel = UITheme.CreatePanel("CreditsModal", canvas.transform, UITheme.PanelDark, new Vector2(0.42f, 0.25f), new Vector2(0.88f, 0.8f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("CredTxt", _creditsPanel.transform,
                "<b>LIKHA STUDIO — BSIT 3-5</b>\n\nDevelopment Team:\nCarida, Jerwin • Cuadara, Precious Faith • Felix, Cyrus C.\nHaradji, Archie • Lara, Jian Lee • Manalastas, Pat Kristian M.\nRubia, Danielle V. • Santiago, Adrian D.C. • Zyron, Agapito G.",
                18, UITheme.TextLight, TextAlignmentOptions.Center);
            _creditsPanel.SetActive(false);
        }

        private static void AddMenuButton(Transform parent, string label, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var btn = UITheme.CreateStyledButton(label, parent, label, col, 16);
            btn.onClick.AddListener(onClick);
        }
    }

    public class CommanderSelectionController : MonoBehaviour
    {
        private TextMeshProUGUI _summaryText;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();
            BuildUI();
        }

        private void BuildUI()
        {
            var cGo = new GameObject("CmdCanvas");
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            cGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            UITheme.CreatePanel("BG", canvas.transform, new Color(0.10f, 0.08f, 0.07f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var header = UITheme.CreateText("Header", canvas.transform, "<color=#E0A840><b>COMMANDER & BATTLEFIELD SETUP</b></color>", 30, UITheme.TextLight, TextAlignmentOptions.Center);
            header.rectTransform.anchorMin = new Vector2(0, 0.88f);
            header.rectTransform.anchorMax = new Vector2(1, 0.98f);

            // Commander cards row
            var row = new GameObject("CmdRow");
            row.transform.SetParent(canvas.transform, false);
            var rrt = row.AddComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.05f, 0.42f);
            rrt.anchorMax = new Vector2(0.95f, 0.84f);
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            foreach (var cmd in DangalDataRegistry.Commanders)
            {
                var btn = UITheme.CreateStyledButton($"Cmd_{cmd.Type}", row.transform,
                    cmd.ArtworkSprite != null ? "" :
                    $"<color=#E0A840><b>{cmd.CommanderName}</b></color>\n<size=13>{cmd.RoleFocus}</size>\n\n" +
                    $"<b>Passive:</b> {cmd.PassiveDescription}\n\n" +
                    $"<b>Signature [{cmd.SignatureInitiative}]:</b> {cmd.SignatureCardName}\n<size=12>{cmd.SignatureDescription}</size>",
                    UITheme.PanelDark, 14);
                if (cmd.ArtworkSprite != null)
                {
                    var img = btn.GetComponent<Image>();
                    img.sprite = cmd.ArtworkSprite;
                    img.preserveAspect = true;
                    img.color = Color.white;
                }
                var captured = cmd.Type;
                btn.onClick.AddListener(() =>
                {
                    GameSessionConfig.Player1Commander = captured;
                    RefreshSummary();
                });
            }

            // Options row
            var optRow = new GameObject("OptRow");
            optRow.transform.SetParent(canvas.transform, false);
            var ort = optRow.AddComponent<RectTransform>();
            ort.anchorMin = new Vector2(0.05f, 0.25f);
            ort.anchorMax = new Vector2(0.95f, 0.38f);
            ort.offsetMin = ort.offsetMax = Vector2.zero;
            var ohlg = optRow.AddComponent<HorizontalLayoutGroup>();
            ohlg.spacing = 10;
            ohlg.childForceExpandWidth = true;
            ohlg.childForceExpandHeight = true;

            var modeBtn = UITheme.CreateStyledButton("ModeBtn", optRow.transform, "Cycle Mode (AI / Hotseat / 2v2)", UITheme.PanelDark, 14);
            modeBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.Mode = (GameMode)(((int)GameSessionConfig.Mode + 1) % 3);
                if (GameSessionConfig.Mode == GameMode.Campaign2v2 && GameSessionConfig.Map == MapMode.Skirmish37)
                    GameSessionConfig.Map = MapMode.Campaign61;
                RefreshSummary();
            });

            var mapBtn = UITheme.CreateStyledButton("MapBtn", optRow.transform, "Cycle Map (37 / 61 / 91 Hex)", UITheme.PanelDark, 14);
            mapBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.Map = GameSessionConfig.Map switch
                {
                    MapMode.Skirmish37 => MapMode.Campaign61,
                    MapMode.Campaign61 => MapMode.FullCampaign91,
                    _ => MapMode.Skirmish37
                };
                RefreshSummary();
            });

            var diffBtn = UITheme.CreateStyledButton("DiffBtn", optRow.transform, "Cycle AI (Easy / Normal / Hard)", UITheme.PanelDark, 14);
            diffBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.Difficulty = (AIDifficulty)(((int)GameSessionConfig.Difficulty + 1) % 3);
                RefreshSummary();
            });

            var capBtn = UITheme.CreateStyledButton("CapBtn", optRow.transform, "Toggle Baryo CP Cap (Optional)", UITheme.PanelDark, 14);
            capBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.CapBaryoIncome = !GameSessionConfig.CapBaryoIncome;
                RefreshSummary();
            });

            var sumPanel = UITheme.CreatePanel("Summary", canvas.transform, UITheme.PanelDark, new Vector2(0.05f, 0.06f), new Vector2(0.68f, 0.21f), Vector2.zero, Vector2.zero);
            _summaryText = UITheme.CreateText("SumTxt", sumPanel.transform, "", 16, UITheme.TextLight, TextAlignmentOptions.Left);

            var backBtn = UITheme.CreateStyledButton("BackBtn", canvas.transform, "BACK", UITheme.PanelDark, 18);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.70f, 0.06f);
            brt.anchorMax = new Vector2(0.81f, 0.21f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            backBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

            var launchBtn = UITheme.CreateStyledButton("LaunchBtn", canvas.transform, "DEPLOY TO BATTLE", UITheme.AccentCrimson, 18);
            var lrt = launchBtn.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.82f, 0.06f);
            lrt.anchorMax = new Vector2(0.95f, 0.21f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            launchBtn.onClick.AddListener(() => SceneManager.LoadScene("Battlefield"));

            RefreshSummary();
        }

        private void RefreshSummary()
        {
            _summaryText.text =
                $"<b>Selected Commander (P1):</b> <color=#E0A840>{GameSessionConfig.Player1Commander}</color>  |  " +
                $"<b>Mode:</b> {GameSessionConfig.Mode}  |  <b>Map:</b> {GameSessionConfig.Map}\n" +
                $"<b>AI Difficulty:</b> {GameSessionConfig.Difficulty}  |  <b>Baryo CP Cap (+3):</b> {(GameSessionConfig.CapBaryoIncome ? "ON" : "OFF (GDD Default)")}";
        }
    }

    public class ResultsSceneController : MonoBehaviour
    {
        private void Start()
        {
            var cGo = new GameObject("ResultsCanvas");
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            cGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            UITheme.CreatePanel("BG", canvas.transform, new Color(0.08f, 0.07f, 0.06f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var card = UITheme.CreatePanel("StatsCard", canvas.transform, UITheme.PanelDark, new Vector2(0.18f, 0.14f), new Vector2(0.82f, 0.88f), Vector2.zero, Vector2.zero);

            var s = LastMatchResults.Stats;
            string headline = s.Winner == Faction.Player1 ? "<color=#E0A840>VICTORY!</color>" : "<color=#D04040>DEFEAT</color>";
            UITheme.CreateText("ResultsTxt", card.transform,
                $"<size=46><b>{headline}</b></size>\n<size=20>{s.Winner} wins by <b>{s.VictoryReason}</b></size>\n\n" +
                $"Rounds Completed: <b>{s.RoundsCompleted}</b>   |   Duration: <b>{s.MatchDurationSeconds:F0}s</b>\n\n" +
                $"Player 1 — Recruited: {s.P1UnitsRecruited} | Destroyed: {s.P1UnitsDestroyed} | Baryos Captured: {s.P1BaryosCaptured} | DMG: {s.P1DamageDealt} | Attrition: {s.P1AttritionTotal} | HQ HP: {s.P1KampamentoHp}\n" +
                $"Player 2 — Recruited: {s.P2UnitsRecruited} | Destroyed: {s.P2UnitsDestroyed} | Baryos Captured: {s.P2BaryosCaptured} | DMG: {s.P2DamageDealt} | Attrition: {s.P2AttritionTotal} | HQ HP: {s.P2KampamentoHp}",
                18, UITheme.TextLight, TextAlignmentOptions.Center);

            var againBtn = UITheme.CreateStyledButton("PlayAgain", canvas.transform, "PLAY AGAIN", UITheme.AccentCrimson, 18);
            var art = againBtn.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0.28f, 0.04f);
            art.anchorMax = new Vector2(0.48f, 0.11f);
            art.offsetMin = art.offsetMax = Vector2.zero;
            againBtn.onClick.AddListener(() => SceneManager.LoadScene("CommanderSelection"));

            var menuBtn = UITheme.CreateStyledButton("MainMenu", canvas.transform, "MAIN MENU", UITheme.PanelDark, 18);
            var mrt = menuBtn.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.52f, 0.04f);
            mrt.anchorMax = new Vector2(0.72f, 0.11f);
            mrt.offsetMin = mrt.offsetMax = Vector2.zero;
            menuBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        }
    }

    public class TutorialSceneController : MonoBehaviour
    {
        private void Start()
        {
            var cGo = new GameObject("TutCanvas");
            var canvas = cGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            cGo.AddComponent<GraphicRaycaster>();

            if (FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            UITheme.CreatePanel("BG", canvas.transform, new Color(0.08f, 0.07f, 0.06f, 1f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = UITheme.CreatePanel("Guide", canvas.transform, UITheme.PanelDark, new Vector2(0.1f, 0.14f), new Vector2(0.9f, 0.9f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("TutTxt", panel.transform,
                "<color=#E0A840><size=30><b>HOW TO PLAY DANGAL: POR FUEGO Y DISKARTE</b></size></color>\n\n" +
                "<b>1. VICTORY CONDITIONS (8-ROUND CAP)</b>\n" +
                "• <b>Supremacy:</b> Destroy enemy Kampamento (10 HP, 15 HP in 2v2).\n" +
                "• <b>Decapitation:</b> Eliminate enemy Command Unit (5 HP).\n" +
                "• <b>Territorial Control:</b> Control the most Baryos at the end of Round 8.\n\n" +
                "<b>2. ROUND STRUCTURE</b>\n" +
                "• <b>Phase 1 (Command & Weather):</b> Weather flips on Rounds 1, 3, 5, 7. Collect +1 Base CP +1 per Baryo. Recruit & Forward Deploy.\n" +
                "• <b>Phase 2 (Simultaneous Lock-In):</b> Secretly pick 1 Diskarte/Signature card and allocate your 4 AP (max 2 AP per unit).\n" +
                "• <b>Phase 3 (Reveal & Resolve):</b> Higher Initiative (10 down to 1) acts first in alternating 2 AP bursts.\n" +
                "• <b>Phase 4 (Reset & Attrition):</b> Units with 2 Attrition tokens rout. Draw 1 Diskarte card.\n\n" +
                "<b>3. CONTROLS</b>\n" +
                "• <b>Left Click:</b> Select Unit / Hex / Target  |  <b>WASD or Right/Middle-Drag:</b> Pan  |  <b>Scroll:</b> Zoom  |  <b>Q/E:</b> Rotate  |  <b>R:</b> Reset Camera",
                17, UITheme.TextLight, TextAlignmentOptions.TopLeft);

            var backBtn = UITheme.CreateStyledButton("BackBtn", canvas.transform, "BACK TO MAIN MENU", UITheme.AccentCrimson, 18);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.35f, 0.04f);
            brt.anchorMax = new Vector2(0.65f, 0.11f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            backBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));
        }
    }
}
