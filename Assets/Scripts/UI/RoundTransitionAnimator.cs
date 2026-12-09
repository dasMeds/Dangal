using System.Collections;
using TMPro;
using UnityEngine;

namespace Dangal.UI
{
    /// <summary>
    /// Ceremonial pixel-art Round Transition banner sliding across the top-center without blocking the battlefield.
    /// Gates UI input briefly during the unfurl and restores immediately when cleared.
    /// </summary>
    public class RoundTransitionAnimator : MonoBehaviour
    {
        private GameObject _bannerObj;
        private RectTransform _bannerRt;
        private TextMeshProUGUI _bannerText;
        private Coroutine _routine;

        public bool IsTransitioning { get; private set; }

        public void Build(Transform canvasTransform)
        {
            _bannerObj = PixelUITheme.CreatePixelPanel("RoundTransitionBanner", canvasTransform, PixelUITheme.HeaderBar, PixelUITheme.GoldSoft,
                new Vector2(0.26f, 1), new Vector2(0.74f, 1), new Vector2(0, -108), new Vector2(0, -56));
            _bannerRt = _bannerObj.GetComponent<RectTransform>();
            _bannerText = PixelUITheme.CreatePixelText("RoundBannerTxt", _bannerObj.transform, "", 16f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);
            _bannerObj.SetActive(false);
        }

        public void PlayRoundBanner(int round, string weatherName)
        {
            if (_bannerObj == null) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(TransitionCoroutine(round, weatherName));
        }

        private IEnumerator TransitionCoroutine(int round, string weatherName)
        {
            IsTransitioning = true;
            _bannerObj.SetActive(true);
            _bannerText.text = $"<b>ROUND {round} — COMMAND & WEATHER PHASE</b>\n<size=11><color=#EFE6D2>Active Weather: {weatherName}</color></size>";

            // Slide down into view
            float t = 0f;
            float slideIn = 0.22f;
            while (t < slideIn)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / slideIn);
                float y = Mathf.Lerp(40f, 0f, u * u * (3f - 2f * u));
                _bannerRt.anchoredPosition = new Vector2(0, y - 82f);
                yield return null;
            }

            yield return new WaitForSeconds(0.85f);

            // Slide back up
            t = 0f;
            float slideOut = 0.20f;
            while (t < slideOut)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / slideOut);
                float y = Mathf.Lerp(0f, 55f, u * u);
                _bannerRt.anchoredPosition = new Vector2(0, y - 82f);
                yield return null;
            }

            _bannerObj.SetActive(false);
            IsTransitioning = false;
            _routine = null;
        }
    }
}
