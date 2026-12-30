using System;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>One square metre of the property. L is the storey: 0 ground and outdoors, 1 upstairs, 2 below ground.</summary>
    [Serializable]
    public struct Cell : IEquatable<Cell>
    {
        public int X, Z, L;
        public Cell(int x, int z, int l = 0) { X = x; Z = z; L = l; }
        public bool Equals(Cell o) => X == o.X && Z == o.Z && L == o.L;
        public override bool Equals(object o) => o is Cell c && Equals(c);
        public override int GetHashCode() => (X * 73856093) ^ (Z * 19349663) ^ (L * 83492791);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);
        public Cell Step(int dx, int dz) => new(X + dx, Z + dz, L);
        public float Flat(Cell o) => Mathf.Sqrt((X - o.X) * (X - o.X) + (Z - o.Z) * (Z - o.Z));
        /// <summary>Distance for sound and instruments: a storey counts as four metres.</summary>
        public float Dist(Cell o) => Flat(o) + 4 * Mathf.Abs((L == 2 ? -1 : L) - (o.L == 2 ? -1 : o.L));
        public override string ToString() => $"({X},{Z},{L})";
    }

    public enum EdgeKind : byte { Open, Wall, Door, Window, ClimbWindow, Fence, Rail, Cliff }
    public enum Light3 { Dark, Dim, Lit }
}
