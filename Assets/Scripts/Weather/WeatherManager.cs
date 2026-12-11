using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;
using Dangal.Cards;
using Dangal.Grid;

namespace Dangal.Weather
{
    /// <summary>
    /// Manages the 5-card Weather deck, Rounds 1/3/5/7 draws, Ang Ilustrado redraw,
    /// and 3D URP weather lighting, fog, and particle visuals.
    /// </summary>
    public class WeatherManager : MonoBehaviour
    {
        public WeatherCardDefinition CurrentWeather { get; private set; }
        public WeatherType CurrentWeatherType => CurrentWeather != null ? CurrentWeather.Type : WeatherType.Maaliwalas;

        private readonly List<WeatherCardDefinition> _deck = new List<WeatherCardDefinition>();
        private readonly List<WeatherCardDefinition> _allWeather = new List<WeatherCardDefinition>();
        private Light _sunLight;
        private ParticleSystem _rainParticles;
        private ParticleSystem _rainSplashParticles;
        private ParticleSystem _dustParticles;
        private ParticleSystem _heatParticles;
        private ParticleSystem _groundFogParticles;
        private ParticleSystem _windWispParticles;
        private ParticleSystem _sunbeamParticles;
        private GridManager _grid;
        private float _lightningTimer;
        private float _baseLightIntensity = 1.35f;
        private int _nextWeatherChangeRound = 1;

        public void Initialize(List<WeatherCardDefinition> weatherCards, Light sunLight, GridManager grid = null)
        {
            _allWeather.Clear();
            _allWeather.AddRange(weatherCards);
            _sunLight = sunLight;
            _grid = grid;
            RefillAndShuffle();
            SetupParticleSystems();
            _nextWeatherChangeRound = 11; // Clear skies for at least 10 rounds from match start

            // Start clear before Round 1 draw
            var clear = _allWeather.Find(w => w.Type == WeatherType.Maaliwalas) ?? _allWeather[0];
            ApplyWeatherVisuals(clear);
        }

        private void Update()
        {
            if (CurrentWeatherType == WeatherType.Bagyo && _sunLight != null)
            {
                _lightningTimer -= Time.deltaTime;
                if (_lightningTimer <= 0f)
                {
                    _lightningTimer = Random.Range(4.0f, 8.0f);
                    StartCoroutine(LightningFlashCoroutine());
                }
            }
            else if (CurrentWeatherType == WeatherType.MatindingInit && _sunLight != null)
            {
                _sunLight.intensity = _baseLightIntensity + Mathf.Sin(Time.time * 2.8f) * 0.14f;
            }
        }

        private IEnumerator LightningFlashCoroutine()
        {
            if (_sunLight == null) yield break;
            float baseInt = _sunLight.intensity;
            Color baseAmb = RenderSettings.ambientLight;
            _sunLight.intensity = 2.05f;
            RenderSettings.ambientLight = new Color(0.65f, 0.75f, 0.92f);
            yield return new WaitForSeconds(0.06f);
            _sunLight.intensity = baseInt;
            RenderSettings.ambientLight = baseAmb;
            yield return new WaitForSeconds(0.06f);
            _sunLight.intensity = 1.85f;
            RenderSettings.ambientLight = new Color(0.60f, 0.70f, 0.88f);
            yield return new WaitForSeconds(0.05f);
            _sunLight.intensity = baseInt;
            RenderSettings.ambientLight = baseAmb;
        }

        public WeatherCardDefinition DrawWeatherForRound(int round)
        {
            // Keep Maaliwalas clear for Rounds 1-10, then minimum 8 rounds between subsequent changes
            if (round < _nextWeatherChangeRound)
                return CurrentWeather;

            if (_deck.Count == 0)
                RefillAndShuffle();

            var drawn = _deck[0];
            _deck.RemoveAt(0);
            if (drawn.Type == CurrentWeatherType && _deck.Count > 0)
            {
                _deck.Add(drawn);
                drawn = _deck[0];
                _deck.RemoveAt(0);
            }
            _nextWeatherChangeRound = round + Random.Range(8, 12);
            ApplyWeatherVisuals(drawn);
            return drawn;
        }

        public WeatherCardDefinition RedrawWeather()
        {
            if (_deck.Count == 0)
                RefillAndShuffle();

            var drawn = _deck[0];
            _deck.RemoveAt(0);
            ApplyWeatherVisuals(drawn);
            return drawn;
        }

        public void SetWeather(WeatherType type)
        {
            var found = DangalDataRegistry.WeatherCards.Find(w => w.Type == type);
            if (found != null)
                ApplyWeatherVisuals(found);
        }

