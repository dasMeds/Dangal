using System.Collections.Generic;
using UnityEngine;

namespace Dangal.Grid
{
    /// <summary>
    /// Generates clean 3D hexagonal prism meshes with flat top, beveled rim, and extruded skirt.
    /// </summary>
    public static class HexMeshGenerator
    {
        public static Mesh CreateHexPrismMesh(float outerRadius, float height, float bevelInset = 0.04f)
        {
            Mesh mesh = new Mesh { name = $"HexPrism_{height:F2}" };

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            float topY = height;
            float bevelY = Mathf.Max(0.02f, height - 0.04f);
            float bottomY = -0.35f;
            float innerR = outerRadius * (1f - bevelInset);

            // 1. Top Cap (center + 6 corners)
            int topCenterIdx = vertices.Count;
            vertices.Add(new Vector3(0f, topY, 0f));
            normals.Add(Vector3.up);
            uvs.Add(new Vector2(0.5f, 0.5f));

            for (int i = 0; i < 6; i++)
            {
                Vector3 corner = GetCorner(i, innerR, topY);
                vertices.Add(corner);
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f + corner.x / (outerRadius * 2f), 0.5f + corner.z / (outerRadius * 2f)));
            }

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                triangles.Add(topCenterIdx);
                triangles.Add(topCenterIdx + 1 + next);
                triangles.Add(topCenterIdx + 1 + i);
            }

            // 2. Bevel Rim & Sides
            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;

                Vector3 t0 = GetCorner(i, innerR, topY);
                Vector3 t1 = GetCorner(next, innerR, topY);
                Vector3 b0 = GetCorner(i, outerRadius, bevelY);
                Vector3 b1 = GetCorner(next, outerRadius, bevelY);

                AddQuad(vertices, normals, uvs, triangles, t0, t1, b1, b0);

                Vector3 s0 = GetCorner(i, outerRadius, bevelY);
                Vector3 s1 = GetCorner(next, outerRadius, bevelY);
                Vector3 sb0 = GetCorner(i, outerRadius, bottomY);
                Vector3 sb1 = GetCorner(next, outerRadius, bottomY);

                AddQuad(vertices, normals, uvs, triangles, s0, s1, sb1, sb0);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh CreateHexRingMesh(float innerRadius, float outerRadius, float yOffset = 0.02f)
        {
            Mesh mesh = new Mesh { name = "HexRing" };
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();

            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                Vector3 i0 = GetCorner(i, innerRadius, yOffset);
                Vector3 i1 = GetCorner(next, innerRadius, yOffset);
                Vector3 o0 = GetCorner(i, outerRadius, yOffset);
                Vector3 o1 = GetCorner(next, outerRadius, yOffset);

                int baseIdx = vertices.Count;
                vertices.Add(i0);
                vertices.Add(i1);
                vertices.Add(o1);
                vertices.Add(o0);
                for (int k = 0; k < 4; k++) normals.Add(Vector3.up);

                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 1);
                triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx);
                triangles.Add(baseIdx + 2);
                triangles.Add(baseIdx + 3);
            }

            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Vector3 GetCorner(int i, float radius, float y)
        {
            float angleDeg = 60f * i - 30f; // Pointy-top
            float angleRad = Mathf.Deg2Rad * angleDeg;
            return new Vector3(radius * Mathf.Cos(angleRad), y, radius * Mathf.Sin(angleRad));
        }

        private static void AddQuad(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 v0, Vector3 v1, Vector3 v2, Vector3 v3)
        {
            int idx = verts.Count;
            verts.Add(v0);
            verts.Add(v1);
            verts.Add(v2);
            verts.Add(v3);

            Vector3 n = Vector3.Cross(v1 - v0, v3 - v0).normalized;
            // Ensure outward normal points away from center/upward
            if (n.y < 0f && Vector3.Dot(n, (v0 + v1) * 0.5f) < 0f)
                n = -n;

            norms.Add(n);
            norms.Add(n);
            norms.Add(n);
            norms.Add(n);

            uvs.Add(new Vector2(0, 1));
            uvs.Add(new Vector2(1, 1));
            uvs.Add(new Vector2(1, 0));
            uvs.Add(new Vector2(0, 0));

            tris.Add(idx);
            tris.Add(idx + 1);
            tris.Add(idx + 2);
            tris.Add(idx);
            tris.Add(idx + 2);
            tris.Add(idx + 3);
        }

        /// <summary>
        /// Flat hexagonal water cap mesh (matches hex edges seamlessly instead of a circular cylinder).
        /// </summary>
        public static Mesh CreateHexWaterCapMesh(float outerRadius)
        {
            Mesh mesh = new Mesh { name = "HexWaterCap" };
            var vertices = new List<Vector3> { Vector3.zero };
            var normals = new List<Vector3> { Vector3.up };
            var uvs = new List<Vector2> { new Vector2(0.5f, 0.5f) };
            var triangles = new List<int>();

            for (int i = 0; i < 6; i++)
            {
                Vector3 c = GetCorner(i, outerRadius, 0f);
                vertices.Add(c);
                normals.Add(Vector3.up);
                uvs.Add(new Vector2(0.5f + c.x / (outerRadius * 2f), 0.5f + c.z / (outerRadius * 2f)));
            }
            for (int i = 0; i < 6; i++)
            {
                int next = (i + 1) % 6;
                triangles.Add(0);
                triangles.Add(1 + next);
                triangles.Add(1 + i);
            }
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Pitched Filipino gable/hip roof mesh for Bahay Kubo and Bahay na Bato buildings.
        /// </summary>
        public static Mesh CreatePitchedRoofMesh(float width, float height, float depth)
        {
            Mesh mesh = new Mesh { name = "PitchedRoof" };
            float hw = width * 0.5f;
            float hd = depth * 0.5f;
            float ridgeHalf = width * 0.34f; // Hip-gable Filipino nipa roof profile

            Vector3 fl = new Vector3(-hw, 0f, -hd);
            Vector3 fr = new Vector3(hw, 0f, -hd);
            Vector3 br = new Vector3(hw, 0f, hd);
            Vector3 bl = new Vector3(-hw, 0f, hd);
            Vector3 rl = new Vector3(-ridgeHalf, height, 0f);
            Vector3 rr = new Vector3(ridgeHalf, height, 0f);

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddTri(Vector3 a, Vector3 b, Vector3 c)
            {
                int idx = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c);
                Vector3 n = Vector3.Cross(b - a, c - a).normalized;
                norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(0.5f, 1));
                tris.Add(idx); tris.Add(idx + 1); tris.Add(idx + 2);
            }

            // Front slope (fl -> fr -> rr -> rl)
            AddTri(fl, rl, fr);
            AddTri(fr, rl, rr);
            // Back slope (br -> bl -> rl -> rr)
            AddTri(br, rr, bl);
            AddTri(bl, rr, rl);
            // Left hip
            AddTri(bl, rl, fl);
            // Right hip
            AddTri(fr, rr, br);

            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
