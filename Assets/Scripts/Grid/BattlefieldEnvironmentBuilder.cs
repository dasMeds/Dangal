using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a clean, lively tropical valley tabletop diorama:
    /// wooden campaign table with lush green grass/foliage tufts, ferns, bushes, warm lanterns,
    /// subtle fireflies, and sparse swaying palms (no giant rocks or sea-foam strips).
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;
        private readonly List<Transform> _swayingFronds = new List<Transform>();
        private readonly List<Light> _lanternLights = new List<Light>();

        public void BuildEnvironment(int mapRadius, float hexOuterRadius)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _swayingFronds.Clear();
            _lanternLights.Clear();

            _envRoot = new GameObject("TabletopDiorama");
            _envRoot.transform.SetParent(transform, false);

            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.10f, 0.17f, 0.16f, 1f);
            }

            // 1. Deep Tropical Backdrop, Mahogany Campaign Table, Brass Trim, & Lush Valley Ground
            CreateBox("DeepBackdrop", new Vector3(0f, -0.85f, 0f),
                new Vector3(boardRadius * 6.0f, 0.08f, boardRadius * 5.6f), new Color(0.09f, 0.18f, 0.20f));
            CreateBox("CampaignTableWood", new Vector3(0f, -0.62f, 0f),
                new Vector3(boardRadius * 3.75f, 0.24f, boardRadius * 3.25f), new Color(0.24f, 0.15f, 0.09f));
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.495f, 0f),
                new Vector3(boardRadius * 3.35f, 0.04f, boardRadius * 2.90f), new Color(0.64f, 0.49f, 0.22f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.465f, 0f),
                new Vector3(boardRadius * 3.24f, 0.05f, boardRadius * 2.80f), new Color(0.18f, 0.34f, 0.20f));

            // Dedicated felt mat under the left tabletop card zone (Draw / Diskarte Stack / Weather)
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX - 0.6f, -0.425f, 0f),
                new Vector3(5.2f, 0.03f, 9.2f), new Color(0.18f, 0.13f, 0.10f));

            // 2. Corner Warm Camp Lanterns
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

            // 3. Sparse Perimeter Palms (10 well-spaced trees, keeping left card mat clear)
            var rng = new System.Random(1898);
            int treeCount = 10;
            for (int i = 0; i < treeCount; i++)
            {
                float angle = (i / (float)treeCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.18f;
                float dist = boardRadius * (1.30f + (float)rng.NextDouble() * 0.24f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.44f, Mathf.Sin(angle) * dist);
                if (pos.x < -boardRadius * 0.85f && Mathf.Abs(pos.z) < 5.8f) continue;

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
                        new Color(0.15f, 0.42f + (float)rng.NextDouble() * 0.14f, 0.17f));
                    _swayingFronds.Add(frond.transform);
                }
            }

            // 4. Abundant Tropical Grasses, Ferns, Bushes & Wildflowers around the Valley
            int grassClusters = 85;
            for (int g = 0; g < grassClusters; g++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = boardRadius * (1.08f + (float)rng.NextDouble() * 0.48f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.44f, Mathf.Sin(angle) * dist);
                if (pos.x < -boardRadius * 0.85f && Mathf.Abs(pos.z) < 5.6f) continue;

                var cluster = new GameObject($"FoliageTuft_{g}");
                cluster.transform.SetParent(_envRoot.transform, false);
                cluster.transform.position = pos;

                int blades = 3 + rng.Next(3);
                Color leafCol = new Color(
                    0.16f + (float)rng.NextDouble() * 0.12f,
                    0.38f + (float)rng.NextDouble() * 0.22f,
                    0.14f + (float)rng.NextDouble() * 0.08f);

                for (int b = 0; b < blades; b++)
                {
                    var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(blade.GetComponent<Collider>());
                    blade.transform.SetParent(cluster.transform, false);
                    blade.transform.localPosition = new Vector3(
                        ((float)rng.NextDouble() - 0.5f) * 0.28f,
                        0.10f + (float)rng.NextDouble() * 0.10f,
                        ((float)rng.NextDouble() - 0.5f) * 0.28f);
                    blade.transform.localScale = new Vector3(
                        0.08f + (float)rng.NextDouble() * 0.10f,
                        0.18f + (float)rng.NextDouble() * 0.24f,
                        0.08f + (float)rng.NextDouble() * 0.10f);
                    blade.transform.localRotation = Quaternion.Euler(rng.Next(-22, 22), rng.Next(0, 360), rng.Next(-22, 22));
                    blade.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(leafCol);
                    _swayingFronds.Add(blade.transform);
                }

                // Occasional tiny wildflower / pebble accent
                if (g % 5 == 0)
                {
                    var flower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(flower.GetComponent<Collider>());
                    flower.transform.SetParent(cluster.transform, false);
                    flower.transform.localPosition = new Vector3(0.08f, 0.22f, 0.05f);
                    flower.transform.localScale = new Vector3(0.08f, 0.08f, 0.08f);
                    flower.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(
                        (g % 10 == 0) ? new Color(0.95f, 0.80f, 0.24f) : new Color(0.88f, 0.36f, 0.32f));
                }
            }

            // 5. Subtle Ambient Fireflies / Golden Motes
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
            em.rateOverTime = 10f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(boardRadius * 2.6f, 1.2f, boardRadius * 2.2f);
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

            for (int i = 0; i < _swayingFronds.Count; i++)
            {
                var f = _swayingFronds[i];
                if (f == null) continue;
                Vector3 e = f.localEulerAngles;
                e.z = Mathf.Sin(t * 1.4f + i * 0.55f) * 3.8f;
                f.localEulerAngles = e;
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
