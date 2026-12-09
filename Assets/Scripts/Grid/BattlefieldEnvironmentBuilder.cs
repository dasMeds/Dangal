using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Builds a humanless 3D campaign tabletop diorama with a rich wooden/felt-trimmed table,
    /// dramatic perimeter tropical foliage (banana/palm fronds, ferns, mossy rocks), and gentle wind sway.
    /// </summary>
    public class BattlefieldEnvironmentBuilder : MonoBehaviour
    {
        private GameObject _envRoot;
        private readonly List<Transform> _swayingFronds = new List<Transform>();

        public void BuildEnvironment(int mapRadius, float hexOuterRadius)
        {
            if (_envRoot != null) Destroy(_envRoot);
            _swayingFronds.Clear();

            _envRoot = new GameObject("TabletopDiorama");
            _envRoot.transform.SetParent(transform, false);

            float boardRadius = (mapRadius + 1.2f) * hexOuterRadius * 1.75f;

            if (UnityEngine.Camera.main != null)
            {
                UnityEngine.Camera.main.clearFlags = CameraClearFlags.SolidColor;
                UnityEngine.Camera.main.backgroundColor = new Color(0.11f, 0.14f, 0.13f, 1f);
            }

            // 1. Coastal Archipelago Sea & Mahogany Campaign Table
            var seaPlane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(seaPlane.GetComponent<Collider>());
            seaPlane.name = "ArchipelagoSea";
            seaPlane.transform.SetParent(_envRoot.transform, false);
            seaPlane.transform.position = new Vector3(0f, -0.78f, 0f);
            seaPlane.transform.localScale = new Vector3(boardRadius * 5.2f, 0.08f, boardRadius * 4.8f);
            seaPlane.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.08f, 0.24f, 0.34f));

            var tableWood = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(tableWood.GetComponent<Collider>());
            tableWood.name = "CampaignTableWood";
            tableWood.transform.SetParent(_envRoot.transform, false);
            tableWood.transform.position = new Vector3(0f, -0.62f, 0f);
            tableWood.transform.localScale = new Vector3(boardRadius * 3.8f, 0.25f, boardRadius * 3.3f);
            tableWood.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.24f, 0.15f, 0.09f));

            var brassTrim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(brassTrim.GetComponent<Collider>());
            brassTrim.name = "CampaignTableBrassTrim";
            brassTrim.transform.SetParent(_envRoot.transform, false);
            brassTrim.transform.position = new Vector3(0f, -0.495f, 0f);
            brassTrim.transform.localScale = new Vector3(boardRadius * 3.35f, 0.04f, boardRadius * 2.92f);
            brassTrim.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.62f, 0.48f, 0.20f));

            var feltTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(feltTop.GetComponent<Collider>());
            feltTop.name = "CampaignTableFelt";
            feltTop.transform.SetParent(_envRoot.transform, false);
            feltTop.transform.position = new Vector3(0f, -0.47f, 0f);
            feltTop.transform.localScale = new Vector3(boardRadius * 3.25f, 0.05f, boardRadius * 2.82f);
            feltTop.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.14f, 0.28f, 0.20f));

            // Dedicated felt mat under the left tabletop card zone (Draw / Diskarte Stack / Weather)
            float cardZoneX = Mathf.Max(12.4f, (mapRadius + 2.4f) * hexOuterRadius * 1.72f);
            var cardMat = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(cardMat.GetComponent<Collider>());
            cardMat.name = "TabletopCardMat";
            cardMat.transform.SetParent(_envRoot.transform, false);
            cardMat.transform.position = new Vector3(-cardZoneX - 0.6f, -0.43f, 0f);
            cardMat.transform.localScale = new Vector3(5.2f, 0.03f, 9.2f);
            cardMat.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.18f, 0.13f, 0.10f));

            // 2. Dramatic Perimeter Tropical Foliage (palms, ferns, banana fronds, mossy rocks)
            var rng = new System.Random(1898);
            int ringCount = 28;
            for (int i = 0; i < ringCount; i++)
            {
                float angle = (i / (float)ringCount) * Mathf.PI * 2f + (float)rng.NextDouble() * 0.12f;
                float dist = boardRadius * (1.26f + (float)rng.NextDouble() * 0.34f);
                Vector3 pos = new Vector3(Mathf.Cos(angle) * dist, -0.45f, Mathf.Sin(angle) * dist);

                // Keep the left tabletop card mat completely clear of trees/rocks
                if (pos.x < -boardRadius * 0.85f && Mathf.Abs(pos.z) < 5.5f)
                    continue;

                if (i % 3 == 0)
                {
                    var mossRock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    DestroyImmediate(mossRock.GetComponent<Collider>());
                    mossRock.name = $"MossRock_{i}";
                    mossRock.transform.SetParent(_envRoot.transform, false);
                    mossRock.transform.position = pos + new Vector3(0f, 0.12f, 0f);
                    float w = 1.4f + (float)rng.NextDouble() * 1.4f;
                    mossRock.transform.localScale = new Vector3(w, w * 0.45f, w * 0.9f);
                    mossRock.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.20f, 0.25f, 0.19f));
                }

                var tree = new GameObject($"TropicalCluster_{i}");
                tree.transform.SetParent(_envRoot.transform, false);
                tree.transform.position = pos;

                float trunkH = 0.85f + (float)rng.NextDouble() * 0.95f;
                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                DestroyImmediate(trunk.GetComponent<Collider>());
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, trunkH * 0.5f, 0f);
                trunk.transform.localScale = new Vector3(0.13f, trunkH * 0.5f, 0.13f);
                trunk.transform.localRotation = Quaternion.Euler(rng.Next(-10, 10), rng.Next(0, 360), rng.Next(-10, 10));
                trunk.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(new Color(0.28f, 0.19f, 0.12f));

                // 3-frond tropical palm/banana crown
                for (int f = 0; f < 3; f++)
                {
                    var frond = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    DestroyImmediate(frond.GetComponent<Collider>());
                    frond.transform.SetParent(tree.transform, false);
                    frond.transform.localPosition = new Vector3(0f, trunkH + 0.08f, 0f);
                    frond.transform.localRotation = Quaternion.Euler(18f, f * 120f + rng.Next(-20, 20), 0f);
                    frond.transform.localScale = new Vector3(0.32f, 0.05f, 1.35f + (float)rng.NextDouble() * 0.45f);
                    frond.GetComponent<MeshRenderer>().sharedMaterial = DangalMaterials.CreateLitInstance(
                        new Color(0.12f, 0.34f + (float)rng.NextDouble() * 0.14f, 0.14f));
                    _swayingFronds.Add(frond.transform);
                }
            }
        }

        private void Update()
        {
            float t = Time.time * 1.4f;
            for (int i = 0; i < _swayingFronds.Count; i++)
            {
                var tr = _swayingFronds[i];
                if (tr == null) continue;
                Vector3 e = tr.localEulerAngles;
                e.z = Mathf.Sin(t + i * 0.7f) * 3.5f;
                tr.localEulerAngles = e;
            }
        }
    }
}
