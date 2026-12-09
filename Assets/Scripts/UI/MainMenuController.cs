using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Grid;
using Dangal.SaveSystem;

namespace Dangal.UI
{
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

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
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

            AddMenuButton(btnBox.transform, "TUTORIAL (GUIDED CAMPAIGN)", new Color(0.18f, 0.46f, 0.28f), () =>
            {
                GameSessionConfig.Mode = GameMode.SinglePlayerAI;
                GameSessionConfig.Player1Commander = CommanderType.AngSupremo;
                GameSessionConfig.Player2Commander = CommanderType.AngHeneral;
                GameSessionConfig.ShowTutorialGuide = true;
                GameSessionConfig.StoryTutorialMode = true;
                SceneManager.LoadScene("Battlefield");
            });

            AddMenuButton(btnBox.transform, "FIELD MANUAL & RULES", UITheme.PanelDark, () => SceneManager.LoadScene("Tutorial"));
            AddMenuButton(btnBox.transform, "SETTINGS", UITheme.PanelDark, () =>
            {
                if (_creditsPanel != null) _creditsPanel.SetActive(false);
                _settingsPanel.SetActive(!_settingsPanel.activeSelf);
            });
            AddMenuButton(btnBox.transform, "CREDITS", UITheme.PanelDark, () =>
            {
                if (_settingsPanel != null) _settingsPanel.SetActive(false);
                _creditsPanel.SetActive(!_creditsPanel.activeSelf);
            });
            AddMenuButton(btnBox.transform, "EXIT", UITheme.PanelDark, Application.Quit);

            // Visible Version & Studio Credits footer on Main Menu
            var verTxt = UITheme.CreateText("VersionFooter", panel.transform,
                $"<color=#C0B090>DANGAL v{Application.version}  •  LIKHA STUDIO (BSIT 3-5)</color>",
                12, UITheme.TextLight, TextAlignmentOptions.Center);
            verTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.01f);
            verTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.055f);
            verTxt.rectTransform.offsetMin = verTxt.rectTransform.offsetMax = Vector2.zero;

            _settingsPanel = UITheme.CreatePanel("SettingsModal", canvas.transform, UITheme.PanelDark, new Vector2(0.42f, 0.3f), new Vector2(0.88f, 0.75f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("SetTxt", _settingsPanel.transform,
                "<b>SETTINGS</b>\n\n• Controls: WASD / Right-Drag to Pan | Scroll to Zoom | Q/E to Rotate | R to Reset Camera\n• Resolution & URP Quality: Desktop Optimized\n• Optional Baryo Cap can be toggled in Commander Selection.",
                18, UITheme.TextLight, TextAlignmentOptions.TopLeft);
            var closeSet = UITheme.CreateStyledButton("CloseSet", _settingsPanel.transform, "CLOSE", UITheme.AccentCrimson, 14);
            var csrt = closeSet.GetComponent<RectTransform>();
            csrt.anchorMin = new Vector2(0.35f, 0.06f);
            csrt.anchorMax = new Vector2(0.65f, 0.20f);
            csrt.offsetMin = csrt.offsetMax = Vector2.zero;
            closeSet.onClick.AddListener(() => _settingsPanel.SetActive(false));
            _settingsPanel.SetActive(false);

            _creditsPanel = UITheme.CreatePanel("CreditsModal", canvas.transform, UITheme.PanelDark, new Vector2(0.42f, 0.22f), new Vector2(0.88f, 0.82f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("CredTxt", _creditsPanel.transform,
                $"<b>DANGAL: Por Fuego y Diskarte — v{Application.version}</b>\n<color=#E0A840>LIKHA STUDIO — BSIT 3-5</color>\n\n<b>Development Team</b>\nCarida, Jerwin • Cuadara, Precious Faith • Felix, Cyrus C.\nHaradji, Archie • Lara, Jian Lee • Manalastas, Pat Kristian M.\nRubia, Danielle V. • Santiago, Adrian D.C. • Zyron, Agapito G.",
                18, UITheme.TextLight, TextAlignmentOptions.Center);
            var closeCred = UITheme.CreateStyledButton("CloseCred", _creditsPanel.transform, "CLOSE", UITheme.AccentCrimson, 14);
            var ccrt = closeCred.GetComponent<RectTransform>();
            ccrt.anchorMin = new Vector2(0.35f, 0.05f);
            ccrt.anchorMax = new Vector2(0.65f, 0.16f);
            ccrt.offsetMin = ccrt.offsetMax = Vector2.zero;
            closeCred.onClick.AddListener(() => _creditsPanel.SetActive(false));
            _creditsPanel.SetActive(false);
        }

        private static void AddMenuButton(Transform parent, string label, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var btn = UITheme.CreateStyledButton(label, parent, label, col, 16);
            btn.onClick.AddListener(onClick);
        }
    }
}
