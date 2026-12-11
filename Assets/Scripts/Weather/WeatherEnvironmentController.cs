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
        private readonly List<Material> _cloudMats = new List<Material>();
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
            var cat = EnvironmentAssetCatalog.Load();
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _cloudMats.Clear();

            // Slice individual cloud silhouettes out of the Farland Skies Low Poly cloud panoramas
            // (Clouds_LP_02 / 03 are 12288x2048 6:1 strips; Clouds_LP_01 is 8192x6144)
            (int texIdx, Vector2 uvScale, Vector2 uvOff, float aspect)[] variants =
            {
                (1, new Vector2(0.16f, 0.85f), new Vector2(0.02f, 0.08f), 1.85f),
                (1, new Vector2(0.18f, 0.85f), new Vector2(0.32f, 0.08f), 2.10f),
                (1, new Vector2(0.15f, 0.85f), new Vector2(0.66f, 0.08f), 1.70f),
                (2, new Vector2(0.17f, 0.85f), new Vector2(0.10f, 0.08f), 2.00f),
                (2, new Vector2(0.16f, 0.85f), new Vector2(0.48f, 0.08f), 1.90f),
                (0, new Vector2(0.24f, 0.30f), new Vector2(0.18f, 0.35f), 1.65f)
            };

            bool hasFarland = cat != null && cat.CloudTextures != null && cat.CloudTextures.Count > 0;
            for (int v = 0; v < variants.Length; v++)
            {
                var m = new Material(shader);
                if (hasFarland)
                {
                    var tex = cat.CloudTextures[variants[v].texIdx % cat.CloudTextures.Count];
                    m.mainTexture = tex;
                    m.mainTextureScale = variants[v].uvScale;
                    m.mainTextureOffset = variants[v].uvOff;
                }
                else
                {
                    m.mainTexture = DangalTextures.GetFogWispyTexture();
                }
                m.color = new Color(1f, 1f, 1f, 0.44f);
                _cloudMats.Add(m);
            }

            var root = new GameObject("LowPolyClouds");
            root.transform.SetParent(transform, false);

            var rng = new System.Random(1896);
            for (int i = 0; i < 12; i++)
            {
                int vIdx = i % variants.Length;
                var cloud = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(cloud.GetComponent<Collider>());
                cloud.name = $"FarlandCloud_{i}_V{vIdx}";
                cloud.transform.SetParent(root.transform, false);
                Vector3 basePos = new Vector3(
                    -24f + (i % 6) * 9.2f + (float)rng.NextDouble() * 3.0f,
                    7.8f + (i % 3) * 0.9f,
                    -16f + (i / 6) * 20f + (float)rng.NextDouble() * 12f);
                cloud.transform.position = basePos;
                cloud.transform.rotation = Quaternion.Euler(90f, (float)rng.Next(-12, 13), 0f);
                float h = 2.1f + (float)rng.NextDouble() * 1.4f;
                cloud.transform.localScale = new Vector3(h * variants[vIdx].aspect, h, 1f);
                cloud.GetComponent<MeshRenderer>().sharedMaterial = _cloudMats[vIdx];
                _clouds.Add((cloud.transform, basePos, 0.28f + (float)rng.NextDouble() * 0.26f));
            }
        }

        private void UpdateClouds(Color col, bool visible)
        {
            bool show = _currentWeather == WeatherType.Maaliwalas || (visible && _currentWeather != WeatherType.MatindingInit);
            // Semi-opaque Farland Skies clouds: clearly visible as clouds while keeping board readable
            float alpha = _currentWeather == WeatherType.Maaliwalas ? 0.44f : 0.30f;
            for (int i = 0; i < _cloudMats.Count; i++)
                if (_cloudMats[i] != null) _cloudMats[i].color = new Color(col.r, col.g, col.b, alpha);
            for (int i = 0; i < _clouds.Count; i++)
                if (_clouds[i].tr != null) _clouds[i].tr.gameObject.SetActive(show);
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
