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

            // 1. Coastal Sea & Dynamic Undulating Shoreline Sea Foam
            CreateBox("CoastalSea", new Vector3(0f, -0.84f, 0f),
                new Vector3(boardRadius * 6.8f, 0.08f, boardRadius * 6.2f), new Color(0.06f, 0.27f, 0.42f));

            for (int f = 0; f < 60; f++)
            {
                float angle = (f / 60f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.09f;
                float rx = boardRadius * 1.66f + (float)rng.NextDouble() * 1.6f;
                float rz = boardRadius * 1.44f + (float)rng.NextDouble() * 1.4f;
                Vector3 fPos = new Vector3(Mathf.Cos(angle) * rx, -0.77f, Mathf.Sin(angle) * rz);
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)).normalized;

                var foam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(foam.GetComponent<Collider>());
                foam.name = $"SeaFoam_{f}";
                foam.transform.SetParent(_envRoot.transform, false);
                foam.transform.position = fPos;
                float rScale = 1.4f + (float)rng.NextDouble() * 2.2f;
                foam.transform.localScale = new Vector3(rScale, 0.025f, rScale * (0.55f + (float)rng.NextDouble() * 0.35f));
                foam.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                foam.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateUnlitInstance(
                    new Color(0.62f, 0.88f, 0.96f, 0.50f + (float)rng.NextDouble() * 0.25f));
                _seaFoamWaves.Add((foam.transform, fPos, dir));
            }

            // 2. Sandy Shore, Brass Trim, & Lush Valley Ground
            CreateBox("CampaignTableWood", new Vector3(0f, -0.64f, 0f),
                new Vector3(boardRadius * 3.55f, 0.22f, boardRadius * 3.12f), new Color(0.58f, 0.49f, 0.34f));
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.50f, 0f),
                new Vector3(boardRadius * 3.35f, 0.04f, boardRadius * 2.90f), new Color(0.42f, 0.34f, 0.18f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.465f, 0f),
                new Vector3(boardRadius * 3.24f, 0.05f, boardRadius * 2.80f), new Color(0.18f, 0.37f, 0.20f));

            // Compact felt mat under the Weather & 3D-stacked Diskarte cards
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX, -0.425f, 0f),
                new Vector3(3.1f, 0.03f, 5.9f), new Color(0.18f, 0.13f, 0.10f));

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

            // 4. Sparse Perimeter Palms (10 well-spaced trees)
            int treeCount = 10;
            for (int i = 0; i < treeCount; i++)
            {
                float angle = (i / (float)treeCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.18f;
                float dist = boardRadius * (1.30f + (float)rng.NextDouble() * 0.24f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.44f, Mathf.Sin(angle) * dist);
                if (Mathf.Abs(pos.x + cardZoneX) < 2.8f && Mathf.Abs(pos.z) < 4.2f) continue;

                var tree = new GameObject($"TropicalPalm_{i}");
                tree.transform.SetParent(_envRoot.transform, false);
                tree.transform.position = pos;

                float trunkH = 0.90f + (float)rng.NextDouble() * 0.75f;
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, trunkH * 0.5f, 0f);
                trunk.transform.localScale = new Vector3(0.13f, trunkH * 0.5f, 0.13f);
                trunk.transform.localRotation = Quaternion.Euler(rng.Next(-10, 10), rng.Next(0, 360), rng.Next(-10, 10));
                trunk.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.32f, 0.21f, 0.13f));

                for (int f = 0; f < 5; f++)
                {
                    var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(frond.GetComponent<Collider>());
                    frond.transform.SetParent(tree.transform, false);
                    frond.transform.localPosition = new Vector3(0f, trunkH + 0.06f, 0f);
                    frond.transform.localRotation = Quaternion.Euler(22f, f * 72f + rng.Next(-15, 15), 0f);
                    frond.transform.localScale = new Vector3(0.28f, 0.04f, 1.15f + (float)rng.NextDouble() * 0.35f);
                    frond.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(
                        new Color(0.15f, 0.44f + (float)rng.NextDouble() * 0.14f, 0.17f));
                    _swayingFoliage.Add((frond.transform, pos));
                }
            }

            // 5. 320 Scattered Dynamic Grass Tufts, Ferns, Bushes & Wildflowers across the Valley
            int grassClusters = 320;
            for (int g = 0; g < grassClusters; g++)
            {
                float x = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.58f;
                float z = ((float)rng.NextDouble() * 2f - 1f) * boardRadius * 1.38f;
                // Skip inside the central hex board footprint and the tabletop card mat
                if (Mathf.Abs(x) < boardRadius * 0.92f && Mathf.Abs(z) < boardRadius * 0.78f) continue;
                if (Mathf.Abs(x + cardZoneX) < 2.2f && Mathf.Abs(z) < 3.6f) continue;

                Vector3 pos = new Vector3(x, -0.44f, z);
                var cluster = new GameObject($"FoliageTuft_{g}");
                cluster.transform.SetParent(_envRoot.transform, false);
                cluster.transform.position = pos;

                int blades = 3 + rng.Next(4);
                Color leafCol = new Color(
                    0.14f + (float)rng.NextDouble() * 0.14f,
                    0.38f + (float)rng.NextDouble() * 0.28f,
                    0.12f + (float)rng.NextDouble() * 0.10f);

                for (int b = 0; b < blades; b++)
                {
                    var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(blade.GetComponent<Collider>());
                    blade.transform.SetParent(cluster.transform, false);
                    blade.transform.localPosition = new Vector3(
                        ((float)rng.NextDouble() - 0.5f) * 0.36f,
                        0.10f + (float)rng.NextDouble() * 0.12f,
                        ((float)rng.NextDouble() - 0.5f) * 0.36f);
                    blade.transform.localScale = new Vector3(
                        0.08f + (float)rng.NextDouble() * 0.12f,
                        0.18f + (float)rng.NextDouble() * 0.30f,
                        0.08f + (float)rng.NextDouble() * 0.12f);
                    blade.transform.localRotation = Quaternion.Euler(rng.Next(-26, 26), rng.Next(0, 360), rng.Next(-26, 26));
                    blade.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(leafCol);
                    _swayingFoliage.Add((blade.transform, pos));
                }

                if (g % 7 == 0)
                {
                    var flower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(flower.GetComponent<Collider>());
                    flower.transform.SetParent(cluster.transform, false);
                    flower.transform.localPosition = new Vector3(0.08f, 0.24f, 0.05f);
                    flower.transform.localScale = new Vector3(0.09f, 0.09f, 0.09f);
                    flower.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(
                        (g % 14 == 0) ? new Color(0.95f, 0.80f, 0.24f) : new Color(0.88f, 0.36f, 0.32f));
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

        private GameObject CreateBox(string objName, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(go.GetComponent<Collider>());
            go.name = objName;
            go.transform.SetParent(_envRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(color);
            return go;
        }

        private void Update()
        {
            if (GameSessionConfig.ReduceMotion) return;
            float t = Time.time;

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
