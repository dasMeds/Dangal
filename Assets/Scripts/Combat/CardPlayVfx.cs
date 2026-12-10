using System.Collections;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Combat
{
    /// <summary>
    /// Spawns custom 3D models, shockwave rings, rising pillars, and flourishes for each Diskarte & Signature card.
    /// </summary>
    public class CardPlayVfx : MonoBehaviour
    {
        public void PlayCardEffect(Vector3 worldPos, DiskarteType cardType)
        {
            switch (cardType)
            {
                case DiskarteType.KutaNgBayan:
                    StartCoroutine(ShieldDomeRoutine(worldPos, new Color(0.32f, 0.78f, 0.96f, 0.85f)));
                    break;
                case DiskarteType.SaksakBayoneta:
                case DiskarteType.SigawNgPagkakaisa:
                case DiskarteType.AgawArmas:
                    StartCoroutine(WarBannerPillarRoutine(worldPos, new Color(0.95f, 0.25f, 0.18f, 0.90f)));
                    break;
                case DiskarteType.BugsoNgBala:
                case DiskarteType.SabayangPutok:
                    StartCoroutine(ShockwaveBurstRoutine(worldPos, new Color(1.0f, 0.78f, 0.22f, 0.92f), 2.8f));
                    break;
                case DiskarteType.BawiNgDangal:
                case DiskarteType.Bayanihan:
                case DiskarteType.TulongNgBaryo:
                case DiskarteType.TawagNgHeneral:
                    StartCoroutine(HealPillarRoutine(worldPos, new Color(0.28f, 0.88f, 0.45f, 0.88f)));
                    break;
                case DiskarteType.LasonSaBalon:
                case DiskarteType.KumakalamNaSikmura:
                    StartCoroutine(PoisonMiasmaRoutine(worldPos, new Color(0.45f, 0.85f, 0.18f, 0.88f)));
                    break;
                case DiskarteType.BasangPolbura:
                    StartCoroutine(SmokeFizzleRoutine(worldPos, new Color(0.55f, 0.58f, 0.62f, 0.85f)));
                    break;
                case DiskarteType.AlasNgLupa:
                    StartCoroutine(ShockwaveBurstRoutine(worldPos, new Color(0.96f, 0.42f, 0.12f, 0.92f), 2.4f));
                    break;
                case DiskarteType.PagsalakaySaHatinggabi:
                case DiskarteType.Ambush:
                    StartCoroutine(ShadowSlashRoutine(worldPos, new Color(0.42f, 0.26f, 0.72f, 0.90f)));
                    break;
                default:
                    StartCoroutine(ShockwaveBurstRoutine(worldPos, new Color(0.95f, 0.80f, 0.32f, 0.90f), 2.1f));
                    break;
            }
        }

        public void PlayCardFlourish(Vector3 worldPos, DiskarteCategory category)
        {
            Color c = category switch
            {
                DiskarteCategory.Offense => new Color(0.95f, 0.28f, 0.18f, 0.90f),
                DiskarteCategory.Tactic => new Color(0.92f, 0.78f, 0.28f, 0.90f),
                DiskarteCategory.Sabotage => new Color(0.55f, 0.35f, 0.68f, 0.90f),
                DiskarteCategory.Support => new Color(0.28f, 0.78f, 0.42f, 0.90f),
                DiskarteCategory.Trap => new Color(0.85f, 0.56f, 0.22f, 0.90f),
                _ => new Color(0.95f, 0.80f, 0.32f, 0.90f)
            };
            StartCoroutine(ShockwaveBurstRoutine(worldPos + Vector3.up * 0.25f, c, 2.2f));
        }

        private IEnumerator ShockwaveBurstRoutine(Vector3 center, Color color, float maxScale)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(ring.GetComponent<Collider>());
            ring.name = "VFX_CardShockwave";
            ring.transform.position = center + Vector3.up * 0.25f;
            var mat = DangalMaterials.CreateUnlitInstance(color);
            ring.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.60f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(0.35f, maxScale, u);
                ring.transform.localScale = new Vector3(s, 0.03f, s);
                ring.transform.position = center + Vector3.up * (0.25f + u * 0.28f);
                yield return null;
            }
            Destroy(ring);
            Destroy(mat);
        }

        private IEnumerator WarBannerPillarRoutine(Vector3 center, Color color)
        {
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(pillar.GetComponent<Collider>());
            pillar.name = "VFX_WarBanner";
            var mat = DangalMaterials.CreateUnlitInstance(color);
            pillar.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.75f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float h = Mathf.Sin(u * Mathf.PI) * 1.9f;
                pillar.transform.localScale = new Vector3(0.24f, Mathf.Max(0.05f, h), 0.24f);
                pillar.transform.position = center + Vector3.up * (h * 0.5f + 0.2f);
                pillar.transform.Rotate(Vector3.up, 180f * Time.deltaTime);
                yield return null;
            }
            Destroy(pillar);
            Destroy(mat);
        }

        private IEnumerator ShieldDomeRoutine(Vector3 center, Color color)
        {
            var dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(dome.GetComponent<Collider>());
            dome.name = "VFX_BarricadeShield";
            var mat = DangalMaterials.CreateUnlitInstance(color);
            dome.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.70f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(0.4f, 1.85f, Mathf.Sin(u * Mathf.PI * 0.5f));
                dome.transform.localScale = new Vector3(s, s * 0.6f, s);
                dome.transform.position = center + Vector3.up * 0.35f;
                yield return null;
            }
            Destroy(dome);
            Destroy(mat);
        }

        private IEnumerator HealPillarRoutine(Vector3 center, Color color)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(orb.GetComponent<Collider>());
            orb.name = "VFX_HealOrb";
            var mat = DangalMaterials.CreateUnlitInstance(color);
            orb.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.65f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = Mathf.Sin(u * Mathf.PI) * 0.65f;
                orb.transform.localScale = Vector3.one * Mathf.Max(0.08f, s);
                orb.transform.position = center + Vector3.up * (0.35f + u * 1.35f);
                yield return null;
            }
            Destroy(orb);
            Destroy(mat);
        }

        private IEnumerator PoisonMiasmaRoutine(Vector3 center, Color color)
        {
            for (int i = 0; i < 3; i++)
            {
                StartCoroutine(ShockwaveBurstRoutine(center + new Vector3((i - 1) * 0.35f, i * 0.18f, 0f), color, 1.45f));
                yield return new WaitForSeconds(0.08f);
            }
        }

        private IEnumerator SmokeFizzleRoutine(Vector3 center, Color color)
        {
            var puff = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            DestroyImmediate(puff.GetComponent<Collider>());
            puff.name = "VFX_SabotageSmoke";
            var mat = DangalMaterials.CreateUnlitInstance(color);
            puff.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.65f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(0.35f, 1.35f, u);
                puff.transform.localScale = Vector3.one * s;
                puff.transform.position = center + Vector3.up * (0.3f + u * 0.8f);
                yield return null;
            }
            Destroy(puff);
            Destroy(mat);
        }

        private IEnumerator ShadowSlashRoutine(Vector3 center, Color color)
        {
            var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(blade.GetComponent<Collider>());
            blade.name = "VFX_NightRaid";
            var mat = DangalMaterials.CreateUnlitInstance(color);
            blade.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.45f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                blade.transform.localScale = new Vector3(1.8f * Mathf.Sin(u * Mathf.PI), 0.12f, 0.18f);
                blade.transform.position = center + Vector3.up * 0.55f;
                blade.transform.rotation = Quaternion.Euler(0f, Mathf.Lerp(-65f, 65f, u), 18f);
                yield return null;
            }
            Destroy(blade);
            Destroy(mat);
        }
    }
}
