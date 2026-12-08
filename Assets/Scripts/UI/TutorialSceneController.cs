using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Dangal.UI
{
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

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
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
