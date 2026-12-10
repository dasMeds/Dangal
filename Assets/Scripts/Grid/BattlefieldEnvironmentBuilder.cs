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
        private readonly List<(Transform tr, Vector3 basePos)> _swayingFoliage = new List<(Transform, Vector3)>();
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

            // 1. Coastal Sea (ShoreLine Stylized Water for URP) & Dynamic Undulating Shoreline Sea Foam
            var cat = EnvironmentAssetCatalog.Load();
            var sea = CreateBox("CoastalSea", new Vector3(0f, -0.84f, 0f),
                new Vector3(boardRadius * 6.8f, 0.08f, boardRadius * 6.2f),
                new Color(0.10f, 0.36f, 0.54f),
                DangalTextures.GetWaterRippleTexture(), 0.72f, new Vector2(12f, 11f));
            if (cat != null && cat.ShoreLineOceanMat != null)
            {
                _seaMat = new Material(cat.ShoreLineOceanMat);
                sea.GetComponent<MeshRenderer>().sharedMaterial = _seaMat;
            }
            else
            {
                _seaMat = sea.GetComponent<MeshRenderer>().sharedMaterial;
            }

            var foamMat = DangalMaterials.CreateUnlitTextured(
                new Color(0.76f, 0.94f, 1.0f, 0.72f),
                DangalTextures.GetSeaFoamTexture(),
                transparent: true);

            for (int f = 0; f < 60; f++)
            {
                float angle = (f / 60f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.09f;
                float rx = boardRadius * 1.66f + (float)rng.NextDouble() * 1.6f;
                float rz = boardRadius * 1.44f + (float)rng.NextDouble() * 1.4f;
                Vector3 fPos = new Vector3(Mathf.Cos(angle) * rx, -0.77f, Mathf.Sin(angle) * rz);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;

                var foam = GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediate(foam.GetComponent<Collider>());
                foam.name = $"SeaFoam_{f}";
                foam.transform.SetParent(_envRoot.transform, false);
                foam.transform.position = fPos;
                float rScale = 1.6f + (float)rng.NextDouble() * 2.4f;
                foam.transform.localScale = new Vector3(rScale, rScale * (0.65f + (float)rng.NextDouble() * 0.35f), 1f);
                foam.transform.rotation = Quaternion.Euler(90f, angle * Mathf.Rad2Deg, 0f);
                foam.GetComponent<MeshRenderer>().sharedMaterial = foamMat;
                _seaFoamWaves.Add((foam.transform, fPos, dir));
            }

            // 2. Sandy Shore, Brass Trim, & Lush Valley Ground
            CreateBox("CampaignTableWood", new Vector3(0f, -0.64f, 0f),
                new Vector3(boardRadius * 3.55f, 0.22f, boardRadius * 3.12f),
                new Color(0.68f, 0.58f, 0.42f),
                DangalTextures.GetWoodGrainTexture(), 0.20f, new Vector2(6f, 6f));
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.50f, 0f),
                new Vector3(boardRadius * 3.35f, 0.04f, boardRadius * 2.90f),
                new Color(0.56f, 0.44f, 0.22f),
                DangalTextures.GetBrassTexture(), 0.58f, new Vector2(8f, 8f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.465f, 0f),
                new Vector3(boardRadius * 3.24f, 0.05f, boardRadius * 2.80f),
                new Color(0.24f, 0.48f, 0.26f),
                DangalTextures.GetValleyMeadowTexture(), 0.14f, new Vector2(10f, 9f));

            // Compact felt mat under the Weather & 3D-stacked Diskarte cards
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX, -0.425f, 0f),
                new Vector3(3.1f, 0.03f, 5.9f),
                new Color(0.24f, 0.18f, 0.14f),
                DangalTextures.GetCardMatTexture(), 0.18f, new Vector2(4f, 7f));

            // 3. Corner Warm Camp Lanterns
            Vector3[] lanternSpots =
            {
                new Vector3(-boardRadius * 1.48f, -0.35f,  boardRadius * 1.25f),
                new Vector3( boardRadius * 1.48f, -0.35f,  boardRadius * 1.25f),
                new Vector3( boardRadius * 1.48f, -0.35f, -boardRadius * 1.25f)
            };
            foreach (var lp in lanternSpots)
            {
                CreateBox("LanternPost", lp + new Vector3(0f, 0.35f, 0f), new Vector3(0.12f, 0.7f, 0.12f), new Color(0.24f, 0.18f, 0.12f));
                var glow = CreateBox("LanternGlow", lp + new Vector3(0f, 0.76f, 0f), new Vector3(0.20f, 0.22f, 0.20f), new Color(1.0f, 0.78f, 0.32f));
                glow.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateUnlitInstance(new Color(1.0f, 0.80f, 0.36f));
                var l = glow.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = new Color(1.0f, 0.72f, 0.30f);
                l.range = 6.5f;
                l.intensity = 1.6f;
                _lanternLights.Add(l);
            }

            // 4. Perimeter Trees (SimpleNaturePack / Village Trees)
            int treeCount = 14;
            for (int i = 0; i < treeCount; i++)
            {
                float angle = (i / (float)treeCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.18f;
                float dist = boardRadius * (1.28f + (float)rng.NextDouble() * 0.26f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.44f, Mathf.Sin(angle) * dist);
                if (Mathf.Abs(pos.x + cardZoneX) < 2.8f && Mathf.Abs(pos.z) < 4.2f) continue;

                if (cat != null && cat.Trees.Count > 0)
                {
                    var tPrefab = cat.Trees[rng.Next(cat.Trees.Count)];
                    var spawned = EnvironmentAssetCatalog.SpawnFitted(tPrefab, _envRoot.transform, pos, 1.65f + (float)rng.NextDouble() * 0.75f, rng.Next(0, 360));
                    if (spawned != null) _swayingFoliage.Add((spawned.transform, pos));
                }
            }

            // 5. Scattered Low-Poly Bushes, Grass, Flowers & Rocks across the Valley
            int natureClusters = 140;
            for (int g = 0; g < natureClusters; g++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.56f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.36f;
                if (Mathf.Abs(x) < boardRadius * 0.94f && Mathf.Abs(z) < boardRadius * 0.80f) continue;
                if (Mathf.Abs(x + cardZoneX) < 2.2f && Mathf.Abs(z) < 3.6f) continue;

                Vector3 pos = new Vector3(x, -0.44f, z);
                if (cat != null && (cat.Bushes.Count > 0 || cat.Grasses.Count > 0))
                {
                    GameObject prefab = null;
                    float sz = 0.55f;
                    int roll = rng.Next(100);
                    if (roll < 35 && cat.Bushes.Count > 0) { prefab = cat.Bushes[rng.Next(cat.Bushes.Count)]; sz = 0.65f + (float)rng.NextDouble() * 0.35f; }
                    else if (roll < 75 && cat.Grasses.Count > 0) { prefab = cat.Grasses[rng.Next(cat.Grasses.Count)]; sz = 0.45f + (float)rng.NextDouble() * 0.25f; }
                    else if (roll < 90 && cat.Flowers.Count > 0) { prefab = cat.Flowers[rng.Next(cat.Flowers.Count)]; sz = 0.40f + (float)rng.NextDouble() * 0.20f; }
                    else if (cat.Rocks.Count > 0) { prefab = cat.Rocks[rng.Next(cat.Rocks.Count)]; sz = 0.50f + (float)rng.NextDouble() * 0.30f; }

                    if (prefab != null)
                        EnvironmentAssetCatalog.SpawnFitted(prefab, _envRoot.transform, pos, sz, rng.Next(0, 360));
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

            // Spatial wind-wave rippling across all grass & palm fronds
            for (int i = 0; i < _swayingFoliage.Count; i++)
            {
                var (tr, basePos) = _swayingFoliage[i];
                if (tr == null) continue;
                float wave = Mathf.Sin(t * 2.2f + basePos.x * 0.45f + basePos.z * 0.45f) * 5.2f;
                Vector3 e = tr.localEulerAngles;
                e.z = wave;
                tr.localEulerAngles = e;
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
