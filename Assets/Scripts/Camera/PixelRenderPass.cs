using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.CameraControl
{
    /// <summary>
    /// Renders the 3D tabletop world to a low-resolution Point-filtered RenderTexture
    /// (640x360 or 480x270) for authentic Pixel-Rendered 2.5D visuals while keeping UI razor-sharp.
    /// </summary>
    public class PixelRenderPass : MonoBehaviour
    {
        private UnityEngine.Camera _worldCam;
        private RenderTexture _rt;
        private RawImage _displayImg;
        private GameObject _backdropCanvasGo;
        private int _lastQuality = -1;

        private void Start()
        {
            _worldCam = GetComponent<UnityEngine.Camera>() ?? UnityEngine.Camera.main;
            ApplyQuality(GameSessionConfig.AmbientQualityLevel);
        }

        public void ApplyQuality(int qualityLevel)
        {
            if (_worldCam == null) return;
            _lastQuality = qualityLevel;

            if (qualityLevel <= 0)
            {
                _worldCam.targetTexture = null;
                if (_backdropCanvasGo != null) _backdropCanvasGo.SetActive(false);
                return;
            }

            int w = qualityLevel == 1 ? 640 : 480;
            int h = qualityLevel == 1 ? 360 : 270;

            if (_rt != null)
            {
                _worldCam.targetTexture = null;
                _rt.Release();
                Destroy(_rt);
            }

            _rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32)
            {
                filterMode = FilterMode.Point,
                useMipMap = false,
                autoGenerateMips = false
            };
            _rt.Create();
            _worldCam.targetTexture = _rt;

            if (_backdropCanvasGo == null)
            {
                _backdropCanvasGo = new GameObject("PixelRenderDisplayCanvas");
                var c = _backdropCanvasGo.AddComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = -100;
                var imgGo = new GameObject("PixelWorldQuad");
                imgGo.transform.SetParent(_backdropCanvasGo.transform, false);
                var rt = imgGo.AddComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                _displayImg = imgGo.AddComponent<RawImage>();
                _displayImg.raycastTarget = false;
            }

            _backdropCanvasGo.SetActive(true);
            _displayImg.texture = _rt;
        }

        private void Update()
        {
            if (_lastQuality != GameSessionConfig.AmbientQualityLevel)
                ApplyQuality(GameSessionConfig.AmbientQualityLevel);
        }

        private void OnDestroy()
        {
            if (_worldCam != null) _worldCam.targetTexture = null;
            if (_rt != null) { _rt.Release(); Destroy(_rt); }
            if (_backdropCanvasGo != null) Destroy(_backdropCanvasGo);
        }
    }
}
