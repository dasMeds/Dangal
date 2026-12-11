using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// Slim, modern PC Video-Game Settings modal with 3 clean tabs:
    /// VIDEO (Display + Graphics), AUDIO, and GAMEPLAY, with a 15-second Keep Changes revert timer.
    /// </summary>
    public class DisplaySettingsView : MonoBehaviour
    {
        private GameObject _rootModal;
        private GameObject _confirmModal;
        private TextMeshProUGUI _confirmTimerTxt;

        private DisplaySettingsData _pending;
        private DisplaySettingsData _previous;
        private List<Resolution> _resolutions = new List<Resolution>();
        private int _resIndex;

        private readonly GameObject[] _tabPages = new GameObject[3];
        private readonly Button[] _tabButtons = new Button[3];
        private int _activeTab = 0;

        // Video (Display + Graphics)
        private TextMeshProUGUI _modeValTxt;
        private TextMeshProUGUI _resValTxt;
        private TextMeshProUGUI _monValTxt;
        private TextMeshProUGUI _uiScaleValTxt;
        private TextMeshProUGUI _vsyncValTxt;
        private TextMeshProUGUI _fpsValTxt;
        private TextMeshProUGUI _qualValTxt;
        private TextMeshProUGUI _qualSummaryTxt;
        private Slider _brightSlider;
        private TextMeshProUGUI _brightValTxt;

        // Audio
        private Slider _masterSlider;
        private TextMeshProUGUI _masterValTxt;
        private Slider _sfxSlider;
        private TextMeshProUGUI _sfxValTxt;
        private Slider _musicSlider;
        private TextMeshProUGUI _musicValTxt;

        // Gameplay
        private Slider _shakeSlider;
        private TextMeshProUGUI _shakeValTxt;
        private TextMeshProUGUI _motionValTxt;
        private TextMeshProUGUI _hintsValTxt;

        private bool _awaitingConfirm;
        private float _revertTimer;

        public bool IsOpen => _rootModal != null && _rootModal.activeSelf;

        public void Build(Transform canvasRoot)
        {
            _resolutions = DisplaySettingsManager.GetCleanResolutions();
            _pending = DisplaySettingsManager.Current;

            _rootModal = new GameObject("DisplaySettingsModalBackdrop");
            _rootModal.transform.SetParent(canvasRoot, false);
            var bgRt = _rootModal.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            _rootModal.AddComponent<Image>().color = new Color(0.01f, 0.02f, 0.03f, 0.68f);

            var panel = PixelUITheme.CreatePixelPanel(
                "DisplaySettingsPanel", _rootModal.transform,
                new Color(0.07f, 0.09f, 0.12f, 0.94f), PixelUITheme.GoldTrim,
                new Vector2(0.18f, 0.10f), new Vector2(0.82f, 0.90f),
                Vector2.zero, Vector2.zero);

            // Header
            var header = PixelUITheme.CreatePixelPanel(
                "Header", panel.transform,
                new Color(0.12f, 0.15f, 0.20f, 0.90f), PixelUITheme.GoldTrim,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -46f), new Vector2(-12f, -10f));
            var hTxt = PixelUITheme.CreatePixelText("Title", header.transform,
                "<b>SETTINGS</b>", 15f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            hTxt.rectTransform.offsetMin = new Vector2(14f, 2f);

            var closeX = PixelUITheme.CreatePixelText("CloseX", header.transform, "<b>X</b>", 17f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            var cRt = closeX.rectTransform;
            cRt.anchorMin = new Vector2(1f, 0.5f);
            cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.sizeDelta = new Vector2(30f, 26f);
            cRt.anchoredPosition = new Vector2(-8f, 0f);
            closeX.gameObject.AddComponent<Button>().onClick.AddListener(Hide);

            // Tab Bar (3 tabs: VIDEO, AUDIO, GAMEPLAY)
            var tabBar = new GameObject("TabBar");
            tabBar.transform.SetParent(panel.transform, false);
            var tbRt = tabBar.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 1f);
            tbRt.anchorMax = new Vector2(1f, 1f);
            tbRt.offsetMin = new Vector2(14f, -84f);
            tbRt.offsetMax = new Vector2(-14f, -52f);
            var tbHlg = tabBar.AddComponent<HorizontalLayoutGroup>();
            tbHlg.spacing = 8f;
            tbHlg.childControlWidth = true;
            tbHlg.childControlHeight = true;
            tbHlg.childForceExpandWidth = true;
            tbHlg.childForceExpandHeight = true;

            string[] tabNames = { "VIDEO", "AUDIO", "GAMEPLAY" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                int idx = i;
                var btn = PixelUITheme.CreatePixelButton($"Tab_{tabNames[i]}", tabBar.transform, tabNames[i], PixelUITheme.PlaqueDark, 12.5f);
                btn.onClick.AddListener(() => SelectTab(idx));
                _tabButtons[i] = btn;
            }

            // Body Frame (lowered slightly for cleaner breathing room under TabBar)
            var body = PixelUITheme.CreatePixelPanel(
                "Body", panel.transform,
                new Color(0.05f, 0.07f, 0.10f, 0.90f), PixelUITheme.GoldTrim,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(14f, 56f), new Vector2(-14f, -96f));

            // Create 3 Non-Scrolling Tab Pages utilizing the full panel width (side-by-side columns for Video)
            for (int i = 0; i < 3; i++)
            {
                var pageGo = new GameObject($"Page_{tabNames[i]}");
                pageGo.transform.SetParent(body.transform, false);
                var pRt = pageGo.AddComponent<RectTransform>();
                pRt.anchorMin = Vector2.zero;
                pRt.anchorMax = Vector2.one;
                pRt.offsetMin = new Vector2(18f, 16f);
                pRt.offsetMax = new Vector2(-18f, -18f);
                _tabPages[i] = pageGo;
            }

            // TAB 0: VIDEO — 2 Side-by-Side Columns (no scrolling!)
            var videoCols = new GameObject("VideoColumns");
            videoCols.transform.SetParent(_tabPages[0].transform, false);
            var vcRt = videoCols.AddComponent<RectTransform>();
            vcRt.anchorMin = Vector2.zero;
            vcRt.anchorMax = Vector2.one;
            vcRt.offsetMin = vcRt.offsetMax = Vector2.zero;
            var vcHlg = videoCols.AddComponent<HorizontalLayoutGroup>();
            vcHlg.spacing = 16f;
            vcHlg.childControlWidth = true;
            vcHlg.childControlHeight = true;
            vcHlg.childForceExpandWidth = true;
            vcHlg.childForceExpandHeight = true;

            Transform videoLeft = CreateColumnContainer(videoCols.transform, "ColLeft");
            Transform videoRight = CreateColumnContainer(videoCols.transform, "ColRight");

            AddSectionLabel(videoLeft, "WINDOW & DISPLAY");
            _modeValTxt = AddCycleRow(videoLeft, "Display Mode", () =>
            {
                _pending.DisplayMode = (_pending.DisplayMode + 1) % 3;
                RefreshLabels();
            }, 195f);
            _resValTxt = AddCycleRow(videoLeft, "Resolution", () =>
            {
                if (_resolutions.Count > 0)
                {
                    _resIndex = (_resIndex + 1) % _resolutions.Count;
                    var r = _resolutions[_resIndex];
                    _pending.Width = r.width;
                    _pending.Height = r.height;
                    _pending.RefreshRate = Mathf.Max(60, Mathf.RoundToInt((float)r.refreshRateRatio.value));
                    RefreshLabels();
                }
            }, 195f);
            _monValTxt = AddCycleRow(videoLeft, "Target Monitor", () =>
            {
                int count = Mathf.Max(1, Display.displays.Length);
                _pending.MonitorIndex = (_pending.MonitorIndex + 1) % count;
                RefreshLabels();
            }, 195f);
            _uiScaleValTxt = AddCycleRow(videoLeft, "UI Scale", () =>
            {
                _pending.UiScaleIndex = (_pending.UiScaleIndex + 1) % DisplaySettingsManager.UiScales.Length;
                RefreshLabels();
            }, 195f);

            AddSectionLabel(videoRight, "GRAPHICS & FRAME PACING");
            _vsyncValTxt = AddCycleRow(videoRight, "V-Sync", () =>
            {
                _pending.VSyncCount = (_pending.VSyncCount + 1) % 3;
                RefreshLabels();
            }, 195f);
            _fpsValTxt = AddCycleRow(videoRight, "Target FPS Cap", () =>
            {
                int curIdx = Array.IndexOf(DisplaySettingsManager.FpsOptions, _pending.TargetFps);
                int nextIdx = (curIdx + 1) % DisplaySettingsManager.FpsOptions.Length;
                _pending.TargetFps = DisplaySettingsManager.FpsOptions[nextIdx];
                RefreshLabels();
            }, 195f);
            _qualValTxt = AddCycleRow(videoRight, "Quality Preset", () =>
            {
                _pending.QualityPreset = (_pending.QualityPreset + 1) % 4;
                RefreshLabels();
            }, 195f);
            _qualSummaryTxt = PixelUITheme.CreatePixelText("QualSum", videoRight, "", 12.5f, PixelUITheme.TextMuted, TextAlignmentOptions.TopLeft);
            _qualSummaryTxt.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            (_brightSlider, _brightValTxt) = AddSliderRow(videoRight, "Brightness / Gamma", -1.5f, 1.5f, _pending.BrightnessExposure, v =>
            {
                _pending.BrightnessExposure = v;
                RefreshLabels();
            }, 150f);

            // TAB 1: AUDIO
            Transform audioRoot = CreateColumnContainer(_tabPages[1].transform, "AudioList");
            AddSectionLabel(audioRoot, "VOLUME MIXER");
            (_masterSlider, _masterValTxt) = AddSliderRow(audioRoot, "Master Volume", 0f, 1f, _pending.MasterVolume, v =>
            {
                _pending.MasterVolume = v;
                RefreshLabels();
            });
            (_sfxSlider, _sfxValTxt) = AddSliderRow(audioRoot, "Combat & UI SFX", 0f, 1f, _pending.SfxVolume, v =>
            {
                _pending.SfxVolume = v;
                RefreshLabels();
            });
            (_musicSlider, _musicValTxt) = AddSliderRow(audioRoot, "Ambient & Music", 0f, 1f, _pending.MusicVolume, v =>
            {
                _pending.MusicVolume = v;
                RefreshLabels();
            });

            // TAB 2: GAMEPLAY
            Transform gameRoot = CreateColumnContainer(_tabPages[2].transform, "GameplayList");
            AddSectionLabel(gameRoot, "CAMERA & ACCESSIBILITY");
            (_shakeSlider, _shakeValTxt) = AddSliderRow(gameRoot, "Screen Shake Intensity", 0f, 1f, _pending.ScreenShakeIntensity, v =>
            {
                _pending.ScreenShakeIntensity = v;
                RefreshLabels();
            });
            _motionValTxt = AddCycleRow(gameRoot, "Reduce Camera Motion", () =>
            {
                _pending.ReduceMotion = !_pending.ReduceMotion;
                RefreshLabels();
            });
            _hintsValTxt = AddCycleRow(gameRoot, "Show Tactical Hints", () =>
            {
                _pending.ShowTutorialHints = !_pending.ShowTutorialHints;
                RefreshLabels();
            });

            // Footer Buttons
            var footer = new GameObject("Footer");
            footer.transform.SetParent(panel.transform, false);
            var fRt = footer.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.offsetMin = new Vector2(14f, 10f);
            fRt.offsetMax = new Vector2(-14f, 48f);
            var fHlg = footer.AddComponent<HorizontalLayoutGroup>();
            fHlg.spacing = 12f;
            fHlg.childControlWidth = true;
            fHlg.childControlHeight = true;
            fHlg.childForceExpandWidth = true;
            fHlg.childForceExpandHeight = true;

            var resetBtn = PixelUITheme.CreatePixelButton("ResetBtn", footer.transform, "RESET TO DEFAULTS", PixelUITheme.PlaqueDark, 12.5f);
            resetBtn.onClick.AddListener(() =>
            {
                _pending = DisplaySettingsManager.GetDefaults();
                SyncResolutionIndex();
                RefreshLabels();
            });

            var applyBtn = PixelUITheme.CreatePixelButton("ApplyBtn", footer.transform, "APPLY CHANGES", PixelUITheme.CrimsonBtn, 12.5f);
            applyBtn.onClick.AddListener(ApplyPendingChanges);

            BuildConfirmModal(panel.transform);
            SelectTab(0);
            _rootModal.SetActive(false);
        }

        private void SelectTab(int index)
        {
            _activeTab = Mathf.Clamp(index, 0, _tabPages.Length - 1);
            for (int i = 0; i < _tabPages.Length; i++)
            {
                if (_tabPages[i] != null) _tabPages[i].SetActive(i == _activeTab);
                if (_tabButtons[i] != null)
                {
                    var img = _tabButtons[i].GetComponent<Image>();
                    if (img != null) img.color = (i == _activeTab) ? PixelUITheme.CobaltBtn : new Color(0.20f, 0.22f, 0.25f, 1f);
                }
            }
        }

        public void Show()
        {
            if (_rootModal == null) return;
            _resolutions = DisplaySettingsManager.GetCleanResolutions();
            _pending = DisplaySettingsManager.Current.Clone();
            SyncResolutionIndex();
            RefreshLabels();
            SelectTab(0);
            _rootModal.SetActive(true);
            _rootModal.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (_awaitingConfirm) RevertPendingChanges();
            if (_rootModal != null) _rootModal.SetActive(false);
        }

        private void Update()
        {
            if (!_awaitingConfirm) return;
            _revertTimer -= Time.unscaledDeltaTime;
            if (_confirmTimerTxt != null)
                _confirmTimerTxt.text = $"<b>Keep these display settings?</b>\nReverting in <b>{Mathf.CeilToInt(Mathf.Max(0f, _revertTimer))}s</b>...";

            if (_revertTimer <= 0f)
                RevertPendingChanges();
        }

        private void ApplyPendingChanges()
        {
            _previous = DisplaySettingsManager.Current.Clone();
            bool displayChanged = _previous.DisplayMode != _pending.DisplayMode ||
                                  _previous.Width != _pending.Width ||
                                  _previous.Height != _pending.Height ||
                                  _previous.MonitorIndex != _pending.MonitorIndex;

            DisplaySettingsManager.Apply(_pending, save: !displayChanged);

            if (displayChanged && _confirmModal != null)
            {
                _awaitingConfirm = true;
                _revertTimer = 15f;
                _confirmModal.SetActive(true);
                _confirmModal.transform.SetAsLastSibling();
            }
        }

        private void ConfirmPendingChanges()
        {
            _awaitingConfirm = false;
            if (_confirmModal != null) _confirmModal.SetActive(false);
            DisplaySettingsManager.Apply(_pending, save: true);
        }

        private void RevertPendingChanges()
        {
            _awaitingConfirm = false;
            if (_confirmModal != null) _confirmModal.SetActive(false);
            _pending = _previous.Clone();
            DisplaySettingsManager.Apply(_pending, save: true);
            SyncResolutionIndex();
            RefreshLabels();
        }

        private void SyncResolutionIndex()
        {
            _resIndex = 0;
            for (int i = 0; i < _resolutions.Count; i++)
            {
                if (_resolutions[i].width == _pending.Width && _resolutions[i].height == _pending.Height)
                {
                    _resIndex = i;
                    break;
                }
            }
        }

        private void RefreshLabels()
        {
            if (_modeValTxt != null)
            {
                _modeValTxt.text = ((DangalDisplayMode)_pending.DisplayMode) switch
                {
                    DangalDisplayMode.ExclusiveFullscreen => "Exclusive Fullscreen",
                    DangalDisplayMode.BorderlessWindowed => "Borderless Windowed",
                    _ => "Windowed"
                };
            }
            if (_resValTxt != null)
                _resValTxt.text = $"{_pending.Width} x {_pending.Height} @ {_pending.RefreshRate}Hz";
            if (_monValTxt != null)
                _monValTxt.text = $"Display {_pending.MonitorIndex + 1} / {Mathf.Max(1, Display.displays.Length)}";
            if (_uiScaleValTxt != null)
                _uiScaleValTxt.text = $"{Mathf.RoundToInt(DisplaySettingsManager.UiScales[Mathf.Clamp(_pending.UiScaleIndex, 0, 3)] * 100f)}%";

            if (_vsyncValTxt != null)
            {
                _vsyncValTxt.text = _pending.VSyncCount switch
                {
                    0 => "Off",
                    1 => "Every V-Blank",
                    _ => "Every 2nd V-Blank"
                };
            }
            if (_fpsValTxt != null)
            {
                _fpsValTxt.text = _pending.VSyncCount > 0
                    ? "Unlocked (V-Sync On)"
                    : (_pending.TargetFps < 0 ? "Unlimited" : $"{_pending.TargetFps} FPS");
            }
            if (_qualValTxt != null)
                _qualValTxt.text = ((DangalQualityPreset)_pending.QualityPreset).ToString();
            if (_qualSummaryTxt != null)
            {
                string msaa = _pending.QualityPreset switch { 0 => "Off", 1 => "2x", 2 => "4x", _ => "8x" };
                string shad = _pending.QualityPreset switch { 0 => "28m", 1 => "45m", 2 => "70m", _ => "100m" };
                string vfx = _pending.QualityPreset switch { 0 => "45%", 1 => "75%", 2 => "100%", _ => "135%" };
                _qualSummaryTxt.text = $"  MSAA: {msaa}   |   Shadow Distance: {shad}   |   Weather & Water VFX: {vfx}";
            }
            if (_brightSlider != null) _brightSlider.SetValueWithoutNotify(_pending.BrightnessExposure);
            if (_brightValTxt != null) _brightValTxt.text = $"{_pending.BrightnessExposure:+0.00;-0.00;0.00} EV";

            if (_masterSlider != null) _masterSlider.SetValueWithoutNotify(_pending.MasterVolume);
            if (_masterValTxt != null) _masterValTxt.text = $"{Mathf.RoundToInt(_pending.MasterVolume * 100f)}%";
            if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(_pending.SfxVolume);
            if (_sfxValTxt != null) _sfxValTxt.text = $"{Mathf.RoundToInt(_pending.SfxVolume * 100f)}%";
            if (_musicSlider != null) _musicSlider.SetValueWithoutNotify(_pending.MusicVolume);
            if (_musicValTxt != null) _musicValTxt.text = $"{Mathf.RoundToInt(_pending.MusicVolume * 100f)}%";

            if (_shakeSlider != null) _shakeSlider.SetValueWithoutNotify(_pending.ScreenShakeIntensity);
            if (_shakeValTxt != null) _shakeValTxt.text = $"{Mathf.RoundToInt(_pending.ScreenShakeIntensity * 100f)}%";
            if (_motionValTxt != null) _motionValTxt.text = _pending.ReduceMotion ? "Enabled" : "Disabled";
            if (_hintsValTxt != null) _hintsValTxt.text = _pending.ShowTutorialHints ? "Enabled" : "Disabled";
        }

        private void BuildConfirmModal(Transform parent)
        {
            _confirmModal = PixelUITheme.CreatePixelPanel(
                "ConfirmRevertModal", parent,
                PixelUITheme.PanelSlate, PixelUITheme.GoldSoft,
                new Vector2(0.24f, 0.34f), new Vector2(0.76f, 0.66f),
                Vector2.zero, Vector2.zero);

            _confirmTimerTxt = PixelUITheme.CreatePixelText("TimerTxt", _confirmModal.transform,
                "<b>Keep these display settings?</b>\nReverting in 15s...", 14f, PixelUITheme.TextLight, TextAlignmentOptions.Center);
            _confirmTimerTxt.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            _confirmTimerTxt.rectTransform.anchorMax = new Vector2(1f, 0.92f);

            var row = new GameObject("ConfirmRow");
            row.transform.SetParent(_confirmModal.transform, false);
            var rRt = row.AddComponent<RectTransform>();
            rRt.anchorMin = new Vector2(0.08f, 0.10f);
            rRt.anchorMax = new Vector2(0.92f, 0.32f);
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var keepBtn = PixelUITheme.CreatePixelButton("KeepBtn", row.transform, "KEEP CHANGES", PixelUITheme.CobaltBtn, 13f);
            keepBtn.onClick.AddListener(ConfirmPendingChanges);

            var revBtn = PixelUITheme.CreatePixelButton("RevertBtn", row.transform, "REVERT", PixelUITheme.CrimsonBtn, 13f);
            revBtn.onClick.AddListener(RevertPendingChanges);

            _confirmModal.SetActive(false);
        }

        private static Transform CreateColumnContainer(Transform parent, string name)
        {
            var col = new GameObject(name);
            col.transform.SetParent(parent, false);
            var rt = col.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var vlg = col.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(8, 8, 16, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            return col.transform;
        }

        private static void AddSectionLabel(Transform parent, string text)
        {
            var t = PixelUITheme.CreatePixelText($"Sec_{text}", parent, $"<b><color=#FFD766>{text}</color></b>", 16f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 28f;
        }

        private static TextMeshProUGUI AddCycleRow(Transform parent, string label, Action onCycle, float valWidth = 240f)
        {
            var row = new GameObject($"Row_{label}");
            row.transform.SetParent(parent, false);
            row.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.17f, 0.85f);
            var le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 38f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 10, 5, 5);
            hlg.spacing = 6f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var lbl = PixelUITheme.CreatePixelText("Lbl", row.transform, label, 14.5f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var prevBtn = PixelUITheme.CreatePixelButton("PrevBtn", row.transform, "<", PixelUITheme.PlaqueDark, 14f);
            prevBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 32f;
            prevBtn.onClick.AddListener(() => onCycle?.Invoke());

            var valBox = PixelUITheme.CreatePixelPanel("ValBox", row.transform, new Color(0.14f, 0.17f, 0.22f, 0.96f), PixelUITheme.GoldTrim,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            valBox.AddComponent<LayoutElement>().preferredWidth = valWidth;
            var valTxt = PixelUITheme.CreatePixelText("Val", valBox.transform, "", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.Center);

            var nextBtn = PixelUITheme.CreatePixelButton("NextBtn", row.transform, ">", PixelUITheme.PlaqueDark, 14f);
            nextBtn.gameObject.AddComponent<LayoutElement>().preferredWidth = 32f;
            nextBtn.onClick.AddListener(() => onCycle?.Invoke());

            return valTxt;
        }

        private static (Slider slider, TextMeshProUGUI valTxt) AddSliderRow(Transform parent, string label, float min, float max, float initial, Action<float> onChanged, float sliderWidth = 240f)
        {
            var row = new GameObject($"SliderRow_{label}");
            row.transform.SetParent(parent, false);
            row.AddComponent<Image>().color = new Color(0.10f, 0.13f, 0.17f, 0.85f);
            var le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 38f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 10, 5, 5);
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;

            var lbl = PixelUITheme.CreatePixelText("Lbl", row.transform, label, 14.5f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Slim centered track container (never a giant thick bar)
            var sliderGo = new GameObject("Slider");
            sliderGo.transform.SetParent(row.transform, false);
            sliderGo.AddComponent<LayoutElement>().preferredWidth = sliderWidth;
            var hitImg = sliderGo.AddComponent<Image>();
            hitImg.color = new Color(0f, 0f, 0f, 0f);

            var trackBg = new GameObject("TrackBg");
            trackBg.transform.SetParent(sliderGo.transform, false);
            var tbRt = trackBg.AddComponent<RectTransform>();
            tbRt.anchorMin = new Vector2(0f, 0.5f);
            tbRt.anchorMax = new Vector2(1f, 0.5f);
            tbRt.sizeDelta = new Vector2(0f, 6f);
            tbRt.anchoredPosition = Vector2.zero;
            trackBg.AddComponent<Image>().color = new Color(0.18f, 0.22f, 0.28f, 0.96f);

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0f, 0.5f);
            faRt.anchorMax = new Vector2(1f, 0.5f);
            faRt.sizeDelta = new Vector2(0f, 6f);
            faRt.anchoredPosition = Vector2.zero;

            var fill = new GameObject("Fill");
            fill.transform.SetParent(fillArea.transform, false);
            var fRt = fill.AddComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.offsetMin = Vector2.zero;
            fRt.offsetMax = Vector2.zero;
            var fillImg = fill.AddComponent<Image>();
            fillImg.color = PixelUITheme.GoldSoft;

            var handleArea = new GameObject("HandleArea");
            handleArea.transform.SetParent(sliderGo.transform, false);
            var haRt = handleArea.AddComponent<RectTransform>();
            haRt.anchorMin = new Vector2(0f, 0.5f);
            haRt.anchorMax = new Vector2(1f, 0.5f);
            haRt.sizeDelta = new Vector2(-12f, 10f);
            haRt.anchoredPosition = Vector2.zero;

            var handle = new GameObject("Handle");
            handle.transform.SetParent(handleArea.transform, false);
            var hRt = handle.AddComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(10f, 10f);
            var handleImg = handle.AddComponent<Image>();
            handleImg.color = Color.white;

            var slider = sliderGo.AddComponent<Slider>();
            slider.fillRect = fRt;
            slider.handleRect = hRt;
            slider.minValue = min;
            slider.maxValue = max;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            var valTxt = PixelUITheme.CreatePixelText("Val", row.transform, "", 13.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineRight);
            valTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 64f;

            return (slider, valTxt);
        }
    }
}