        public void ApplyWeatherVisuals(WeatherCardDefinition weather)
        {
            CurrentWeather = weather;
            if (weather == null) return;

            RenderSettings.fog = true;

            if (_grid != null)
            {
                foreach (var tile in _grid.Tiles.Values)
                    tile.SetWeatherVisualState(weather.Type);
            }

            switch (weather.Type)
            {
                case WeatherType.Maaliwalas:
                    SetLight(new Color(1.0f, 0.94f, 0.82f), 1.38f);
                    RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.84f);
                    RenderSettings.fogDensity = 0.004f;
                    SetParticles(rain: false, dust: true, heat: false, fog: false, splash: false, wind: false, sunbeam: false,
                        rainRate: 0f, dustRate: 10f, heatRate: 0f, fogRate: 0f, windRate: 0f, sunRate: 0f);
                    break;

                case WeatherType.Bagyo:
                    SetLight(new Color(0.54f, 0.62f, 0.74f), 0.82f);
                    RenderSettings.fogColor = new Color(0.24f, 0.30f, 0.38f);
                    RenderSettings.fogDensity = 0.012f;
                    if (_rainParticles != null)
                    {
                        _rainParticles.transform.rotation = Quaternion.identity;
                        var rm = _rainParticles.main;
                        rm.startSpeed = 1f;
                        rm.startColor = new Color(0.74f, 0.86f, 0.98f, 0.38f);
                        var vel = _rainParticles.velocityOverLifetime;
                        vel.enabled = true;
                        vel.x = 4.5f;
                        vel.y = -24f;
                        vel.z = -1.5f;
                    }
                    if (_rainSplashParticles != null)
                    {
                        var spm = _rainSplashParticles.main;
                        spm.startSize = new ParticleSystem.MinMaxCurve(0.24f, 0.44f);
                        spm.startColor = new Color(0.88f, 0.96f, 1f, 0.85f);
                    }
                    SetParticles(rain: true, dust: false, heat: false, fog: true, splash: true, wind: true, sunbeam: false,
                        rainRate: 340f, dustRate: 0f, heatRate: 0f, fogRate: 14f, windRate: 34f, sunRate: 0f, splashRate: 560f);
                    break;

                case WeatherType.MatindingInit:
                    SetLight(new Color(1.0f, 0.78f, 0.42f), 1.68f);
                    RenderSettings.fogColor = new Color(0.92f, 0.70f, 0.38f);
                    RenderSettings.fogDensity = 0.008f;
                    SetParticles(rain: false, dust: false, heat: true, fog: false, splash: false, wind: false, sunbeam: true,
                        rainRate: 0f, dustRate: 0f, heatRate: 55f, fogRate: 0f, windRate: 0f, sunRate: 10f);
                    break;

                case WeatherType.MakapalNaHamog:
                    SetLight(new Color(0.76f, 0.80f, 0.84f), 0.90f);
                    RenderSettings.fogColor = new Color(0.76f, 0.80f, 0.82f);
                    RenderSettings.fogDensity = 0.020f;
                    SetParticles(rain: false, dust: false, heat: false, fog: true, splash: false, wind: true, sunbeam: false,
                        rainRate: 0f, dustRate: 0f, heatRate: 0f, fogRate: 36f, windRate: 12f, sunRate: 0f);
                    break;

                case WeatherType.Habagat:
                    SetLight(new Color(0.64f, 0.72f, 0.82f), 0.94f);
                    RenderSettings.fogColor = new Color(0.45f, 0.52f, 0.58f);
                    RenderSettings.fogDensity = 0.010f;
                    if (_rainParticles != null)
                    {
                        _rainParticles.transform.rotation = Quaternion.identity;
                        var rm = _rainParticles.main;
                        rm.startSpeed = 1f;
                        rm.startColor = new Color(0.70f, 0.84f, 0.98f, 0.28f);
                        var vel = _rainParticles.velocityOverLifetime;
                        vel.enabled = true;
                        vel.x = 2.2f;
                        vel.y = -18f;
                        vel.z = -0.8f;
                    }
                    if (_rainSplashParticles != null)
                    {
                        var spm = _rainSplashParticles.main;
                        spm.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.30f);
                        spm.startColor = new Color(0.84f, 0.94f, 1f, 0.65f);
                    }
                    SetParticles(rain: true, dust: false, heat: false, fog: true, splash: true, wind: true, sunbeam: false,
                        rainRate: 150f, dustRate: 0f, heatRate: 0f, fogRate: 10f, windRate: 18f, sunRate: 0f, splashRate: 120f);
                    break;
            }

