using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Architects.Tests
{
    /// <summary>M009: the shapeshifter's face, the banshee's breath, the shadow and the lamps, and campaigns from before there were any of them.</summary>
    public sealed class ThingTests
    {
        static MissionConfig Cfg() => AssetDatabase.LoadAssetAtPath<MissionConfig>("Assets/Architects/Settings/MissionConfig.asset") is { } c && c ? c : MissionConfig.Default();
        static readonly EntityKind[] Three = { EntityKind.Shapeshifter, EntityKind.Banshee, EntityKind.Shadow };
        static Mission New(EntityKind k, string site, int seed, int team = 4) => new(Cfg(), SiteTests.Data(site), Setup.Quick(Case.Make(seed, k, Sites.Get(site)), Profile.Fresh(), team));
        static Hunter Beside(Mission m, Cell at, float far = 3) { var h = m.Hunters.First(x => x.Find(m.Entity.Def.Tool) != null); foreach (var c in m.Map.Reach(at, far + 2).Cost.Keys.OrderBy(c => Mathf.Abs(c.Flat(at) - far))) if (c.L == at.L && !m.Occupied(c, h) && m.Map.Sight(c, at) && m.Map.LampLight(c) != Light3.Lit | m.Entity.Kind != EntityKind.Shadow) { h.Cell = c; break; } m.Face(h, Mathf.Atan2(at.X - h.Cell.X, at.Z - h.Cell.Z) * Mathf.Rad2Deg); return h; }
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void EveryTraceNamesItsOwnEntity([ValueSource(nameof(Three))] EntityKind k)
        {
            foreach (var s in Sites.All) for (int seed = 1; seed <= 12; seed++) { var m = New(k, s.Key, seed); foreach (var e in m.Evidence) Assert.AreNotEqual(0, e.Fits & Catalog.Bit(k), $"{s.Key} {seed}: {e.Title}"); int mask = Catalog.AllEntities; foreach (var e in m.Evidence) mask &= e.Fits; Assert.AreEqual(Catalog.Bit(k), mask, $"{s.Key} {seed}: all of it together does not settle it"); }
        }
        [Test] public void TheFaceComesOffBeforeAnythingCanBeSet()
        {
            var m = New(EntityKind.Shapeshifter, "Farmhouse", 5); m.Arrive(); var h = Beside(m, m.Entity.Cell, 1); m.Options(h).First(i => i.Key == "confront").Do(); var e = m.Entity; Assert.IsTrue(e.Hostile && e.Masked); Beside(m, e.Cell); h.Ap = 3;
            var use = m.Options(h).First(i => i.Key.StartsWith("use:") && i.Gear?.Kind == ItemKind.FormStabiliser); Assert.IsFalse(use.Ok); StringAssert.Contains("face", use.Why); m.Drain(); typeof(Mission).GetMethod("Unmask", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(m, new object[] { h }); Assert.IsFalse(e.Masked); Assert.IsTrue(m.Drain().Any(x => x.Type == Ev.Mask && x.Id == 0), "the team is shown what it is");
        }
        [Test] public void TheBansheeBreathesCriesAndIsSpent()
        {
            var m = New(EntityKind.Banshee, "Farmhouse", 5); m.Arrive(); Assert.IsFalse(m.Voice); var h = Beside(m, m.Entity.Cell); m.Options(h).First(i => i.Key == "provoke").Do(); Assert.IsTrue(m.Entity.Hostile); Assert.AreEqual(Breath.Calm, m.Entity.Breath);
            m.EndTurn(); Assert.AreEqual(Breath.Drawing, m.Entity.Breath); foreach (var x in m.Hunters) x.Guard = true; int hp = m.Hunters.Sum(x => x.Hp); m.EndTurn(); Assert.AreEqual(Breath.Spent, m.Entity.Breath); Assert.AreEqual(hp, m.Hunters.Sum(x => x.Hp), "braced"); Assert.IsTrue(m.Voice); m.EndTurn(); Assert.AreEqual(Breath.Drawing, m.Entity.Breath);
        }
        [Test] public void TheShadowDoesNotEnterLamplight()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var m = New(EntityKind.Shadow, Sites.All[seed % Sites.All.Count].Key, seed); m.Arrive(); var h = Beside(m, m.Entity.Cell); m.Options(h).First(i => i.Key == "provoke").Do(); for (int t = 0; t < 12 && !m.Over; t++) { m.Drain(); var before = m.Map.Lamps.Select(l => l.Shines).ToList(); m.EndTurn(); if (m.Map.Lamps.Select(l => l.Shines).SequenceEqual(before)) foreach (var x in m.Drain().Where(x => x.Type == Ev.EntityStep)) Assert.AreNotEqual(Light3.Lit, m.Map.LampLight(x.To), $"seed {seed} turn {t}"); }
            }
        }
        [Test] public void OldFilesAreAsTheyWere()
        {
            for (int s = 1; s < 80; s++) { var c = Case.Make(s, null, known: Catalog.Classic); Assert.AreEqual(0, Catalog.Mask(c.Suspects.ToArray()) & ~Catalog.Classic); }
            var old = Campaign.Begin(3); old.Format = 2; old.Stores.Items.RemoveAll(i => i.Kind > ItemKind.Flashbang); foreach (var i in old.Incidents) { i.Edition = 0; i.Truth = EntityKind.Ghost; } old = JsonUtility.FromJson<Campaign>(JsonUtility.ToJson(old)); old.Upgrade(); Assert.AreEqual(Campaign.Version, old.Format);
            foreach (var k in Three) Assert.IsTrue(old.Stores.Items.Any(i => i.Kind == Catalog.Def(k).Tool)); foreach (var i in old.Incidents) Assert.IsTrue(old.File(i).Suspects.All(k => k <= EntityKind.Ghost));
        }
        [Test] public void TheThreeCanBeBeaten([ValueSource(nameof(Three))] EntityKind k)
        {
            int won = 0, n = 0, lost = 0; float turns = 0; var bad = new List<string>(); foreach (var s in Sites.All) for (int seed = 1; seed <= 3; seed++) { n++; var m = New(k, s.Key, seed * 7 + n); var b = new Bot(m); b.Play(45); if (m.Entity.Neutralized) { won++; turns += m.Turn; } else bad.Add($"{s.Key}/{seed * 7 + n}:{m.Turn}:{(m.Identified == k ? "known" : "?")}:{(m.Entity.Hostile ? "out" : "calm")}{(m.Voice ? ":voice" : "")}"); lost += b.Downs; }
            TestContext.WriteLine($"{k}: {won}/{n} in {turns / Mathf.Max(1, won):0.0} turns, {lost} down. {string.Join(" ", bad)}"); Assert.Greater(won, n / 2, string.Join(" ", bad));
        }
    }
}
