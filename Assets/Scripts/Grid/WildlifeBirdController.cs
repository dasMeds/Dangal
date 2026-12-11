using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Spawns clearly visible low-poly bird flocks (using Zacxophone URP bird prefabs with procedural fallback):
    /// 1. Flushes a startled flock upward when a unit enters or leaves a Kasukalan (forest) hex.
    /// 2. Periodically sends small-to-large ambient flocks gliding across the board and coastal background.
    /// </summary>
    public class WildlifeBirdController : MonoBehaviour
    {
        public static WildlifeBirdController Instance { get; private set; }

        private struct ActiveFlock
        {
            public GameObject Root;
            public Vector3 Velocity;
            public float Life;
            public float MaxLife;
            public float Phase;
            public Vector3 BaseScale;
        }

        private readonly List<ActiveFlock> _flocks = new List<ActiveFlock>();
        private float _nextAmbientTimer;

        private void Awake()
        {
            Instance = this;
            _nextAmbientTimer = Random.Range(10f, 18f);
        }

        public void FlushBirdsFromHex(Vector3 hexWorldPos)
        {
            if (GameSessionConfig.ReduceMotion) return;

            var cat = EnvironmentAssetCatalog.Load();
            GameObject prefab = null;
            if (cat != null && cat.BirdPrefabs != null && cat.BirdPrefabs.Count > 0)
            {
                // Pick 03 or 05 birds for forest flush
                int idx = Mathf.Clamp(Random.Range(1, 3), 0, cat.BirdPrefabs.Count - 1);
                prefab = cat.BirdPrefabs[idx];
            }

            Vector3 spawnPos = hexWorldPos + new Vector3(Random.Range(-0.20f, 0.20f), 0.72f, Random.Range(-0.20f, 0.20f));
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0.42f, Mathf.Sin(angle)).normalized;

            SpawnFlock(prefab, spawnPos, dir * Random.Range(3.4f, 4.6f), targetSize: 1.45f, maxLife: 6.5f);
        }

        private void SpawnAmbientFlock()
        {
            if (GameSessionConfig.ReduceMotion) return;

            var cat = EnvironmentAssetCatalog.Load();
            GameObject prefab = null;
            int idx = 0;
            if (cat != null && cat.BirdPrefabs != null && cat.BirdPrefabs.Count > 0)
            {
                idx = Random.Range(0, cat.BirdPrefabs.Count);
                prefab = cat.BirdPrefabs[idx];
            }

            bool fromLeft = Random.value > 0.5f;
            float startX = fromLeft ? -26f : 26f;
            float startZ = Random.Range(-15f, 15f);
            float y = Random.Range(3.2f, 4.8f);
            Vector3 dir = new Vector3(fromLeft ? 1f : -1f, 0f, Random.Range(-0.30f, 0.30f)).normalized;

            // Scale appropriately for flock size (single bird ~0.65m, 15-bird flock ~2.4m span)
            float targetSize = idx == 0 ? 0.65f : (idx <= 2 ? 1.55f : 2.35f);
            SpawnFlock(prefab, new Vector3(startX, y, startZ), dir * Random.Range(2.4f, 3.6f), targetSize: targetSize, maxLife: 22f);
        }

        private void SpawnFlock(GameObject prefab, Vector3 pos, Vector3 velocity, float targetSize, float maxLife)
        {
            GameObject root;
            Vector3 baseScale = Vector3.one;
            if (prefab != null)
            {
                root = Instantiate(prefab, transform);
                root.name = "LowPolyBirdFlock";
                root.transform.position = pos;
                Vector3 flatDir = new Vector3(velocity.x, 0f, velocity.z);
                if (flatDir.sqrMagnitude > 0.001f)
                    root.transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                    Destroy(c);

                // Normalize prefab bounds so birds are clearly visible regardless of FBX import scale
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    float s = maxDim > 0.001f ? (targetSize / maxDim) : 1f;
                    baseScale = Vector3.one * Mathf.Clamp(s, 0.35f, 8f);
                }
                root.transform.localScale = baseScale * 0.05f;
            }
            else
            {
                root = BuildFallbackFlock(pos, velocity, targetSize);
                baseScale = root.transform.localScale;
            }

            _flocks.Add(new ActiveFlock
            {
                Root = root,
                Velocity = velocity,
                Life = 0f,
                MaxLife = maxLife,
                Phase = Random.Range(0f, 6.28f),
                BaseScale = baseScale
            });
        }

        private GameObject BuildFallbackFlock(Vector3 pos, Vector3 velocity, float targetSize)
        {
            var root = new GameObject("FallbackBirdFlock");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            Vector3 flatDir = new Vector3(velocity.x, 0f, velocity.z);
            if (flatDir.sqrMagnitude > 0.001f)
                root.transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            var mat = DangalMaterials.CreateLitInstance(new Color(0.95f, 0.95f, 0.96f));
            int count = Random.Range(3, 6);
            for (int i = 0; i < count; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(root.transform, false);
                b.transform.localPosition = new Vector3((i % 3 - 1) * 0.45f, Random.Range(-0.12f, 0.12f), -i * 0.32f);
                b.transform.localScale = new Vector3(0.32f, 0.05f, 0.14f);
                b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            root.transform.localScale = Vector3.one * Mathf.Max(0.6f, targetSize * 0.55f);
            return root;
        }

        private void Update()
        {
            _nextAmbientTimer -= Time.deltaTime;
            if (_nextAmbientTimer <= 0f)
            {
                _nextAmbientTimer = Random.Range(14f, 26f);
                if (_flocks.Count < 4)
                    SpawnAmbientFlock();
            }

            for (int i = _flocks.Count - 1; i >= 0; i--)
            {
                var f = _flocks[i];
                if (f.Root == null)
                {
                    _flocks.RemoveAt(i);
                    continue;
                }

                f.Life += Time.deltaTime;
                if (f.Life >= f.MaxLife)
                {
                    Destroy(f.Root);
                    _flocks.RemoveAt(i);
                    continue;
                }

                Vector3 p = f.Root.transform.position + f.Velocity * Time.deltaTime;
                p.y += Mathf.Sin(Time.time * 5.8f + f.Phase) * 0.014f;
                f.Root.transform.position = p;

                float fadeIn = Mathf.Clamp01(f.Life / 0.35f);
                float fadeOut = Mathf.Clamp01((f.MaxLife - f.Life) / 0.8f);
                f.Root.transform.localScale = f.BaseScale * Mathf.Min(fadeIn, fadeOut);

                _flocks[i] = f;
            }
        }
    }
}
