using System.Diagnostics;
using System.Linq;
using Architects.Game;
using Architects.Tactics;
using Architects.World;
using NUnit.Framework;

namespace Architects.Tests
{
    /// <summary>What the ear is told: open air is free, doors and walls and floors are not, and round a corner a sound comes from the opening.</summary>
    public sealed class SoundTests
    {
        [TearDown] public void Back() => Layout.Use(Sites.Farmhouse);

        [Test] public void DoorsDecideWhatIsHeard([Values("Farmhouse", "Chapel", "Mill", "Hospital", "Transmitter", "Quarry", "Motel", "Estate")] string key)
        {
            Layout.Use(Sites.Get(key)); var m = new TacticalMap(SiteTests.Data(key)); var s = new SoundPaths(); int shut = 0, bent = 0; foreach (var d in m.Doors) d.Open = true;
            foreach (var d in m.Doors)
            {
                var far = d.B; s.Update(m, d.A); var open = s.From(far); Assert.AreEqual(0, open.loss, $"{key}: through an open door nothing is lost"); Assert.IsNull(open.through, "it is in plain sight"); d.Open = false; Assert.IsTrue(s.Update(m, d.A), "a door that moves is noticed"); var closed = s.From(far); if (closed.loss > 0 || closed.metres > open.metres + 1) shut++; d.Open = true;
            }
            Assert.AreEqual(m.Doors.Count(), shut, "every shut door makes a difference"); var ear = m.Doors.First().A; s.Update(m, ear); Assert.IsFalse(s.Update(m, ear), "nothing is worked out twice");
            for (int l = 0; l < Layout.Levels; l++) for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { var c = new Cell(x, z, l); if (m.RoomOf(c) == ' ') continue; var (loss, metres, through) = s.From(c); Assert.Less(metres, 400); if (through is not { } t) continue; bent++; Assert.IsTrue(t == ear || m.Sight(ear, t) || t.L != ear.L || m.Sight(t, ear), $"{key}: {c} is heard from {t}, which cannot be seen from {ear}"); } Assert.Greater(bent, 50);
            var w = Stopwatch.StartNew(); int n = 0; foreach (var d in m.Doors) for (int k = 0; k < 10; k++) { s.Update(m, new Cell(d.A.X, d.A.Z, k % 2)); n++; } TestContext.WriteLine($"{key}: {w.Elapsed.TotalMilliseconds / n:0.00} ms each"); Assert.Less(w.Elapsed.TotalMilliseconds / n, 12);
        }
    }
}
