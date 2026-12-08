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
        private GridManager _grid;
        private float _lightningTimer;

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
                    _lightningTimer = Random.Range(4.5f, 9f);
                    StartCoroutine(LightningFlashCoroutine());
                }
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
                    RenderSettings.fogDensity = 0.012f;
                    SetParticles(rain: false, dust: false, 0f);
                    break;

                case WeatherType.Bagyo:
                    SetLight(new Color(0.55f, 0.62f, 0.72f), 0.75f);
                    RenderSettings.fogColor = new Color(0.28f, 0.34f, 0.40f);
                    RenderSettings.fogDensity = 0.032f;
                    SetParticles(rain: true, dust: false, 160f);
                    break;

                case WeatherType.MatindingInit:
                    SetLight(new Color(1.0f, 0.82f, 0.56f), 1.65f);
                    RenderSettings.fogColor = new Color(0.84f, 0.72f, 0.52f);
                    RenderSettings.fogDensity = 0.018f;
                    SetParticles(rain: false, dust: true, 45f);
                    break;

                case WeatherType.MakapalNaHamog:
                    SetLight(new Color(0.78f, 0.82f, 0.84f), 0.90f);
                    RenderSettings.fogColor = new Color(0.75f, 0.78f, 0.80f);
                    RenderSettings.fogDensity = 0.065f;
                    SetParticles(rain: false, dust: true, 25f);
                    break;

                case WeatherType.Habagat:
                    SetLight(new Color(0.65f, 0.72f, 0.78f), 0.95f);
                    RenderSettings.fogColor = new Color(0.45f, 0.52f, 0.58f);
                    RenderSettings.fogDensity = 0.025f;
                    SetParticles(rain: true, dust: false, 95f);
                    break;
            }
        }

        private void SetLight(Color color, float intensity)
        {
            if (_sunLight == null) return;
            _sunLight.color = color;
            _sunLight.intensity = intensity;
        }

        private void SetParticles(bool rain, bool dust, float rate)
        {
            if (_rainParticles != null)
            {
                var em = _rainParticles.emission;
                em.rateOverTime = rain ? rate : 0f;
                if (rain && !_rainParticles.isPlaying) _rainParticles.Play();
                else if (!rain && _rainParticles.isPlaying) _rainParticles.Stop();
            }

            if (_dustParticles != null)
            {
                var em = _dustParticles.emission;
                em.rateOverTime = dust ? rate : 0f;
                if (dust && !_dustParticles.isPlaying) _dustParticles.Play();
                else if (!dust && _dustParticles.isPlaying) _dustParticles.Stop();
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
