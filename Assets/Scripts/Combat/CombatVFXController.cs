using System.Collections;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Combat
{
    /// <summary>
    /// Spawns realistic 3D tabletop combat VFX: staggered rifleman volleys with soft gunpowder smoke,
    /// heavy Lantaka cannon barrages with smoking shells, debris, and shockwaves, plus melee steel sparks.
    /// </summary>
    public class CombatVFXController : MonoBehaviour
    {
        public static CombatVFXController Instance { get; private set; }

        private Texture2D _softRadialTex;
        private Shader _particleShader;

        private void Awake()
        {
            Instance = this;
            _particleShader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
            _softRadialTex = BuildSoftRadialTexture(64);
        }

        public void PlayMeleeStrike(Vector3 from, Vector3 to)
        {
            StartCoroutine(MeleeClashCoroutine(from + Vector3.up * 0.38f, to + Vector3.up * 0.38f));
        }

        public void PlayRifleShot(Vector3 from, Vector3 to, int volleyCount = 6, bool isPrecision = false)
        {
            StartCoroutine(RifleVolleyCoroutine(from + Vector3.up * 0.36f, to + Vector3.up * 0.36f, Mathf.Clamp(volleyCount, 1, 10), isPrecision));
        }

        public void PlayLantakaBlast(Vector3 from, Vector3 target)
        {
            StartCoroutine(LantakaBarrageCoroutine(from + Vector3.up * 0.35f, target + Vector3.up * 0.18f));
        }

        public void PlayEffectBurst(Vector3 pos, Color color, float maxScale = 1.2f, float duration = 0.45f)
        {
            StartCoroutine(SpawnSoftBurstCoroutine(pos + Vector3.up * 0.3f, color, maxScale, duration));
        }

        public void PlayMoveTrail(Vector3 pos, TerrainType terrain)
        {
            if (terrain == TerrainType.Ilog)
            {
                StartCoroutine(SpawnSoftBurstCoroutine(pos + Vector3.up * 0.10f, new Color(0.75f, 0.94f, 1f, 0.85f), 0.95f, 0.45f));
            }
            else
            {
                Color dust = terrain == TerrainType.Kasukalan
                    ? new Color(0.32f, 0.50f, 0.24f, 0.55f)
                    : new Color(0.74f, 0.66f, 0.50f, 0.55f);
                StartCoroutine(SpawnSmokePlumeCoroutine(pos + Vector3.up * 0.12f, dust, 3, 0.35f, 0.65f));
            }
        }

        public void PlayEliminationExplosion(Vector3 pos, bool isStructure)
        {
            float scale = isStructure ? 2.8f : 1.5f;
            StartCoroutine(SpawnSoftBurstCoroutine(pos + Vector3.up * 0.35f, new Color(1.0f, 0.42f, 0.14f, 0.95f), scale, 0.65f));
            StartCoroutine(SpawnDebrisSprayCoroutine(pos + Vector3.up * 0.25f, new Color(0.28f, 0.24f, 0.20f), isStructure ? 16 : 9, isStructure ? 3.8f : 2.6f));
            StartCoroutine(SpawnSmokePlumeCoroutine(pos + Vector3.up * 0.2f, new Color(0.32f, 0.30f, 0.28f, 0.75f), isStructure ? 10 : 6, isStructure ? 1.4f : 0.9f, 1.8f));
        }

        private IEnumerator MeleeClashCoroutine(Vector3 from, Vector3 to)
        {
            // Ground dust + dual criss-cross steel slashes + metallic spark shower
            StartCoroutine(SpawnSmokePlumeCoroutine(to - Vector3.up * 0.2f, new Color(0.76f, 0.70f, 0.56f, 0.50f), 4, 0.45f, 0.85f));
            StartCoroutine(SingleSlashCoroutine(from, to, -25f, new Color(1f, 0.94f, 0.75f)));
            yield return new WaitForSeconds(0.06f);
            StartCoroutine(SingleSlashCoroutine(from, to, 28f, new Color(1f, 0.78f, 0.38f)));
            StartCoroutine(SpawnDebrisSprayCoroutine(to, new Color(1f, 0.86f, 0.35f), 10, 2.8f, gravity: 5.5f, scale: 0.06f));
            yield return SpawnSoftBurstCoroutine(to, new Color(1f, 0.85f, 0.45f, 0.9f), 0.95f, 0.24f);
        }

        private IEnumerator SingleSlashCoroutine(Vector3 from, Vector3 to, float tiltZ, Color color)
        {
            var slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(slash.GetComponent<Collider>());
            slash.name = "VFX_SteelSlash";
            slash.transform.position = to;
            Vector3 dir = (to - from).normalized;
            Quaternion baseRot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;
            var mat = DangalMaterials.CreateUnlitInstance(color);
            slash.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.22f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                slash.transform.rotation = baseRot * Quaternion.Euler(0f, Mathf.Lerp(-72f, 72f, u), tiltZ);
                slash.transform.localScale = new Vector3(Mathf.Lerp(0.25f, 1.45f, u), 0.05f, 0.14f);
                yield return null;
            }
            Destroy(slash);
            Destroy(mat);
        }

        private IEnumerator RifleVolleyCoroutine(Vector3 from, Vector3 to, int volleyCount, bool isPrecision)
        {
            Vector3 dir = (to - from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;

            if (isPrecision)
            {
                // Mangangaso sharpshooter: 1 or 3 crisp precision shots with light barrel wisp
                int shots = Random.value < 0.55f ? 1 : 3;
                for (int i = 0; i < shots; i++)
                {
                    float lat = shots == 1 ? 0f : Random.Range(-0.14f, 0.14f);
                    Vector3 muzzle = from + right * lat + dir * 0.08f + Vector3.up * 0.04f;
                    Vector3 hitPoint = to + right * (lat * 0.35f) + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.02f, 0.06f), Random.Range(-0.08f, 0.08f));

                    StartCoroutine(SpawnSoftBurstCoroutine(muzzle, new Color(1f, 0.88f, 0.42f, 0.95f), 0.44f, 0.09f));
                    StartCoroutine(SpawnSmokePlumeCoroutine(muzzle, new Color(0.88f, 0.88f, 0.90f, 0.42f), 2, 0.38f, 1.15f));
                    StartCoroutine(SingleTracerCoroutine(muzzle, hitPoint));

                    if (i < shots - 1)
                        yield return new WaitForSeconds(Random.Range(0.11f, 0.18f));
                }
                yield break;
            }

            // Rank-and-file volley fire: rapid overlapping shots + intense lingering black-powder smoke
            int volleyShots = Mathf.Max(4, volleyCount) + Random.Range(0, 3);
            StartCoroutine(SpawnSmokePlumeCoroutine(from + dir * 0.12f, new Color(0.84f, 0.84f, 0.86f, 0.78f), 6, 1.18f, 3.8f));

            for (int i = 0; i < volleyShots; i++)
            {
                float lat = Random.Range(-0.38f, 0.38f);
                float fwd = Random.Range(-0.10f, 0.14f);
                Vector3 muzzle = from + right * lat + dir * fwd + Vector3.up * Random.Range(-0.04f, 0.08f);
                Vector3 hitPoint = to + right * (lat * 0.55f) + new Vector3(Random.Range(-0.24f, 0.24f), Random.Range(-0.05f, 0.10f), Random.Range(-0.24f, 0.24f));

                StartCoroutine(SpawnSoftBurstCoroutine(muzzle, new Color(1f, 0.84f, 0.36f, 0.95f), Random.Range(0.40f, 0.56f), 0.10f));
                StartCoroutine(SpawnSmokePlumeCoroutine(muzzle, new Color(0.85f, 0.85f, 0.87f, 0.72f), Random.Range(3, 5), 0.92f, 3.4f));
                StartCoroutine(SingleTracerCoroutine(muzzle, hitPoint));

                yield return new WaitForSeconds(Random.Range(0.022f, 0.068f));
            }
        }

        private IEnumerator SingleTracerCoroutine(Vector3 start, Vector3 end)
        {
            var tracer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(tracer.GetComponent<Collider>());
            tracer.name = "VFX_RifleTracer";
            Vector3 dir = (end - start).normalized;
            if (dir.sqrMagnitude > 0.001f) tracer.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            tracer.transform.localScale = new Vector3(0.06f, 0.06f, 0.62f);
            var mat = DangalMaterials.CreateUnlitInstance(new Color(1f, 0.95f, 0.48f));
            tracer.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.28f;
            while (t < dur)
            {
                t += Time.deltaTime;
                tracer.transform.position = Vector3.Lerp(start, end, Mathf.Clamp01(t / dur));
                yield return null;
            }

            Destroy(tracer);
            Destroy(mat);
            StartCoroutine(SpawnSoftBurstCoroutine(end, new Color(1f, 0.72f, 0.28f, 0.9f), 0.45f, 0.16f));
            StartCoroutine(SpawnDebrisSprayCoroutine(end, new Color(0.72f, 0.64f, 0.48f), 4, 1.8f, gravity: 6.5f, scale: 0.05f));
            StartCoroutine(SpawnSmokePlumeCoroutine(end, new Color(0.72f, 0.68f, 0.62f, 0.45f), 2, 0.40f, 0.95f));
        }

        private IEnumerator LantakaBarrageCoroutine(Vector3 from, Vector3 target)
        {
            Vector3 dir = (target - from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, dir).normalized;
            int salvoCount = Random.Range(2, 4); // 2-3 randomized artillery shells per volley

            for (int s = 0; s < salvoCount; s++)
            {
                float lat = Random.Range(-0.34f, 0.34f);
                Vector3 muzzle = from + right * lat + dir * Random.Range(-0.08f, 0.10f);
                Vector3 impact = target + new Vector3(Random.Range(-0.32f, 0.32f), 0f, Random.Range(-0.32f, 0.32f));
                StartCoroutine(SingleCannonShellCoroutine(muzzle, impact, Random.Range(0.55f, 0.78f), Random.Range(0.75f, 1.15f)));
                yield return new WaitForSeconds(Random.Range(0.11f, 0.22f));
            }
        }

        private IEnumerator SingleCannonShellCoroutine(Vector3 muzzle, Vector3 impact, float travelDur, float arcHeight)
        {
            // Heavy flaming cannon blast + thick black-powder smoke cloud + muzzle embers
            StartCoroutine(SpawnSoftBurstCoroutine(muzzle, new Color(1f, 0.58f, 0.14f, 0.98f), Random.Range(0.95f, 1.25f), 0.20f));
            StartCoroutine(SpawnDebrisSprayCoroutine(muzzle, new Color(1f, 0.68f, 0.22f), 6, 2.2f, gravity: 2.5f, scale: 0.055f));
            StartCoroutine(SpawnSmokePlumeCoroutine(muzzle, new Color(0.76f, 0.76f, 0.78f, 0.68f), 7, 0.80f, 2.0f));

            // Smoking cannonball arc
            yield return SmokingShellCoroutine(muzzle, impact, travelDur, arcHeight);

            // Multi-stage crater explosion
            StartCoroutine(SpawnSoftBurstCoroutine(impact, new Color(1f, 0.92f, 0.65f, 1.0f), 1.3f, 0.16f));
            StartCoroutine(SpawnSoftBurstCoroutine(impact, new Color(1f, 0.42f, 0.10f, 0.92f), 2.3f, 0.48f));
            StartCoroutine(SpawnShockwaveRingCoroutine(impact, new Color(1f, 0.62f, 0.20f, 0.80f), 3.0f, 0.55f));
            StartCoroutine(SpawnDebrisSprayCoroutine(impact, new Color(0.28f, 0.22f, 0.18f), 10, 3.4f, gravity: 8.5f, scale: 0.085f));
            StartCoroutine(SpawnSmokePlumeCoroutine(impact, new Color(0.36f, 0.34f, 0.32f, 0.70f), 6, 0.95f, 1.9f));
        }

        private IEnumerator SmokingShellCoroutine(Vector3 start, Vector3 end, float duration, float arcHeight = 0.85f)
        {
            var proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(proj.GetComponent<Collider>());
            proj.name = "VFX_Cannonball";
            proj.transform.localScale = Vector3.one * 0.20f;
            var mat = DangalMaterials.CreateUnlitInstance(new Color(0.16f, 0.16f, 0.16f));
            proj.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float nextSmoke = 0.05f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                Vector3 pos = Vector3.Lerp(start, end, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * arcHeight;
                proj.transform.position = pos;
                if (t >= nextSmoke)
                {
                    nextSmoke += 0.06f;
                    StartCoroutine(SoftBillboardPuffCoroutine(pos, new Color(0.68f, 0.68f, 0.68f, 0.45f), 0.34f, 0.55f, Vector3.up * 0.35f));
                }
                yield return null;
            }

            Destroy(proj);
            Destroy(mat);
        }

        private IEnumerator SpawnDebrisSprayCoroutine(Vector3 origin, Color color, int count, float speed, float gravity = 7.5f, float scale = 0.07f)
        {
            for (int i = 0; i < count; i++)
            {
                StartCoroutine(DebrisChunkCoroutine(origin, color, speed, gravity, scale));
            }
            yield break;
        }

        private IEnumerator DebrisChunkCoroutine(Vector3 origin, Color color, float speed, float gravity, float scale)
        {
            var chunk = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(chunk.GetComponent<Collider>());
            chunk.name = "VFX_Debris";
            chunk.transform.position = origin;
            chunk.transform.localScale = Vector3.one * scale * Random.Range(0.7f, 1.4f);
            var mat = DangalMaterials.CreateUnlitInstance(color);
            chunk.GetComponent<MeshRenderer>().sharedMaterial = mat;

            Vector3 vel = new Vector3(Random.Range(-1f, 1f), Random.Range(0.6f, 1.5f), Random.Range(-1f, 1f)).normalized * speed * Random.Range(0.6f, 1.15f);
            float t = 0f;
            float dur = Random.Range(0.35f, 0.60f);
            Vector3 pos = origin;
            while (t < dur)
            {
                t += Time.deltaTime;
                vel.y -= gravity * Time.deltaTime;
                pos += vel * Time.deltaTime;
                if (pos.y < 0.08f) { pos.y = 0.08f; vel.y *= -0.3f; }
                chunk.transform.position = pos;
                chunk.transform.Rotate(240f * Time.deltaTime, 180f * Time.deltaTime, 0f);
                yield return null;
            }
            Destroy(chunk);
            Destroy(mat);
        }

        private IEnumerator SpawnSmokePlumeCoroutine(Vector3 origin, Color baseColor, int puffCount, float maxScale, float duration)
        {
            for (int i = 0; i < puffCount; i++)
            {
                Vector3 pos = origin + new Vector3(Random.Range(-0.22f, 0.22f), Random.Range(0f, 0.14f), Random.Range(-0.22f, 0.22f));
                Vector3 drift = new Vector3(Random.Range(-0.42f, 0.42f), Random.Range(0.65f, 1.30f), Random.Range(-0.42f, 0.42f));
                StartCoroutine(SoftBillboardPuffCoroutine(pos, baseColor, maxScale * Random.Range(0.8f, 1.25f), duration * Random.Range(0.8f, 1.15f), drift));
                yield return new WaitForSeconds(0.03f);
            }
        }

        private IEnumerator SoftBillboardPuffCoroutine(Vector3 start, Color baseColor, float maxScale, float duration, Vector3 drift)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "VFX_SoftSmoke";
            quad.transform.position = start;
            var mat = CreateSoftTransparentMaterial(baseColor);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var cam = UnityEngine.Camera.main;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.18f, maxScale, Mathf.Sqrt(u));
                quad.transform.localScale = Vector3.one * s;
                quad.transform.position = start + drift * u;
                if (cam != null) quad.transform.rotation = cam.transform.rotation;
                Color c = baseColor;
                c.a = baseColor.a * (1f - Mathf.Pow(u, 1.5f));
                mat.color = c;
                yield return null;
            }

            Destroy(quad);
            Destroy(mat);
        }

        private IEnumerator SpawnSoftBurstCoroutine(Vector3 center, Color color, float maxScale, float duration)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "VFX_SoftBurst";
            quad.transform.position = center;
            var mat = CreateSoftTransparentMaterial(color);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var cam = UnityEngine.Camera.main;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.20f, maxScale, Mathf.Sqrt(u));
                quad.transform.localScale = Vector3.one * s;
                if (cam != null) quad.transform.rotation = cam.transform.rotation;
                Color c = color;
                c.a = color.a * (1f - u);
                mat.color = c;
                yield return null;
            }

            Destroy(quad);
            Destroy(mat);
        }

        private IEnumerator SpawnShockwaveRingCoroutine(Vector3 center, Color color, float maxScale, float duration)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            DestroyImmediate(quad.GetComponent<Collider>());
            quad.name = "VFX_Shockwave";
            quad.transform.position = center + Vector3.up * 0.04f;
            quad.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var mat = CreateSoftTransparentMaterial(color);
            quad.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.35f, maxScale, u);
                quad.transform.localScale = new Vector3(s, s, 1f);
                Color c = color;
                c.a = color.a * (1f - u);
                mat.color = c;
                yield return null;
            }

            Destroy(quad);
            Destroy(mat);
        }

        private Material CreateSoftTransparentMaterial(Color color)
        {
            var mat = new Material(_particleShader);
            mat.mainTexture = _softRadialTex;
            mat.color = color;
            return mat;
        }

        private static Texture2D BuildSoftRadialTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * (3f - 2f * a);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            return tex;
        }
    }
}
