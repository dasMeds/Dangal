using UnityEngine;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a stylized 3D tropical archipelago & foliage surround around the hex battlefield
    /// so the background is rich and atmospheric instead of a plain brown/gray horizon.
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;

        public void BuildEnvironment(int mapRadius, float hexOuterRadius)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _envRoot = new GameObject("TropicalEnvironment");
            _envRoot.transform.SetParent(transform, false);

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;

            // Warm tropical sky background on Main Camera
            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.46f, 0.68f, 0.82f, 1f);
            }

            // 1. Shimmering Tropical Sea
            var sea = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(sea.GetComponent<Collider>());
            sea.name = "TropicalSea";
            sea.transform.SetParent(_envRoot.transform, false);
            sea.transform.position = new Vector3(0f, -0.58f, 0f);
            sea.transform.localScale = new Vector3(boardRadius * 5.5f, 0.1f, boardRadius * 5.5f);
            var seaMat = new Material(litShader) { color = new Color(0.14f, 0.42f, 0.56f) };
            sea.GetComponent<MeshRenderer>().sharedMaterial = seaMat;

            // 2. Coastal Island Base under the hex board
            var island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(island.GetComponent<Collider>());
            island.name = "IslandBase";
            island.transform.SetParent(_envRoot.transform, false);
            island.transform.position = new Vector3(0f, -0.44f, 0f);
            island.transform.localScale = new Vector3(boardRadius * 2.28f, 0.18f, boardRadius * 2.28f);
            var islandMat = new Material(litShader) { color = new Color(0.28f, 0.44f, 0.22f) };
            island.GetComponent<MeshRenderer>().sharedMaterial = islandMat;

            // 3. Framing Tropical Foliage, Palms & Distant Emerald Hills outside the playable hexes
            var rng = new System.Random(1898);
            int ringCount = 26;
            for (int i = 0; i < ringCount; i++)
            {
                float angle = (i / (float)ringCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.15f;
                float dist = boardRadius * (1.18f + (float)rng.NextDouble() * 0.35f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.35f, Mathf.Sin(angle) * dist);

                if (i % 2 == 0)
                {
                    // Distant lush hill mound
                    var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    DestroyImmediate(hill.GetComponent<Collider>());
                    hill.name = $"DistantHill_{i}";
                    hill.transform.SetParent(_envRoot.transform, false);
                    hill.transform.position = pos + new Vector3(0f, 0.1f, 0f);
                    float w = 2.4f + (float)rng.NextDouble() * 2.2f;
                    float h = 1.0f + (float)rng.NextDouble() * 1.1f;
                    hill.transform.localScale = new Vector3(w, h, w);
                    var hMat = new Material(litShader)
                    {
                        color = new Color(0.18f + (float)rng.NextDouble() * 0.08f, 0.36f + (float)rng.NextDouble() * 0.1f, 0.16f)
                    };
                    hill.GetComponent<MeshRenderer>().sharedMaterial = hMat;
                }

                // Tropical Palm / Jungle Cluster
                var tree = new GameObject($"PerimeterPalm_{i}");
                tree.transform.SetParent(_envRoot.transform, false);
                tree.transform.position = pos;

                float trunkH = 0.9f + (float)rng.NextDouble() * 0.8f;
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, trunkH * 0.5f, 0f);
                trunk.transform.localScale = new Vector3(0.14f, trunkH * 0.5f, 0.14f);
                trunk.transform.localRotation = Quaternion.Euler(rng.Next(-8, 8), rng.Next(0, 360), rng.Next(-8, 8));
                trunk.GetComponent<MeshRenderer>().sharedMaterial = new Material(litShader) { color = new Color(0.38f, 0.25f, 0.15f) };

                var canopy = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                DestroyImmediate(canopy.GetComponent<Collider>());
                canopy.transform.SetParent(tree.transform, false);
                canopy.transform.localPosition = new Vector3(0f, trunkH + 0.18f, 0f);
                float cs = 0.85f + (float)rng.NextDouble() * 0.55f;
                canopy.transform.localScale = new Vector3(cs * 1.3f, cs * 0.65f, cs * 1.3f);
                canopy.GetComponent<MeshRenderer>().sharedMaterial = new Material(litShader)
                {
                    color = new Color(0.13f, 0.38f + (float)rng.NextDouble() * 0.12f, 0.14f)
                };
            }
        }
    }
}
