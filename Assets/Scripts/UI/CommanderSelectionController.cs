using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    public class CommanderSelectionController : MonoBehaviour
    {
        private TextMeshProUGUI _summaryText;
        private Transform _camRig;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();

            // Retain live 3D battlefield diorama background
            var gridGo = new GameObject("CmdDioramaGrid");
            var grid = gridGo.AddComponent<Dangal.Grid.GridManager>();
            grid.GenerateMap(MapMode.Skirmish37, 1898);

            var camGo = new GameObject("CmdCameraRig");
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

            BuildUI();
        }

        private void Update()
        {
            if (_camRig != null)
                _camRig.Rotate(Vector3.up, 3.5f * Time.deltaTime, Space.World);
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

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }

            // Keep live 3D background visible (no opaque menu backdrop)
            var header = UITheme.CreateText("Header", canvas.transform, "<color=#E0A840><b>COMMANDER & BATTLEFIELD SETUP</b></color>", 32, UITheme.TextLight, TextAlignmentOptions.Center);
            if (UITheme.DisplayFont != null) header.font = UITheme.DisplayFont;
            header.rectTransform.anchorMin = new Vector2(0, 0.88f);
            header.rectTransform.anchorMax = new Vector2(1, 0.98f);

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

            var modeBtn = UITheme.CreateStyledButton("ModeBtn", optRow.transform, "Cycle Mode (AI / Hotseat / 2v2 / Sandbox)", UITheme.PanelDark, 14);
            modeBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.Mode = (GameMode)(((int)GameSessionConfig.Mode + 1) % 4);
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

            var sumPanel = UITheme.CreatePanel("Summary", canvas.transform, UITheme.PanelDark, new Vector2(0.05f, 0.04f), new Vector2(0.68f, 0.23f), Vector2.zero, Vector2.zero);
            _summaryText = UITheme.CreateText("SumTxt", sumPanel.transform, "", 14, UITheme.TextLight, TextAlignmentOptions.TopLeft);
            _summaryText.rectTransform.offsetMin = new Vector2(14, 8);
            _summaryText.rectTransform.offsetMax = new Vector2(-14, -8);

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
            launchBtn.onClick.AddListener(() => { GameSessionConfig.StoryTutorialMode = false; SceneManager.LoadScene("Battlefield"); });

            RefreshSummary();
        }

        private void RefreshSummary()
        {
            var cmd = DangalDataRegistry.GetCommander(GameSessionConfig.Player1Commander);
            string cmdDetails = cmd != null
                ? $"<color=#E0A840><b>{cmd.CommanderName}</b></color> <color=#B8AC96>({cmd.RoleFocus})</color>\n" +
                  $"• <b>Passive:</b> {cmd.PassiveDescription}\n" +
                  $"• <b>Signature — {cmd.SignatureCardName} (Init {cmd.SignatureInitiative}):</b> {cmd.SignatureDescription}\n"
                : $"<b>Selected Commander (P1):</b> <color=#E0A840>{GameSessionConfig.Player1Commander}</color>\n";

            _summaryText.text =
                cmdDetails +
                $"<size=13><color=#C8B890>Mode: <b>{GameSessionConfig.Mode}</b>  |  Map: <b>{GameSessionConfig.Map}</b>  |  " +
                $"AI: <b>{GameSessionConfig.Difficulty}</b>  |  Baryo Cap (+3): <b>{(GameSessionConfig.CapBaryoIncome ? "ON" : "OFF")}</b></color></size>";
        }
    }
}
