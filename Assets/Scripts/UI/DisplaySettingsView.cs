using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Dangal.Core;

namespace Dangal.UI
{
    /// <summary>
    /// PC-Grade Display, Frame Pacing, Graphics Quality, UI Scale, Brightness, and Screen Shake settings modal
    /// with a 15-second "Keep Changes?" automatic revert safety timer.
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

        private TextMeshProUGUI _modeValTxt;
        private TextMeshProUGUI _resValTxt;
        private TextMeshProUGUI _monValTxt;
        private TextMeshProUGUI _vsyncValTxt;
        private TextMeshProUGUI _fpsValTxt;
        private TextMeshProUGUI _qualValTxt;
        private TextMeshProUGUI _qualSummaryTxt;
        private TextMeshProUGUI _uiScaleValTxt;
        private Slider _brightSlider;
        private TextMeshProUGUI _brightValTxt;
        private Slider _shakeSlider;
        private TextMeshProUGUI _shakeValTxt;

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
            _rootModal.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.02f, 0.75f);

            var panel = PixelUITheme.CreatePixelPanel(
                "DisplaySettingsPanel", _rootModal.transform,
                PixelUITheme.PanelSlate, PixelUITheme.GoldTrim,
                new Vector2(0.14f, 0.10f), new Vector2(0.86f, 0.90f),
                Vector2.zero, Vector2.zero);

            var header = PixelUITheme.CreatePixelPanel(
                "Header", panel.transform,
                PixelUITheme.HeaderBar, PixelUITheme.GoldTrim,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(12f, -48f), new Vector2(-12f, -10f));
            var hTxt = PixelUITheme.CreatePixelText("Title", header.transform,
                "<b>DISPLAY & GRAPHICS SETTINGS</b>", 15f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineLeft);
            hTxt.rectTransform.offsetMin = new Vector2(12f, 2f);

            var closeBtn = PixelUITheme.CreatePixelButton("CloseBtn", header.transform, "X CLOSE", PixelUITheme.CrimsonBtn, 12f);
            var cRt = closeBtn.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 0.5f);
            cRt.anchorMax = new Vector2(1f, 0.5f);
            cRt.pivot = new Vector2(1f, 0.5f);
            cRt.sizeDelta = new Vector2(90f, 28f);
            cRt.anchoredPosition = new Vector2(-8f, 0f);
            closeBtn.onClick.AddListener(Hide);

            // Body Container
            var body = PixelUITheme.CreatePixelPanel(
                "Body", panel.transform,
                new Color(0.13f, 0.11f, 0.09f, 0.96f), PixelUITheme.GoldTrim,
                new Vector2(0f, 0f), new Vector2(1f, 1f),
                new Vector2(16f, 62f), new Vector2(-16f, -56f));

            var vlg = body.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 12, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;

            AddSectionLabel(body.transform, "WINDOW & RESOLUTION");
            _modeValTxt = AddCycleRow(body.transform, "Display Mode", () =>
            {
                _pending.DisplayMode = (_pending.DisplayMode + 1) % 3;
                RefreshLabels();
            });
            _resValTxt = AddCycleRow(body.transform, "Resolution", () =>
            {
                if (_resolutions.Count > 0)
                {
                    _resIndex = (_resIndex + 1) % _resolutions.Count;
                    var r = _resolutions[_resIndex];
                    _pending.Width = r.width;
                    _pending.Height = r.height;
                    _pending.RefreshRate = Mathf.Max(30, Mathf.RoundToInt((float)r.refreshRateRatio.value));
                    RefreshLabels();
                }
            });
            _monValTxt = AddCycleRow(body.transform, "Target Monitor", () =>
            {
                int count = Mathf.Max(1, Display.displays.Length);
                _pending.MonitorIndex = (_pending.MonitorIndex + 1) % count;
                RefreshLabels();
            });

            AddSectionLabel(body.transform, "FRAME PACING & GRAPHICS QUALITY");
            _vsyncValTxt = AddCycleRow(body.transform, "V-Sync", () =>
            {
                _pending.VSyncCount = (_pending.VSyncCount + 1) % 3;
                RefreshLabels();
            });
            _fpsValTxt = AddCycleRow(body.transform, "Target FPS Cap", () =>
            {
                int cur = Array.IndexOf(DisplaySettingsManager.FpsOptions, _pending.TargetFps);
                int next = (cur + 1) % DisplaySettingsManager.FpsOptions.Length;
                _pending.TargetFps = DisplaySettingsManager.FpsOptions[next];
                RefreshLabels();
            });
            _qualValTxt = AddCycleRow(body.transform, "Quality Preset", () =>
            {
                _pending.QualityPreset = (_pending.QualityPreset + 1) % 4;
                RefreshLabels();
            });

            _qualSummaryTxt = PixelUITheme.CreatePixelText("QualSummary", body.transform, "", 11.5f, PixelUITheme.TextMuted, TextAlignmentOptions.MidlineLeft);
            var qle = _qualSummaryTxt.gameObject.AddComponent<LayoutElement>();
            qle.preferredHeight = 20f;

            AddSectionLabel(body.transform, "CAMERA & UI ACCESSIBILITY");
            _uiScaleValTxt = AddCycleRow(body.transform, "UI Scale", () =>
            {
                _pending.UiScaleIndex = (_pending.UiScaleIndex + 1) % DisplaySettingsManager.UiScales.Length;
                RefreshLabels();
            });

            (_brightSlider, _brightValTxt) = AddSliderRow(body.transform, "Brightness / Exposure", -1.5f, 1.5f, val =>
            {
                _pending.BrightnessExposure = val;
                RefreshLabels();
            });
            (_shakeSlider, _shakeValTxt) = AddSliderRow(body.transform, "Screen Shake Intensity", 0f, 1f, val =>
            {
                _pending.ScreenShakeIntensity = val;
                RefreshLabels();
            });

            // Footer Buttons
            var footer = new GameObject("Footer");
            footer.transform.SetParent(panel.transform, false);
            var fRt = footer.AddComponent<RectTransform>();
            fRt.anchorMin = new Vector2(0f, 0f);
            fRt.anchorMax = new Vector2(1f, 0f);
            fRt.offsetMin = new Vector2(16f, 12f);
            fRt.offsetMax = new Vector2(-16f, 52f);
            var fhlg = footer.AddComponent<HorizontalLayoutGroup>();
            fhlg.spacing = 12f;
            fhlg.childControlWidth = true;
            fhlg.childControlHeight = true;

            var resetBtn = PixelUITheme.CreatePixelButton("ResetBtn", footer.transform, "RESET TO DEFAULTS", PixelUITheme.PlaqueDark, 12.5f);
            resetBtn.onClick.AddListener(() =>
            {
                _pending = DisplaySettingsManager.GetDefaults();
                SyncResolutionIndex();
                RefreshLabels();
            });

            var applyBtn = PixelUITheme.CreatePixelButton("ApplyBtn", footer.transform, "APPLY CHANGES", PixelUITheme.CrimsonBtn, 13f);
            applyBtn.onClick.AddListener(ApplyPendingChanges);

            BuildConfirmModal(panel.transform);
            _rootModal.SetActive(false);
        }

        public void Show()
        {
            if (_rootModal == null) return;
            _resolutions = DisplaySettingsManager.GetCleanResolutions();
            _pending = DisplaySettingsManager.Current.Clone();
            SyncResolutionIndex();
            RefreshLabels();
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
            {
                _qualValTxt.text = ((DangalQualityPreset)_pending.QualityPreset).ToString();
            }
            if (_qualSummaryTxt != null)
            {
                string msaa = _pending.QualityPreset switch { 0 => "Off", 1 => "2x", 2 => "4x", _ => "8x" };
                string shad = _pending.QualityPreset switch { 0 => "28m", 1 => "45m", 2 => "70m", _ => "100m" };
                string vfx = _pending.QualityPreset switch { 0 => "45%", 1 => "75%", 2 => "100%", _ => "135%" };
                _qualSummaryTxt.text = $"  MSAA: {msaa}   |   Shadow Distance: {shad}   |   Weather & Water VFX: {vfx}";
            }
            if (_uiScaleValTxt != null)
                _uiScaleValTxt.text = $"{Mathf.RoundToInt(DisplaySettingsManager.UiScales[Mathf.Clamp(_pending.UiScaleIndex, 0, 3)] * 100f)}%";
            if (_brightSlider != null) _brightSlider.SetValueWithoutNotify(_pending.BrightnessExposure);
            if (_brightValTxt != null) _brightValTxt.text = $"{_pending.BrightnessExposure:+0.00;-0.00;0.00} EV";
            if (_shakeSlider != null) _shakeSlider.SetValueWithoutNotify(_pending.ScreenShakeIntensity);
            if (_shakeValTxt != null) _shakeValTxt.text = $"{Mathf.RoundToInt(_pending.ScreenShakeIntensity * 100f)}%";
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

        private static void AddSectionLabel(Transform parent, string text)
        {
            var t = PixelUITheme.CreatePixelText($"Sec_{text}", parent, $"<b><color=#F5C451>{text}</color></b>", 12f, PixelUITheme.GoldSoft, TextAlignmentOptions.BottomLeft);
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 20f;
        }

        private static TextMeshProUGUI AddCycleRow(Transform parent, string label, Action onCycle)
        {
            var row = new GameObject($"Row_{label}");
            row.transform.SetParent(parent, false);
            var le = row.AddComponent<LayoutElement>();
            le.preferredHeight = 30f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var lbl = PixelUITheme.CreatePixelText("Label", row.transform, label, 13f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var btn = PixelUITheme.CreatePixelButton("CycleBtn", row.transform, "", PixelUITheme.CobaltBtn, 12.5f);
            btn.gameObject.AddComponent<LayoutElement>().preferredWidth = 240f;
            btn.onClick.AddListener(() => onCycle?.Invoke());
            return btn.GetComponentInChildren<TextMeshProUGUI>();
        }

        private static (Slider slider, TextMeshProUGUI valTxt) AddSliderRow(Transform parent, string label, float min, float max, Action<float> onChanged)
        {
            var row = new GameObject($"SliderRow_{label}");
            row.transform.SetParent(parent, false);
            row.AddComponent<LayoutElement>().preferredHeight = 30f;
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 10f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var lbl = PixelUITheme.CreatePixelText("Label", row.transform, label, 13f, PixelUITheme.TextLight, TextAlignmentOptions.MidlineLeft);
            lbl.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            var sliderGo = PixelUITheme.CreatePixelPanel("SliderTrack", row.transform, PixelUITheme.PlaqueDark, PixelUITheme.GoldTrim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            sliderGo.AddComponent<LayoutElement>().preferredWidth = 165f;
            var slider = sliderGo.AddComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;

            var fillArea = new GameObject("FillArea");
            fillArea.transform.SetParent(sliderGo.transform, false);
            var faRt = fillArea.AddComponent<RectTransform>();
            faRt.anchorMin = new Vector2(0.04f, 0.2f);
            faRt.anchorMax = new Vector2(0.96f, 0.8f);
            faRt.offsetMin = Vector2.zero;
            faRt.offsetMax = Vector2.zero;

            var handle = PixelUITheme.CreatePixelPanel("Handle", fillArea.transform, PixelUITheme.GoldSoft, PixelUITheme.GoldTrim, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var hRt = handle.GetComponent<RectTransform>();
            hRt.sizeDelta = new Vector2(14f, 0f);
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = hRt;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));

            var valTxt = PixelUITheme.CreatePixelText("Val", row.transform, "", 12.5f, PixelUITheme.GoldSoft, TextAlignmentOptions.MidlineRight);
            valTxt.gameObject.AddComponent<LayoutElement>().preferredWidth = 75f;

            return (slider, valTxt);
        }
    }
}
