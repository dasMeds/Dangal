using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Displays persistent 3D planned-movement arrows (Gold/Cyan) and planned-attack arrows (Crimson/Orange).
    /// Arrows remain visible throughout planning and reveal until the unit actually executes its Move or Attack.
    /// </summary>
    public class MoveArrowVisualizer : MonoBehaviour
    {
        private readonly Dictionary<int, GameObject> _moveArrows = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> _attackArrows = new Dictionary<int, GameObject>();
        private readonly List<Material> _materials = new List<Material>();

        public void ShowMoveArrow(int unitId, Vector3 fromWorld, Vector3 toWorld, Faction owner)
        {
            RemoveMoveArrow(unitId);
            Color baseColor = owner == Faction.Player1
                ? new Color(1.0f, 0.84f, 0.18f)
                : new Color(0.28f, 0.80f, 1.0f);
            var go = BuildArrowObject($"MoveArrow_Unit_{unitId}", fromWorld, toWorld, baseColor, yHeight: 0.56f, shaftWidth: 0.16f);
            if (go != null) _moveArrows[unitId] = go;
        }

        public void ShowAttackArrow(int unitId, Vector3 fromWorld, Vector3 toWorld, Faction owner)
        {
            RemoveAttackArrow(unitId);
            Color baseColor = owner == Faction.Player1
                ? new Color(0.98f, 0.24f, 0.16f)
                : new Color(1.0f, 0.48f, 0.16f);
            var go = BuildArrowObject($"AttackArrow_Unit_{unitId}", fromWorld, toWorld, baseColor, yHeight: 0.68f, shaftWidth: 0.14f);
            if (go != null) _attackArrows[unitId] = go;
        }

        private GameObject BuildArrowObject(string arrowName, Vector3 fromWorld, Vector3 toWorld, Color baseColor, float yHeight, float shaftWidth)
        {
            Vector3 start = new Vector3(fromWorld.x, yHeight, fromWorld.z);
            Vector3 end = new Vector3(toWorld.x, yHeight, toWorld.z);
            Vector3 delta = end - start;
            float totalDist = delta.magnitude;
            if (totalDist < 0.05f) return null;

            Vector3 dir = delta / totalDist;
            Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);

            var root = new GameObject(arrowName);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.zero;

            float headLen = 0.44f;
            float shaftLen = Mathf.Max(0.15f, totalDist - headLen * 0.70f);
            var mat = DangalMaterials.CreateUnlitInstance(baseColor);
            _materials.Add(mat);

            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.name = "ArrowShaft";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.position = start + dir * (shaftLen * 0.5f);
            shaft.transform.rotation = lookRot;
            shaft.transform.localScale = new Vector3(shaftWidth, 0.06f, shaftLen);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var headTip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(headTip.GetComponent<Collider>());
            headTip.name = "ArrowHead";
            headTip.transform.SetParent(root.transform, false);
            headTip.transform.position = end - dir * (headLen * 0.40f);
            headTip.transform.rotation = lookRot * Quaternion.Euler(0f, 45f, 0f);
            headTip.transform.localScale = new Vector3(0.38f, 0.08f, 0.38f);
            headTip.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var destMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            DestroyImmediate(destMarker.GetComponent<Collider>());
            destMarker.name = "ArrowDestMarker";
            destMarker.transform.SetParent(root.transform, false);
            destMarker.transform.position = new Vector3(toWorld.x, yHeight - 0.14f, toWorld.z);
            destMarker.transform.localScale = new Vector3(0.52f, 0.03f, 0.52f);
            destMarker.GetComponent<MeshRenderer>().sharedMaterial = mat;

            return root;
        }

        public void RemoveMoveArrow(int unitId)
        {
            if (_moveArrows.TryGetValue(unitId, out var go))
            {
                if (go != null) Destroy(go);
                _moveArrows.Remove(unitId);
            }
        }

        public void RemoveAttackArrow(int unitId)
        {
            if (_attackArrows.TryGetValue(unitId, out var go))
            {
                if (go != null) Destroy(go);
                _attackArrows.Remove(unitId);
            }
        }

        public void ClearAllArrows()
        {
            foreach (var kvp in _moveArrows) if (kvp.Value != null) Destroy(kvp.Value);
            foreach (var kvp in _attackArrows) if (kvp.Value != null) Destroy(kvp.Value);
            _moveArrows.Clear();
            _attackArrows.Clear();
            foreach (var m in _materials) if (m != null) Destroy(m);
            _materials.Clear();
        }

        private void Update()
        {
            if (_moveArrows.Count == 0 && _attackArrows.Count == 0) return;
            float bob = Mathf.Sin(Time.time * 3.5f) * 0.05f;
            foreach (var kvp in _moveArrows)
            {
                if (kvp.Value != null)
                {
                    var p = kvp.Value.transform.localPosition;
                    p.y = bob;
                    kvp.Value.transform.localPosition = p;
                }
            }
            foreach (var kvp in _attackArrows)
            {
                if (kvp.Value != null)
                {
                    var p = kvp.Value.transform.localPosition;
                    p.y = -bob;
                    kvp.Value.transform.localPosition = p;
                }
            }
        }
    }
}
