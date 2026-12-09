using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Cards;

namespace Dangal.UI
{
    /// <summary>
    /// Ceremonial center-screen Round Transition Cutscene displaying Round number,
    /// active Weather card artwork & rules, and round income before settling cleanly.
    /// Gates board input during the brief cutscene and restores immediately afterward.
    /// </summary>
    public class RoundTransitionAnimator : MonoBehaviour
    {
        private GameObject _backdropObj;
        private Image _backdropImg;
        private GameObject _bannerObj;
        private RectTransform _bannerRt;
        private Image _weatherThumb;
        private TextMeshProUGUI _titleText;
        private TextMeshProUGUI _subtitleText;
        private Coroutine _routine;

        public bool IsTransitioning { get; private set; }

        public void Build(Transform canvasTransform)
        {
            _backdropObj = new GameObject("RoundCutsceneBackdrop");
            _backdropObj.transform.SetParent(canvasTransform, false);
            var bdrt = _backdropObj.AddComponent<RectTransform>();
            bdrt.anchorMin = Vector2.zero;
            bdrt.anchorMax = Vector2.one;
            bdrt.offsetMin = bdrt.offsetMax = Vector2.zero;
            _backdropImg = _backdropObj.AddComponent<Image>();
            _backdropImg.color = new Color(0.03f, 0.02f, 0.02f, 0f);
            _backdropObj.SetActive(false);

            _bannerObj = PixelUITheme.CreatePixelPanel("RoundCutsceneBanner", canvasTransform, PixelUITheme.HeaderBar, PixelUITheme.GoldSoft,
                new Vector2(0.22f, 0.36f), new Vector2(0.78f, 0.66f), Vector2.zero, Vector2.zero);
            _bannerRt = _bannerObj.GetComponent<RectTransform>();

            var iconFrame = PixelUITheme.CreatePixelPanel("WeatherThumbFrame", _bannerObj.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0.03f, 0.12f), new Vector2(0.20f, 0.88f), Vector2.zero, Vector2.zero);
            var imgGo = new GameObject("WeatherThumb");
            imgGo.transform.SetParent(iconFrame.transform, false);
            var irt = imgGo.AddComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(4, 4);
            irt.offsetMax = new Vector2(-4, -4);
            _weatherThumb = imgGo.AddComponent<Image>();
            _weatherThumb.preserveAspect = true;

            _titleText = PixelUITheme.CreatePixelText("CutsceneTitle", _bannerObj.transform, "", 28f, PixelUITheme.GoldSoft, TextAlignmentOptions.Left);
            _titleText.rectTransform.anchorMin = new Vector2(0.22f, 0.52f);
            _titleText.rectTransform.anchorMax = new Vector2(0.97f, 0.92f);

            _subtitleText = PixelUITheme.CreatePixelText("CutsceneSub", _bannerObj.transform, "", 15f, PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _subtitleText.rectTransform.anchorMin = new Vector2(0.22f, 0.08f);
            _subtitleText.rectTransform.anchorMax = new Vector2(0.97f, 0.54f);

            _bannerObj.SetActive(false);
        }

        public void PlayRoundBanner(int round, WeatherCardDefinition weather, string incomeNote = "")
        {
            if (_bannerObj == null) return;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(TransitionCoroutine(round, weather, incomeNote));
        }

        private IEnumerator TransitionCoroutine(int round, WeatherCardDefinition weather, string incomeNote)
        {
            IsTransitioning = true;
            _backdropObj.SetActive(true);
            _bannerObj.SetActive(true);

            string wName = weather != null ? $"{weather.WeatherName} ({weather.Subtitle})" : "Maaliwalas";
            string wRule = weather != null ? weather.CombatUnitEffectsText : "Standard rules apply.";
            if (_weatherThumb != null)
            {
                _weatherThumb.sprite = weather?.ArtworkSprite;
                _weatherThumb.color = weather?.ArtworkSprite != null ? Color.white : new Color(1, 1, 1, 0.2f);
            }

            _titleText.text = $"<b>ROUND {round} — COMMAND & WEATHER</b>";
            _subtitleText.text = $"<b>Weather:</b> <color=#F5C451>{wName}</color>\n{wRule}" +
                                 (string.IsNullOrEmpty(incomeNote) ? "" : $"\n<color=#88E098>{incomeNote}</color>");

            // Unfurl in
            float t = 0f;
            float inDur = 0.28f;
            while (t < inDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / inDur);
                float ease = u * u * (3f - 2f * u);
                _bannerRt.localScale = Vector3.Lerp(new Vector3(0.85f, 0.15f, 1f), Vector3.one, ease);
                _backdropImg.color = new Color(0.03f, 0.02f, 0.02f, Mathf.Lerp(0f, 0.56f, ease));
                yield return null;
            }
            _bannerRt.localScale = Vector3.one;

            yield return new WaitForSeconds(1.25f);

            // Fade/collapse out
            t = 0f;
            float outDur = 0.22f;
            while (t < outDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / outDur);
                _bannerRt.localScale = Vector3.Lerp(Vector3.one, new Vector3(1.04f, 0f, 1f), u * u);
                _backdropImg.color = new Color(0.03f, 0.02f, 0.02f, Mathf.Lerp(0.56f, 0f, u));
                yield return null;
            }

            _bannerObj.SetActive(false);
            _backdropObj.SetActive(false);
            IsTransitioning = false;
            _routine = null;
        }
    }
}
