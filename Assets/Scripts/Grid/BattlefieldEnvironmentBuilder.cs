using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a lush, living Philippine valley diorama:
    /// coastal sea with dynamic undulating sea foam, sandy shoreline, 320 wind-swaying grass/foliage clusters,
    /// sparse swaying palms, warm camp lanterns, and drifting fireflies.
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;
        private Material _seaMat;
        private Dangal.Weather.WeatherManager _weatherMgr;
        private readonly List<(Transform tr, Vector3 basePos, Quaternion baseRot, float flex)> _swayingFoliage = new List<(Transform, Vector3, Quaternion, float)>();
        private readonly List<(Transform tr, Vector3 basePos, Vector3 dir)> _seaFoamWaves = new List<(Transform, Vector3, Vector3)>();
        private readonly List<Light> _lanternLights = new List<Light>();

        public void BuildEnvironment(int mapRadius, float hexOuterRadius, IReadOnlyDictionary<HexCoord, HexTile> tiles = null)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _swayingFoliage.Clear();
            _seaFoamWaves.Clear();
            _lanternLights.Clear();

            _envRoot = new GameObject("TabletopDiorama");
            _envRoot.transform.SetParent(transform, false);

            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;
            var rng = new System.Random(1898);

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.07f, 0.22f, 0.32f, 1f);
            }

            // 1. Coastal Sea using Simple Water Shader (balanced gentle waves & sea foam)
            var cat = EnvironmentAssetCatalog.Load();
            var sea = CreateBox("CoastalSea", new Vector3(0f, -0.84f, 0f),
                new Vector3(boardRadius * 6.8f, 0.08f, boardRadius * 6.2f),
                new Color(0.10f, 0.38f, 0.56f),
                DangalTextures.GetWaterRippleTexture(), 0.42f, new Vector2(12f, 11f));
            if (cat != null && cat.SimpleWaterMat != null)
            {
                _seaMat = new Material(cat.SimpleWaterMat);
                if (_seaMat.HasProperty("_WavesSpeed")) _seaMat.SetFloat("_WavesSpeed", 24f);
                if (_seaMat.HasProperty("_WaveIntensity")) _seaMat.SetFloat("_WaveIntensity", 0.016f);
                if (_seaMat.HasProperty("_Transparency")) _seaMat.SetFloat("_Transparency", 0.35f);
                if (_seaMat.HasProperty("_Emission")) _seaMat.SetFloat("_Emission", 0.015f);
                if (_seaMat.HasProperty("_FoamAmount")) _seaMat.SetFloat("_FoamAmount", 0.11f);
                if (_seaMat.HasProperty("_WaterFoamAmount")) _seaMat.SetFloat("_WaterFoamAmount", 0.09f);
                if (_seaMat.HasProperty("_ShoreFoamAmount")) _seaMat.SetFloat("_ShoreFoamAmount", 0.24f);
                if (_seaMat.HasProperty("_FoamSpeed")) _seaMat.SetFloat("_FoamSpeed", 0.004f);
                if (_seaMat.HasProperty("_WaterFoamSpeed")) _seaMat.SetFloat("_WaterFoamSpeed", 0.006f);
                if (_seaMat.HasProperty("_WaterBrightColor")) _seaMat.SetColor("_WaterBrightColor", new Color(0.14f, 0.52f, 0.72f, 0.95f));
                if (_seaMat.HasProperty("_WaterNearColor")) _seaMat.SetColor("_WaterNearColor", new Color(0.16f, 0.50f, 0.68f, 0.94f));
                if (_seaMat.HasProperty("_WaterDarkColor")) _seaMat.SetColor("_WaterDarkColor", new Color(0.07f, 0.32f, 0.52f, 0.96f));
                if (_seaMat.HasProperty("_WaterDeepColor")) _seaMat.SetColor("_WaterDeepColor", new Color(0.05f, 0.25f, 0.44f, 0.98f));
                sea.GetComponent<MeshRenderer>().sharedMaterial = _seaMat;
            }
            else
            {
                _seaMat = sea.GetComponent<MeshRenderer>().sharedMaterial;
            }

            // 2. Lower Sandy Beach Terrace + Undulating Shoreline Sea Foam + Elevated Grass Island Plateau
            float beachHalfX = boardRadius * 3.62f * 0.5f;
            float beachHalfZ = boardRadius * 3.18f * 0.5f;
            CreateBox("CampaignTableWood", new Vector3(0f, -0.74f, 0f),
                new Vector3(boardRadius * 3.62f, 0.14f, boardRadius * 3.18f),
                new Color(0.86f, 0.76f, 0.56f),
                DangalTextures.GetSmoothSandTexture(), 0.06f, new Vector2(12f, 10f));

            // Soft frothy sea foam hugging all 4 sides of the lower sandy beach
            var foamMat = DangalMaterials.CreateUnlitTextured(
                new Color(0.92f, 0.98f, 1.0f, 0.76f),
                DangalTextures.GetSeaFoamTexture(),
                transparent: true);
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                int count = alongX ? 22 : 18;
                float span = alongX ? beachHalfX * 2.02f : beachHalfZ * 2.02f;
                for (int f = 0; f < count; f++)
                {
                    float u = -0.5f + (f + 0.5f) / count;
                    Vector3 fPos;
                    Vector3 dir;
                    float rotY;
                    if (side == 0) { fPos = new Vector3(u * span, -0.75f,  beachHalfZ + 0.30f); dir = Vector3.forward; rotY = 0f; }
                    else if (side == 1) { fPos = new Vector3(u * span, -0.75f, -beachHalfZ - 0.30f); dir = Vector3.back; rotY = 180f; }
                    else if (side == 2) { fPos = new Vector3( beachHalfX + 0.30f, -0.75f, u * span); dir = Vector3.right; rotY = 90f; }
                    else { fPos = new Vector3(-beachHalfX - 0.30f, -0.75f, u * span); dir = Vector3.left; rotY = 270f; }

                    var foam = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    DestroyImmediate(foam.GetComponent<Collider>());
                    foam.name = $"ShoreFoam_{side}_{f}";
                    foam.transform.SetParent(_envRoot.transform, false);
                    foam.transform.position = fPos;
                    float segW = (span / count) * 1.65f;
                    foam.transform.localScale = new Vector3(segW, 1.15f + (float)rng.NextDouble() * 0.45f, 1f);
                    foam.transform.rotation = Quaternion.Euler(90f, rotY, 0f);
                    foam.GetComponent<MeshRenderer>().sharedMaterial = foamMat;
                    _seaFoamWaves.Add((foam.transform, fPos, dir));
                }
            }

            // Elevated earth/stone embankment + elevated lush valley plateau (board sits slightly above the beach)
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.56f, 0f),
                new Vector3(boardRadius * 3.30f, 0.22f, boardRadius * 2.86f),
                new Color(0.48f, 0.38f, 0.24f),
                DangalTextures.GetStoneTexture(), 0.14f, new Vector2(10f, 10f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.35f, 0f),
                new Vector3(boardRadius * 3.22f, 0.22f, boardRadius * 2.78f),
                new Color(0.24f, 0.48f, 0.26f),
                DangalTextures.GetValleyMeadowTexture(), 0.14f, new Vector2(10f, 9f));

            // Compact felt mat under the Weather & 3D-stacked Diskarte cards (flush with elevated plateau)
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX, -0.225f, 0f),
                new Vector3(3.1f, 0.03f, 5.9f),
                new Color(0.24f, 0.18f, 0.14f),
                DangalTextures.GetCardMatTexture(), 0.18f, new Vector2(4f, 7f));

            // 4. Dense Perimeter Tropical Forests (68 trees grouped in natural wooded groves)
            if (cat != null && cat.Trees.Count > 0)
            {
                int groveCenters = 12;
                for (int g = 0; g < groveCenters; g++)
                {
                    float angle = (g / (float)groveCenters) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.25f;
                    float cx = Mathf.Cos(angle) * boardRadius * (1.22f + (float)rng.NextDouble() * 0.26f);
                    float cz = Mathf.Sin(angle) * boardRadius * (1.08f + (float)rng.NextDouble() * 0.22f);
                    int treesInGrove = 4 + rng.Next(4);
                    for (int t = 0; t < treesInGrove; t++)
                    {
                        float tx = cx + ((float)rng.NextDouble() - 0.5f) * 3.4f;
                        float tz = cz + ((float)rng.NextDouble() - 0.5f) * 3.0f;
                        if (Mathf.Abs(tx) < boardRadius * 0.96f && Mathf.Abs(tz) < boardRadius * 0.84f) continue;
                        if (Mathf.Abs(tx) > boardRadius * 1.54f || Mathf.Abs(tz) > boardRadius * 1.34f) continue;
                        if (Mathf.Abs(tx + cardZoneX) < 2.8f && Mathf.Abs(tz) < 4.0f) continue;

                        Vector3 pos = new Vector3(tx, -0.24f, tz);
                        var tPrefab = cat.Trees[rng.Next(cat.Trees.Count)];
                        var spawned = EnvironmentAssetCatalog.SpawnFitted(tPrefab, _envRoot.transform, pos, 0.68f + (float)rng.NextDouble() * 0.40f, rng.Next(0, 360));
                        if (spawned != null) _swayingFoliage.Add((spawned.transform, pos, spawned.transform.localRotation, 0.72f));
                    }
                }
            }

            // 5. Dense Valley Undergrowth: 360 Bushes, Tall Grasses, Wildflowers & Stylized Boulders
            int natureClusters = 360;
            for (int g = 0; g < natureClusters; g++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.56f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.36f;
                if (Mathf.Abs(x) < boardRadius * 0.94f && Mathf.Abs(z) < boardRadius * 0.80f) continue;
                if (Mathf.Abs(x + cardZoneX) < 2.2f && Mathf.Abs(z) < 3.6f) continue;

                Vector3 pos = new Vector3(x, -0.24f, z);
                if (cat != null && (cat.Bushes.Count > 0 || cat.Grasses.Count > 0))
                {
                    GameObject prefab = null;
                    float sz = 0.55f;
                    int roll = rng.Next(100);
                    bool isRock = false;
                    if (roll < 36 && cat.Bushes.Count > 0) { prefab = cat.Bushes[rng.Next(cat.Bushes.Count)]; sz = 0.28f + (float)rng.NextDouble() * 0.16f; }
                    else if (roll < 76 && cat.Grasses.Count > 0) { prefab = cat.Grasses[rng.Next(cat.Grasses.Count)]; sz = 0.22f + (float)rng.NextDouble() * 0.14f; }
                    else if (roll < 91 && cat.Flowers.Count > 0) { prefab = cat.Flowers[rng.Next(cat.Flowers.Count)]; sz = 0.20f + (float)rng.NextDouble() * 0.12f; }
                    else if (cat.Rocks.Count > 0) { prefab = cat.Rocks[rng.Next(cat.Rocks.Count)]; sz = 0.24f + (float)rng.NextDouble() * 0.16f; isRock = true; }

                    if (prefab != null)
                    {
                        var spawned = EnvironmentAssetCatalog.SpawnFitted(prefab, _envRoot.transform, pos, sz, rng.Next(0, 360));
                        if (spawned != null && !isRock)
                            _swayingFoliage.Add((spawned.transform, pos, spawned.transform.localRotation, roll < 36 ? 0.85f : 1.15f));
                    }
                }
            }

            // 6. Subtle Ambient Fireflies / Golden Motes
            var ffGo = new GameObject("AmbientFireflies");
            ffGo.transform.SetParent(_envRoot.transform, false);
            ffGo.transform.position = new Vector3(0f, 0.7f, 0f);
            var ps = ffGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.startLifetime = 4.5f;
            main.startSpeed = 0.35f;
            main.startSize = 0.08f;
            main.startColor = new Color(1.0f, 0.90f, 0.42f, 0.55f);
            var em = ps.emission;
            em.rateOverTime = 12f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(boardRadius * 2.8f, 1.2f, boardRadius * 2.4f);
            var psr = ffGo.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = DangalMaterials.CreateUnlitInstance(new Color(1.0f, 0.90f, 0.45f, 0.8f));
        }

        private GameObject CreateBox(string objName, Vector3 pos, Vector3 scale, Color color, Texture2D tex = null, float smoothness = 0.20f, Vector2? tiling = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = objName;
            go.transform.SetParent(_envRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = tex != null
                ? DangalMaterials.CreateLitTextured(color, tex, smoothness, tiling)
                : DangalMaterials.CreateLitInstance(color);
            return go;
        }

        private void Update()
        {
            if (GameSessionConfig.ReduceMotion) return;
            float t = Time.time;

            if (_seaMat != null)
            {
                Vector2 seaUv = new Vector2(t * 0.03f, t * 0.02f);
                _seaMat.mainTextureOffset = seaUv;
                if (_seaMat.HasProperty("_BaseMap")) _seaMat.SetTextureOffset("_BaseMap", seaUv);
            }

            if (_weatherMgr == null) _weatherMgr = FindAnyObjectByType<Dangal.Weather.WeatherManager>();
            WeatherType w = _weatherMgr != null ? _weatherMgr.CurrentWeatherType : WeatherType.Maaliwalas;

            float windLean = w switch
            {
                WeatherType.Bagyo => 14.5f,
                WeatherType.Habagat => 8.5f,
                _ => 1.0f
            };
            float windAmp = w switch
            {
                WeatherType.Bagyo => 12.5f,
                WeatherType.Habagat => 7.2f,
                WeatherType.MakapalNaHamog => 2.0f,
                _ => 3.2f
            };
            float windFreq = w switch
            {
                WeatherType.Bagyo => 5.6f,
                WeatherType.Habagat => 4.0f,
                _ => 2.0f
            };

            // Weather-driven spatial wind gusts rippling across all perimeter trees, bushes & grass
            for (int i = 0; i < _swayingFoliage.Count; i++)
            {
                var (tr, basePos, baseRot, flex) = _swayingFoliage[i];
                if (tr == null) continue;
                float gust = Mathf.Sin(t * windFreq + basePos.x * 0.42f + basePos.z * 0.38f)
                           + 0.45f * Mathf.Sin(t * windFreq * 1.85f + basePos.x * 0.85f);
                float bendZ = (windLean + gust * windAmp) * flex;
                float bendX = (windLean * 0.35f + gust * windAmp * 0.4f) * flex;
                tr.localRotation = baseRot * Quaternion.Euler(bendX, 0f, bendZ);
            }

            // Dynamic undulating coastal sea foam (tide surge + vertical ripple)
            for (int i = 0; i < _seaFoamWaves.Count; i++)
            {
                var (tr, basePos, dir) = _seaFoamWaves[i];
                if (tr == null) continue;
                float surge = Mathf.Sin(t * 1.4f + i * 0.45f);
                tr.localPosition = basePos + dir * (surge * 0.28f) + Vector3.up * (surge * 0.025f);
            }

            for (int i = 0; i < _lanternLights.Count; i++)
            {
                var l = _lanternLights[i];
                if (l == null) continue;
                l.intensity = 1.5f + Mathf.Sin(t * 7.5f + i * 2.1f) * 0.22f;
            }
        }
    }
}
