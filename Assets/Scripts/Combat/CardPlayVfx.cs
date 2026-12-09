using System.Collections;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Combat
{
    /// <summary>
    /// Spawns ceremonial pixel/tabletop flourishes when Diskarte or Signature cards activate
    /// (golden rallying rings, ember runes, tactical ink stamps, or wet-powder fizzle puffs).
    /// </summary>
    public class CardPlayVfx : MonoBehaviour
    {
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
            StartCoroutine(FlourishRoutine(worldPos + Vector3.up * 0.25f, c));
        }

        private IEnumerator FlourishRoutine(Vector3 center, Color color)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(ring.GetComponent<Collider>());
            ring.name = "VFX_CardInkStamp";
            ring.transform.position = center;
            var mat = DangalMaterials.CreateUnlitInstance(color);
            ring.GetComponent<MeshRenderer>().sharedMaterial = mat;

            float t = 0f;
            float dur = 0.55f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float s = Mathf.Lerp(0.35f, 2.2f, u);
                ring.transform.localScale = new Vector3(s, 0.025f, s);
                ring.transform.position = center + Vector3.up * (u * 0.22f);
                yield return null;
            }

            Destroy(ring);
            Destroy(mat);
        }
    }
}
