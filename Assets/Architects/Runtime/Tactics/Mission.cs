using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// The rules of one night at the farmhouse. Entirely turn-based and scene-free: every order resolves at once and leaves a list of
    /// <see cref="GameEvent"/> for the presentation to replay. Split over Mission*.cs: setup and turns, orders, the Guest.
    /// </summary>
    public sealed partial class Mission
    {
        public readonly MissionConfig Cfg; public readonly TacticalMap Map; public readonly int Seed; readonly System.Random rng;
        public readonly List<Hunter> Hunters = new(); public readonly List<Keepsake> Keepsakes = new(); public readonly List<Clue> Clues = new();
        public readonly List<Ward> Wards = new(); public readonly List<Lantern> Lanterns = new(); public readonly List<JournalEntry> Journal = new(); public readonly HashSet<string> Learned = new();
        public readonly Guest Guest = new(); public Circle Circle; public int Turn = 1; public Outcome Outcome; public float Disturbance;
        public Keepsake Anchor { get; private set; } public Element Refuses { get; private set; }
        public readonly List<GameEvent> Events = new(); public readonly bool?[] Minds = new bool?[3];   // per element: true refuses it, false does not mind, null unknown
        int nextId = 1; readonly byte[,,] torchLight = new byte[TacticalMap.Levels, TacticalMap.W, TacticalMap.H];
        public bool Over => Outcome != Outcome.None;
        public IEnumerable<Hunter> Active => Hunters.Where(h => h.Active);

        static readonly (string model, string name, string odd, string plain)[] KeepsakeKinds =
        {
            ("mantel_clock_01", "Mantel clock", "It runs, and it is right, and nobody has wound it. It is warm on the side that faces the wall.", "Stopped years ago. Dust under it, dust on it."),
            ("standing_picture_frame_02", "Family photograph", "Four people on the porch, posed around a gap. The glass is fogged from the inside.", "Four people on the porch. An ordinary summer."),
            ("vintage_oil_lamp", "Oil lamp", "No oil in it. The wick is warm.", "Dry wick, cold glass."),
            ("marble_bust_01", "Marble bust", "The face has been worn smooth, as if by hands. It is warm.", "A cheap copy of something Roman. Cold."),
            ("carved_wooden_elephant", "Carved elephant", "There is a name scratched underneath, and it is not one of theirs. The wood is warm.", "Holiday souvenir. Price sticker still on it."),
            ("cassette_player", "Cassette recorder", "The batteries are out. The reels are turning, very slowly.", "Dead batteries. A pop compilation."),
            ("alarm_clock_01", "Alarm clock", "It is set for 02:11. The ticking stops when you touch it.", "Ticks. Ten minutes slow."),
            ("jug_01", "Water jug", "Full to the brim. The water leans toward you.", "Empty, with a dead moth in it."),
            ("rubber_duck_toy", "Toy duck", "Too heavy. It is warm, and it has been turned to face the door.", "A toy duck. Somebody chewed the tail."),
        };
        public static readonly string[] ElementName = { "salt", "iron", "flame" };

        public Mission(MissionConfig cfg, MapData data, int seed, IList<Tool[]> loadout = null)
        {
            Cfg = cfg; Seed = seed; rng = new System.Random(seed); Map = new TacticalMap(data); Disturbance = cfg.DisturbStart;
            loadout ??= DefaultLoadout; string[] names = { "Ruth", "Tomas", "Ade", "Harald" };
            for (int i = 0; i < 4; i++)
            {
                var h = new Hunter { Id = i, Name = names[i], Cell = Free(Layout.Starts[i]), Facing = 350, Ap = cfg.ActionPoints, Hp = cfg.Health };
                foreach (var t in loadout[i]) h.Tools.Add(new ToolItem { Tool = t, Charges = cfg.Spec(t).Charges }); Hunters.Add(h);
            }
            Populate(); RelightTorches();
            Emit(Ev.PlayerTurn, 0, value: Turn);
        }
        public static readonly Tool[][] DefaultLoadout = { new[] { Tool.EmfDetector, Tool.RiteKit }, new[] { Tool.Wards, Tool.Lanterns }, new[] { Tool.UVLamp, Tool.SpiritCamera }, new[] { Tool.MedKit, Tool.Bell } };

        // ---- setup -------------------------------------------------------------------------------------------

        T Pick<T>(IList<T> l) => l[rng.Next(l.Count)];
        bool Chance(double p) => rng.NextDouble() < p;
        List<T> Shuffled<T>(IEnumerable<T> s) => s.OrderBy(_ => rng.Next()).ToList();
        Cell Free(Cell c) { if (Map.Walkable(c) && !Hunters.Any(h => h.Present && h.Cell == c)) return c; return Nearest(c, x => !Hunters.Any(h => h.Present && h.Cell == x)); }
        Cell Nearest(Cell c, Func<Cell, bool> ok)
        {
            Cell best = c; float bd = 1e9f;
            for (int x = c.X - 6; x <= c.X + 6; x++) for (int z = c.Z - 6; z <= c.Z + 6; z++)
            { var n = new Cell(x, z, c.L); float d = n.Flat(c) + (Map.RoomOf(n) == Map.RoomOf(c) ? 0 : 8); if (d < bd && Map.Walkable(n) && ok(n)) { bd = d; best = n; } }
            return best;
        }

        void Populate()
        {
            Guest.Temper = (Temper)rng.Next(3); Refuses = (Element)rng.Next(3); Guest.Cell = Nearest(Pick(Layout.GuestStarts), _ => true);
            foreach (var p in Map.Lamps) if (!p.Outdoor && Chance(.18)) p.On = !p.On;
            foreach (var d in Map.Doors) if (!d.Garage && Chance(.25)) d.Open = !d.Open;
            Map.RelightLamps();

            var slots = Shuffled(Layout.KeepsakeSlots); var kinds = Shuffled(KeepsakeKinds);
            for (int i = 0; i < 9; i++) { var k = kinds[i]; Keepsakes.Add(new Keepsake { Id = i, Model = k.model, Name = k.name, Odd = k.odd, Plain = k.plain, Slot = slots[i], Cell = slots[i].Cell, At = slots[i].At }); }
            Anchor = Keepsakes[rng.Next(9)]; foreach (var k in Shuffled(Keepsakes.Where(k => k != Anchor)).Take(2)) k.Touched = true;   // handled by it, not brought by it

            // prints: two trails that end where the keepsake stands, one that only shows where it has been walking
            var rooms = Shuffled(new[] { Layout.C(6, 1), Layout.C(10, 5), Layout.C(6, 7, 1), Layout.C(6, 3, 1), Layout.C(2, 6), Layout.C(6, 8), new Cell(21, 12), Layout.C(10, 7, 1) });
            var home = Nearest(Anchor.Cell, _ => true); Trail(rooms[0], home, true); Trail(rooms[1], home, true); Trail(rooms[2], Guest.Cell, false);

            // writing: each mark shows one element drawn whole, the one it does not mind
            var harmless = Shuffled(new[] { Element.Salt, Element.Iron, Element.Flame }.Where(e => e != Refuses)); var marks = Shuffled(Layout.SigilSpots);
            for (int i = 0; i < 4; i++)
            {
                var e = harmless[i % 2]; var m = marks[i];
                Clues.Add(new Clue { Id = nextId++, Kind = ClueKind.Sigil, Cell = m.Cell, At = m.At, Normal = m.Normal, Variant = (int)e, Element = e, Refuses = false, Title = "Writing on the wall", Text = $"A doorway and five tallies for a family of four. The mark for {ElementName[(int)e]} is drawn whole; the others are gouged out. It does not mind {ElementName[(int)e]}." });
            }
            // traces: two of the three things the family tried are still there
            string[] yes = { "A line of salt across the threshold, unbroken. Bare prints come up to it, stop, and turn back.", "Iron nails hammered into the bench in a ring. Everything inside the ring is untouched; everything outside has been thrown.", "Five candles, burned all the way down. Scorched floorboards behind one chair, as if something stood there and could not come closer." };
            string[] no = { "A line of salt across the threshold. Something walked straight through it.", "Iron nails hammered into the bench in a ring. They have been pulled, one by one, and laid in a row.", "Five candles, all snuffed at the same height. The wicks are pinched flat." };
            int missing = rng.Next(3);
            for (int i = 0; i < 3; i++)
            {
                if (i == missing) continue; var s = Layout.TraceSites[i]; bool r = (int)Refuses == i;
                Clues.Add(new Clue { Id = nextId++, Kind = ClueKind.Trace, Cell = s.Cell, At = s.At, Normal = Vector3.up, Yaw = s.Yaw, Variant = i * 2 + (r ? 0 : 1), Element = (Element)i, Refuses = r, Revealed = true, Title = new[] { "Salt on the threshold", "Nails in the bench", "Candles on the table" }[i], Text = r ? yes[i] : no[i] });
            }
            foreach (var n in Layout.Notes) Clues.Add(new Clue { Id = nextId++, Kind = ClueKind.Note, Cell = n.Cell, At = n.At, Normal = n.Normal, Yaw = n.Yaw, Revealed = true, Title = n.Title, Text = n.Text, Variant = Array.IndexOf(Layout.Notes, n) });
            Orbs(home, true); Orbs(home, true); Orbs(Guest.Cell, false); Orbs(Nearest(rooms[3], _ => true), false);
        }

        void Orbs(Cell near, bool anchor)
        {
            var c = Nearest(new Cell(near.X + rng.Next(-1, 2), near.Z + rng.Next(-1, 2), near.L), x => Map.RoomOf(x) == Map.RoomOf(near)); string room = Layout.NameOf(c);
            Clues.Add(new Clue { Id = nextId++, Kind = ClueKind.Orbs, Cell = c, At = Layout.World(c) + new Vector3(0, 1.3f, 0), Variant = anchor ? 1 : 0, Points = anchor, Title = "Orbs", Text = anchor ? $"Pale orbs in the {room}, circling slowly, as if around something." : $"A few orbs drifting through the {room} and away." });
        }

        void Trail(Cell from, Cell to, bool anchor)
        {
            from = Nearest(from, _ => true); var path = Map.Reach(from, 70).PathTo(to); if (path.Count < 3) return;
            int every = 2, n = 0; var prev = from; string end = Layout.NameOf(to);
            for (int i = 1; i < path.Count; i++)
            {
                var c = path[i]; var d = path[i].L == prev.L ? new Vector3(c.X - prev.X, 0, c.Z - prev.Z) : Vector3.forward; var door = Map.DoorBetween(prev, c); prev = c;
                if (TacticalMap.IsStair(c)) continue;
                float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; var side = Quaternion.Euler(0, yaw, 0) * Vector3.right * (n % 2 == 0 ? .16f : -.16f);
                if (door != null)
                {
                    bool ns = d.x == 0; var at = Layout.World(c) - d * .5f + (ns ? Vector3.right : Vector3.forward) * .66f + Vector3.up * 1.25f - d * .1f;
                    Clues.Add(new Clue { Id = nextId++, Kind = ClueKind.Print, Cell = path[i - 1], At = at, Normal = -d, Variant = n % 3, Title = "Handprint", Text = $"A long handprint by the {door.Name}. The fingers have one joint too many." });
                }
                else if (i % every == 0 || i == path.Count - 1)
                    Clues.Add(new Clue { Id = nextId++, Kind = ClueKind.Print, Cell = c, At = Layout.World(c) + side + Vector3.up * .01f, Normal = Vector3.up, Yaw = yaw, Variant = 3, Points = anchor && i >= path.Count - 3, Title = "Footprints", Text = i >= path.Count - 3 ? (anchor ? $"Bare footprints. They stop in the {end}, all facing the same spot." : $"Bare footprints. They end in the {end}, in the middle of the floor.") : $"Bare footprints, a long stride, heading {Compass(yaw)} through the {Layout.NameOf(c)}." });
                n++;
            }
        }
        public static string Compass(float yaw) => new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[Mathf.RoundToInt(Mathf.Repeat(yaw, 360) / 45) % 8];

        // ---- bookkeeping -------------------------------------------------------------------------------------

        GameEvent Emit(Ev t, int id = 0, Cell from = default, Cell to = default, float value = 0, string text = null, int other = 0, bool seen = false, Vector3 at = default)
        { var e = new GameEvent { Type = t, Id = id, From = from, To = to, Value = value, Text = text, Other = other, Seen = seen, At = at }; Events.Add(e); return e; }
        public List<GameEvent> Drain() { var l = new List<GameEvent>(Events); Events.Clear(); return l; }
        void Log(ClueKind k, string title, string text, Cell where, bool key = false) { Journal.Add(new JournalEntry { Turn = Turn, Kind = k, Title = title, Text = text, Where = Layout.NameOf(where), Key = key, Cell = where }); Emit(Ev.Journal, (int)k, to: where, text: title); }
        void Learn(string id, string title, string text, Cell where) { if (Learned.Add(id)) Log(ClueKind.Behaviour, title, text, where, true); }
        void Disturb(float d) => Disturbance = Mathf.Clamp(Disturbance + d, 0, 100);

        void Record(Clue c)
        {
            if (c.Logged) return; c.Logged = c.Revealed = true; Log(c.Kind, c.Title, c.Text, c.Cell, c.Kind is ClueKind.Trace or ClueKind.Note or ClueKind.Sigil); Emit(Ev.Clue, c.Id, to: c.Cell, text: c.Title, at: c.At);
            if (c.Points && Anchor.Inspected) Confirm(Anchor);
            if (c.Kind is ClueKind.Sigil or ClueKind.Trace) Minds[(int)c.Element] = c.Refuses;
            Deduce();
        }
        void Confirm(Keepsake k)
        {
            if (k.Confirmed) return; k.Confirmed = true; foreach (var o in Keepsakes) if (o != k) o.RuledOut = true;
            Log(ClueKind.Keepsake, $"It brought the {k.Name.ToLowerInvariant()}", "Two things agree now: how the object feels, and what the house shows around it. This is what it carried in.", k.Cell, true);
        }
        void Deduce()
        {
            if (Minds.Count(m => m == false) == 2) for (int i = 0; i < 3; i++) Minds[i] ??= true;
            if (Minds.Any(m => m == true)) for (int i = 0; i < 3; i++) Minds[i] ??= false;
        }

        // ---- light and sight ---------------------------------------------------------------------------------

        public void RelightTorches()
        {
            Array.Clear(torchLight, 0, torchLight.Length);
            foreach (var l in Lanterns) if (l.Lit) Map.Flood(l.Cell, Cfg.Spec(Tool.Lanterns).Range, torchLight);
            foreach (var h in Hunters) if (h.Torch) foreach (var c in Cone(h, Cfg.TorchRange, Cfg.TorchHalfAngle)) { byte v = (byte)(c.Flat(h.Cell) < Cfg.TorchRange * .85f ? 2 : 1); if (torchLight[c.L, c.X, c.Z] < v) torchLight[c.L, c.X, c.Z] = v; }
        }
        public Light3 LightAt(Cell c) => !TacticalMap.In(c) ? Light3.Dark : (Light3)Math.Max((int)Map.LampLight(c), torchLight[c.L, c.X, c.Z]);

        /// <summary>Cells in front of a hunter that they have a clear line to.</summary>
        public IEnumerable<Cell> Cone(Hunter h, float range, float half)
        {
            int r = Mathf.CeilToInt(range);
            for (int l = 0; l < 2; l++)
            {
                if (l != h.Cell.L && !(TacticalMap.IsStair(h.Cell) || h.Cell.L == 1)) continue;
                for (int x = h.Cell.X - r; x <= h.Cell.X + r; x++) for (int z = h.Cell.Z - r; z <= h.Cell.Z + r; z++)
                { var c = new Cell(x, z, l); if (TacticalMap.In(c) && InArc(h, c, range, half) && Map.Sight(h.Cell, c)) yield return c; }
            }
        }
        static bool InArc(Hunter h, Cell c, float range, float half)
        {
            float d = c.Flat(h.Cell); if (d > range) return false; if (d < 1.1f) return true;
            return Mathf.Abs(Mathf.DeltaAngle(h.Facing, Mathf.Atan2(c.X - h.Cell.X, c.Z - h.Cell.Z) * Mathf.Rad2Deg)) <= half + 14f / Mathf.Max(d, 1);
        }
        public bool Sees(Hunter h, Cell c)
        {
            if (!h.Active || h.Hidden) return false; float d = h.Cell.Flat(c); var l = LightAt(c);
            float r = l == Light3.Lit ? Cfg.SightLit : l == Light3.Dim ? Cfg.SightDim : Cfg.SightDark;
            return d <= r && InArc(h, c, r, Cfg.ViewHalfAngle) && Map.Sight(h.Cell, c);
        }
        public bool AnyoneSees(Cell c) => Hunters.Any(h => Sees(h, c));
        public bool GuestVisible => !Guest.Banished && Guest.Dormant == 0 && (Guest.Flash > 0 || AnyoneSees(Guest.Cell));
        /// <summary>It cannot move while someone is looking at it in good light.</summary>
        public bool HeldAt(Cell c) => Guest.Flash > 0 || (LightAt(c) == Light3.Lit && AnyoneSees(c));

        public bool Warded(Cell c) => Wards.Any(w => InWard(w, c));
        bool InWard(Ward w, Cell c) => w.Cell.L == c.L && w.Cell.Flat(c) < 1.5f && Map.Touching(w.Cell, c);

        // ---- turns -------------------------------------------------------------------------------------------

        public void EndTurn()
        {
            if (Over) return; Emit(Ev.WorldTurn);
            foreach (var h in Hunters.Where(h => h.State == Condition.Down && !h.Steadied && h.CarriedBy == null).ToList())
            { h.Fade--; if (h.Fade <= 0) Lose(h); else Emit(Ev.Message, h.Id, text: $"{h.Name} is fading. {h.Fade} {(h.Fade == 1 ? "turn" : "turns")} left."); }
            if (!CheckOver()) { GuestTurn(); CheckOver(); }
            if (Over) return;
            Turn++; Guest.Flash = 0;
            foreach (var h in Hunters) { if (h.TorchDead > 0 && --h.TorchDead == 0 && h.TorchOn && h.Active) Emit(Ev.Torch, h.Id, value: 1); if (h.Active) { h.Ap = Cfg.ActionPoints; h.Stride = 0; } }
            RelightTorches();
            foreach (var h in Active) if (h.Find(Tool.EmfDetector) != null && !h.Hidden) { int r = ReadEmf(h.Cell); if (r >= 3) Emit(Ev.EmfPassive, h.Id, to: h.Cell, value: r); }
            Emit(Ev.PlayerTurn, value: Turn); NoticeGuest();
        }

        void Lose(Hunter h)
        {
            h.State = Condition.Lost; Emit(Ev.Lost, h.Id, to: h.Cell, text: $"{h.Name} is gone."); Log(ClueKind.Behaviour, $"{h.Name} is gone", "We looked away. When the light came back there was only the floor.", h.Cell, true);
            if (h.Held != null) Drop(h);
        }

        bool CheckOver()
        {
            if (Over) return true;
            if (Guest.Banished) return Finish(Outcome.Banished);
            if (!Hunters.Any(h => h.Active)) return Finish(Hunters.Any(h => h.State == Condition.Away) ? Outcome.Withdrawn : Outcome.Lost);
            return false;
        }
        bool Finish(Outcome o)
        {
            Outcome = o; if (o != Outcome.Banished) foreach (var h in Hunters.Where(h => h.State == Condition.Down)) { h.State = Condition.Lost; Emit(Ev.Lost, h.Id, to: h.Cell, text: $"{h.Name} was left behind."); }
            Emit(Ev.End, (int)o); return true;
        }

        public (int found, int total) EvidenceCount
        {
            get { var real = Clues.Where(c => c.Kind is not ClueKind.Print).ToList(); int prints = Clues.Count(c => c.Kind == ClueKind.Print && c.Logged); return (real.Count(c => c.Logged) + Mathf.Min(prints, 3) + (Anchor.Confirmed ? 1 : 0), real.Count + 4); }
        }
    }
}
