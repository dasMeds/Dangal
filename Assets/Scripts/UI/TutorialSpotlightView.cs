using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Dangal.UI
{
    public enum SpotlightArrowDir
    {
        None,
        Up,
        Down,
        Left,
        Right
    }

    /// <summary>
    /// Guided Tutorial spotlight overlay: dims the background slightly, highlights a target UI module
    /// with a pulsing golden border, and shows a directional arrow + explanation box.
    /// </summary>
    public class TutorialSpotlightView : MonoBehaviour
    {
        private GameObject _root;
        private Image _dimBg;
        private RectTransform _highlightRt;
        private GameObject _highlightObj;
        private RectTransform _boxRt;
        private TextMeshProUGUI _titleTxt;
        private TextMeshProUGUI _bodyTxt;
        private TextMeshProUGUI _arrowTxt;
        private Button _nextBtn;
        private Button _skipAllBtn;
        private Action _onNext;
        private Action _onSkipAll;

        public bool IsOpen => _root != null && _root.activeSelf;

        public void Initialize(Transform parentCanvas, Action onSkipAll)
        {
            _onSkipAll = onSkipAll;

            _root = new GameObject("TutorialSpotlightOverlay");
            _root.transform.SetParent(parentCanvas, false);
            var rrt = _root.AddComponent<RectTransform>();
            rrt.anchorMin = Vector2.zero;
            rrt.anchorMax = Vector2.one;
            rrt.offsetMin = rrt.offsetMax = Vector2.zero;

            _dimBg = _root.AddComponent<Image>();
            _dimBg.color = new Color(0.02f, 0.02f, 0.04f, 0.48f);
            _dimBg.raycastTarget = false;

            // Pulsing golden highlight frame around the target UI module
            _highlightObj = PixelUITheme.CreatePixelPanel("SpotlightTargetFrame", _root.transform,
                Color.clear, new Color(1.0f, 0.88f, 0.25f, 1f),
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            _highlightObj.GetComponent<Image>().raycastTarget = false;
            _highlightRt = _highlightObj.GetComponent<RectTransform>();

            // Callout Message Box
            var box = PixelUITheme.CreatePixelPanel("SpotlightCalloutBox", _root.transform,
                new Color(0.10f, 0.09f, 0.08f, 0.97f), PixelUITheme.GoldSoft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-230, -95), new Vector2(230, 95));
            _boxRt = box.GetComponent<RectTransform>();

            _titleTxt = PixelUITheme.CreatePixelText("CalloutTitle", box.transform, "", 14f,
                PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _titleTxt.fontStyle = FontStyles.Bold;
            _titleTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.74f);
            _titleTxt.rectTransform.anchorMax = new Vector2(0.82f, 0.95f);
            _titleTxt.rectTransform.offsetMin = _titleTxt.rectTransform.offsetMax = Vector2.zero;

            _arrowTxt = PixelUITheme.CreatePixelText("CalloutArrow", box.transform, "", 24f,
                new Color(1.0f, 0.86f, 0.22f), TextAlignmentOptions.Center);
            _arrowTxt.fontStyle = FontStyles.Bold;
            _arrowTxt.rectTransform.anchorMin = new Vector2(0.84f, 0.72f);
            _arrowTxt.rectTransform.anchorMax = new Vector2(0.98f, 0.96f);
            _arrowTxt.rectTransform.offsetMin = _arrowTxt.rectTransform.offsetMax = Vector2.zero;

            _bodyTxt = PixelUITheme.CreatePixelText("CalloutBody", box.transform, "", 13f,
                PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _bodyTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.24f);
            _bodyTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.72f);
            _bodyTxt.rectTransform.offsetMin = _bodyTxt.rectTransform.offsetMax = Vector2.zero;

            _nextBtn = PixelUITheme.CreatePixelButton("SpotlightNextBtn", box.transform, "GOT IT / NEXT >>", PixelUITheme.CrimsonBtn, 12f);
            var nrt = _nextBtn.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.48f, 0.05f);
            nrt.anchorMax = new Vector2(0.96f, 0.22f);
            nrt.offsetMin = nrt.offsetMax = Vector2.zero;
            _nextBtn.onClick.AddListener(() => _onNext?.Invoke());

            _skipAllBtn = PixelUITheme.CreatePixelButton("SpotlightSkipBtn", box.transform, "SKIP GUIDE", PixelUITheme.PlaqueDark, 10.5f);
            var srt = _skipAllBtn.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.04f, 0.05f);
            srt.anchorMax = new Vector2(0.32f, 0.22f);
            srt.offsetMin = srt.offsetMax = Vector2.zero;
            _skipAllBtn.onClick.AddListener(() => { Hide(); _onSkipAll?.Invoke(); });

            _root.SetActive(false);
        }

        public void Show(
            string title,
            string body,
            SpotlightArrowDir arrowDir,
            Vector2 targetAnchorMin,
            Vector2 targetAnchorMax,
            Vector2 targetOffsetMin,
            Vector2 targetOffsetMax,
            Vector2 calloutCenterAnchor,
            bool showNextButton,
            bool blockBackgroundClicks,
            Action onNext = null)
        {
            if (_root == null) return;
            _onNext = onNext;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();

            _dimBg.raycastTarget = blockBackgroundClicks;
            _titleTxt.text = title;
            _bodyTxt.text = body;
            _nextBtn.gameObject.SetActive(showNextButton);

            _arrowTxt.text = arrowDir switch
            {
                SpotlightArrowDir.Up => "▲",
                SpotlightArrowDir.Down => "▼",
                SpotlightArrowDir.Left => "◄",
                SpotlightArrowDir.Right => "►",
                _ => "•"
            };

            bool hasTarget = targetAnchorMin != Vector2.zero || targetAnchorMax != Vector2.zero || targetOffsetMin != Vector2.zero || targetOffsetMax != Vector2.zero;
            _highlightObj.SetActive(hasTarget);
            if (hasTarget)
            {
                _highlightRt.anchorMin = targetAnchorMin;
                _highlightRt.anchorMax = targetAnchorMax;
                _highlightRt.offsetMin = targetOffsetMin;
                _highlightRt.offsetMax = targetOffsetMax;
            }

            _boxRt.anchorMin = calloutCenterAnchor;
            _boxRt.anchorMax = calloutCenterAnchor;
            _boxRt.anchoredPosition = Vector2.zero;
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;
            float pulse = 0.72f + Mathf.Sin(Time.unscaledTime * 5f) * 0.28f;
            if (_arrowTxt != null)
                _arrowTxt.color = new Color(1.0f, 0.86f, 0.22f, pulse);
        }
    }
}
