using System.Collections;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Combat
{
    /// <summary>
    /// Spawns lightweight 3D URP tabletop VFX for melee strikes, rifle shots, Lantaka AoE blasts,
    /// card effects, river splashes, and HQ/unit eliminations.
    /// </summary>
    public class CombatVFXController : MonoBehaviour
    {
        private Shader _unlitShader;

        private void Awake()
        {
            _unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Standard");
        }

        public void PlayMeleeStrike(Vector3 from, Vector3 to)
        {
            StartCoroutine(MeleeSlashCoroutine(from + Vector3.up * 0.42f, to + Vector3.up * 0.42f));
        }

        public void PlayRifleShot(Vector3 from, Vector3 to)
        {
            StartCoroutine(RifleTracerCoroutine(from + Vector3.up * 0.38f, to + Vector3.up * 0.38f));
        }

        public void PlayLantakaBlast(Vector3 from, Vector3 target)
        {
            StartCoroutine(LantakaSequence(from + Vector3.up * 0.35f, target + Vector3.up * 0.2f));
        }

        public void PlayEffectBurst(Vector3 pos, Color color, float maxScale = 1.2f, float duration = 0.45f)
        {
            StartCoroutine(SpawnBurstCoroutine(pos + Vector3.up * 0.3f, color, maxScale, duration));
        }

        public void PlayEliminationExplosion(Vector3 pos, bool isStructure)
        {
            float scale = isStructure ? 2.4f : 1.35f;
            StartCoroutine(SpawnBurstCoroutine(pos + Vector3.up * 0.4f, new Color(0.95f, 0.32f, 0.15f), scale, 0.55f));
        }

        private IEnumerator MeleeSlashCoroutine(Vector3 from, Vector3 to)
        {
            StartCoroutine(SpawnSmokePlumeCoroutine(to - Vector3.up * 0.2f, new Color(0.76f, 0.70f, 0.58f, 0.55f), 3, 0.35f, 0.75f));
            var slash = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(slash.GetComponent<Collider>());
            slash.name = "VFX_MeleeSlash";
            Vector3 center = to;
            slash.transform.position = center;
            Vector3 dir = (to - from).normalized;
            Quaternion baseRot = dir.sqrMagnitude > 0.001f ? Quaternion.LookRotation(dir, Vector3.up) : Quaternion.identity;
            var mat = DangalMaterials.CreateUnlitInstance(new Color(1f, 0.85f, 0.35f, 1f));
            slash.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.28f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                slash.transform.rotation = baseRot * Quaternion.Euler(0f, Mathf.Lerp(-65f, 65f, u), 22f);
                slash.transform.localScale = new Vector3(Mathf.Lerp(0.2f, 1.35f, u), 0.06f, 0.18f);
                Color c = mat.color;
                c.a = 1f - u;
                mat.color = c;
                yield return null;
            }

            Destroy(slash);
            Destroy(mat);
            yield return SpawnBurstCoroutine(to, new Color(1f, 0.75f, 0.25f), 0.90f, 0.25f);
        }

        private IEnumerator RifleTracerCoroutine(Vector3 from, Vector3 to)
        {
            // Bright muzzle flash + lingering gunpowder smoke plume
            StartCoroutine(SpawnBurstCoroutine(from, new Color(1f, 0.82f, 0.35f, 0.9f), 0.45f, 0.14f));
            StartCoroutine(SpawnSmokePlumeCoroutine(from, new Color(0.84f, 0.84f, 0.84f, 0.72f), 5, 0.42f, 1.45f));

            var tracer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(tracer.GetComponent<Collider>());
            tracer.name = "VFX_RifleTracer";
            Vector3 dir = (to - from).normalized;
            if (dir.sqrMagnitude > 0.001f) tracer.transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            tracer.transform.localScale = new Vector3(0.08f, 0.08f, 0.55f);
            var mat = DangalMaterials.CreateUnlitInstance(new Color(1f, 0.94f, 0.45f));
            tracer.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.20f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                tracer.transform.position = Vector3.Lerp(from, to, u);
                yield return null;
            }

            Destroy(tracer);
            Destroy(mat);
            StartCoroutine(SpawnSmokePlumeCoroutine(to, new Color(0.75f, 0.70f, 0.62f, 0.55f), 3, 0.34f, 0.9f));
            yield return SpawnBurstCoroutine(to, new Color(1f, 0.65f, 0.25f), 0.65f, 0.22f);
        }

        private IEnumerator LantakaSequence(Vector3 from, Vector3 target)
        {
            // Heavy cannon flash + billowing black-powder smoke cloud
            StartCoroutine(SpawnBurstCoroutine(from, new Color(1f, 0.62f, 0.18f, 0.95f), 0.95f, 0.22f));
            StartCoroutine(SpawnSmokePlumeCoroutine(from, new Color(0.72f, 0.72f, 0.72f, 0.80f), 8, 0.62f, 1.9f));

            yield return SpawnProjectileCoroutine(from, target, new Color(0.18f, 0.18f, 0.18f), 0.42f);

            // Impact explosion + shockwave + lingering crater smoke
            StartCoroutine(SpawnShockwaveRingCoroutine(target, new Color(1f, 0.58f, 0.18f), 3.0f, 0.58f));
            StartCoroutine(SpawnSmokePlumeCoroutine(target, new Color(0.42f, 0.38f, 0.35f, 0.78f), 7, 0.75f, 1.8f));
            yield return SpawnBurstCoroutine(target, new Color(1f, 0.45f, 0.12f), 2.4f, 0.48f);
        }

        private IEnumerator SpawnSmokePlumeCoroutine(Vector3 origin, Color baseColor, int puffCount, float maxScale, float duration)
        {
            for (int i = 0; i < puffCount; i++)
            {
                StartCoroutine(SmokePuffCoroutine(
                    origin + new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(0f, 0.12f), Random.Range(-0.18f, 0.18f)),
                    baseColor,
                    maxScale * Random.Range(0.75f, 1.25f),
                    duration * Random.Range(0.8f, 1.15f)));
                yield return new WaitForSeconds(0.03f);
            }
        }

        private IEnumerator SmokePuffCoroutine(Vector3 start, Color baseColor, float maxScale, float duration)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(puff.GetComponent<Collider>());
            puff.name = "VFX_SmokePuff";
            puff.transform.position = start;
            var mat = DangalMaterials.CreateUnlitInstance(baseColor);
            puff.GetComponent<MeshRenderer>().sharedMaterial = mat;

            Vector3 drift = new Vector3(Random.Range(-0.35f, 0.35f), Random.Range(0.65f, 1.15f), Random.Range(-0.35f, 0.35f));
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.16f, maxScale, Mathf.Sqrt(u));
                puff.transform.localScale = Vector3.one * s;
                puff.transform.position = start + drift * u;
                Color c = baseColor;
                c.a = baseColor.a * (1f - u * u);
                mat.color = c;
                yield return null;
            }

            Destroy(puff);
            Destroy(mat);
        }

        private IEnumerator SpawnShockwaveRingCoroutine(Vector3 center, Color color, float maxScale, float duration)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(ring.GetComponent<Collider>());
            ring.name = "VFX_Shockwave";
            ring.transform.position = center;
            var mat = DangalMaterials.CreateUnlitInstance(color);
            ring.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.3f, maxScale, u);
                ring.transform.localScale = new Vector3(s, 0.02f, s);
                Color c = color;
                c.a = (1f - u) * 0.75f;
                mat.color = c;
                yield return null;
            }

            Destroy(ring);
            Destroy(mat);
        }

        private IEnumerator SpawnProjectileCoroutine(Vector3 start, Vector3 end, Color color, float duration)
        {
            var proj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(proj.GetComponent<Collider>());
            proj.name = "VFX_Projectile";
            proj.transform.localScale = Vector3.one * 0.16f;
            var mat = DangalMaterials.CreateUnlitInstance(color);
            proj.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                Vector3 pos = Vector3.Lerp(start, end, u);
                pos.y += Mathf.Sin(u * Mathf.PI) * 0.45f;
                proj.transform.position = pos;
                yield return null;
            }

            Destroy(proj);
            Destroy(mat);
        }

        private IEnumerator SpawnBurstCoroutine(Vector3 center, Color color, float maxScale, float duration)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(sphere.GetComponent<Collider>());
            sphere.name = "VFX_Burst";
            sphere.transform.position = center;
            var mat = DangalMaterials.CreateUnlitInstance(color);
            sphere.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                float s = Mathf.Lerp(0.15f, maxScale, u);
                sphere.transform.localScale = new Vector3(s, s * 0.35f, s);
                Color c = color;
                c.a = 1f - u;
                mat.color = c;
                yield return null;
            }

            Destroy(sphere);
            Destroy(mat);
        }
    }
}
