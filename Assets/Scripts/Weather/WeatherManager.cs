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
        private ParticleSystem _dustParticles;
        private ParticleSystem _heatParticles;
        private readonly List<Transform> _fogBanks = new List<Transform>();
        private GridManager _grid;
        private float _lightningTimer;
        private float _baseLightIntensity = 1.35f;

        public void Initialize(List<WeatherCardDefinition> weatherCards, Light sunLight, GridManager grid = null)
        {
            _allWeather.Clear();
            _allWeather.AddRange(weatherCards);
            _sunLight = sunLight;
            _grid = grid;
            RefillAndShuffle();
            SetupParticleSystems();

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

            for (int i = 0; i < _fogBanks.Count; i++)
            {
                var bank = _fogBanks[i];
                if (bank == null || !bank.gameObject.activeSelf) continue;
                float speed = 0.45f + (i % 3) * 0.22f;
                Vector3 pos = bank.localPosition;
                pos.x += speed * Time.deltaTime;
                pos.y = 0.75f + Mathf.Sin(Time.time * 0.8f + i) * 0.14f;
                if (pos.x > 16f) pos.x = -16f;
                bank.localPosition = pos;
            }
        }

        private IEnumerator LightningFlashCoroutine()
        {
            if (_sunLight == null) yield break;
            float baseInt = _sunLight.intensity;
            _sunLight.intensity = 3.2f;
            yield return new WaitForSeconds(0.07f);
            _sunLight.intensity = baseInt;
            yield return new WaitForSeconds(0.06f);
            _sunLight.intensity = 2.6f;
            yield return new WaitForSeconds(0.05f);
            _sunLight.intensity = baseInt;
        }

        public WeatherCardDefinition DrawWeatherForRound(int round)
        {
            // Draw weather cards on Rounds 1, 3, 5, and 7
            if (round != 1 && round != 3 && round != 5 && round != 7)
                return CurrentWeather;

            if (_deck.Count == 0)
                RefillAndShuffle();

            var drawn = _deck[0];
            _deck.RemoveAt(0);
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
                    SetLight(new Color(1.0f, 0.94f, 0.82f), 1.35f);
                    RenderSettings.fogColor = new Color(0.68f, 0.78f, 0.84f);
                    RenderSettings.fogDensity = 0.010f;
                    SetParticles(rain: false, dust: true, heat: false, rainRate: 0f, dustRate: 14f, heatRate: 0f);
                    SetFogBanks(false, Color.clear);
                    break;

                case WeatherType.Bagyo:
                    SetLight(new Color(0.50f, 0.58f, 0.70f), 0.72f);
                    RenderSettings.fogColor = new Color(0.24f, 0.30f, 0.38f);
                    RenderSettings.fogDensity = 0.030f;
                    if (_rainParticles != null) _rainParticles.transform.rotation = Quaternion.Euler(78f, 25f, 18f);
                    SetParticles(rain: true, dust: false, heat: false, rainRate: 185f, dustRate: 0f, heatRate: 0f);
                    SetFogBanks(true, new Color(0.32f, 0.38f, 0.45f, 0.14f));
                    break;

                case WeatherType.MatindingInit:
                    SetLight(new Color(1.0f, 0.80f, 0.52f), 1.68f);
                    RenderSettings.fogColor = new Color(0.84f, 0.72f, 0.52f);
                    RenderSettings.fogDensity = 0.016f;
                    SetParticles(rain: false, dust: true, heat: true, rainRate: 0f, dustRate: 30f, heatRate: 42f);
                    SetFogBanks(false, Color.clear);
                    break;

                case WeatherType.MakapalNaHamog:
                    SetLight(new Color(0.76f, 0.80f, 0.84f), 0.88f);
                    RenderSettings.fogColor = new Color(0.76f, 0.80f, 0.82f);
                    RenderSettings.fogDensity = 0.058f;
                    SetParticles(rain: false, dust: true, heat: false, rainRate: 0f, dustRate: 28f, heatRate: 0f);
                    SetFogBanks(true, new Color(0.82f, 0.86f, 0.88f, 0.24f));
                    break;

                case WeatherType.Habagat:
                    SetLight(new Color(0.62f, 0.70f, 0.78f), 0.92f);
                    RenderSettings.fogColor = new Color(0.45f, 0.52f, 0.58f);
                    RenderSettings.fogDensity = 0.024f;
                    if (_rainParticles != null) _rainParticles.transform.rotation = Quaternion.Euler(84f, -15f, 10f);
                    SetParticles(rain: true, dust: false, heat: false, rainRate: 110f, dustRate: 0f, heatRate: 0f);
                    SetFogBanks(true, new Color(0.50f, 0.58f, 0.64f, 0.12f));
                    break;
            }
        }

        private void SetLight(Color color, float intensity)
        {
            _baseLightIntensity = intensity;
            if (_sunLight == null) return;
            _sunLight.color = color;
            _sunLight.intensity = intensity;
        }

        private void SetFogBanks(bool active, Color tint)
        {
            foreach (var bank in _fogBanks)
            {
                if (bank == null) continue;
                bank.gameObject.SetActive(active);
                if (active)
                {
                    var mr = bank.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial != null)
                        mr.sharedMaterial.color = tint;
                }
            }
        }

        private void SetParticles(bool rain, bool dust, bool heat, float rainRate, float dustRate, float heatRate)
        {
            if (_rainParticles != null)
            {
                var em = _rainParticles.emission;
                em.rateOverTime = rain ? rainRate : 0f;
                if (rain && !_rainParticles.isPlaying) _rainParticles.Play();
                else if (!rain && _rainParticles.isPlaying) _rainParticles.Stop();
            }

            if (_dustParticles != null)
            {
                var em = _dustParticles.emission;
                em.rateOverTime = dust ? dustRate : 0f;
                if (dust && !_dustParticles.isPlaying) _dustParticles.Play();
                else if (!dust && _dustParticles.isPlaying) _dustParticles.Stop();
            }

            if (_heatParticles != null)
            {
                var em = _heatParticles.emission;
                em.rateOverTime = heat ? heatRate : 0f;
                if (heat && !_heatParticles.isPlaying) _heatParticles.Play();
                else if (!heat && _heatParticles.isPlaying) _heatParticles.Stop();
            }
        }

        private void SetupParticleSystems()
        {
            if (_rainParticles == null)
            {
                var rainGo = new GameObject("WeatherRainVFX");
                rainGo.transform.SetParent(transform, false);
                rainGo.transform.position = new Vector3(0f, 10f, 0f);
                _rainParticles = rainGo.AddComponent<ParticleSystem>();
                var main = _rainParticles.main;
                main.startLifetime = 1.1f;
                main.startSpeed = 14f;
                main.startSize = 0.06f;
                main.startColor = new Color(0.72f, 0.84f, 0.95f, 0.55f);
                var shape = _rainParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(16f, 0.5f, 16f);
                rainGo.transform.rotation = Quaternion.Euler(90f, 0f, 12f);
                _rainParticles.Stop();
            }

            if (_dustParticles == null)
            {
                var dustGo = new GameObject("WeatherDustVFX");
                dustGo.transform.SetParent(transform, false);
                dustGo.transform.position = new Vector3(0f, 2f, 0f);
                _dustParticles = dustGo.AddComponent<ParticleSystem>();
                var main = _dustParticles.main;
                main.startLifetime = 3.5f;
                main.startSpeed = 0.6f;
                main.startSize = 0.14f;
                main.startColor = new Color(0.92f, 0.85f, 0.68f, 0.30f);
                var shape = _dustParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(15f, 2f, 15f);
                _dustParticles.Stop();
            }

            if (_heatParticles == null)
            {
                var heatGo = new GameObject("WeatherHeatEmbersVFX");
                heatGo.transform.SetParent(transform, false);
                heatGo.transform.position = new Vector3(0f, 0.5f, 0f);
                _heatParticles = heatGo.AddComponent<ParticleSystem>();
                var main = _heatParticles.main;
                main.startLifetime = 2.4f;
                main.startSpeed = 1.6f;
                main.startSize = 0.11f;
                main.startColor = new Color(1.0f, 0.62f, 0.20f, 0.55f);
                var shape = _heatParticles.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(16f, 0.5f, 16f);
                heatGo.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
                _heatParticles.Stop();
            }

            if (_fogBanks.Count == 0)
            {
                for (int i = 0; i < 6; i++)
                {
                    var fog = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(fog.GetComponent<Collider>());
                    fog.name = $"WeatherFogBank_{i}";
                    fog.transform.SetParent(transform, false);
                    fog.transform.localPosition = new Vector3(-12f + i * 5f, 0.75f, (i % 2 == 0 ? -3.2f : 3.2f));
                    fog.transform.localScale = new Vector3(6.5f, 0.08f, 4.8f);
                    fog.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateUnlitInstance(new Color(0.8f, 0.85f, 0.88f, 0.2f));
                    fog.SetActive(false);
                    _fogBanks.Add(fog.transform);
                }
            }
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
