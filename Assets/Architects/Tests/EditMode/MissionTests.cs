using System.Collections.Generic;
using System.Linq;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    public sealed class MissionTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static MapData Data() => AssetDatabase.LoadAssetAtPath<MapData>("Assets/Architects/Settings/FarmhouseMap.asset");
        static Mission New(int seed) => new(Cfg(), Data(), seed);
        static void Put(Mission m, Hunter h, Cell c, float yaw) { h.Cell = c; h.Facing = yaw; m.RelightTorches(); }

        [Test] public void EveryRoomSlotAndNoteIsReachable()
        {
            var m = New(1); var f = m.Map.Reach(m.Hunters[0].Cell, 999); var bad = new List<string>();
            void Check(string what, Cell c) { if (!f.Cost.Keys.Any(k => { m.Hunters[0].Cell = k; return m.Near(m.Hunters[0], c); })) bad.Add($"{what} {c}"); }
            foreach (var s in Layout.KeepsakeSlots) Check(s.Where, s.Cell); foreach (var s in Layout.TraceSites) Check(s.Where, s.Cell); foreach (var n in Layout.Notes) Check(n.Title, n.Cell); foreach (var s in Layout.SigilSpots) Check("sigil", s.Cell);
            foreach (var l in Layout.Lamps) Check(l.Name, l.Switch); foreach (var h in Layout.Hides) Check(h.Name, h.Cell);
            for (int l = 0; l < 2; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { var c = new Cell(x, z, l); if (m.Map.Walkable(c) && !f.Cost.ContainsKey(c) && !m.Map.Outdoors(c)) bad.Add("sealed " + c + Layout.NameOf(c)); }
            Assert.IsEmpty(bad, string.Join("; ", bad));
        }

        [Test] public void WalkingSpendsStrideAndKeepsTheRest()
        {
            var m = New(2); var h = m.Hunters[0]; var f = m.ReachOf(h); var to = f.Cost.First(k => k.Value is > 3 and < 5 && !m.Occupied(k.Key)).Key; Assert.IsTrue(m.Move(h, to));
            Assert.AreEqual(m.Cfg.ActionPoints - 1, h.Ap); Assert.Greater(h.Stride, 1.9f); Assert.AreEqual(0, m.MoveCost(h, h.Stride));
        }

        [Test] public void ItCannotMoveWhileWatchedInLightButWearsTheLightOut()
        {
            var m = New(3); foreach (var o in m.Hunters.Skip(1)) o.TorchOn = false;
            foreach (var p in m.Map.Lamps) p.On = false; m.Map.RelightLamps();
            m.Guest.Cell = new Cell(22, 12); m.Guest.Mode = GuestMode.Roam; Put(m, m.Hunters[0], new Cell(22, 7), 0); foreach (var o in m.Hunters.Skip(1)) Put(m, o, new Cell(26 + o.Id, 4), 180);
            Assert.IsTrue(m.HeldAt(m.Guest.Cell)); m.EndTurn(); Assert.AreEqual(new Cell(22, 12), m.Guest.Cell); Assert.IsTrue(m.Hunters[0].Torch);
            m.EndTurn(); Assert.IsFalse(m.Hunters[0].Torch, "the second turn of holding should cost the light");
        }

        [Test] public void WardStopsItFromTouchingAnyoneInside()
        {
            var m = New(4); foreach (var o in m.Hunters) { o.TorchOn = false; Put(m, o, new Cell(26 + o.Id, 4), 180); } foreach (var p in m.Map.Lamps) p.On = false; m.Map.RelightLamps();
            var h = m.Hunters[1]; Put(m, h, new Cell(22, 11), 180); m.Options(h).First(i => i.Key == "ward").Do(); m.Guest.Cell = new Cell(22, 15); m.Guest.Cell = new Cell(25, 12); m.Guest.Mode = GuestMode.Hunt; m.Guest.HuntTurns = 1; m.Guest.Beliefs[1] = (h.Cell, 1);
            m.EndTurn(); Assert.AreEqual(m.Cfg.Health, h.Hp); Assert.AreEqual(m.Cfg.WardStrength - 1, m.Wards[0].Strength);
        }

        [Test] public void TheRefusalNeedsTheRightObjectTheRightElementAndItsPresence()
        {
            var m = New(5); var h = m.Hunters[0]; Put(m, h, new Cell(24, 12), 0); foreach (var p in m.Map.Lamps) p.On = false; m.Map.RelightLamps();
            void Do(string key) { h.Ap = 3; var o = m.Options(h).First(i => i.Key == key); Assert.IsTrue(o.Ok, $"{key}: {o.Why}"); o.Do(); }
            Do("circle"); h.Held = m.Anchor; m.Anchor.Holder = h; Do("seat"); int e = (int)m.Refuses; Do("verse:" + e);
            m.Circle.LastTurn = -1; Do("verse"); m.Circle.LastTurn = -1; Do("verse"); m.Circle.LastTurn = -1; m.Guest.Cell = new Cell(5, 38); h.Ap = 3; Assert.IsFalse(m.Options(h).First(i => i.Key == "verse").Ok);
            m.Guest.Cell = new Cell(24, 17 - 5); m.Guest.Cell = new Cell(27, 12); Do("verse"); Assert.AreEqual(Outcome.Banished, m.Outcome);
        }

        [Test] public void SameSeedSameNight()
        {
            string Run() { var m = New(77); new Bot(m).Play(12); return m.Anchor.Name + m.Refuses + m.Guest.Cell + string.Join(",", m.Hunters.Select(h => h.Cell + "" + h.Hp)) + m.Disturbance; }
            Assert.AreEqual(Run(), Run());
        }

        [Test] public void SixtyNightsPlayToAnEndWithMixedResults()
        {
            var r = new List<(Outcome o, int turns, int lost, int hurt, float peak)>();
            for (int s = 100; s < 160; s++) { var m = New(s); float peak = 0; var b = new Bot(m); b.Play(60); peak = m.Disturbance; r.Add((m.Outcome, m.Turn, m.Hunters.Count(h => h.State == Condition.Lost), m.Hunters.Count(h => h.Hp < 3), peak)); }
            Debug.Log("NIGHTS " + string.Join(" ", r.GroupBy(x => x.o).Select(g => $"{g.Key}:{g.Count()}")) + $" turns {r.Average(x => x.turns):0.0} lost {r.Average(x => x.lost):0.0} hurt {r.Average(x => x.hurt):0.0} | " + string.Join(" ", r.Take(24).Select(x => $"{x.o.ToString()[0]}{x.turns}/{x.lost}")));
            Assert.Greater(r.Count(x => x.o == Outcome.Banished), 12); Assert.Less(r.Count(x => x.o == Outcome.None), 12);
        }
    }
}
