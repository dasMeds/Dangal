using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Dangal.Core;

namespace Dangal.Weather
{
    /// <summary>
    /// Controls URP Volume post-processing (ColorAdjustments exposure/tint, Bloom),
    /// Directional Light mood, and drifting low-poly clouds across all 5 weather states.
    /// </summary>
    public class WeatherEnvironmentController : MonoBehaviour
    {
        private Volume _volume;
        private ColorAdjustments _colorAdj;
        private Bloom _bloom;
        private Light _sunLight;
        private readonly List<(Transform tr, Vector3 basePos, float speed)> _clouds = new List<(Transform, Vector3, float)>();
        private Material _cloudMat;
        private WeatherType _currentWeather = WeatherType.Maaliwalas;

        private void Awake()
        {
            SetupVolume();
            SetupLowPolyClouds();
            DisplaySettingsManager.OnSettingsApplied += OnDisplaySettingsApplied;
        }

        private void OnDestroy()
        {
            DisplaySettingsManager.OnSettingsApplied -= OnDisplaySettingsApplied;
        }

        private void OnDisplaySettingsApplied(DisplaySettingsData data)
        {
            ApplyWeatherMood(_currentWeather);
        }

        public void ApplyWeatherMood(WeatherType weather)
        {
            _currentWeather = weather;
            if (_sunLight == null)
            {
                var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
                foreach (var l in lights)
                    if (l.type == LightType.Directional) { _sunLight = l; break; }
            }

            float userExposure = DisplaySettingsManager.Current.BrightnessExposure;
            bool highVfx = DisplaySettingsManager.Current.QualityPreset >= 1;

            switch (weather)
            {
                case WeatherType.Bagyo:
                    if (_sunLight != null) { _sunLight.color = new Color(0.56f, 0.64f, 0.78f); _sunLight.intensity = 0.72f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure - 0.18f);
                        _colorAdj.colorFilter.Override(new Color(0.84f, 0.89f, 0.98f));
                        _colorAdj.saturation.Override(-18f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.35f : 0.1f);
                    UpdateClouds(new Color(0.42f, 0.46f, 0.54f, 0.92f), true);
                    break;

                case WeatherType.MatindingInit:
                    if (_sunLight != null) { _sunLight.color = new Color(1.0f, 0.88f, 0.66f); _sunLight.intensity = 1.38f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure + 0.12f);
                        _colorAdj.colorFilter.Override(new Color(1.0f, 0.95f, 0.85f));
                        _colorAdj.saturation.Override(12f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.45f : 0.15f);
                    UpdateClouds(new Color(0.98f, 0.96f, 0.90f, 0.55f), false);
                    break;

                case WeatherType.MakapalNaHamog:
                    if (_sunLight != null) { _sunLight.color = new Color(0.82f, 0.86f, 0.88f); _sunLight.intensity = 0.85f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure - 0.05f);
                        _colorAdj.colorFilter.Override(new Color(0.90f, 0.93f, 0.95f));
                        _colorAdj.saturation.Override(-22f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.30f : 0.1f);
                    UpdateClouds(new Color(0.82f, 0.85f, 0.88f, 0.80f), true);
                    break;

                case WeatherType.Habagat:
                    if (_sunLight != null) { _sunLight.color = new Color(0.68f, 0.76f, 0.84f); _sunLight.intensity = 0.88f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure - 0.10f);
                        _colorAdj.colorFilter.Override(new Color(0.88f, 0.92f, 0.97f));
                        _colorAdj.saturation.Override(-10f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.30f : 0.1f);
                    UpdateClouds(new Color(0.58f, 0.63f, 0.70f, 0.85f), true);
                    break;

                default: // Maaliwalas
                    if (_sunLight != null) { _sunLight.color = new Color(1.0f, 0.96f, 0.88f); _sunLight.intensity = 1.15f; }
                    if (_colorAdj != null)
                    {
                        _colorAdj.postExposure.Override(userExposure);
                        _colorAdj.colorFilter.Override(Color.white);
                        _colorAdj.saturation.Override(4f);
                    }
                    if (_bloom != null) _bloom.intensity.Override(highVfx ? 0.22f : 0.05f);
                    UpdateClouds(new Color(0.98f, 0.98f, 0.96f, 0.78f), true);
                    break;
            }
        }

        private void SetupVolume()
        {
            _volume = gameObject.GetComponent<Volume>() ?? gameObject.AddComponent<Volume>();
            _volume.isGlobal = true;
            _volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _colorAdj = profile.Add<ColorAdjustments>(true);
            _bloom = profile.Add<Bloom>(true);
            _bloom.threshold.Override(0.95f);
            _volume.sharedProfile = profile;
        }

        private void SetupLowPolyClouds()
        {
            _cloudMat = DangalMaterials.CreateLitTextured(
                new Color(0.96f, 0.96f, 0.96f),
                DangalTextures.GetCanvasClothTexture(),
                0.05f);

            var root = new GameObject("LowPolyClouds");
            root.transform.SetParent(transform, false);

            var rng = new System.Random(1896);
            for (int i = 0; i < 6; i++)
            {
                var cloud = new GameObject($"LowPolyCloud_{i}");
                cloud.transform.SetParent(root.transform, false);
                Vector3 basePos = new Vector3(-12f + i * 4.8f, 9.5f + (i % 2) * 1.1f, -6f + (float)rng.NextDouble() * 12f);
                cloud.transform.position = basePos;

                for (int p = 0; p < 3; p++)
                {
                    var puff = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(puff.GetComponent<Collider>());
                    puff.transform.SetParent(cloud.transform, false);
                    puff.transform.localPosition = new Vector3((p - 1) * 0.9f, (p == 1 ? 0.22f : 0f), 0f);
                    puff.transform.localScale = new Vector3(1.3f + (p == 1 ? 0.5f : 0f), 0.55f + (p == 1 ? 0.25f : 0f), 1.0f);
                    puff.GetComponent<MeshRenderer>().sharedMaterial = _cloudMat;
                }
                _clouds.Add((cloud.transform, basePos, 0.25f + (float)rng.NextDouble() * 0.22f));
            }
        }

        private void UpdateClouds(Color col, bool visible)
        {
            if (_cloudMat != null) _cloudMat.color = col;
            foreach (var (tr, _, _) in _clouds)
                if (tr != null) tr.gameObject.SetActive(visible);
        }

        private void Update()
        {
            if (GameSessionConfig.ReduceMotion) return;
            for (int i = 0; i < _clouds.Count; i++)
            {
                var (tr, basePos, spd) = _clouds[i];
                if (tr == null || !tr.gameObject.activeSelf) continue;
                float x = Mathf.Repeat(basePos.x + Time.time * spd + 18f, 36f) - 18f;
                tr.position = new Vector3(x, basePos.y, basePos.z);
            }
        }
    }
}
