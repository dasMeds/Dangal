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
    /// Guided Tutorial spotlight overlay:
    /// - Dims everything OUTSIDE the target module while leaving the target module bright & highlighted
    /// - Renders a thick pulsing golden frame around the target
    /// - Positions a large bobbing directional arrow pointing straight from the callout box to the target.
    /// </summary>
    public class TutorialSpotlightView : MonoBehaviour
    {
        private GameObject _root;
        private Image _dimTop;
        private Image _dimBottom;
        private Image _dimLeft;
        private Image _dimRight;
        private RectTransform _highlightRt;
        private GameObject _highlightObj;
        private Image[] _borderEdges;
        private RectTransform _boxRt;
        private RectTransform _arrowRt;
        private Image _arrowImg;
        private Vector2 _arrowBasePos;
        private SpotlightArrowDir _currentDir;

        private TextMeshProUGUI _titleTxt;
        private TextMeshProUGUI _bodyTxt;
        private Button _prevBtn;
        private Button _nextBtn;
        private Button _skipAllBtn;
        private Action _onPrev;
        private Action _onNext;
        private Action _onSkipAll;

        private static Sprite _arrowSprite;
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

            // 4-panel dim cutout so the highlighted UI module stays 100% bright!
            _dimTop = CreateDimPanel("DimTop");
            _dimBottom = CreateDimPanel("DimBottom");
            _dimLeft = CreateDimPanel("DimLeft");
            _dimRight = CreateDimPanel("DimRight");

            // Thick pulsing golden highlight frame around target
            _highlightObj = new GameObject("SpotlightTargetFrame");
            _highlightObj.transform.SetParent(_root.transform, false);
            _highlightRt = _highlightObj.AddComponent<RectTransform>();
            var tint = _highlightObj.AddComponent<Image>();
            tint.color = new Color(1.0f, 0.90f, 0.25f, 0.12f);
            tint.raycastTarget = false;

            _borderEdges = new Image[4];
            _borderEdges[0] = CreateEdge("TopEdge", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -5), Vector2.zero);
            _borderEdges[1] = CreateEdge("BotEdge", new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 5));
            _borderEdges[2] = CreateEdge("LeftEdge", new Vector2(0, 0), new Vector2(0, 1), Vector2.zero, new Vector2(5, 0));
            _borderEdges[3] = CreateEdge("RightEdge", new Vector2(1, 0), new Vector2(1, 1), new Vector2(-5, 0), Vector2.zero);

            // Callout Message Box (sized for clear, easy-to-read step explanations)
            var box = PixelUITheme.CreatePixelPanel("SpotlightCalloutBox", _root.transform,
                new Color(0.10f, 0.09f, 0.08f, 0.97f), PixelUITheme.GoldSoft,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-265, -120), new Vector2(265, 120));
            _boxRt = box.GetComponent<RectTransform>();

            _titleTxt = PixelUITheme.CreatePixelText("CalloutTitle", box.transform, "", 14.5f,
                PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _titleTxt.fontStyle = FontStyles.Bold;
            _titleTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.78f);
            _titleTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.95f);
            _titleTxt.rectTransform.offsetMin = _titleTxt.rectTransform.offsetMax = Vector2.zero;

            _bodyTxt = PixelUITheme.CreatePixelText("CalloutBody", box.transform, "", 13f,
                PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _bodyTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.22f);
            _bodyTxt.rectTransform.anchorMax = new Vector2(0.96f, 0.76f);
            _bodyTxt.rectTransform.offsetMin = _bodyTxt.rectTransform.offsetMax = Vector2.zero;

            _skipAllBtn = PixelUITheme.CreatePixelButton("SpotlightSkipBtn", box.transform, "SKIP", PixelUITheme.PlaqueDark, 11f);
            var srt = _skipAllBtn.GetComponent<RectTransform>();
            srt.anchorMin = new Vector2(0.04f, 0.05f);
            srt.anchorMax = new Vector2(0.24f, 0.21f);
            srt.offsetMin = srt.offsetMax = Vector2.zero;
            _skipAllBtn.onClick.AddListener(() => { Hide(); _onSkipAll?.Invoke(); });

            _prevBtn = PixelUITheme.CreatePixelButton("SpotlightPrevBtn", box.transform, "< PREV", PixelUITheme.CobaltBtn, 11.5f);
            var prt = _prevBtn.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.38f, 0.05f);
            prt.anchorMax = new Vector2(0.64f, 0.21f);
            prt.offsetMin = prt.offsetMax = Vector2.zero;
            _prevBtn.onClick.AddListener(() => _onPrev?.Invoke());

            _nextBtn = PixelUITheme.CreatePixelButton("SpotlightNextBtn", box.transform, "NEXT >", PixelUITheme.CrimsonBtn, 12f);
            var nrt = _nextBtn.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.67f, 0.05f);
            nrt.anchorMax = new Vector2(0.96f, 0.21f);
            nrt.offsetMin = nrt.offsetMax = Vector2.zero;
            _nextBtn.onClick.AddListener(() => _onNext?.Invoke());

            // Large animated pointer arrow attached to the outside edge of the callout box
            var arrowGo = new GameObject("SpotlightPointerArrow");
            arrowGo.transform.SetParent(box.transform, false);
            _arrowRt = arrowGo.AddComponent<RectTransform>();
            _arrowRt.sizeDelta = new Vector2(56, 56);
            _arrowImg = arrowGo.AddComponent<Image>();
            _arrowImg.sprite = GetArrowSprite();
            _arrowImg.color = new Color(1.0f, 0.88f, 0.20f, 1f);
            _arrowImg.raycastTarget = false;

            _root.SetActive(false);
        }

        private Image CreateDimPanel(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = new Color(0.02f, 0.02f, 0.04f, 0.56f);
            img.raycastTarget = false;
            return img;
        }

        private Image CreateEdge(string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_highlightObj.transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
            var img = go.AddComponent<Image>();
            img.color = new Color(1.0f, 0.88f, 0.22f, 1f);
            img.raycastTarget = false;
            return img;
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
            Action onNext = null,
            Action onPrev = null)
        {
            if (_root == null) return;
            _onNext = onNext;
            _onPrev = onPrev;
            _currentDir = arrowDir;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();

            _titleTxt.text = title;
            _bodyTxt.text = body;
            _prevBtn.gameObject.SetActive(true);
            _prevBtn.interactable = onPrev != null;
            _nextBtn.gameObject.SetActive(showNextButton || onNext != null);

            bool hasTarget = targetAnchorMin != Vector2.zero || targetAnchorMax != Vector2.zero || targetOffsetMin != Vector2.zero || targetOffsetMax != Vector2.zero;
            _highlightObj.SetActive(hasTarget);

            if (hasTarget)
            {
                _highlightRt.anchorMin = targetAnchorMin;
                _highlightRt.anchorMax = targetAnchorMax;
                _highlightRt.offsetMin = targetOffsetMin;
                _highlightRt.offsetMax = targetOffsetMax;

                // Position the 4 dim panels cleanly OUTSIDE the highlighted target
                SetDimRect(_dimTop,    new Vector2(0, targetAnchorMax.y), new Vector2(1, 1), new Vector2(0, targetOffsetMax.y), Vector2.zero, blockBackgroundClicks);
                SetDimRect(_dimBottom, new Vector2(0, 0), new Vector2(1, targetAnchorMin.y), Vector2.zero, new Vector2(0, targetOffsetMin.y), blockBackgroundClicks);
                SetDimRect(_dimLeft,   new Vector2(0, targetAnchorMin.y), new Vector2(targetAnchorMin.x, targetAnchorMax.y), new Vector2(0, targetOffsetMin.y), new Vector2(targetOffsetMin.x, targetOffsetMax.y), blockBackgroundClicks);
                SetDimRect(_dimRight,  new Vector2(targetAnchorMax.x, targetAnchorMin.y), new Vector2(1, targetAnchorMax.y), new Vector2(targetOffsetMax.x, targetOffsetMin.y), new Vector2(0, targetOffsetMax.y), blockBackgroundClicks);
            }
            else
            {
                SetDimRect(_dimTop, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, blockBackgroundClicks);
                _dimBottom.gameObject.SetActive(false);
                _dimLeft.gameObject.SetActive(false);
                _dimRight.gameObject.SetActive(false);
            }

            _boxRt.anchorMin = calloutCenterAnchor;
            _boxRt.anchorMax = calloutCenterAnchor;
            _boxRt.anchoredPosition = Vector2.zero;

            // Orient and position the large pointer arrow pointing straight at the target!
            _arrowImg.gameObject.SetActive(arrowDir != SpotlightArrowDir.None);
            switch (arrowDir)
            {
                case SpotlightArrowDir.Up:
                    _arrowBasePos = new Vector2(0, 152);
                    _arrowRt.localRotation = Quaternion.Euler(0, 0, 0);
                    break;
                case SpotlightArrowDir.Down:
                    _arrowBasePos = new Vector2(0, -152);
                    _arrowRt.localRotation = Quaternion.Euler(0, 0, 180);
                    break;
                case SpotlightArrowDir.Left:
                    _arrowBasePos = new Vector2(-300, 0);
                    _arrowRt.localRotation = Quaternion.Euler(0, 0, 90);
                    break;
                case SpotlightArrowDir.Right:
                    _arrowBasePos = new Vector2(300, 0);
                    _arrowRt.localRotation = Quaternion.Euler(0, 0, -90);
                    break;
            }
            _arrowRt.anchoredPosition = _arrowBasePos;
        }

        private static void SetDimRect(Image img, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, bool raycast)
        {
            img.gameObject.SetActive(true);
            img.raycastTarget = raycast;
            var rt = img.rectTransform;
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.offsetMin = oMin;
            rt.offsetMax = oMax;
        }

        public void Hide()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;
            float t = Time.unscaledTime;
            float pulse = 0.65f + Mathf.Sin(t * 5.5f) * 0.35f;

            if (_borderEdges != null)
            {
                for (int i = 0; i < _borderEdges.Length; i++)
                    if (_borderEdges[i] != null)
                        _borderEdges[i].color = new Color(1.0f, 0.88f, 0.22f, pulse);
            }

            if (_arrowRt != null && _currentDir != SpotlightArrowDir.None)
            {
                float bob = Mathf.Sin(t * 6f) * 10f;
                Vector2 dirVec = _currentDir switch
                {
                    SpotlightArrowDir.Up => new Vector2(0, bob),
                    SpotlightArrowDir.Down => new Vector2(0, -bob),
                    SpotlightArrowDir.Left => new Vector2(-bob, 0),
                    SpotlightArrowDir.Right => new Vector2(bob, 0),
                    _ => Vector2.zero
                };
                _arrowRt.anchoredPosition = _arrowBasePos + dirVec;
            }
        }

        private static Sprite GetArrowSprite()
        {
            if (_arrowSprite != null) return _arrowSprite;
            const int sz = 32;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    bool inHead = y >= 14 && Mathf.Abs(x - 15.5f) <= (31 - y) * 0.85f;
                    bool inShaft = y >= 2 && y < 15 && x >= 12 && x <= 19;
                    tex.SetPixel(x, y, (inHead || inShaft) ? Color.white : Color.clear);
                }
            }
            tex.Apply();
            _arrowSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 32f);
            return _arrowSprite;
        }
    }
}
