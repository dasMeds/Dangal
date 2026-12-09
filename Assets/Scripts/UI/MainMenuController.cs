using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.CameraControl;
using Dangal.Core;
using Dangal.Grid;
using Dangal.SaveSystem;

namespace Dangal.UI
{
    /// <summary>
    /// Pixel-art Main Menu with animated 2.5D diorama, Story Tutorial primary CTA,
    /// Continue Saved Match disabled tooltip, and Quality/Accessibility settings.
    /// </summary>
    public class MainMenuController : MonoBehaviour
    {
        private Transform _camRig;
        private GameObject _settingsPanel;
        private GameObject _creditsPanel;

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();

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
            if (cam.GetComponent<PixelRenderPass>() == null)
                cam.gameObject.AddComponent<PixelRenderPass>();

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.85f, 0.56f, 0.36f);
            RenderSettings.fogDensity = 0.02f;

            BuildMenuUI();
        }

        private void Update()
        {
            if (_camRig != null && !GameSessionConfig.ReduceMotion)
                _camRig.Rotate(Vector3.up, 3.2f * Time.deltaTime, Space.World);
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

            var panel = PixelUITheme.CreatePixelPanel("MenuPanel", canvas.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.05f, 0.08f), new Vector2(0.38f, 0.92f), Vector2.zero, Vector2.zero);

            var title = PixelUITheme.CreatePixelText("Logo", panel.transform,
                "<color=#F5C451><b>DANGAL</b></color>\n<size=19>POR FUEGO Y DISKARTE</size>\n<size=12><color=#C0B090>LIKHA STUDIO • Pixel 2.5D Tabletop</color></size>",
                42, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0, 0.76f);
            title.rectTransform.anchorMax = new Vector2(1, 0.98f);

            var btnBox = new GameObject("Buttons");
            btnBox.transform.SetParent(panel.transform, false);
            var brt = btnBox.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.09f, 0.05f);
            brt.anchorMax = new Vector2(0.91f, 0.74f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            var vlg = btnBox.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 8;
            vlg.childForceExpandHeight = true;

            AddMenuButton(btnBox.transform, "STORY TUTORIAL: ANG HULING PULONG", PixelUITheme.GoldTrim, () =>
            {
                GameSessionConfig.StoryTutorialMode = true;
                GameSessionConfig.ShowTutorialGuide = true;
                GameSessionConfig.Mode = GameMode.SinglePlayerAI;
                GameSessionConfig.Map = MapMode.Campaign61;
                GameSessionConfig.LoadSavedMatch = false;
                SceneManager.LoadScene("Battlefield");
            });

            AddMenuButton(btnBox.transform, "PLAY (1v1 SKIRMISH vs AI)", PixelUITheme.CrimsonBtn, () =>
            {
                GameSessionConfig.StoryTutorialMode = false;
                GameSessionConfig.Mode = GameMode.SinglePlayerAI;
                GameSessionConfig.LoadSavedMatch = false;
                SceneManager.LoadScene("CommanderSelection");
            });

            bool hasSave = SaveManager.HasSaveFile();
            var contBtn = AddMenuButton(btnBox.transform,
                hasSave ? "CONTINUE SAVED MATCH" : "CONTINUE SAVED MATCH <size=11>(No saved match found)</size>",
                PixelUITheme.PlaqueDark, () =>
                {
                    GameSessionConfig.LoadSavedMatch = true;
                    SceneManager.LoadScene("Battlefield");
                });
            contBtn.interactable = hasSave;

            AddMenuButton(btnBox.transform, "GAME MODES (HOTSEAT / 2v2)", PixelUITheme.PlaqueDark, () =>
            {
                GameSessionConfig.StoryTutorialMode = false;
                GameSessionConfig.Mode = GameMode.LocalHotseat1v1;
                GameSessionConfig.LoadSavedMatch = false;
                SceneManager.LoadScene("CommanderSelection");
            });

            AddMenuButton(btnBox.transform, "FIELD MANUAL & RULES", PixelUITheme.CobaltBtn, () => SceneManager.LoadScene("Tutorial"));
            AddMenuButton(btnBox.transform, "SETTINGS", PixelUITheme.PlaqueDark, () => { if (_settingsPanel != null) _settingsPanel.SetActive(!_settingsPanel.activeSelf); });
            AddMenuButton(btnBox.transform, "CREDITS", PixelUITheme.PlaqueDark, () => { if (_creditsPanel != null) _creditsPanel.SetActive(!_creditsPanel.activeSelf); });
            AddMenuButton(btnBox.transform, "EXIT", PixelUITheme.PlaqueDark, () => Application.Quit());

            BuildSettingsModal(canvas.transform);
            BuildCreditsModal(canvas.transform);
        }

        private Button AddMenuButton(Transform parent, string label, Color bg, System.Action onClick)
        {
            var btn = PixelUITheme.CreatePixelButton($"Btn_{label}", parent, label, bg, 14f);
            btn.onClick.AddListener(() => onClick?.Invoke());
            return btn;
        }

        private void BuildSettingsModal(Transform canvas)
        {
            _settingsPanel = PixelUITheme.CreatePixelPanel("SettingsModal", canvas, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.42f, 0.24f), new Vector2(0.86f, 0.78f), Vector2.zero, Vector2.zero);

            var txt = PixelUITheme.CreatePixelText("SetTxt", _settingsPanel.transform,
                "<color=#F5C451><b>SETTINGS</b></color>\n\n" +
                "• <b>Pixel 2.5D Render:</b> Toggle Native / 360p / 270p Point pass.\n" +
                "• <b>Reduce Motion:</b> Disables camera drift & screen shake.\n" +
                "• <b>Hotkeys:</b> WASD Pan | Scroll Zoom | Q/E Rotate | Tab Cycle | Ctrl+Z Undo.",
                15f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            txt.rectTransform.offsetMin = new Vector2(18, 120);

            var qualBtn = PixelUITheme.CreatePixelButton("QualBtn", _settingsPanel.transform,
                $"Pixel Pass: {QualityLabel(GameSessionConfig.AmbientQualityLevel)}", PixelUITheme.CobaltBtn, 14f);
            var qrt = qualBtn.GetComponent<RectTransform>();
            qrt.anchorMin = new Vector2(0.06f, 0.18f);
            qrt.anchorMax = new Vector2(0.48f, 0.32f);
            qrt.offsetMin = qrt.offsetMax = Vector2.zero;
            qualBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.AmbientQualityLevel = (GameSessionConfig.AmbientQualityLevel + 1) % 3;
                qualBtn.GetComponentInChildren<TextMeshProUGUI>().text = $"Pixel Pass: {QualityLabel(GameSessionConfig.AmbientQualityLevel)}";
            });

            var motBtn = PixelUITheme.CreatePixelButton("MotBtn", _settingsPanel.transform,
                $"Reduce Motion: {(GameSessionConfig.ReduceMotion ? "ON" : "OFF")}", PixelUITheme.PlaqueDark, 14f);
            var mrt = motBtn.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.52f, 0.18f);
            mrt.anchorMax = new Vector2(0.94f, 0.32f);
            mrt.offsetMin = mrt.offsetMax = Vector2.zero;
            motBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.ReduceMotion = !GameSessionConfig.ReduceMotion;
                motBtn.GetComponentInChildren<TextMeshProUGUI>().text = $"Reduce Motion: {(GameSessionConfig.ReduceMotion ? "ON" : "OFF")}";
            });

            var close = PixelUITheme.CreatePixelButton("CloseSet", _settingsPanel.transform, "CLOSE", PixelUITheme.CrimsonBtn, 14f);
            var crt = close.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.35f, 0.04f);
            crt.anchorMax = new Vector2(0.65f, 0.14f);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            close.onClick.AddListener(() => _settingsPanel.SetActive(false));
            _settingsPanel.SetActive(false);
        }

        private static string QualityLabel(int lvl) => lvl switch { 0 => "Off (Native)", 1 => "Low (640x360)", _ => "High (480x270)" };

        private void BuildCreditsModal(Transform canvas)
        {
            _creditsPanel = PixelUITheme.CreatePixelPanel("CreditsModal", canvas, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.42f, 0.28f), new Vector2(0.86f, 0.72f), Vector2.zero, Vector2.zero);
            PixelUITheme.CreatePixelText("CredTxt", _creditsPanel.transform,
                "<color=#F5C451><b>CREDITS — LIKHA STUDIO</b></color>\n\n" +
                "<b>DANGAL: Por Fuego y Diskarte</b>\n" +
                "Tactical Hex-and-Counter Wargame set in the late Spanish-colonial / revolutionary Philippines.\n" +
                "Historical role-driven storytelling with no real-person names.",
                16f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            var close = PixelUITheme.CreatePixelButton("CloseCred", _creditsPanel.transform, "CLOSE", PixelUITheme.CrimsonBtn, 14f);
            var crt = close.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.35f, 0.06f);
            crt.anchorMax = new Vector2(0.65f, 0.18f);
            crt.offsetMin = crt.offsetMax = Vector2.zero;
            close.onClick.AddListener(() => _creditsPanel.SetActive(false));
            _creditsPanel.SetActive(false);
        }
    }
}