            var envCtrl = GetComponent<WeatherEnvironmentController>() ?? gameObject.AddComponent<WeatherEnvironmentController>();
            envCtrl.ApplyWeatherMood(CurrentWeatherType);
        }

        private void SetLight(Color color, float intensity)
        {
            _baseLightIntensity = intensity;
            if (_sunLight == null) return;
            _sunLight.color = color;
            _sunLight.intensity = intensity;
        }

        private void SetParticles(bool rain, bool dust, bool heat, bool fog, bool splash, bool wind, bool sunbeam,
            float rainRate, float dustRate, float heatRate, float fogRate, float windRate, float sunRate, float splashRate = -1f)
        {
            ToggleEmitter(_rainParticles, rain, rainRate);
            ToggleEmitter(_rainSplashParticles, splash, splashRate >= 0f ? splashRate : rainRate * 0.45f);
            ToggleEmitter(_dustParticles, dust, dustRate);
            ToggleEmitter(_heatParticles, heat, heatRate);
            ToggleEmitter(_groundFogParticles, fog, fogRate);
            ToggleEmitter(_windWispParticles, wind, windRate);
            ToggleEmitter(_sunbeamParticles, sunbeam, sunRate);
        }

        private static void ToggleEmitter(ParticleSystem ps, bool active, float rate)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.rateOverTime = active ? rate * DisplaySettingsManager.VfxDensityMultiplier : 0f;
            if (active && !ps.isPlaying) ps.Play();
            else if (!active && ps.isPlaying) ps.Stop();
        }

        private void SetupParticleSystems()
        {
            var cat = EnvironmentAssetCatalog.Load();
            var softMat = CreateParticleMaterial(null);
            var rainMat = (cat != null && cat.RainSpriteMat != null) ? cat.RainSpriteMat : CreateParticleMaterial(DangalTextures.GetRainStreakTexture());
            var splashMat = (cat != null && cat.RainGroundHitMat != null) ? cat.RainGroundHitMat : CreateParticleMaterial(DangalTextures.GetFogWispyTexture());
            var fogMat = CreateParticleMaterial(DangalTextures.GetFogWispyTexture());
            var sunMat = CreateParticleMaterial(DangalTextures.GetSunbeamDustTexture());

            if (_rainParticles == null)
            {
                var rainGo = new GameObject("WeatherRainVFX");
                rainGo.transform.SetParent(transform, false);
                rainGo.transform.position = new Vector3(0f, 11f, 0f);
                _rainParticles = rainGo.AddComponent<ParticleSystem>();
                var main = _rainParticles.main;
                main.startLifetime = 0.65f;
                main.startSpeed = 1f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.022f, 0.038f);
                main.startColor = new Color(0.76f, 0.88f, 1.0f, 0.34f);
                var shape = _rainParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(46f, 2f, 42f);
                var vel = _rainParticles.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.World;
                vel.x = 2.5f;
                vel.y = -20f;
                vel.z = -1f;
                var psr = rainGo.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.lengthScale = 1.6f;
                psr.velocityScale = 0.035f;
                psr.sharedMaterial = rainMat;
                rainGo.transform.rotation = Quaternion.identity;
                _rainParticles.Stop();
            }

            if (_rainSplashParticles == null)
            {
                var spGo = new GameObject("WeatherRainSplashesVFX");
                spGo.transform.SetParent(transform, false);
                spGo.transform.position = new Vector3(0f, 0.38f, 0f);
                _rainSplashParticles = spGo.AddComponent<ParticleSystem>();
                var main = _rainSplashParticles.main;
                main.startLifetime = 0.32f;
                main.startSpeed = 0.05f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.34f);
                main.startColor = new Color(0.84f, 0.94f, 1f, 0.68f);
                var shape = _rainSplashParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(44f, 0.45f, 40f);
                var szLife = _rainSplashParticles.sizeOverLifetime;
                szLife.enabled = true;
                szLife.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(1f, 1.15f)));
                var colLife = _rainSplashParticles.colorOverLifetime;
                colLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
                colLife.color = new ParticleSystem.MinMaxGradient(grad);
                var psr = spGo.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
                psr.sharedMaterial = splashMat;
                _rainSplashParticles.Stop();
            }

            if (_dustParticles == null)
            {
                var dustGo = new GameObject("WeatherDustVFX");
                dustGo.transform.SetParent(transform, false);
                dustGo.transform.position = new Vector3(0f, 2f, 0f);
                _dustParticles = dustGo.AddComponent<ParticleSystem>();
                var main = _dustParticles.main;
                main.startLifetime = 3.5f;
                main.startSpeed = 0.5f;
                main.startSize = 0.08f;
                main.startColor = new Color(1.0f, 0.92f, 0.62f, 0.35f);
                var shape = _dustParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(40f, 2f, 40f);
                dustGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = sunMat;
                _dustParticles.Stop();
            }

            if (_heatParticles == null)
            {
                var heatGo = new GameObject("WeatherHeatEmbersVFX");
                heatGo.transform.SetParent(transform, false);
                heatGo.transform.position = new Vector3(0f, 0.4f, 0f);
                _heatParticles = heatGo.AddComponent<ParticleSystem>();
                var main = _heatParticles.main;
                main.startLifetime = 2.6f;
                main.startSpeed = 1.4f;
                main.startSize = 0.14f;
                main.startColor = new Color(1.0f, 0.48f, 0.08f, 0.65f);
                var shape = _heatParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(40f, 0.4f, 40f);
                heatGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                heatGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = sunMat;
                _heatParticles.Stop();
            }

            if (_groundFogParticles == null)
            {
                var fogGo = new GameObject("WeatherVolumetricFogVFX");
                fogGo.transform.SetParent(transform, false);
                fogGo.transform.position = new Vector3(0f, 0.75f, 0f);
                _groundFogParticles = fogGo.AddComponent<ParticleSystem>();
                var main = _groundFogParticles.main;
                main.startLifetime = 6.5f;
                main.startSpeed = 0.8f;
                main.startSize = new ParticleSystem.MinMaxCurve(2.2f, 3.4f);
                main.startColor = new Color(0.86f, 0.90f, 0.92f, 0.13f);
                var shape = _groundFogParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(42f, 0.7f, 42f);
                var colLife = _groundFogParticles.colorOverLifetime;
                colLife.enabled = true;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0.85f, 0.7f), new GradientAlphaKey(0f, 1f) }
                );
                colLife.color = new ParticleSystem.MinMaxGradient(grad);
                fogGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                fogGo.GetComponent<ParticleSystemRenderer>().sharedMaterial = fogMat;
                _groundFogParticles.Stop();
            }

            if (_windWispParticles == null)
            {
                var windGo = new GameObject("WeatherWindWispsVFX");
                windGo.transform.SetParent(transform, false);
                windGo.transform.position = new Vector3(0f, 1.4f, 0f);
                _windWispParticles = windGo.AddComponent<ParticleSystem>();
                var main = _windWispParticles.main;
                main.startLifetime = 1.6f;
                main.startSpeed = 7.5f;
                main.startSize = 0.16f;
                main.startColor = new Color(0.78f, 0.86f, 0.94f, 0.24f);
                var shape = _windWispParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(40f, 2f, 40f);
                var psr = windGo.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.lengthScale = 6.5f;
                psr.sharedMaterial = fogMat;
                windGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                _windWispParticles.Stop();
            }

            if (_sunbeamParticles == null)
            {
                var sunGo = new GameObject("WeatherSunbeamsVFX");
                sunGo.transform.SetParent(transform, false);
                sunGo.transform.position = new Vector3(0f, 5.5f, 0f);
                _sunbeamParticles = sunGo.AddComponent<ParticleSystem>();
                var main = _sunbeamParticles.main;
                main.startLifetime = 4.5f;
                main.startSpeed = 0.25f;
                main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.0f);
                main.startColor = new Color(1.0f, 0.88f, 0.48f, 0.08f);
                var shape = _sunbeamParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(40f, 0.5f, 40f);
                var psr = sunGo.GetComponent<ParticleSystemRenderer>();
                psr.renderMode = ParticleSystemRenderMode.Stretch;
                psr.lengthScale = 4.0f;
                psr.sharedMaterial = sunMat;
                sunGo.transform.rotation = Quaternion.Euler(65f, 20f, 0f);
                _sunbeamParticles.Stop();
            }
        }

        private static Material CreateParticleMaterial(Texture2D customTex)
        {
            Texture2D tex = customTex;
            if (tex == null)
            {
                int size = 64;
                tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float center = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - center) / center;
                        float dy = (y - center) / center;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * (3f - 2f * a);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                }
                tex.Apply();
            }

            var shader = Shader.Find("Sprites/Default");
            Material mat;
            if (shader != null)
            {
                mat = new Material(shader);
            }
            else
            {
                mat = DangalMaterials.CreateUnlitInstance(Color.white);
                mat.SetFloat("_Surface", 1f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
            }
            mat.mainTexture = tex;
            return mat;
        }

        private void RefillAndShuffle()
        {
            _deck.Clear();
            _deck.AddRange(_allWeather);
            for (int i = _deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (_deck[i], _deck[j]) = (_deck[j], _deck[i]);
            }
        }
    }
}
