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
        private DisplaySettingsView _displaySettings;
        private ChangelogPanelView _changelogView;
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
                _changelogView?.Hide();
                _displaySettings?.Show();
            });
            AddMenuButton(btnBox.transform, "CREDITS", UITheme.PanelDark, () =>
            {
                _displaySettings?.Hide();
                _changelogView?.Hide();
                _creditsPanel.SetActive(!_creditsPanel.activeSelf);
            });
            AddMenuButton(btnBox.transform, "EXIT", UITheme.PanelDark, Application.Quit);

            // Clickable Version & Studio Credits footer on Main Menu (opens Changelog)
            var verBtnGo = new GameObject("VersionFooterBtn");
            verBtnGo.transform.SetParent(panel.transform, false);
            var verBtnRt = verBtnGo.AddComponent<RectTransform>();
            verBtnRt.anchorMin = new Vector2(0.04f, 0.01f);
            verBtnRt.anchorMax = new Vector2(0.96f, 0.055f);
            verBtnRt.offsetMin = verBtnRt.offsetMax = Vector2.zero;
            var verBtnImg = verBtnGo.AddComponent<Image>();
            verBtnImg.color = new Color(0f, 0f, 0f, 0f);
            var verBtn = verBtnGo.AddComponent<Button>();
            verBtn.onClick.AddListener(() => _changelogView?.Show());
            var verTxt = UITheme.CreateText("VersionFooter", verBtnGo.transform,
                $"<color=#C0B090>DANGAL v{Application.version} (Changelog)  •  LIKHA STUDIO (BSIT 3-5)</color>",
                12, UITheme.TextLight, TextAlignmentOptions.Center);
            verTxt.rectTransform.anchorMin = Vector2.zero;
            verTxt.rectTransform.anchorMax = Vector2.one;
            verTxt.rectTransform.offsetMin = verTxt.rectTransform.offsetMax = Vector2.zero;

            Dangal.Core.DisplaySettingsManager.LoadAndApply();
            _displaySettings = gameObject.AddComponent<DisplaySettingsView>();
            _displaySettings.Build(canvas.transform);
            _changelogView = gameObject.AddComponent<ChangelogPanelView>();
            _changelogView.Build(canvas.transform);

            // Always-visible Changelog summary card on the right side of the Main Menu
            var clCard = PixelUITheme.CreatePixelPanel(
                "MainMenuChangelogCard", canvas.transform,
                PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.70f, 0.12f), new Vector2(0.96f, 0.88f),
                Vector2.zero, Vector2.zero);
            var clHeader = PixelUITheme.CreatePixelPanel(
                "CLHeader", clCard.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(8f, -40f), new Vector2(-8f, -8f));
            PixelUITheme.CreatePixelText("CLTitle", clHeader.transform,
                $"<b>WHAT'S NEW — v{Application.version}</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var clBody = PixelUITheme.CreatePixelText("CLBody", clCard.transform,
                "<color=#88D498><b>[ NEW FEATURES ]</b></color>\n" +
                "• PC Display Settings (Resolution, V-Sync, FPS Cap, MSAA, UI Scale, Brightness, Screen Shake) with 15s revert.\n" +
                "• In-Match Game Menu (ESC / ≡ MENU) & Uncapped Rounds.\n\n" +
                "<color=#88D498><b>[ VISUALS & ENVIRONMENT ]</b></color>\n" +
                "• Hexagonal rivers & calm coastal sea with Simple Water Shader.\n" +
                "• Pitched Filipino Bahay Kubo huts, colonial Municipios, village walls & fences, stylized rocks & forests.\n" +
                "• Full-board weather VFX & wind-driven foliage physics.\n\n" +
                "<color=#88D498><b>[ BALANCE ]</b></color>\n" +
                "• All 9 troops reworked & balanced + 24 Diskarte cards.",
                12.5f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            clBody.rectTransform.anchorMin = new Vector2(0f, 0f);
            clBody.rectTransform.anchorMax = new Vector2(1f, 1f);
            clBody.rectTransform.offsetMin = new Vector2(12f, 48f);
            clBody.rectTransform.offsetMax = new Vector2(-12f, -46f);

            var fullClBtn = PixelUITheme.CreatePixelButton("FullChangelogBtn", clCard.transform, "FULL PATCH HISTORY", PixelUITheme.CobaltBtn, 12f);
            var fclRt = fullClBtn.GetComponent<RectTransform>();
            fclRt.anchorMin = new Vector2(0.08f, 0.02f);
            fclRt.anchorMax = new Vector2(0.92f, 0.085f);
            fclRt.offsetMin = fclRt.offsetMax = Vector2.zero;
            fullClBtn.onClick.AddListener(() => _changelogView?.Show());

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
