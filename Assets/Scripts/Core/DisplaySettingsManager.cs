using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Dangal.Core
{
    public enum DangalDisplayMode
    {
        ExclusiveFullscreen = 0,
        BorderlessWindowed = 1,
        Windowed = 2
    }

    public enum DangalQualityPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    [Serializable]
    public struct DisplaySettingsData
    {
        public int DisplayMode;
        public int Width;
        public int Height;
        public int RefreshRate;
        public int MonitorIndex;
        public int VSyncCount;      // 0 = Off, 1 = Every V-Blank, 2 = Every 2nd V-Blank
        public int TargetFps;       // 30, 60, 120, 144, -1
        public int QualityPreset;   // 0=Low, 1=Medium, 2=High, 3=Ultra
        public int UiScaleIndex;    // 0=85%, 1=100%, 2=115%, 3=125%
        public float BrightnessExposure; // -1.5 to +1.5
        public float ScreenShakeIntensity; // 0.0 to 1.0
        public float MasterVolume; // 0.0 to 1.0
        public float SfxVolume;    // 0.0 to 1.0
        public float MusicVolume;  // 0.0 to 1.0
        public bool ReduceMotion;
        public bool ShowTutorialHints;

        public DisplaySettingsData Clone() => (DisplaySettingsData)MemberwiseClone();
    }

    /// <summary>
    /// Persists and applies PC display, frame pacing, URP graphics quality, UI scale, and camera shake settings.
    /// </summary>
    public static class DisplaySettingsManager
    {
        private const string PrefKey = "DANGAL_DISPLAY_SETTINGS_V2";
        private static bool _initialized;
        private static DisplaySettingsData _current;

        public static readonly float[] UiScales = { 0.85f, 1.00f, 1.15f, 1.25f };
        public static readonly int[] FpsOptions = { 30, 60, 120, 144, -1 };

        public static event Action<DisplaySettingsData> OnSettingsApplied;

        public static DisplaySettingsData Current
        {
            get
            {
                if (!_initialized) LoadAndApply();
                return _current;
            }
        }

        public static float ScreenShakeMultiplier => Current.ScreenShakeIntensity;

        public static float VfxDensityMultiplier => Current.QualityPreset switch
        {
            0 => 0.45f,
            1 => 0.75f,
            2 => 1.00f,
            _ => 1.35f
        };

        public static float UiScaleFactor
        {
            get
            {
                int idx = Mathf.Clamp(Current.UiScaleIndex, 0, UiScales.Length - 1);
                return UiScales[idx];
            }
        }

        public static DisplaySettingsData GetDefaults()
        {
            var res = Screen.currentResolution;
            return new DisplaySettingsData
            {
                DisplayMode = (int)DangalDisplayMode.BorderlessWindowed,
                Width = res.width > 0 ? res.width : 1920,
                Height = res.height > 0 ? res.height : 1080,
                RefreshRate = Mathf.Max(60, Mathf.RoundToInt((float)res.refreshRateRatio.value)),
                MonitorIndex = 0,
                VSyncCount = 1,
                TargetFps = 60,
                QualityPreset = (int)DangalQualityPreset.High,
                UiScaleIndex = 1,
                BrightnessExposure = 0f,
                ScreenShakeIntensity = 1f,
                MasterVolume = 1f,
                SfxVolume = 1f,
                MusicVolume = 0.7f,
                ReduceMotion = false,
                ShowTutorialHints = true
            };
        }

        public static void LoadAndApply()
        {
            _initialized = true;
            if (PlayerPrefs.HasKey(PrefKey))
            {
                try
                {
                    _current = JsonUtility.FromJson<DisplaySettingsData>(PlayerPrefs.GetString(PrefKey));
                }
                catch
                {
                    _current = GetDefaults();
                }
            }
            else
            {
                _current = GetDefaults();
            }
            Apply(_current, save: false);
        }

        public static void Apply(DisplaySettingsData data, bool save = true)
        {
            _initialized = true;
            data.UiScaleIndex = Mathf.Clamp(data.UiScaleIndex, 0, UiScales.Length - 1);
            data.QualityPreset = Mathf.Clamp(data.QualityPreset, 0, 3);
            data.VSyncCount = Mathf.Clamp(data.VSyncCount, 0, 2);
            data.BrightnessExposure = Mathf.Clamp(data.BrightnessExposure, -1.5f, 1.5f);
            data.ScreenShakeIntensity = Mathf.Clamp01(data.ScreenShakeIntensity);
            data.MasterVolume = Mathf.Clamp01(data.MasterVolume);
            data.SfxVolume = Mathf.Clamp01(data.SfxVolume);
            data.MusicVolume = Mathf.Clamp01(data.MusicVolume);
            _current = data;

            AudioListener.volume = data.MasterVolume;

            // 1. Display Mode & Resolution
            FullScreenMode mode = (DangalDisplayMode)data.DisplayMode switch
            {
                DangalDisplayMode.ExclusiveFullscreen => FullScreenMode.ExclusiveFullScreen,
                DangalDisplayMode.BorderlessWindowed => FullScreenMode.FullScreenWindow,
                _ => FullScreenMode.Windowed
            };

            if (data.Width >= 800 && data.Height >= 600)
            {
                var rate = new RefreshRate { numerator = (uint)Mathf.Max(30, data.RefreshRate), denominator = 1 };
                Screen.SetResolution(data.Width, data.Height, mode, rate);
            }
            else
            {
                Screen.fullScreenMode = mode;
            }

            // 2. Monitor selection (best-effort on standalone)
            if (data.MonitorIndex >= 0 && data.MonitorIndex < Display.displays.Length && data.MonitorIndex != 0)
            {
                var targetDisplay = Display.displays[data.MonitorIndex];
                if (!targetDisplay.active) targetDisplay.Activate();
            }

            // 3. V-Sync & FPS Cap
            QualitySettings.vSyncCount = data.VSyncCount;
            Application.targetFrameRate = data.VSyncCount > 0 ? -1 : data.TargetFps;

            // 4. URP Graphics Quality Preset
            if (QualitySettings.names != null && QualitySettings.names.Length > 0)
            {
                int qIdx = Mathf.Clamp(data.QualityPreset, 0, QualitySettings.names.Length - 1);
                QualitySettings.SetQualityLevel(qIdx, false);
            }

            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                switch ((DangalQualityPreset)data.QualityPreset)
                {
                    case DangalQualityPreset.Low:
                        urp.msaaSampleCount = 1;
                        urp.shadowDistance = 28f;
                        urp.shadowCascadeCount = 1;
                        break;
                    case DangalQualityPreset.Medium:
                        urp.msaaSampleCount = 2;
                        urp.shadowDistance = 45f;
                        urp.shadowCascadeCount = 2;
                        break;
                    case DangalQualityPreset.High:
                        urp.msaaSampleCount = 4;
                        urp.shadowDistance = 70f;
                        urp.shadowCascadeCount = 3;
                        break;
                    case DangalQualityPreset.Ultra:
                        urp.msaaSampleCount = 8;
                        urp.shadowDistance = 100f;
                        urp.shadowCascadeCount = 4;
                        break;
                }
            }

            // 5. UI Scale across active CanvasScalers
            ApplyUiScaleToScene();

            if (save)
            {
                PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(_current));
                PlayerPrefs.Save();
            }

            OnSettingsApplied?.Invoke(_current);
        }

        public static void ApplyUiScaleToScene()
        {
            float scale = UiScaleFactor;
            var scalers = UnityEngine.Object.FindObjectsByType<CanvasScaler>(FindObjectsSortMode.None);
            foreach (var s in scalers)
            {
                if (s.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    s.referenceResolution = new Vector2(1920f / scale, 1080f / scale);
                else if (s.uiScaleMode == CanvasScaler.ScaleMode.ConstantPixelSize)
                    s.scaleFactor = scale;
            }
        }

        public static List<Resolution> GetCleanResolutions()
        {
            var list = new List<Resolution>();
            var seen = new HashSet<string>();
            foreach (var r in Screen.resolutions)
            {
                if (r.width < 1024 || r.height < 640) continue;
                float aspect = r.width / (float)r.height;
                bool cleanAspect =
                    Mathf.Abs(aspect - 16f / 9f) < 0.06f ||
                    Mathf.Abs(aspect - 16f / 10f) < 0.06f ||
                    Mathf.Abs(aspect - 21f / 9f) < 0.08f;
                if (!cleanAspect) continue;

                int hz = Mathf.RoundToInt((float)r.refreshRateRatio.value);
                string key = $"{r.width}x{r.height}@{hz}";
                if (seen.Add(key)) list.Add(r);
            }

            if (list.Count == 0) list.Add(Screen.currentResolution);
            return list;
        }
    }
}
