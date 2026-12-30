using System;
using Architects.Tactics;
using Architects.World;
using UnityEngine;

namespace Architects.Game
{
    /// <summary>
    /// How sound gets from anywhere on the property to the listener: the easiest way through the grid, along rooms and open doors for nothing, through windows, shut doors,
    /// walls and floors at a loss. Whatever is round a corner is heard from the opening it comes through. Worked out again only when the listener changes cell or a door moves,
    /// into arrays made once.
    /// </summary>
    public sealed class SoundPaths
    {
        const int W = Layout.W, H = Layout.H, N = W * H * Layout.Levels, Far = int.MaxValue; const int Window = 45, ShutDoor = 50, Wall = 110, Floor = 90;
        readonly int[] total = new int[N], length = new int[N], loss = new int[N], via = new int[N], heap = new int[N * 6], key = new int[N * 6]; readonly bool[] done = new bool[N]; int count, doors = -1; Cell ear; TacticalMap map;
        static readonly (int x, int z)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        static int At(Cell c) => (c.L * H + c.Z) * W + c.X;
        static Cell Of(int i) => new(i % W, i / W % H, i / (W * H));
        /// <summary>True when something had to be worked out again.</summary>
        public bool Update(TacticalMap m, Cell listener)
        {
            int open = 17; foreach (var d in m.Doors) open = open * 3 + (d.Open ? 1 : 0); if (m == map && listener == ear && open == doors) return false; map = m; ear = listener; doors = open; Solve(); return true;
        }
        /// <summary>What is in the way in decimetres of air it is worth (0 is nothing), how far the sound has travelled in metres, and the opening it comes through, if it is out of sight.</summary>
        public (float loss, float metres, Cell? through) From(Cell c) { int i = At(c); return total[i] == Far ? (Wall * 2, 40, null) : (loss[i], length[i] * .1f, via[i] < 0 ? null : Of(via[i])); }

        void Solve()
        {
            Array.Fill(total, Far); Array.Clear(done, 0, N); count = 0; int s = At(ear); total[s] = length[s] = loss[s] = 0; via[s] = -1; Push(s, 0);
            while (count > 0)
            {
                int i = Pop(); if (done[i]) continue; done[i] = true; var c = Of(i);
                foreach (var (dx, dz) in Sides) { var n = c.Step(dx, dz); if (TacticalMap.In(n)) Try(i, c, n, 10, Between(c, n, dx, dz)); }
                if (Layout.Link(c) is { } way) Try(i, c, way, 30, 0);
                char a = map.RoomOf(c); if (a == ' ') continue; if (c.L == 0) { Through(i, c, a, 1); Through(i, c, a, Layout.Below); } else Through(i, c, a, 0);
            }
        }
        void Through(int i, Cell c, char a, int l) { var other = new Cell(c.X, c.Z, l); char b = map.RoomOf(other); if (b != ' ') Try(i, c, other, 30, l != Layout.Below && c.L != Layout.Below && a is 's' or 'v' && b is 's' or 'v' ? 0 : Floor); }
        int Between(Cell c, Cell n, int dx, int dz) => map.Edge(c, dx, dz) switch { EdgeKind.Wall => Wall, EdgeKind.Window or EdgeKind.ClimbWindow => Window, EdgeKind.Door => map.DoorBetween(c, n) is { Open: false } ? ShutDoor : 0, _ => 0 };
        void Try(int i, Cell c, Cell n, int far, int lost)
        {
            int j = At(n), t = total[i] + far + lost; if (done[j] || t >= total[j]) return; total[j] = t; length[j] = length[i] + far; loss[j] = loss[i] + lost; via[j] = via[i] >= 0 ? via[i] : map.Sight(ear, n) ? -1 : i; Push(j, t);
        }
        void Push(int i, int k) { if (count >= heap.Length) return; int at = count++; while (at > 0) { int up = (at - 1) / 2; if (key[up] <= k) break; heap[at] = heap[up]; key[at] = key[up]; at = up; } heap[at] = i; key[at] = k; }
        int Pop()
        {
            int top = heap[0]; count--; if (count == 0) return top; int i = heap[count], k = key[count], at = 0;
            while (true) { int n = at * 2 + 1; if (n >= count) break; if (n + 1 < count && key[n + 1] < key[n]) n++; if (key[n] >= k) break; heap[at] = heap[n]; key[at] = key[n]; at = n; } heap[at] = i; key[at] = k; return top;
        }
    }
}
