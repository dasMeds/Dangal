using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a lively 3D Philippine archipelago campaign tabletop diorama:
    /// shimmering sea waves, sandy shoreline, layered mountain silhouettes, flickering camp lanterns,
    /// drifting fireflies, and swaying tropical palms/bamboo.
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;
        private readonly List<Transform> _swayingFronds = new List<Transform>();
        private readonly List<Transform> _waveRings = new List<Transform>();
        private readonly List<Light> _lanternLights = new List<Light>();

        public void BuildEnvironment(int mapRadius, float hexOuterRadius)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _swayingFronds.Clear();
            _waveRings.Clear();
            _lanternLights.Clear();

            _envRoot = new GameObject("TabletopDiorama");
            _envRoot.transform.SetParent(transform, false);

            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.08f, 0.16f, 0.22f, 1f);
            }

            // 1. Shimmering Archipelago Sea + Animated Foam Rings
            var seaPlane = CreateBox("ArchipelagoSea", new Vector3(0f, -0.82f, 0f),
                new Vector3(boardRadius * 6.0f, 0.08f, boardRadius * 5.6f), new Color(0.08f, 0.27f, 0.39f));

            for (int w = 0; w < 2; w++)
            {
                float s = 3.9f + w * 0.45f;
                var foam = CreateBox($"SeaFoamRing_{w}", new Vector3(0f, -0.76f + w * 0.01f, 0f),
                    new Vector3(boardRadius * s, 0.03f, boardRadius * (s - 0.35f)),
                    new Color(0.24f, 0.56f, 0.68f));
                _waveRings.Add(foam.transform);
            }

            // 2. Mahogany Campaign Table, Brass Trim, & Lush Valley Felt
            CreateBox("CampaignTableWood", new Vector3(0f, -0.62f, 0f),
                new Vector3(boardRadius * 3.75f, 0.24f, boardRadius * 3.25f), new Color(0.25f, 0.15f, 0.09f));
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.495f, 0f),
                new Vector3(boardRadius * 3.35f, 0.04f, boardRadius * 2.90f), new Color(0.66f, 0.50f, 0.22f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.465f, 0f),
                new Vector3(boardRadius * 3.24f, 0.05f, boardRadius * 2.80f), new Color(0.15f, 0.30f, 0.21f));

            // Dedicated felt mat under the left tabletop card zone (Draw / Diskarte Stack / Weather)
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX - 0.6f, -0.425f, 0f),
                new Vector3(5.2f, 0.03f, 9.2f), new Color(0.19f, 0.14f, 0.11f));

            // 3. Distant Mountain Silhouettes along the far horizon
            var rng = new System.Random(1898);
            for (int m = 0; m < 10; m++)
            {
                float x = -boardRadius * 2.0f + m * (boardRadius * 0.44f);
                float z = boardRadius * 1.68f + (float)rng.NextDouble() * 1.5f;
                float h = 1.6f + (float)rng.NextDouble() * 2.0f;
                var peak = CreateBox($"SierraPeak_{m}", new Vector3(x, -0.4f + h * 0.45f, z),
                    new Vector3(2.8f + (float)rng.NextDouble() * 1.5f, h, 2.2f),
                    new Color(0.11f + (m % 2) * 0.03f, 0.22f, 0.20f));
                peak.transform.rotation = Quaternion.Euler(0f, 35f + m * 12f, 0f);
            }

            // 4. Corner Warm Camp Lanterns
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

            // 5. Lush Perimeter Tropical Palms, Bamboo & Mossy Rocks
            int ringCount = 34;
            for (int i = 0; i < ringCount; i++)
            {
                float angle = (i / (float)ringCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.10f;
                float dist = boardRadius * (1.28f + (float)rng.NextDouble() * 0.30f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.44f, Mathf.Sin(angle) * dist);

                if (pos.x < -boardRadius * 0.85f && Mathf.Abs(pos.z) < 5.6f)
                    continue;

                if (i % 3 == 0)
                {
                    var mossRock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    DestroyImmediate(mossRock.GetComponent<Collider>());
                    mossRock.name = $"MossRock_{i}";
                    mossRock.transform.SetParent(_envRoot.transform, false);
                    mossRock.transform.position = pos + new Vector3(0f, 0.10f, 0f);
                    float w = 1.2f + (float)rng.NextDouble() * 1.1f;
                    mossRock.transform.localScale = new Vector3(w, w * 0.42f, w * 0.85f);
                    mossRock.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.22f, 0.28f, 0.20f));
                }

                var tree = new GameObject($"TropicalCluster_{i}");
                tree.transform.SetParent(_envRoot.transform, false);
                tree.transform.position = pos;

                float trunkH = 0.95f + (float)rng.NextDouble() * 0.95f;
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, trunkH * 0.5f, 0f);
                trunk.transform.localScale = new Vector3(0.14f, trunkH * 0.5f, 0.14f);
                trunk.transform.localRotation = Quaternion.Euler(rng.Next(-12, 12), rng.Next(0, 360), rng.Next(-12, 12));
                trunk.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.32f, 0.21f, 0.13f));

                for (int f = 0; f < 5; f++)
                {
                    var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(frond.GetComponent<Collider>());
                    frond.transform.SetParent(tree.transform, false);
                    frond.transform.localPosition = new Vector3(0f, trunkH + 0.08f, 0f);
                    frond.transform.localRotation = Quaternion.Euler(22f, f * 72f + rng.Next(-15, 15), 0f);
                    frond.transform.localScale = new Vector3(0.30f, 0.05f, 1.30f + (float)rng.NextDouble() * 0.45f);
                    frond.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(
                        new Color(0.14f, 0.40f + (float)rng.NextDouble() * 0.14f, 0.16f));
                    _swayingFronds.Add(frond.transform);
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
            main.startSize = 0.09f;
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
                e.z = Mathf.Sin(t * 1.4f + i * 0.55f) * 4.2f;
                f.localEulerAngles = e;
            }

            for (int i = 0; i < _waveRings.Count; i++)
            {
                var w = _waveRings[i];
                if (w == null) continue;
                Vector3 p = w.localPosition;
                p.y = -0.76f + Mathf.Sin(t * 1.1f + i * 1.8f) * 0.025f;
                w.localPosition = p;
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
