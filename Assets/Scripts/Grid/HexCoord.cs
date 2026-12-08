using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dangal.Grid
{
    /// <summary>
    /// Axial hex coordinate (q, r) with cube conversion (s = -q - r).
    /// Uses pointy-top hex orientation.
    /// </summary>
    [Serializable]
    public struct HexCoord : IEquatable<HexCoord>
    {
        public int q;
        public int r;

        public int s => -q - r;

        public HexCoord(int q, int r)
        {
            this.q = q;
            this.r = r;
        }

        public static readonly HexCoord[] Directions = new HexCoord[]
        {
            new HexCoord(1, 0),
            new HexCoord(1, -1),
            new HexCoord(0, -1),
            new HexCoord(-1, 0),
            new HexCoord(-1, 1),
            new HexCoord(0, 1)
        };

        public static HexCoord operator +(HexCoord a, HexCoord b) => new HexCoord(a.q + b.q, a.r + b.r);
        public static HexCoord operator -(HexCoord a, HexCoord b) => new HexCoord(a.q - b.q, a.r - b.r);
        public static bool operator ==(HexCoord a, HexCoord b) => a.q == b.q && a.r == b.r;
        public static bool operator !=(HexCoord a, HexCoord b) => !(a == b);

        public bool Equals(HexCoord other) => q == other.q && r == other.r;
        public override bool Equals(object obj) => obj is HexCoord other && Equals(other);
        public override int GetHashCode() => (q * 397) ^ r;
        public override string ToString() => $"({q}, {r})";

        public static HexCoord FromOffset(int col, int row)
        {
            int q = col - ((row - (row & 1)) >> 1);
            return new HexCoord(q, row);
        }

        public static HexCoord FromOffsetCoord(Dangal.Simulation.HexOffsetCoord offset)
        {
            return FromOffset(offset.Col, offset.Row);
        }

        public Dangal.Simulation.HexOffsetCoord ToOffsetCoord()
        {
            int col = q + ((r - (r & 1)) >> 1);
            return new Dangal.Simulation.HexOffsetCoord(col, r);
        }

        public int DistanceTo(HexCoord other)
        {
            int dq = Mathf.Abs(q - other.q);
            int dr = Mathf.Abs(r - other.r);
            int ds = Mathf.Abs(s - other.s);
            return (dq + dr + ds) / 2;
        }

        public HexCoord GetNeighbor(int dirIndex)
        {
            int idx = ((dirIndex % 6) + 6) % 6;
            return this + Directions[idx];
        }

        public List<HexCoord> GetNeighbors()
        {
            var list = new List<HexCoord>(6);
            for (int i = 0; i < 6; i++)
                list.Add(this + Directions[i]);
            return list;
        }

        /// <summary>
        /// Converts axial hex coordinates to 3D world position (pointy-top hexes on XZ plane).
        /// </summary>
        public Vector3 ToWorldPosition(float outerRadius, float elevationY = 0f)
        {
            float x = outerRadius * Mathf.Sqrt(3f) * (q + r * 0.5f);
            float z = outerRadius * 1.5f * r;
            return new Vector3(x, elevationY, z);
        }

        /// <summary>
        /// Converts a 3D world position on XZ plane to the nearest rounded HexCoord.
        /// </summary>
        public static HexCoord FromWorldPosition(Vector3 worldPos, float outerRadius)
        {
            float fq = (Mathf.Sqrt(3f) / 3f * worldPos.x - 1f / 3f * worldPos.z) / outerRadius;
            float fr = (2f / 3f * worldPos.z) / outerRadius;
            return Round(fq, fr);
        }

        public static HexCoord Round(float fq, float fr)
        {
            float fs = -fq - fr;
            int rq = Mathf.RoundToInt(fq);
            int rr = Mathf.RoundToInt(fr);
            int rs = Mathf.RoundToInt(fs);

            float qDiff = Mathf.Abs(rq - fq);
            float rDiff = Mathf.Abs(rr - fr);
            float sDiff = Mathf.Abs(rs - fs);

            if (qDiff > rDiff && qDiff > sDiff)
                rq = -rr - rs;
            else if (rDiff > sDiff)
                rr = -rq - rs;

            return new HexCoord(rq, rr);
        }

        public static List<HexCoord> GenerateHexGrid(int radius)
        {
            var coords = new List<HexCoord>();
            for (int q = -radius; q <= radius; q++)
            {
                int r1 = Mathf.Max(-radius, -q - radius);
                int r2 = Mathf.Min(radius, -q + radius);
                for (int r = r1; r <= r2; r++)
                {
                    coords.Add(new HexCoord(q, r));
                }
            }
            return coords;
        }
    }
}
