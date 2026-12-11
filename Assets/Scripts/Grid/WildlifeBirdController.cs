using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Spawns tiny low-poly bird flocks (using Zacxophone URP bird prefabs with procedural fallback):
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
            public float BaseY;
            public float Phase;
            public float TargetScale;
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
                // Pick smaller flocks (03 or 05 birds) for forest flush
                int idx = Mathf.Min(cat.BirdPrefabs.Count - 1, Random.Range(1, Mathf.Min(3, cat.BirdPrefabs.Count)));
                prefab = cat.BirdPrefabs[idx];
            }

            Vector3 spawnPos = hexWorldPos + new Vector3(Random.Range(-0.25f, 0.25f), 0.55f, Random.Range(-0.25f, 0.25f));
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Cos(angle), 0.35f, Mathf.Sin(angle)).normalized;

            SpawnFlock(prefab, spawnPos, dir * Random.Range(3.2f, 4.4f), scale: 0.22f, maxLife: 6.5f);
        }

        private void SpawnAmbientFlock()
        {
            if (GameSessionConfig.ReduceMotion) return;

            var cat = EnvironmentAssetCatalog.Load();
            GameObject prefab = null;
            if (cat != null && cat.BirdPrefabs != null && cat.BirdPrefabs.Count > 0)
                prefab = cat.BirdPrefabs[Random.Range(0, cat.BirdPrefabs.Count)];

            bool fromLeft = Random.value > 0.5f;
            float startX = fromLeft ? -26f : 26f;
            float startZ = Random.Range(-16f, 16f);
            float y = Random.Range(3.4f, 5.2f);
            Vector3 dir = new Vector3(fromLeft ? 1f : -1f, 0f, Random.Range(-0.35f, 0.35f)).normalized;

            SpawnFlock(prefab, new Vector3(startX, y, startZ), dir * Random.Range(2.2f, 3.4f), scale: Random.Range(0.24f, 0.34f), maxLife: 22f);
        }

        private void SpawnFlock(GameObject prefab, Vector3 pos, Vector3 velocity, float scale, float maxLife)
        {
            GameObject root;
            if (prefab != null)
            {
                root = Instantiate(prefab, transform);
                root.name = "LowPolyBirdFlock";
                root.transform.position = pos;
                root.transform.rotation = Quaternion.LookRotation(new Vector3(velocity.x, 0f, velocity.z).normalized, Vector3.up);
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                root.transform.localScale = Vector3.one * scale;
            }
            else
            {
                root = BuildFallbackFlock(pos, velocity, scale);
            }

            _flocks.Add(new ActiveFlock
            {
                Root = root,
                Velocity = velocity,
                Life = 0f,
                MaxLife = maxLife,
                BaseY = pos.y,
                Phase = Random.Range(0f, 6.28f),
                TargetScale = scale
            });
        }

        private GameObject BuildFallbackFlock(Vector3 pos, Vector3 velocity, float scale)
        {
            var root = new GameObject("FallbackBirdFlock");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.LookRotation(new Vector3(velocity.x, 0f, velocity.z).normalized, Vector3.up);
            var mat = DangalMaterials.CreateLitInstance(new Color(0.92f, 0.92f, 0.94f));
            int count = Random.Range(3, 7);
            for (int i = 0; i < count; i++)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(b.GetComponent<Collider>());
                b.transform.SetParent(root.transform, false);
                b.transform.localPosition = new Vector3((i % 3 - 1) * 0.45f, Random.Range(-0.15f, 0.15f), -i * 0.35f);
                b.transform.localScale = new Vector3(0.26f, 0.04f, 0.10f);
                b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            root.transform.localScale = Vector3.one * scale;
            return root;
        }

        private void Update()
        {
            _nextAmbientTimer -= Time.deltaTime;
            if (_nextAmbientTimer <= 0f)
            {
                // Infrequent natural flocks of varying sizes
                _nextAmbientTimer = Random.Range(15f, 30f);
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
                p.y += Mathf.Sin(Time.time * 5.2f + f.Phase) * 0.008f;
                f.Root.transform.position = p;

                // Gentle fade-in / fade-out scale
                float fadeIn = Mathf.Clamp01(f.Life / 0.5f);
                float fadeOut = Mathf.Clamp01((f.MaxLife - f.Life) / 0.8f);
                f.Root.transform.localScale = Vector3.one * (f.TargetScale * Mathf.Min(fadeIn, fadeOut));

                _flocks[i] = f;
            }
        }
    }
}
