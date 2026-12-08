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
            StartCoroutine(SpawnBurstCoroutine((from + to) * 0.5f + Vector3.up * 0.4f, new Color(1f, 0.78f, 0.32f), 0.7f, 0.25f));
        }

        public void PlayRifleShot(Vector3 from, Vector3 to)
        {
            StartCoroutine(SpawnProjectileCoroutine(from + Vector3.up * 0.35f, to + Vector3.up * 0.35f, new Color(1f, 0.92f, 0.55f), 0.18f));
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

        private IEnumerator LantakaSequence(Vector3 from, Vector3 target)
        {
            yield return SpawnProjectileCoroutine(from, target, new Color(0.25f, 0.25f, 0.25f), 0.28f);
            yield return SpawnBurstCoroutine(target, new Color(1f, 0.45f, 0.12f), 2.3f, 0.45f);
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
