using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Architects.Game
{
    /// <summary>A block of voxels painted in metres, turned into one merged mesh. Part of the voxel comparison only.</summary>
    public sealed class VoxelGrid
    {
        public readonly float S; readonly int nx, ny, nz; readonly byte[] v; readonly Vector3 o; readonly List<(Color c, float smooth, float glow)> palette = new() { default };
        public VoxelGrid(Vector3 min, Vector3 max, float size) { S = size; o = min; nx = Mathf.CeilToInt((max.x - min.x) / size); ny = Mathf.CeilToInt((max.y - min.y) / size); nz = Mathf.CeilToInt((max.z - min.z) / size); v = new byte[nx * ny * nz]; }
        public byte Ink(float r, float g, float b, float smooth = .1f, float glow = 0) { palette.Add((new Color(r, g, b), smooth, glow)); return (byte)(palette.Count - 1); }
        int I(float a, float min) => Mathf.RoundToInt((a - min) / S);
        /// <summary>Fills a box. The painter gets voxel indices counted from the box corner and may return 0 for a gap, or 255 to leave what was there.</summary>
        public void Box(float x0, float y0, float z0, float x1, float y1, float z1, Func<int, int, int, int> paint)
        {
            int ax = I(x0, o.x), ay = I(y0, o.y), az = I(z0, o.z), bx = Mathf.Max(ax + 1, I(x1, o.x)), by = Mathf.Max(ay + 1, I(y1, o.y)), bz = Mathf.Max(az + 1, I(z1, o.z));
            for (int z = Mathf.Max(0, az); z < Mathf.Min(nz, bz); z++) for (int y = Mathf.Max(0, ay); y < Mathf.Min(ny, by); y++) for (int x = Mathf.Max(0, ax); x < Mathf.Min(nx, bx); x++) { int c = paint(x - ax, y - ay, z - az); if (c != 255) v[(z * ny + y) * nx + x] = (byte)c; }
        }
        public void Box(float x0, float y0, float z0, float x1, float y1, float z1, byte c) => Box(x0, y0, z0, x1, y1, z1, (_, _, _) => c);
        byte At(int x, int y, int z) => x < 0 || y < 0 || z < 0 || x >= nx || y >= ny || z >= nz ? (byte)0 : v[(z * ny + y) * nx + x];

        /// <summary>Greedy meshing: neighbouring faces of one colour become one rectangle.</summary>
        public Mesh Build()
        {
            var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color>(); var m = new List<Vector2>(); var t = new List<int>(); int[] dim = { nx, ny, nz }, q = new int[3];
            for (int d = 0; d < 3; d++)
            {
                int u = (d + 1) % 3, w = (d + 2) % 3, du = dim[u], dw = dim[w]; var mask = new byte[du * dw];
                for (int side = -1; side <= 1; side += 2) for (int s = 0; s < dim[d]; s++)
                {
                    bool any = false;
                    for (int j = 0; j < dw; j++) for (int i = 0; i < du; i++)
                    {
                        q[d] = s; q[u] = i; q[w] = j; byte here = At(q[0], q[1], q[2]);
                        if (here != 0) { q[d] = s + side; if (At(q[0], q[1], q[2]) != 0 || d == 1 && side < 0 && s == 0) here = 0; }
                        mask[j * du + i] = here; any |= here != 0;
                    }
                    if (!any) continue;
                    for (int j = 0; j < dw; j++) for (int i = 0; i < du;)
                    {
                        byte k = mask[j * du + i]; if (k == 0) { i++; continue; } int a = 1; while (i + a < du && mask[j * du + i + a] == k) a++; int b = 1;
                        for (; j + b < dw; b++) { bool same = true; for (int x = 0; x < a; x++) if (mask[(j + b) * du + i + x] != k) { same = false; break; } if (!same) break; }
                        for (int y = 0; y < b; y++) Array.Clear(mask, (j + y) * du + i, a);
                        Vector3 P(int i0, int j0) { var r = Vector3.zero; r[d] = s + (side > 0 ? 1 : 0); r[u] = i0; r[w] = j0; return o + r * S; }
                        int e = p.Count; p.Add(P(i, j)); p.Add(P(i + a, j)); p.Add(P(i + a, j + b)); p.Add(P(i, j + b)); var nn = Vector3.zero; nn[d] = side; var (col, smooth, glow) = palette[k]; for (int x = 0; x < 4; x++) { n.Add(nn); c.Add(col); m.Add(new Vector2(smooth, glow)); }
                        if (side > 0) { t.Add(e); t.Add(e + 1); t.Add(e + 2); t.Add(e); t.Add(e + 2); t.Add(e + 3); } else { t.Add(e); t.Add(e + 2); t.Add(e + 1); t.Add(e); t.Add(e + 3); t.Add(e + 2); } i += a;
                    }
                }
            }
            var mesh = new Mesh { name = "Voxels", indexFormat = IndexFormat.UInt32 }; mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetUVs(0, m); mesh.SetTriangles(t, 0); mesh.RecalculateBounds(); return mesh;
        }
    }
}
