using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;

namespace Dangal.UI
{
    public class CommanderSelectionController : MonoBehaviour
    {
        private TextMeshProUGUI _commanderDescText;
        private TextMeshProUGUI _modeValTxt;
        private TextMeshProUGUI _mapValTxt;
        private TextMeshProUGUI _diffValTxt;
        private TextMeshProUGUI _capValTxt;
        private Transform _camRig;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();

            // Reuse exact Field Manual / Main Menu diorama lighting & camera setup
            var light = FindAnyObjectByType<Light>();
            if (light == null)
            {
                var lGo = new GameObject("CmdDioramaSun");
                light = lGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.color = new Color(1.0f, 0.94f, 0.84f);
                light.intensity = 1.4f;
                lGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }
            RenderSettings.ambientLight = new Color(0.55f, 0.56f, 0.60f);

            var gridGo = new GameObject("CmdDioramaGrid");
            var grid = gridGo.AddComponent<GridManager>();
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
            cam.orthographicSize = 4.9f;

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.85f, 0.56f, 0.36f);
            RenderSettings.fogDensity = 0.015f;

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

            var header = UITheme.CreateText("Header", canvas.transform,
                "<color=#FFD766><b>COMMANDER & BATTLEFIELD SETUP</b></color>", 30, UITheme.TextLight, TextAlignmentOptions.Center);
            if (UITheme.DisplayFont != null) header.font = UITheme.DisplayFont;
            header.rectTransform.anchorMin = new Vector2(0, 0.89f);
            header.rectTransform.anchorMax = new Vector2(1, 0.98f);

