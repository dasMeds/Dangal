using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a lush tropical valley island diorama:
    /// coastal sea with organic shoreline foam, river trails extending from edge Ilog hexes to the sea,
    /// abundant swaying grasses/ferns/bushes, sparse palms, warm camp lanterns, and fireflies.
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;
        private readonly List<Transform> _swayingFronds = new List<Transform>();
        private readonly List<Transform> _seaFoamPatches = new List<Transform>();
        private readonly List<Light> _lanternLights = new List<Light>();

        public void BuildEnvironment(int mapRadius, float hexOuterRadius, IReadOnlyDictionary<HexCoord, HexTile> tiles = null)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _swayingFronds.Clear();
            _seaFoamPatches.Clear();
            _lanternLights.Clear();

            _envRoot = new GameObject("TabletopDiorama");
            _envRoot.transform.SetParent(transform, false);

            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;
            var rng = new System.Random(1898);

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.07f, 0.21f, 0.30f, 1f);
            }

            // 1. Coastal Sea & Organic Shoreline Sand + Sea Foam
            CreateBox("CoastalSea", new Vector3(0f, -0.84f, 0f),
                new Vector3(boardRadius * 6.5f, 0.08f, boardRadius * 6.0f), new Color(0.07f, 0.28f, 0.42f));

            // Organic coastal sea-foam & shallow reef clusters around the island perimeter
            for (int f = 0; f < 38; f++)
            {
                float angle = (f / 38f) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.12f;
                float rx = boardRadius * 1.66f + (float)rng.NextDouble() * 1.4f;
                float rz = boardRadius * 1.46f + (float)rng.NextDouble() * 1.2f;
                Vector3 fPos = new Vector3(Mathf.Cos(angle) * rx, -0.77f, Mathf.Sin(angle) * rz);

                var reef = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(reef.GetComponent<Collider>());
                reef.name = $"SeaFoam_{f}";
                reef.transform.SetParent(_envRoot.transform, false);
                reef.transform.position = fPos;
                float rScale = 1.6f + (float)rng.NextDouble() * 2.4f;
                reef.transform.localScale = new Vector3(rScale, 0.025f, rScale * (0.6f + (float)rng.NextDouble() * 0.4f));
                reef.transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                reef.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateUnlitInstance(new Color(0.55f, 0.84f, 0.92f, 0.55f));
                _seaFoamPatches.Add(reef.transform);
            }

            // 2. Mahogany Table Rim, Sandy Shore, & Lush Valley Ground
            CreateBox("CampaignTableWood", new Vector3(0f, -0.64f, 0f),
                new Vector3(boardRadius * 3.60f, 0.22f, boardRadius * 3.15f), new Color(0.58f, 0.49f, 0.34f)); // sandy shore
            CreateBox("CampaignTableBrassTrim", new Vector3(0f, -0.50f, 0f),
                new Vector3(boardRadius * 3.35f, 0.04f, boardRadius * 2.90f), new Color(0.42f, 0.34f, 0.18f));
            CreateBox("CampaignTableFelt", new Vector3(0f, -0.465f, 0f),
                new Vector3(boardRadius * 3.24f, 0.05f, boardRadius * 2.80f), new Color(0.18f, 0.36f, 0.20f));

            // Dedicated felt mat under the left tabletop card zone (Draw / Diskarte Stack / Weather)
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            CreateBox("TabletopCardMat", new Vector3(-cardZoneX - 0.6f, -0.425f, 0f),
                new Vector3(5.2f, 0.03f, 9.2f), new Color(0.18f, 0.13f, 0.10f));

            // 3. River-to-Sea Trails from any edge Ilog (River) hexes
            if (tiles != null)
            {
                BuildEdgeRiverTrails(tiles, boardRadius, rng);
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

            // 5. Sparse Perimeter Palms (10 well-spaced trees)
            int treeCount = 10;
            for (int i = 0; i < treeCount; i++)
            {
                float angle = (i / (float)treeCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.18f;
                float dist = boardRadius * (1.28f + (float)rng.NextDouble() * 0.24f);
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
                        new Color(0.15f, 0.44f + (float)rng.NextDouble() * 0.14f, 0.17f));
                    _swayingFronds.Add(frond.transform);
                }
            }

            // 6. Rich Tropical Foliage: 180 Grass Tufts, Ferns, Bushes & Wildflowers
            int grassClusters = 180;
            for (int g = 0; g < grassClusters; g++)
            {
                float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                float dist = boardRadius * (1.04f + (float)rng.NextDouble() * 0.52f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.44f, Mathf.Sin(angle) * dist);
                if (pos.x < -boardRadius * 0.84f && Mathf.Abs(pos.z) < 5.7f) continue;

                var cluster = new GameObject($"FoliageTuft_{g}");
                cluster.transform.SetParent(_envRoot.transform, false);
                cluster.transform.position = pos;

                int blades = 3 + rng.Next(4);
                Color leafCol = new Color(
                    0.14f + (float)rng.NextDouble() * 0.14f,
                    0.38f + (float)rng.NextDouble() * 0.26f,
                    0.13f + (float)rng.NextDouble() * 0.09f);

                for (int b = 0; b < blades; b++)
                {
                    var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(blade.GetComponent<Collider>());
                    blade.transform.SetParent(cluster.transform, false);
                    blade.transform.localPosition = new Vector3(
                        ((float)rng.NextDouble() - 0.5f) * 0.34f,
                        0.10f + (float)rng.NextDouble() * 0.12f,
                        ((float)rng.NextDouble() - 0.5f) * 0.34f);
                    blade.transform.localScale = new Vector3(
                        0.08f + (float)rng.NextDouble() * 0.12f,
                        0.18f + (float)rng.NextDouble() * 0.28f,
                        0.08f + (float)rng.NextDouble() * 0.12f);
                    blade.transform.localRotation = Quaternion.Euler(rng.Next(-26, 26), rng.Next(0, 360), rng.Next(-26, 26));
                    blade.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(leafCol);
                    _swayingFronds.Add(blade.transform);
                }

                if (g % 6 == 0)
                {
                    var flower = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(flower.GetComponent<Collider>());
                    flower.transform.SetParent(cluster.transform, false);
                    flower.transform.localPosition = new Vector3(0.08f, 0.24f, 0.05f);
                    flower.transform.localScale = new Vector3(0.09f, 0.09f, 0.09f);
                    flower.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(
                        (g % 12 == 0) ? new Color(0.95f, 0.80f, 0.24f) : new Color(0.88f, 0.36f, 0.32f));
                }
            }

            // 7. Subtle Ambient Fireflies / Golden Motes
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

        private void BuildEdgeRiverTrails(IReadOnlyDictionary<HexCoord, HexTile> tiles, float boardRadius, System.Random rng)
        {
            Color riverWater = new Color(0.16f, 0.48f, 0.78f);
            Color riverBank = new Color(0.46f, 0.40f, 0.28f);

            foreach (var kvp in tiles)
            {
                var tile = kvp.Value;
                if (tile == null || tile.Terrain != TerrainType.Ilog) continue;

                // Check if this river hex is on the outer border of the hex grid
                int neighborCount = 0;
                foreach (var n in tile.Coord.GetNeighbors())
                {
                    if (tiles.ContainsKey(n)) neighborCount++;
                }
                if (neighborCount >= 6) continue;

                Vector3 start = tile.transform.position;
                Vector3 outward = new Vector3(start.x, 0f, start.z).normalized;
                if (outward.sqrMagnitude < 0.01f) continue;
                Vector3 perp = new Vector3(-outward.z, 0f, outward.x);

                // Build a 6-segment winding river channel flowing from the edge hex out to the sea
                for (int s = 1; s <= 6; s++)
                {
                    float dist = s * 1.15f;
                    float meander = Mathf.Sin(s * 0.9f + start.x) * 0.35f;
                    Vector3 segPos = new Vector3(start.x, -0.43f, start.z) + outward * dist + perp * meander;

                    // Keep left tabletop card mat clear of river trails
                    if (segPos.x < -boardRadius * 0.85f && Mathf.Abs(segPos.z) < 5.6f)
                        break;

                    var bank = CreateBox($"RiverBank_{tile.Coord}_{s}", segPos + new Vector3(0f, -0.02f, 0f),
                        new Vector3(1.35f, 0.04f, 1.35f), riverBank);
                    bank.transform.rotation = Quaternion.LookRotation(outward, Vector3.up);

                    var stream = CreateBox($"RiverTrail_{tile.Coord}_{s}", segPos + new Vector3(0f, 0.01f, 0f),
                        new Vector3(0.95f + s * 0.08f, 0.04f, 1.38f), riverWater);
                    stream.transform.rotation = Quaternion.LookRotation(outward, Vector3.up);
                }
            }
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

            for (int i = 0; i < _seaFoamPatches.Count; i++)
            {
                var p = _seaFoamPatches[i];
                if (p == null) continue;
                Vector3 pos = p.localPosition;
                pos.y = -0.77f + Mathf.Sin(t * 1.5f + i * 0.7f) * 0.02f;
                p.localPosition = pos;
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
