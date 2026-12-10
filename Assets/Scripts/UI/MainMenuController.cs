using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Combat;
using Dangal.Core;
using Dangal.Grid;
using Dangal.SaveSystem;
using Dangal.Units;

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
            cam.orthographicSize = 4.45f;

            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.85f, 0.56f, 0.36f);
            RenderSettings.fogDensity = 0.015f;

            var vfx = gameObject.AddComponent<CombatVFXController>();
            StartCoroutine(RunDioramaSkirmish(grid, vfx));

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

            // Left navigation floats cleanly over the live 3D diorama (no opaque box behind buttons)
            var panel = new GameObject("MenuPanel");
            panel.transform.SetParent(canvas.transform, false);
            var prt = panel.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.04f, 0.08f);
            prt.anchorMax = new Vector2(0.35f, 0.92f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;

            var title = UITheme.CreateText("Logo", panel.transform,
                "<color=#E0A840><b>DANGAL</b></color>\n<size=18>POR FUEGO Y DISKARTE</size>\n<size=12><color=#C0B090>LIKHA STUDIO • 2.5D Tactical Tabletop</color></size>",
                44, UITheme.TextLight, TextAlignmentOptions.Center);
            if (UITheme.DisplayFont != null) title.font = UITheme.DisplayFont;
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

            AddMenuButton(btnBox.transform, "GAME MODES (HOTSEAT / 2v2 / SANDBOX)", UITheme.PanelDark, () =>
            {
                GameSessionConfig.Mode = GameMode.LocalHotseat1v1;
                SceneManager.LoadScene("CommanderSelection");
            });

            AddMenuButton(btnBox.transform, "FIELD MANUAL & TUTORIAL", new Color(0.18f, 0.46f, 0.28f), () => SceneManager.LoadScene("Tutorial"));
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
                $"<color=#D8CCB4>DANGAL v{Application.version} (Changelog)  •  LIKHA STUDIO</color>",
                12, UITheme.TextLight, TextAlignmentOptions.Center);
            verTxt.rectTransform.anchorMin = Vector2.zero;
            verTxt.rectTransform.anchorMax = Vector2.one;
            verTxt.rectTransform.offsetMin = verTxt.rectTransform.offsetMax = Vector2.zero;

            Dangal.Core.DisplaySettingsManager.LoadAndApply();
            _displaySettings = gameObject.AddComponent<DisplaySettingsView>();
            _displaySettings.Build(canvas.transform);
            _changelogView = gameObject.AddComponent<ChangelogPanelView>();
            _changelogView.Build(canvas.transform);

            // Sleek translucent vertical Release Feed on the right edge (+ major / - minor)
            BuildReleaseFeed(canvas.transform);

            _creditsPanel = UITheme.CreatePanel("CreditsModal", canvas.transform, new Color(0.08f, 0.10f, 0.12f, 0.64f), new Vector2(0.42f, 0.22f), new Vector2(0.88f, 0.82f), Vector2.zero, Vector2.zero);
            UITheme.CreateText("CredTxt", _creditsPanel.transform,
                $"<b>DANGAL: Por Fuego y Diskarte — v{Application.version}</b>\n<color=#F5C451>LIKHA STUDIO</color>\n\n<b>Development Team</b>\nCarida, Jerwin • Cuadara, Precious Faith • Felix, Cyrus C.\nHaradji, Archie • Lara, Jian Lee • Manalastas, Pat Kristian M.\nRubia, Danielle V. • Santiago, Adrian D.C. • Zyron, Agapito G.",
                18, UITheme.TextLight, TextAlignmentOptions.Center);
            var closeCred = UITheme.CreateStyledButton("CloseCred", _creditsPanel.transform, "CLOSE", UITheme.AccentCrimson, 14);
            var ccrt = closeCred.GetComponent<RectTransform>();
            ccrt.anchorMin = new Vector2(0.35f, 0.05f);
            ccrt.anchorMax = new Vector2(0.65f, 0.16f);
            ccrt.offsetMin = ccrt.offsetMax = Vector2.zero;
            closeCred.onClick.AddListener(() => _creditsPanel.SetActive(false));
            _creditsPanel.SetActive(false);
        }

        private void BuildReleaseFeed(Transform canvasRoot)
        {
            var feedGo = new GameObject("ReleaseFeedPanel");
            feedGo.transform.SetParent(canvasRoot, false);
            var fRt = feedGo.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0.77f, 0.14f);
            fRt.anchorMax = new Vector2(0.985f, 0.88f);
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var fImg = feedGo.AddComponent<Image>();
            fImg.color = new Color(0.04f, 0.04f, 0.05f, 0.22f); // See-through backdrop behind hard-colored changelog cards

            var vlg = feedGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(10, 10, 10, 10);
            vlg.spacing = 6f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandHeight = false;

            var summaries = _changelogView.GetSummaries();
            foreach (var s in summaries)
            {
                int idx = s.Index;
                var rowGo = new GameObject($"ReleaseRow_{idx}");
                rowGo.transform.SetParent(feedGo.transform, false);
                rowGo.AddComponent<LayoutElement>().preferredHeight = 46f;
                var rowImg = rowGo.AddComponent<Image>();
                rowImg.color = new Color(0.20f, 0.24f, 0.29f, 0.96f); // Lighter high-contrast slate card
                var rowOut = rowGo.AddComponent<Outline>();
                rowOut.effectColor = new Color(0.95f, 0.78f, 0.36f, 0.82f);
                rowOut.effectDistance = new Vector2(1f, -1f);

                var btn = rowGo.AddComponent<Button>();
                var cb = btn.colors;
                cb.normalColor = new Color(1f, 1f, 1f, 1f);
                cb.highlightedColor = new Color(1.2f, 1.1f, 0.9f, 1f);
                cb.pressedColor = new Color(0.85f, 0.8f, 0.7f, 1f);
                btn.colors = cb;
                btn.onClick.AddListener(() => _changelogView?.ShowVersionByIndex(idx));

                var rowHlg = rowGo.AddComponent<HorizontalLayoutGroup>();
                rowHlg.padding = new RectOffset(8, 8, 4, 4);
                rowHlg.spacing = 10f;
                rowHlg.childControlWidth = true;
                rowHlg.childControlHeight = true;

                // + for major updates, — for minor patches
                string glyph = s.IsMajor ? "<b>+</b>" : "<b>—</b>";
                Color glyphCol = s.IsMajor ? PixelUITheme.GoldSoft : new Color(0.86f, 0.64f, 0.30f, 0.85f);
                var iconTxt = PixelUITheme.CreatePixelText("Glyph", rowGo.transform, glyph, s.IsMajor ? 22f : 18f, glyphCol, TextAlignmentOptions.Center);
                var ile = iconTxt.gameObject.AddComponent<LayoutElement>();
                ile.preferredWidth = 24f;
                ile.flexibleWidth = 0f;

                string shortTitle = s.Title.Length > 30 ? s.Title.Substring(0, 29) + "…" : s.Title;
                var labelTxt = PixelUITheme.CreatePixelText("Label", rowGo.transform,
                    $"<b><color=#FFFFFF>{s.Version}</color></b>\n<size=11><color=#E2DDD0>{shortTitle}</color></size>",
                    12.5f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
                labelTxt.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            }
        }

        private IEnumerator RunDioramaSkirmish(GridManager grid, CombatVFXController vfx)
        {
            if (grid == null || vfx == null) yield break;

            var allTiles = new List<HexTile>(grid.Tiles.Values);
            var landTiles = new List<HexTile>();
            foreach (var t in allTiles)
                if (t != null && t.Terrain != TerrainType.Ilog)
                    landTiles.Add(t);
            if (landTiles.Count < 6) yield break;

            var p1Types = new[] { UnitType.Tiradores, UnitType.Sandatahan, UnitType.Lantaka };
            var p2Types = new[] { UnitType.GuwardiyaSibil, UnitType.Kabalyero, UnitType.Mangangaso };

            var p1Units = new List<(UnitTokenView view, UnitType type, HexTile tile)>();
            var p2Units = new List<(UnitTokenView view, UnitType type, HexTile tile)>();

            for (int i = 0; i < 3; i++)
            {
                var t1 = landTiles[(i * 3) % landTiles.Count];
                var d1 = DangalDataRegistry.GetUnit(p1Types[i]);
                var v1 = SpawnDioramaToken(i + 1, d1, Faction.Player1, t1);
                p1Units.Add((v1, p1Types[i], t1));

                var t2 = landTiles[(landTiles.Count - 1 - i * 3) % landTiles.Count];
                var d2 = DangalDataRegistry.GetUnit(p2Types[i]);
                var v2 = SpawnDioramaToken(i + 10, d2, Faction.Player2, t2);
                p2Units.Add((v2, p2Types[i], t2));
            }

            yield return new WaitForSeconds(2.0f);

            int step = 0;
            while (this != null && gameObject.activeInHierarchy)
            {
                bool p1Turn = (step % 2 == 0);
                var actors = p1Turn ? p1Units : p2Units;
                var targets = p1Turn ? p2Units : p1Units;

                int aIdx = step % actors.Count;
                int tIdx = (step + 1) % targets.Count;
                var actor = actors[aIdx];
                var target = targets[tIdx];

                if (actor.view != null && target.view != null)
                {
                    // Move actor to a random nearby land tile occasionally
                    if (step % 3 == 0)
                    {
                        var dest = landTiles[Random.Range(0, landTiles.Count)];
                        Vector3 destPos = dest.transform.position + Vector3.up * 0.25f;
                        actor.view.MoveToPosition(destPos, dest.Terrain);
                        yield return new WaitForSeconds(1.85f);
                    }

                    Vector3 from = actor.view.transform.position + Vector3.up * 0.25f;
                    Vector3 to = target.view.transform.position + Vector3.up * 0.25f;

                    if (actor.type == UnitType.Lantaka)
                        vfx.PlayLantakaBlast(from, to);
                    else if (actor.type == UnitType.Tiradores || actor.type == UnitType.GuwardiyaSibil || actor.type == UnitType.Mangangaso)
                        vfx.PlayRifleShot(from, to);
                    else
                    {
                        actor.view.PlayAttackLunge(to);
                        vfx.PlayMeleeStrike(from, to);
                    }
                }

                step++;
                yield return new WaitForSeconds(3.6f);
            }
        }

        private static UnitTokenView SpawnDioramaToken(int id, UnitDefinition def, Faction owner, HexTile tile)
        {
            var go = new GameObject($"Diorama_{owner}_{def.Type}");
            go.transform.position = tile.transform.position + Vector3.up * 0.25f;
            var view = go.AddComponent<UnitTokenView>();
            var sprite = DangalDataRegistry.GetTeamUnitSprite(def.Type, owner) ?? def.TokenSprite;
            view.Initialize(new UnitInstance(id, def, owner, tile.Coord), sprite, DangalDataRegistry.CircleTokenSprite, go.transform.position);
            view.SetShowHudLabels(false);
            return view;
        }

        private static void AddMenuButton(Transform parent, string label, Color col, UnityEngine.Events.UnityAction onClick)
        {
            var btn = UITheme.CreateStyledButton(label, parent, label, col, 16);
            btn.onClick.AddListener(onClick);
        }
    }
}