            // Top: 4 Commander Cards
            var row = new GameObject("CmdRow");
            row.transform.SetParent(canvas.transform, false);
            var rrt = row.AddComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.05f, 0.43f);
            rrt.anchorMax = new Vector2(0.95f, 0.87f);
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 16;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            foreach (var cmd in DangalDataRegistry.Commanders)
            {
                var btn = UITheme.CreateStyledButton($"Cmd_{cmd.Type}", row.transform,
                    cmd.ArtworkSprite != null ? "" :
                    $"<color=#E0A840><b>{cmd.CommanderName}</b></color>\n<size=13>{cmd.RoleFocus}</size>\n\n" +
                    $"<b>Passive:</b> {cmd.PassiveDescription}\n\n" +
                    $"<b>Signature [{cmd.SignatureInitiative}]:</b> {cmd.SignatureCardName}",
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

            // Bottom-Left: Selected Commander Details (separated from Game Mode controls)
            var leftPanel = PixelUITheme.CreatePixelPanel("CommanderDetailsPanel", canvas.transform,
                new Color(0.08f, 0.10f, 0.13f, 0.78f), PixelUITheme.GoldTrim,
                new Vector2(0.05f, 0.05f), new Vector2(0.48f, 0.39f), Vector2.zero, Vector2.zero);

            var leftHdr = PixelUITheme.CreatePixelPanel("LeftHdr", leftPanel.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -30), new Vector2(-2, -2));
            PixelUITheme.CreatePixelText("HdrTxt", leftHdr.transform, "<b>SELECTED COMMANDER</b>", 13f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            _commanderDescText = PixelUITheme.CreatePixelText("CmdDescTxt", leftPanel.transform, "", 14.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _commanderDescText.textWrappingMode = TextWrappingModes.Normal;
            _commanderDescText.rectTransform.offsetMin = new Vector2(14, 10);
            _commanderDescText.rectTransform.offsetMax = new Vector2(-14, -38);

            // Bottom-Right: Game Mode Settings (< Value > arrow selectors) + Action Buttons
            var rightPanel = PixelUITheme.CreatePixelPanel("MatchSettingsPanel", canvas.transform,
                new Color(0.08f, 0.10f, 0.13f, 0.78f), PixelUITheme.GoldTrim,
                new Vector2(0.50f, 0.14f), new Vector2(0.95f, 0.39f), Vector2.zero, Vector2.zero);

            var rightHdr = PixelUITheme.CreatePixelPanel("RightHdr", rightPanel.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, -30), new Vector2(-2, -2));
            PixelUITheme.CreatePixelText("HdrTxt", rightHdr.transform, "<b>MATCH SETTINGS</b>", 13f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var settingsList = new GameObject("SettingsRows");
            settingsList.transform.SetParent(rightPanel.transform, false);
            var slRt = settingsList.AddComponent<RectTransform>();
            slRt.anchorMin = Vector2.zero;
            slRt.anchorMax = Vector2.one;
            slRt.offsetMin = new Vector2(12, 8);
            slRt.offsetMax = new Vector2(-12, -34);
            var vlg = settingsList.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 6;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = true;

            _modeValTxt = AddArrowSelector(settingsList.transform, "Game Mode", delta =>
            {
                int count = 4;
                GameSessionConfig.Mode = (GameMode)(((int)GameSessionConfig.Mode + delta + count) % count);
                if (GameSessionConfig.Mode == GameMode.Campaign2v2 && GameSessionConfig.Map == MapMode.Skirmish37)
                    GameSessionConfig.Map = MapMode.Campaign61;
                RefreshSummary();
            });

            _diffValTxt = AddArrowSelector(settingsList.transform, "AI Difficulty", delta =>
            {
                int count = 3;
                GameSessionConfig.Difficulty = (AIDifficulty)(((int)GameSessionConfig.Difficulty + delta + count) % count);
                RefreshSummary();
            });

            _mapValTxt = AddArrowSelector(settingsList.transform, "Map Symmetry", delta =>
            {
                GameSessionConfig.MirroredMap = !GameSessionConfig.MirroredMap;
                RefreshSummary();
            });

            _capValTxt = AddArrowSelector(settingsList.transform, "Baryo Cap (+3)", delta =>
            {
                GameSessionConfig.CapBaryoIncome = !GameSessionConfig.CapBaryoIncome;
                RefreshSummary();
            });

            var backBtn = PixelUITheme.CreatePixelButton("BackBtn", canvas.transform, "BACK", PixelUITheme.PlaqueDark, 16f);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.50f, 0.05f);
            brt.anchorMax = new Vector2(0.68f, 0.12f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            backBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

            var launchBtn = PixelUITheme.CreatePixelButton("LaunchBtn", canvas.transform, "DEPLOY TO BATTLE", PixelUITheme.CrimsonBtn, 16f);
            var lrt = launchBtn.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.70f, 0.05f);
            lrt.anchorMax = new Vector2(0.95f, 0.12f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            launchBtn.onClick.AddListener(() => { GameSessionConfig.StoryTutorialMode = false; SceneManager.LoadScene("Battlefield"); });

            RefreshSummary();
        }

        private static TextMeshProUGUI AddArrowSelector(Transform parent, string label, Action<int> onStep)
        {
            var row = new GameObject($"Sel_{label}");
            row.transform.SetParent(parent, false);
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var lbl = PixelUITheme.CreatePixelText("Lbl", row.transform, label, 13.5f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var prevBtn = PixelUITheme.CreatePixelButton("Prev", row.transform, "<", PixelUITheme.PlaqueDark, 14f);
            prevBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;
            prevBtn.onClick.AddListener(() => onStep?.Invoke(-1));

            var valBox = PixelUITheme.CreatePixelPanel("ValBox", row.transform, new Color(0.14f, 0.17f, 0.22f, 0.92f), PixelUITheme.GoldTrim,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            valBox.AddComponent<LayoutElement>().preferredWidth = 185f;
            var valTxt = PixelUITheme.CreatePixelText("Val", valBox.transform, "", 13f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var nextBtn = PixelUITheme.CreatePixelButton("Next", row.transform, ">", PixelUITheme.PlaqueDark, 14f);
            nextBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;
            nextBtn.onClick.AddListener(() => onStep?.Invoke(+1));

            return valTxt;
        }

        private void RefreshSummary()
        {
            var cmd = DangalDataRegistry.GetCommander(GameSessionConfig.Player1Commander);
            if (_commanderDescText != null)
            {
                _commanderDescText.text = cmd != null
                    ? $"<color=#FFD766><b>{cmd.CommanderName}</b></color>  <color=#8BE8A5>({cmd.RoleFocus})</color>\n\n" +
                      $"• <b>Passive:</b> {cmd.PassiveDescription}\n\n" +
                      $"• <b>Signature [{cmd.SignatureInitiative}]: <color=#7AD0FF>{cmd.SignatureCardName}</color></b>\n" +
                      $"  {cmd.SignatureDescription}"
                    : $"<b>Selected Commander (P1):</b> <color=#FFD766>{GameSessionConfig.Player1Commander}</color>";
            }

            if (_modeValTxt != null)
            {
                _modeValTxt.text = GameSessionConfig.Mode switch
                {
                    GameMode.SinglePlayerAI => "1v1 vs AI",
                    GameMode.LocalHotseat1v1 => "Hotseat 1v1",
                    GameMode.Campaign2v2 => "Campaign 2v2",
                    GameMode.Sandbox => "Sandbox (99 CP)",
                    _ => GameSessionConfig.Mode.ToString()
                };
            }
            if (_diffValTxt != null) _diffValTxt.text = GameSessionConfig.Difficulty.ToString();
            if (_mapValTxt != null) _mapValTxt.text = GameSessionConfig.MirroredMap ? "Mirrored" : "Asymmetric";
            if (_capValTxt != null) _capValTxt.text = GameSessionConfig.CapBaryoIncome ? "ON" : "OFF";
        }
    }
}
