using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Displays persistent 3D planned-movement arrows from a unit's current hex to its queued destination.
    /// Arrows remain visible throughout planning and reveal until the unit actually executes its move.
    /// </summary>
    public class MoveArrowVisualizer : MonoBehaviour
    {
        private readonly Dictionary<int, GameObject> _arrows = new Dictionary<int, GameObject>();
        private readonly List<Material> _materials = new List<Material>();

        public void ShowMoveArrow(int unitId, Vector3 fromWorld, Vector3 toWorld, Faction owner)
        {
            RemoveMoveArrow(unitId);

            Vector3 start = fromWorld + Vector3.up * 0.42f;
            Vector3 end = toWorld + Vector3.up * 0.42f;
            Vector3 delta = end - start;
            float totalDist = delta.magnitude;
            if (totalDist < 0.05f) return;

            Vector3 dir = delta / totalDist;
            Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);

            Color baseColor = owner == Faction.Player1
                ? new Color(1.0f, 0.82f, 0.22f, 0.95f)
                : new Color(0.38f, 0.78f, 1.0f, 0.95f);

            var root = new GameObject($"MoveArrow_Unit_{unitId}");
            root.transform.SetParent(transform, false);
            root.transform.position = start;

            // Shaft
            float headLen = 0.46f;
            float shaftLen = Mathf.Max(0.15f, totalDist - headLen * 0.75f);
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.name = "ArrowShaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.position = start + dir * (shaftLen * 0.5f);
            shaft.transform.rotation = lookRot;
            shaft.transform.localScale = new Vector3(0.16f, 0.06f, shaftLen);
            var mat = DangalMaterials.CreateUnlitInstance(baseColor);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = mat;
            _materials.Add(mat);

            // Arrowhead (3-piece chevron / diamond tip)
            var headTip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(headTip.GetComponent<Collider>());
            headTip.name = "ArrowHead";
            headTip.transform.SetParent(root.transform, false);
            headTip.transform.position = end - dir * (headLen * 0.42f);
            headTip.transform.rotation = lookRot * Quaternion.Euler(0f, 45f, 0f);
            headTip.transform.localScale = new Vector3(0.36f, 0.08f, 0.36f);
            headTip.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Destination ring pulse
            var destMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(destMarker.GetComponent<Collider>());
            destMarker.name = "ArrowDestRing";
            destMarker.transform.SetParent(root.transform, false);
            destMarker.transform.position = toWorld + Vector3.up * 0.26f;
            destMarker.transform.localScale = new Vector3(0.55f, 0.03f, 0.55f);
            var ringMat = DangalMaterials.CreateUnlitInstance(new Color(baseColor.r, baseColor.g, baseColor.b, 0.55f));
            destMarker.GetComponent<MeshRenderer>().sharedMaterial = ringMat;
            _materials.Add(ringMat);

            _arrows[unitId] = root;
        }

        public void RemoveMoveArrow(int unitId)
        {
            if (_arrows.TryGetValue(unitId, out var go))
            {
                if (go != null) Destroy(go);
                _arrows.Remove(unitId);
            }
        }

        public void ClearAllArrows()
        {
            foreach (var kvp in _arrows)
            {
                if (kvp.Value != null) Destroy(kvp.Value);
            }
            _arrows.Clear();
            foreach (var m in _materials)
            {
                if (m != null) Destroy(m);
            }
            _materials.Clear();
        }

        private void Update()
        {
            if (_arrows.Count == 0) return;
            float bob = Mathf.Sin(Time.time * 4.0f) * 0.06f;
            foreach (var kvp in _arrows)
            {
                if (kvp.Value != null)
                {
                    var pos = kvp.Value.transform.localPosition;
                    pos.y = bob;
                    kvp.Value.transform.localPosition = pos;
                }
            }
        }
    }
}
