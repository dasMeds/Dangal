using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;
using Dangal.Gameplay;

namespace Dangal.UI
{
    /// <summary>
    /// Letterboxed pixel-art cutscene modal for Story Tutorial ("Ang Huling Pulong").
    /// Displays speaker role, optional commander portrait, typewriter text, Next & Skip controls.
    /// </summary>
    public class CutsceneModalView : MonoBehaviour
    {
        private GameObject _root;
        private TextMeshProUGUI _chapterTitle;
        private TextMeshProUGUI _speakerText;
        private TextMeshProUGUI _bodyText;
        private Image _portraitImg;
        private GameObject _portraitFrame;
        private Button _nextBtn;
        private Button _skipBtn;

        private readonly Queue<StoryDialogueLine> _queue = new Queue<StoryDialogueLine>();
        private Action _onComplete;
        private string _fullLine = "";
        private float _typeTimer;
        private int _visibleChars;
        private bool _isTyping;

        public bool IsOpen => _root != null && _root.activeSelf;

        public void Initialize(Transform parentCanvas)
        {
            _root = new GameObject("CutsceneModal");
            _root.transform.SetParent(parentCanvas, false);
            var rt = _root.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var dim = _root.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.02f, 0.03f, 0.72f);

            CreateLetterboxBar(_root.transform, true);
            CreateLetterboxBar(_root.transform, false);

            var box = PixelUITheme.CreatePixelPanel("DialogueBox", _root.transform,
                PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.12f, 0.05f), new Vector2(0.88f, 0.30f), Vector2.zero, Vector2.zero);

            _chapterTitle = PixelUITheme.CreatePixelText("ChapterTitle", box.transform, "", 13f,
                PixelUITheme.GoldSoft, TextAlignmentOptions.TopLeft);
            _chapterTitle.fontStyle = FontStyles.Bold;
            _chapterTitle.rectTransform.anchorMin = new Vector2(0.02f, 0.78f);
            _chapterTitle.rectTransform.anchorMax = new Vector2(0.70f, 0.96f);
            _chapterTitle.rectTransform.offsetMin = Vector2.zero;
            _chapterTitle.rectTransform.offsetMax = Vector2.zero;

            _portraitFrame = PixelUITheme.CreatePixelPanel("PortraitFrame", box.transform,
                PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim,
                new Vector2(0.02f, 0.08f), new Vector2(0.14f, 0.76f), Vector2.zero, Vector2.zero);
            var pGo = new GameObject("PortraitImg");
            pGo.transform.SetParent(_portraitFrame.transform, false);
            var prt = pGo.AddComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.08f, 0.08f);
            prt.anchorMax = new Vector2(0.92f, 0.92f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            _portraitImg = pGo.AddComponent<Image>();
            _portraitImg.preserveAspect = true;

            _speakerText = PixelUITheme.CreatePixelText("SpeakerRole", box.transform, "", 15f,
                PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            _speakerText.fontStyle = FontStyles.Bold;
            _speakerText.rectTransform.anchorMin = new Vector2(0.16f, 0.62f);
            _speakerText.rectTransform.anchorMax = new Vector2(0.75f, 0.80f);
            _speakerText.rectTransform.offsetMin = Vector2.zero;
            _speakerText.rectTransform.offsetMax = Vector2.zero;

            _bodyText = PixelUITheme.CreatePixelText("BodyText", box.transform, "", 15f,
                PixelUITheme.TextLight, TextAlignmentOptions.TopLeft);
            _bodyText.rectTransform.anchorMin = new Vector2(0.16f, 0.10f);
            _bodyText.rectTransform.anchorMax = new Vector2(0.78f, 0.60f);
            _bodyText.rectTransform.offsetMin = Vector2.zero;
            _bodyText.rectTransform.offsetMax = Vector2.zero;

            _nextBtn = PixelUITheme.CreatePixelButton("NextBtn", box.transform, "NEXT >>", PixelUITheme.CrimsonBtn, 13f);
            var nrt = _nextBtn.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.80f, 0.10f);
            nrt.anchorMax = new Vector2(0.98f, 0.44f);
            nrt.offsetMin = Vector2.zero;
            nrt.offsetMax = Vector2.zero;
            _nextBtn.onClick.AddListener(OnNextClicked);

            _skipBtn = PixelUITheme.CreatePixelButton("SkipBtn", box.transform, "SKIP", PixelUITheme.PlaqueDark, 11f);
            var skrt = _skipBtn.GetComponent<RectTransform>();
            skrt.anchorMin = new Vector2(0.84f, 0.64f);
            skrt.anchorMax = new Vector2(0.98f, 0.90f);
            skrt.offsetMin = Vector2.zero;
            skrt.offsetMax = Vector2.zero;
            _skipBtn.onClick.AddListener(CloseCutscene);

            _root.SetActive(false);
        }

        private void CreateLetterboxBar(Transform parent, bool top)
        {
            var bar = new GameObject(top ? "LetterboxTop" : "LetterboxBottom");
            bar.transform.SetParent(parent, false);
            var rt = bar.AddComponent<RectTransform>();
            rt.anchorMin = top ? new Vector2(0, 0.91f) : new Vector2(0, 0);
            rt.anchorMax = top ? new Vector2(1, 1) : new Vector2(1, 0.04f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            bar.AddComponent<Image>().color = Color.black;
        }

        public void PlayBeat(StoryCutsceneBeat beat, Action onComplete)
        {
            if (beat == null || beat.Lines == null || beat.Lines.Count == 0)
            {
                onComplete?.Invoke();
                return;
            }

            _queue.Clear();
            foreach (var l in beat.Lines) _queue.Enqueue(l);
            _onComplete = onComplete;
            _chapterTitle.text = beat.Title;
            _root.SetActive(true);
            _root.transform.SetAsLastSibling();
            ShowNextLine();
        }

        private void ShowNextLine()
        {
            if (_queue.Count == 0)
            {
                CloseCutscene();
                return;
            }

            var line = _queue.Dequeue();
            _speakerText.text = line.SpeakerRole.ToUpperInvariant();
            _fullLine = line.Text;
            _visibleChars = 0;
            _typeTimer = 0f;
            _isTyping = !GameSessionConfig.ReduceMotion;
            _bodyText.text = _isTyping ? "" : _fullLine;

            var cmdDef = DangalDataRegistry.GetCommander(line.PortraitCommander);
            bool showPortrait = line.HasPortrait && cmdDef != null && cmdDef.ArtworkSprite != null;
            _portraitFrame.SetActive(showPortrait);
            if (showPortrait) _portraitImg.sprite = cmdDef.ArtworkSprite;
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (_isTyping)
            {
                _typeTimer += Time.unscaledDeltaTime * 55f;
                int target = Mathf.Clamp(Mathf.FloorToInt(_typeTimer), 0, _fullLine.Length);
                if (target != _visibleChars)
                {
                    _visibleChars = target;
                    _bodyText.text = _fullLine.Substring(0, _visibleChars);
                }
                if (_visibleChars >= _fullLine.Length)
                    _isTyping = false;
            }

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))
                OnNextClicked();
        }

        private void OnNextClicked()
        {
            if (_isTyping)
            {
                _isTyping = false;
                _bodyText.text = _fullLine;
                return;
            }
            ShowNextLine();
        }

        private void CloseCutscene()
        {
            _queue.Clear();
            _isTyping = false;
            _root.SetActive(false);
            var cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }
    }
}
