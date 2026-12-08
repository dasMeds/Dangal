using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Gameplay;

namespace Dangal.UI
{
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

            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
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
}
