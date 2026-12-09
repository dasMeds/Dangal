using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Pixel-art Commander & Battlefield Setup with highlighted Commander cards,
    /// dedicated detail panel, segmented option selectors (no Cycle buttons), and readable summary.
    /// </summary>
    public class CommanderSelectionController : MonoBehaviour
    {
        private TextMeshProUGUI _detailText;
        private TextMeshProUGUI _summaryText;
        private readonly Dictionary<CommanderType, GameObject> _cmdHighlights = new Dictionary<CommanderType, GameObject>();
        private readonly List<(Button btn, System.Func<bool> isActive)> _segmentedRefresh = new List<(Button, System.Func<bool>)>();

        private void Start()
        {
            DangalDataRegistry.EnsureInitialized();
            BuildUI();
            RefreshAll();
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

            PixelUITheme.CreatePixelPanel("BG", canvas.transform, new Color(0.09f, 0.07f, 0.06f, 1f), PixelUITheme.GoldTrim,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var header = PixelUITheme.CreatePixelText("Header", canvas.transform, "<color=#F5C451><b>COMMANDER & BATTLEFIELD SETUP</b></color>",
                28f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            header.rectTransform.anchorMin = new Vector2(0, 0.90f);
            header.rectTransform.anchorMax = new Vector2(1, 0.99f);

            // Commander Cards Row (no-text art + dynamic title/passive/signature overlay)
            var row = new GameObject("CmdRow");
            row.transform.SetParent(canvas.transform, false);
            var rrt = row.AddComponent<RectTransform>();
            rrt.anchorMin = new Vector2(0.04f, 0.50f);
            rrt.anchorMax = new Vector2(0.96f, 0.89f);
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            foreach (var cmd in DangalDataRegistry.Commanders)
            {
                var cardPanel = PixelUITheme.CreatePixelPanel($"Cmd_{cmd.Type}", row.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                    Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

                var selGlow = PixelUITheme.CreatePixelPanel("SelGlow", cardPanel.transform, Color.clear, PixelUITheme.GoldSoft,
                    Vector2.zero, Vector2.one, new Vector2(-4, -4), new Vector2(4, 4));
                selGlow.GetComponent<Image>().raycastTarget = false;
                _cmdHighlights[cmd.Type] = selGlow;

                if (cmd.ArtworkSprite != null)
                {
                    var artGo = new GameObject("Art");
                    artGo.transform.SetParent(cardPanel.transform, false);
                    var artRt = artGo.AddComponent<RectTransform>();
                    artRt.anchorMin = new Vector2(0.05f, 0.24f);
                    artRt.anchorMax = new Vector2(0.95f, 0.95f);
                    artRt.offsetMin = artRt.offsetMax = Vector2.zero;
                    var img = artGo.AddComponent<Image>();
                    img.sprite = cmd.ArtworkSprite;
                    img.preserveAspect = true;
                }

                var foot = PixelUITheme.CreatePixelPanel("Foot", cardPanel.transform, new Color(0.08f, 0.06f, 0.05f, 0.92f), PixelUITheme.GoldTrim,
                    new Vector2(0.03f, 0.02f), new Vector2(0.97f, 0.24f), Vector2.zero, Vector2.zero);
                PixelUITheme.CreatePixelText("CmdLbl", foot.transform,
                    $"<color=#F5C451><b>{cmd.CommanderName}</b></color>\n<size=11>Sig [{cmd.SignatureInitiative}]: {cmd.SignatureCardName}</size>",
                    13f, PixelUITheme.TextLight, TextAlignmentOptions.Center);

                var btn = cardPanel.AddComponent<Button>();
                var captured = cmd.Type;
                btn.onClick.AddListener(() =>
                {
                    GameSessionConfig.Player1Commander = captured;
                    RefreshAll();
                });
            }

            // Commander Detail Panel (Center Left)
            var detailBox = PixelUITheme.CreatePixelPanel("CmdDetailBox", canvas.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.04f, 0.24f), new Vector2(0.49f, 0.48f), Vector2.zero, Vector2.zero);
            _detailText = PixelUITheme.CreatePixelText("DetailTxt", detailBox.transform, "", 14f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);

            // Segmented Selectors (Center Right — no hidden Cycle buttons)
            var optBox = PixelUITheme.CreatePixelPanel("OptBox", canvas.transform, PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.51f, 0.24f), new Vector2(0.96f, 0.48f), Vector2.zero, Vector2.zero);
            var ovlg = optBox.AddComponent<VerticalLayoutGroup>();
            ovlg.spacing = 6;
            ovlg.padding = new RectOffset(10, 10, 10, 10);
            ovlg.childForceExpandHeight = true;

            BuildSegmentedRow(optBox.transform, "Mode:", new (string, System.Action, System.Func<bool>)[]
            {
                ("vs AI", () => { GameSessionConfig.Mode = GameMode.SinglePlayerAI; RefreshAll(); }, () => GameSessionConfig.Mode == GameMode.SinglePlayerAI),
                ("Hotseat", () => { GameSessionConfig.Mode = GameMode.LocalHotseat1v1; RefreshAll(); }, () => GameSessionConfig.Mode == GameMode.LocalHotseat1v1),
                ("2v2", () => { GameSessionConfig.Mode = GameMode.Campaign2v2; if (GameSessionConfig.Map == MapMode.Skirmish37) GameSessionConfig.Map = MapMode.Campaign61; RefreshAll(); }, () => GameSessionConfig.Mode == GameMode.Campaign2v2)
            });

            BuildSegmentedRow(optBox.transform, "Map:", new (string, System.Action, System.Func<bool>)[]
            {
                ("37 Hex", () => { GameSessionConfig.Map = MapMode.Skirmish37; RefreshAll(); }, () => GameSessionConfig.Map == MapMode.Skirmish37),
                ("61 Hex", () => { GameSessionConfig.Map = MapMode.Campaign61; RefreshAll(); }, () => GameSessionConfig.Map == MapMode.Campaign61),
                ("91 Hex", () => { GameSessionConfig.Map = MapMode.FullCampaign91; RefreshAll(); }, () => GameSessionConfig.Map == MapMode.FullCampaign91)
            });

            BuildSegmentedRow(optBox.transform, "AI:", new (string, System.Action, System.Func<bool>)[]
            {
                ("Easy", () => { GameSessionConfig.Difficulty = AIDifficulty.Easy; RefreshAll(); }, () => GameSessionConfig.Difficulty == AIDifficulty.Easy),
                ("Normal", () => { GameSessionConfig.Difficulty = AIDifficulty.Normal; RefreshAll(); }, () => GameSessionConfig.Difficulty == AIDifficulty.Normal),
                ("Hard", () => { GameSessionConfig.Difficulty = AIDifficulty.Hard; RefreshAll(); }, () => GameSessionConfig.Difficulty == AIDifficulty.Hard)
            });

            BuildSegmentedRow(optBox.transform, "Baryo Cap:", new (string, System.Action, System.Func<bool>)[]
            {
                ("Uncapped", () => { GameSessionConfig.CapBaryoIncome = false; RefreshAll(); }, () => !GameSessionConfig.CapBaryoIncome),
                ("Cap 3 CP", () => { GameSessionConfig.CapBaryoIncome = true; RefreshAll(); }, () => GameSessionConfig.CapBaryoIncome)
            });

            // Readable Summary Card
            var sumPanel = PixelUITheme.CreatePixelPanel("SummaryPanel", canvas.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0.04f, 0.13f), new Vector2(0.96f, 0.22f), Vector2.zero, Vector2.zero);
            _summaryText = PixelUITheme.CreatePixelText("Summary", sumPanel.transform, "", 16f, PixelUITheme.TextLight, TextAlignmentOptions.Center);

            var backBtn = PixelUITheme.CreatePixelButton("BackBtn", canvas.transform, "BACK TO MENU", PixelUITheme.PlaqueDark, 16f);
            var brt = backBtn.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.15f, 0.03f);
            brt.anchorMax = new Vector2(0.42f, 0.11f);
            brt.offsetMin = brt.offsetMax = Vector2.zero;
            backBtn.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

            var launchBtn = PixelUITheme.CreatePixelButton("LaunchBtn", canvas.transform, "DEPLOY TO BATTLEFIELD >>", PixelUITheme.CrimsonBtn, 18f);
            var lrt = launchBtn.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.46f, 0.03f);
            lrt.anchorMax = new Vector2(0.85f, 0.11f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            launchBtn.onClick.AddListener(() =>
            {
                GameSessionConfig.StoryTutorialMode = false;
                GameSessionConfig.LoadSavedMatch = false;
                SceneManager.LoadScene("Battlefield");
            });
        }

        private void BuildSegmentedRow(Transform parent, string label, (string text, System.Action onClick, System.Func<bool> isActive)[] options)
        {
            var row = new GameObject($"Row_{label}");
            row.transform.SetParent(parent, false);
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var lbl = PixelUITheme.CreatePixelText("Lbl", row.transform, $"<b>{label}</b>", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Left);
            var le = lbl.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 95;

            foreach (var opt in options)
            {
                var btn = PixelUITheme.CreatePixelButton($"Opt_{opt.text}", row.transform, opt.text, PixelUITheme.PlaqueDark, 13f);
                var cb = opt.onClick;
                btn.onClick.AddListener(() => cb?.Invoke());
                _segmentedRefresh.Add((btn, opt.isActive));
            }
        }

        private void RefreshAll()
        {
            foreach (var kvp in _cmdHighlights)
                if (kvp.Value != null) kvp.Value.SetActive(kvp.Key == GameSessionConfig.Player1Commander);

            foreach (var (btn, isActive) in _segmentedRefresh)
            {
                if (btn == null) continue;
                var img = btn.GetComponent<Image>();
                if (img != null) img.color = isActive() ? new Color(1.0f, 0.86f, 0.42f, 1f) : new Color(0.70f, 0.66f, 0.60f, 1f);
            }

            var cmd = DangalDataRegistry.GetCommander(GameSessionConfig.Player1Commander);
            if (_detailText != null && cmd != null)
            {
                _detailText.text =
                    $"<color=#F5C451><b>{cmd.CommanderName}</b></color> — <i>{cmd.RoleFocus}</i>\n" +
                    $"• <b>Passive:</b> {cmd.PassiveDescription}\n" +
                    $"• <b>Signature [{cmd.SignatureInitiative}]: {cmd.SignatureCardName}</b> — {cmd.SignatureDescription}";
            }

            string modeStr = GameSessionConfig.Mode switch
            {
                GameMode.SinglePlayerAI => $"vs AI ({GameSessionConfig.Difficulty})",
                GameMode.LocalHotseat1v1 => "Local Hotseat (1v1)",
                _ => "Campaign 2v2"
            };
            string mapStr = GameSessionConfig.Map switch
            {
                MapMode.Skirmish37 => "Skirmish (37 Hexes)",
                MapMode.Campaign61 => "Campaign (61 Hexes)",
                _ => "Full Campaign (91 Hexes)"
            };
            string capStr = GameSessionConfig.CapBaryoIncome ? "Baryo Cap: 3 CP" : "Baryo Income: Uncapped";

            if (_summaryText != null)
                _summaryText.text = $"Commander: <color=#F5C451><b>{cmd?.CommanderName}</b></color>  ·  Mode: <b>{modeStr}</b>  ·  Map: <b>{mapStr}</b>  ·  {capStr}";
        }
    }
}
