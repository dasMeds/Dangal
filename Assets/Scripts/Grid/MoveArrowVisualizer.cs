using System.Collections.Generic;
using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Displays HOI4-style tapered tactical order arrows with dark outline backing,
    /// animated marching chevrons, and crisp triangular arrowheads.
    /// </summary>
    public class MoveArrowVisualizer : MonoBehaviour
    {
        private struct ArrowAnim
        {
            public GameObject Root;
            public List<Transform> Chevrons;
            public Vector3 Start;
            public Vector3 Dir;
            public float ShaftLen;
        }

        private readonly Dictionary<int, ArrowAnim> _moveArrows = new Dictionary<int, ArrowAnim>();
        private readonly Dictionary<int, ArrowAnim> _attackArrows = new Dictionary<int, ArrowAnim>();
        private readonly List<Material> _materials = new List<Material>();
        private Mesh _triangleMesh;

        public void ShowMoveArrow(int unitId, Vector3 fromWorld, Vector3 toWorld, Faction owner)
        {
            RemoveMoveArrow(unitId);
            Color baseColor = owner == Faction.Player1
                ? new Color(1.0f, 0.84f, 0.22f)
                : new Color(0.28f, 0.82f, 1.0f);
            var anim = BuildHoi4Arrow($"MoveArrow_Unit_{unitId}", fromWorld, toWorld, baseColor, yHeight: 0.72f, shaftWidth: 0.14f);
            if (anim.Root != null) _moveArrows[unitId] = anim;
        }

        public void ShowAttackArrow(int unitId, Vector3 fromWorld, Vector3 toWorld, Faction owner)
        {
            RemoveAttackArrow(unitId);
            Color baseColor = owner == Faction.Player1
                ? new Color(0.96f, 0.22f, 0.18f)
                : new Color(1.0f, 0.50f, 0.16f);
            var anim = BuildHoi4Arrow($"AttackArrow_Unit_{unitId}", fromWorld, toWorld, baseColor, yHeight: 0.82f, shaftWidth: 0.12f);
            if (anim.Root != null) _attackArrows[unitId] = anim;
        }

        private ArrowAnim BuildHoi4Arrow(string arrowName, Vector3 fromWorld, Vector3 toWorld, Color baseColor, float yHeight, float shaftWidth)
        {
            Vector3 start = new Vector3(fromWorld.x, yHeight, fromWorld.z);
            Vector3 end = new Vector3(toWorld.x, yHeight, toWorld.z);
            Vector3 delta = end - start;
            float totalDist = delta.magnitude;
            if (totalDist < 0.08f) return default;

            Vector3 dir = delta / totalDist;
            Quaternion lookRot = Quaternion.LookRotation(dir, Vector3.up);

            var root = new GameObject(arrowName);
            root.transform.SetParent(transform, false);

            float headLen = 0.42f;
            float shaftLen = Mathf.Max(0.18f, totalDist - headLen * 0.75f);

            var outlineMat = DangalMaterials.CreateUnlitInstance(new Color(0.08f, 0.07f, 0.06f, 0.88f));
            var mainMat = DangalMaterials.CreateUnlitInstance(baseColor);
            var chevMat = DangalMaterials.CreateUnlitInstance(Color.Lerp(baseColor, Color.white, 0.45f));
            _materials.Add(outlineMat);
            _materials.Add(mainMat);
            _materials.Add(chevMat);

            // Dark outline backing ribbon (gives crisp HOI4-like contrast over any terrain)
            var outline = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(outline.GetComponent<Collider>());
            outline.name = "RibbonOutline";
            outline.transform.SetParent(root.transform, false);
            outline.transform.position = start + dir * (shaftLen * 0.5f) - Vector3.up * 0.015f;
            outline.transform.rotation = lookRot;
            outline.transform.localScale = new Vector3(shaftWidth + 0.06f, 0.02f, shaftLen);
            outline.GetComponent<MeshRenderer>().sharedMaterial = outlineMat;

            // Main colored ribbon
            var shaft = GameObject.CreatePrimitive(PrimitiveType.Cube);
            DestroyImmediate(shaft.GetComponent<Collider>());
            shaft.name = "RibbonBody";
            shaft.transform.SetParent(root.transform, false);
            shaft.transform.position = start + dir * (shaftLen * 0.5f);
            shaft.transform.rotation = lookRot;
            shaft.transform.localScale = new Vector3(shaftWidth, 0.025f, shaftLen);
            shaft.GetComponent<MeshRenderer>().sharedMaterial = mainMat;

            // Sharp triangular arrowhead (pointing along +Z)
            EnsureTriangleMesh();
            var headOutline = new GameObject("ArrowHeadOutline");
            headOutline.transform.SetParent(root.transform, false);
            headOutline.transform.position = end - dir * (headLen * 0.45f) - Vector3.up * 0.015f;
            headOutline.transform.rotation = lookRot;
            headOutline.transform.localScale = new Vector3(0.46f, 1f, headLen + 0.08f);
            headOutline.AddComponent<MeshFilter>().sharedMesh = _triangleMesh;
            headOutline.AddComponent<MeshRenderer>().sharedMaterial = outlineMat;

            var head = new GameObject("ArrowHead");
            head.transform.SetParent(root.transform, false);
            head.transform.position = end - dir * (headLen * 0.45f);
            head.transform.rotation = lookRot;
            head.transform.localScale = new Vector3(0.36f, 1f, headLen);
            head.AddComponent<MeshFilter>().sharedMesh = _triangleMesh;
            head.AddComponent<MeshRenderer>().sharedMaterial = mainMat;

            // Marching chevrons along the ribbon
            int chevCount = Mathf.Clamp(Mathf.FloorToInt(shaftLen / 0.34f), 2, 8);
            var chevrons = new List<Transform>(chevCount);
            for (int i = 0; i < chevCount; i++)
            {
                var chev = new GameObject($"Chevron_{i}");
                chev.transform.SetParent(root.transform, false);
                chev.transform.rotation = lookRot;
                chev.transform.localScale = new Vector3(shaftWidth * 0.85f, 1f, 0.14f);
                chev.AddComponent<MeshFilter>().sharedMesh = _triangleMesh;
                chev.AddComponent<MeshRenderer>().sharedMaterial = chevMat;
                chevrons.Add(chev.transform);
            }

            return new ArrowAnim
            {
                Root = root,
                Chevrons = chevrons,
                Start = start + Vector3.up * 0.02f,
                Dir = dir,
                ShaftLen = shaftLen
            };
        }

        private void EnsureTriangleMesh()
        {
            if (_triangleMesh != null) return;
            _triangleMesh = new Mesh { name = "Hoi4ArrowTriangle" };
            _triangleMesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3( 0.5f, 0f, -0.5f),
                new Vector3( 0.0f, 0f,  0.5f)
            };
            _triangleMesh.triangles = new[] { 0, 2, 1 };
            _triangleMesh.RecalculateNormals();
        }

        public void RemoveMoveArrow(int unitId)
        {
            if (_moveArrows.TryGetValue(unitId, out var anim))
            {
                if (anim.Root != null) Destroy(anim.Root);
                _moveArrows.Remove(unitId);
            }
        }

        public void RemoveAttackArrow(int unitId)
        {
            if (_attackArrows.TryGetValue(unitId, out var anim))
            {
                if (anim.Root != null) Destroy(anim.Root);
                _attackArrows.Remove(unitId);
            }
        }

        public void ClearAllArrows()
        {
            foreach (var kvp in _moveArrows) if (kvp.Value.Root != null) Destroy(kvp.Value.Root);
            foreach (var kvp in _attackArrows) if (kvp.Value.Root != null) Destroy(kvp.Value.Root);
            _moveArrows.Clear();
            _attackArrows.Clear();
            foreach (var m in _materials) if (m != null) Destroy(m);
            _materials.Clear();
        }

        private void Update()
        {
            AnimateChevrons(_moveArrows);
            AnimateChevrons(_attackArrows);
        }

        private static void AnimateChevrons(Dictionary<int, ArrowAnim> dict)
        {
            if (dict.Count == 0) return;
            float scroll = Time.time * 0.65f;
            foreach (var kvp in dict)
            {
                var anim = kvp.Value;
                if (anim.Root == null || anim.Chevrons == null) continue;
                int count = anim.Chevrons.Count;
                for (int i = 0; i < count; i++)
                {
                    if (anim.Chevrons[i] == null) continue;
                    float frac = ((i / (float)count) + scroll) % 1f;
                    anim.Chevrons[i].position = anim.Start + anim.Dir * (frac * anim.ShaftLen);
                }
            }
        }
    }
}
