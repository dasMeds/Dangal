using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Dangal.Core;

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
}
