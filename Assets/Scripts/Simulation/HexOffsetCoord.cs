using System;
using System.Collections.Generic;

namespace Dangal.Simulation
{
    /// <summary>
    /// 14 x 13 Odd-R offset hex coordinate for DANGAL V1.1 (col 0..13, row 0..12 = 182 hexes).
    /// Pure C# struct with zero Unity dependencies.
    /// </summary>
    [Serializable]
    public struct HexOffsetCoord : IEquatable<HexOffsetCoord>
    {
        public int Col;
        public int Row;

        public HexOffsetCoord(int col, int row)
        {
            Col = col;
            Row = row;
        }

        public bool IsInBounds()
        {
            return Col >= 0 && Col < GameConstants.GridCols &&
                   Row >= 0 && Row < GameConstants.GridRows;
        }

        public int ToIndex() => Row * GameConstants.GridCols + Col;

        public static HexOffsetCoord FromIndex(int index)
        {
            return new HexOffsetCoord(index % GameConstants.GridCols, index / GameConstants.GridCols);
        }

        public HexOffsetCoord Mirrored180()
        {
            return new HexOffsetCoord(
                GameConstants.GridCols - 1 - Col,
                GameConstants.GridRows - 1 - Row);
        }

        public void ToCube(out int x, out int y, out int z)
        {
            x = Col - ((Row - (Row & 1)) >> 1);
            z = Row;
            y = -x - z;
        }

        public int DistanceTo(HexOffsetCoord other)
        {
            ToCube(out int x1, out int y1, out int z1);
            other.ToCube(out int x2, out int y2, out int z2);
            return (Math.Abs(x1 - x2) + Math.Abs(y1 - y2) + Math.Abs(z1 - z2)) / 2;
        }

        private static readonly int[,] EvenRowDirs =
        {
            { +1,  0 }, {  0, -1 }, { -1, -1 },
            { -1,  0 }, { -1, +1 }, {  0, +1 }
        };

        private static readonly int[,] OddRowDirs =
        {
            { +1,  0 }, { +1, -1 }, {  0, -1 },
            { -1,  0 }, {  0, +1 }, { +1, +1 }
        };

        public List<HexOffsetCoord> GetNeighbors()
        {
            var result = new List<HexOffsetCoord>(6);
            int[,] dirs = (Row & 1) == 0 ? EvenRowDirs : OddRowDirs;
            for (int i = 0; i < 6; i++)
            {
                var n = new HexOffsetCoord(Col + dirs[i, 0], Row + dirs[i, 1]);
                if (n.IsInBounds())
                    result.Add(n);
            }
            return result;
        }

        public void GetNeighborsNonAlloc(List<HexOffsetCoord> buffer)
        {
            buffer.Clear();
            int[,] dirs = (Row & 1) == 0 ? EvenRowDirs : OddRowDirs;
            for (int i = 0; i < 6; i++)
            {
                var n = new HexOffsetCoord(Col + dirs[i, 0], Row + dirs[i, 1]);
                if (n.IsInBounds())
                    buffer.Add(n);
            }
        }

        public bool Equals(HexOffsetCoord other) => Col == other.Col && Row == other.Row;
        public override bool Equals(object obj) => obj is HexOffsetCoord other && Equals(other);
        public override int GetHashCode() => (Row * 397) ^ Col;
        public static bool operator ==(HexOffsetCoord a, HexOffsetCoord b) => a.Equals(b);
        public static bool operator !=(HexOffsetCoord a, HexOffsetCoord b) => !a.Equals(b);
        public override string ToString() => $"({Col}, {Row})";
    }
}
