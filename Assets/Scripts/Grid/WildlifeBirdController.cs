using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Spawns natural low-poly bird flocks (using Zacxophone URP bird prefabs with procedural fallback):
    /// 1. Forest Flush: bursts 4-6 individual startled birds radially upward out of the Kasukalan canopy with fluttering leaves.
    /// 2. Ambient Flocks: periodically sends small-to-large flocks gliding across the board and coastal background.
    /// </summary>
    public class WildlifeBirdController : MonoBehaviour
    {
        public static WildlifeBirdController Instance { get; private set; }

        private struct ActiveFlock
        {
            public GameObject Root;
            public Vector3 Velocity;
            public float ClimbDecay;
            public float Life;
            public float MaxLife;
            public float Phase;
            public Vector3 BaseScale;
        }

        private readonly List<ActiveFlock> _flocks = new List<ActiveFlock>();
        private float _nextAmbientTimer;
        private Dangal.Weather.WeatherManager _weatherMgr;

        private void Awake()
        {
            Instance = this;
            _nextAmbientTimer = Random.Range(10f, 18f);
        }

        private bool IsStormOrRainActive()
        {
            if (_weatherMgr == null)
                _weatherMgr = FindAnyObjectByType<Dangal.Weather.WeatherManager>();
            if (_weatherMgr == null) return false;
            var w = _weatherMgr.CurrentWeatherType;
            return w == WeatherType.Bagyo || w == WeatherType.Habagat;
        }

        public void FlushBirdsFromHex(Vector3 hexWorldPos)
        {
            if (GameSessionConfig.ReduceMotion || IsStormOrRainActive()) return;
            StartCoroutine(ForestFlushRoutine(hexWorldPos));
        }

        private IEnumerator ForestFlushRoutine(Vector3 hexWorldPos)
        {
            var cat = EnvironmentAssetCatalog.Load();
            GameObject singleBird = (cat != null && cat.BirdPrefabs != null && cat.BirdPrefabs.Count > 0)
                ? cat.BirdPrefabs[0]
                : null;

            // Spawn a burst of fluttering canopy leaves
            SpawnCanopyLeafBurst(hexWorldPos + Vector3.up * 0.45f);

            int count = Random.Range(4, 7);
            float baseAngle = Random.Range(0f, 360f);
            for (int i = 0; i < count; i++)
            {
                float ang = (baseAngle + i * (360f / count) + Random.Range(-22f, 22f)) * Mathf.Deg2Rad;
                Vector3 spawnPos = hexWorldPos + new Vector3(Mathf.Cos(ang) * 0.22f, 0.52f + Random.Range(0f, 0.18f), Mathf.Sin(ang) * 0.22f);
                Vector3 horiz = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * Random.Range(2.4f, 3.6f);
                Vector3 vel = horiz + Vector3.up * Random.Range(2.1f, 2.9f);

                SpawnFlock(singleBird, spawnPos, vel, targetSize: Random.Range(0.36f, 0.48f), maxLife: Random.Range(3.6f, 5.2f), climbDecay: 0.72f);
                yield return new WaitForSeconds(Random.Range(0.03f, 0.08f));
            }
        }

        private void SpawnCanopyLeafBurst(Vector3 origin)
        {
            var leafMat = DangalMaterials.CreateUnlitInstance(new Color(0.24f, 0.52f, 0.20f, 0.9f));
            for (int i = 0; i < 6; i++)
            {
                var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(leaf.GetComponent<Collider>());
                leaf.name = "FlushLeaf";
                leaf.transform.position = origin + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(0f, 0.2f), Random.Range(-0.3f, 0.3f));
                leaf.transform.localScale = new Vector3(0.09f, 0.02f, 0.06f);
                leaf.GetComponent<MeshRenderer>().sharedMaterial = leafMat;
                StartCoroutine(AnimateLeaf(leaf, new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.8f, 1.5f), Random.Range(-0.9f, 0.9f))));
            }
        }

        private static IEnumerator AnimateLeaf(GameObject leaf, Vector3 vel)
        {
            float t = 0f;
            float dur = 1.1f;
            while (t < dur && leaf != null)
            {
                t += Time.deltaTime;
                vel.y -= 1.8f * Time.deltaTime;
                leaf.transform.position += vel * Time.deltaTime;
                leaf.transform.Rotate(160f * Time.deltaTime, 220f * Time.deltaTime, 90f * Time.deltaTime);
                yield return null;
            }
            if (leaf != null) Destroy(leaf);
        }

        private void SpawnAmbientFlock()
        {
            if (GameSessionConfig.ReduceMotion || IsStormOrRainActive()) return;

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
            float y = Random.Range(4.8f, 6.2f);
            Vector3 dir = new Vector3(fromLeft ? 1f : -1f, 0f, Random.Range(-0.30f, 0.30f)).normalized;

            // Balanced tabletop scale: noticeable yet never oversized
            float targetSize = idx == 0 ? 0.42f : (idx <= 2 ? 0.95f : 1.45f);
            SpawnFlock(prefab, new Vector3(startX, y, startZ), dir * Random.Range(2.4f, 3.5f), targetSize: targetSize, maxLife: 22f, climbDecay: 0f);
        }

        private void SpawnFlock(GameObject prefab, Vector3 pos, Vector3 velocity, float targetSize, float maxLife, float climbDecay)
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

                var renderers = root.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds b = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
                    float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                    float s = maxDim > 0.001f ? (targetSize / maxDim) : 1f;
                    baseScale = Vector3.one * Mathf.Clamp(s, 0.25f, 6f);
                }
                root.transform.localScale = baseScale * 0.1f;
            }
            else
            {
                root = BuildFallbackBird(pos, velocity, targetSize);
                baseScale = root.transform.localScale;
            }

            _flocks.Add(new ActiveFlock
            {
                Root = root,
                Velocity = velocity,
                ClimbDecay = climbDecay,
                Life = 0f,
                MaxLife = maxLife,
                Phase = Random.Range(0f, 6.28f),
                BaseScale = baseScale
            });
        }

        private GameObject BuildFallbackBird(Vector3 pos, Vector3 velocity, float targetSize)
        {
            var root = new GameObject("FallbackBird");
            root.transform.SetParent(transform, false);
            root.transform.position = pos;
            Vector3 flatDir = new Vector3(velocity.x, 0f, velocity.z);
            if (flatDir.sqrMagnitude > 0.001f)
                root.transform.rotation = Quaternion.LookRotation(flatDir.normalized, Vector3.up);
            var mat = DangalMaterials.CreateLitInstance(new Color(0.95f, 0.95f, 0.96f));
            var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root.transform, false);
            b.transform.localScale = new Vector3(0.30f, 0.05f, 0.14f);
            b.GetComponent<MeshRenderer>().sharedMaterial = mat;
            root.transform.localScale = Vector3.one * Mathf.Max(0.4f, targetSize);
            return root;
        }

        private void Update()
        {
            _nextAmbientTimer -= Time.deltaTime;
            if (_nextAmbientTimer <= 0f)
            {
                _nextAmbientTimer = Random.Range(14f, 26f);
                if (!IsStormOrRainActive() && _flocks.Count < 6)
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

                // Forest-flush birds climb steeply out of canopy then level out into a glide
                if (f.ClimbDecay > 0f && f.Velocity.y > 0.25f)
                    f.Velocity.y = Mathf.Max(0.25f, f.Velocity.y - f.ClimbDecay * Time.deltaTime * 2.2f);

                Vector3 p = f.Root.transform.position + f.Velocity * Time.deltaTime;
                f.Root.transform.position = p;

                float fadeIn = Mathf.Clamp01(f.Life / 0.25f);
                float fadeOut = Mathf.Clamp01((f.MaxLife - f.Life) / 0.75f);
                f.Root.transform.localScale = f.BaseScale * Mathf.Min(fadeIn, fadeOut);

                _flocks[i] = f;
            }
        }
    }
}
