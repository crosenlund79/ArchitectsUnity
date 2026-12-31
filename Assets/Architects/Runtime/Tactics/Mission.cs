using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// The rules of one case at one property. Entirely turn-based and scene-free: every order resolves at once and leaves a list of
    /// <see cref="GameEvent"/> for the presentation to replay. Split over Mission*.cs: setup, perception and turns here; orders; the entity and occupant.
    /// </summary>
    public sealed partial class Mission
    {
        public readonly MissionConfig Cfg; public readonly TacticalMap Map; public readonly Case Case; public readonly int Seed; readonly System.Random rng;
        public readonly List<Hunter> Hunters = new(); public readonly List<Evidence> Evidence = new(); public readonly List<Keepsake> Keepsakes = new(); public readonly List<Cache> Caches = new();
        public readonly List<JournalEntry> Journal = new(); public readonly List<CommsLine> Comms = new(); public readonly List<Scan> Scans = new(); public readonly List<int> Verses = new();
        public readonly Entity Entity = new(); public readonly Occupant Occupant; public int Turn = 1; public Outcome Outcome; public float Aggression; public bool Arrived;
        /// <summary>Entity types still consistent with everything the team knows, as a mask over <see cref="EntityKind"/>.</summary>
        public int Candidates { get; private set; }
        /// <summary>Everything that spoke for or against an entity, in order, with the reasons.</summary>
        public readonly List<Finding> Findings = new(); public readonly bool Teaching; public readonly Difficulty Level;
        /// <summary>Does the interface say what to do next? Always in a lesson, and on the easiest difficulty.</summary>
        public bool Guided => Teaching || Level == Difficulty.Easy;
        static Site Site => Layout.Site;
        /// <summary>Anyone who was taken and got free again.</summary>
        public readonly List<Hunter> Rescued = new();
        /// <summary>What people did for one another tonight, for their service records. Nothing in the rules reads it.</summary>
        public readonly List<Deed> Deeds = new();
        void Did(DeedKind k, Hunter by, Hunter whom = null) { if (by != null && by != whom && !Deeds.Exists(d => d.Kind == k && d.By == by && d.Whom == whom)) Deeds.Add(new Deed(k, by, whom)); }
        public readonly List<Item> Haul = new(); public readonly List<int> NewVerses = new(); public int Cash;
        public readonly List<(float delta, string why, int turn)> AggressionLog = new();
        public readonly List<GameEvent> Events = new();
        readonly int insight; static string Noun => Layout.Site.Noun; int nextId = 1; readonly byte[,,] torchLight = new byte[TacticalMap.Levels, TacticalMap.W, TacticalMap.H]; readonly HashSet<char> lairsEntered = new(); int band;
        public bool Over => Outcome != Outcome.None;
        public IEnumerable<Hunter> Active => Hunters.Where(h => h.Active);
        public EntityKind? Identified => Catalog.Count(Candidates) == 1 ? Catalog.In(Candidates).First() : null;
        public bool Knows(EntityKind k) => Identified == k;

        static readonly (string model, string name, string odd, string plain)[] KeepsakeKinds =
        {
            ("mantel_clock_01", "Mantel clock", "It runs, and it is right, and nobody has wound it in months.", "Stopped years ago. Dust under it, dust on it."),
            ("standing_picture_frame_02", "Wedding photograph", "The glass is fogged from the inside, around one face.", "A wedding on the church steps. An ordinary summer."),
            ("vintage_oil_lamp", "Oil lamp", "No oil in it. The wick is warm.", "Dry wick, cold glass."),
            ("marble_bust_01", "Marble bust", "The face has been worn smooth, as if by hands.", "A cheap copy of something Roman."),
            ("carved_wooden_elephant", "Carved elephant", "There is a name scratched underneath.", "A holiday souvenir. Price sticker still on it."),
            ("pocket_watch", "Pocket watch", "Stopped at twenty past two. It is warm, as if just taken from a pocket.", "A cheap watch with a cracked glass."),
            ("alarm_clock_01", "Alarm clock", "Set for 02:20. The ticking stops when you touch it.", "Ticks. Ten minutes slow."),
            ("jug_01", "Water jug", "Full to the brim. The water leans toward you.", "Empty, with a dead moth in it."),
            ("vintage_lighter", "Brass lighter", "Engraved with initials. It smells of smoke that was never lit.", "A lighter with no flint."),
        };

        public Mission(MissionConfig cfg, MapData data, Setup setup)
        {
            Level = setup.Difficulty; Cfg = cfg = cfg.For(Level); Case = setup.Case; Layout.Use(Case.Site); insight = setup.Insight; Seed = Case.Seed; rng = new System.Random(Seed * 31 + 7); fate = new System.Random(Seed * 53 + 19); Primary = setup.Aim; Bound = setup.Bound; BoundKnown = setup.BoundKnown && Bound != Patron.None; also.AddRange(setup.Also.Where(a => a != setup.Aim)); brief = setup.Brief; prepared = setup.Prepared; Map = new TacticalMap(data); Aggression = cfg.AggressionStart + setup.Unrest; Candidates = Case.Candidates == 0 ? Catalog.AllEntities : Case.Candidates; Verses.AddRange(setup.Verses); Teaching = setup.Teaching; if (Teaching) Candidates = Catalog.Bit(Case.Truth);
            var starts = ChooseStarts(setup); knewIt = Identified != null;
            for (int i = 0; i < setup.Team.Count && i < starts.Length; i++)
            {
                var (who, kit) = setup.Team[i]; var h = new Hunter { Id = i, Who = who, Name = Catalog.First(who), Cell = Free(starts[i]), Facing = 350, Ap = cfg.ActionPoints, Hp = Mathf.Max(1, cfg.Health - who.Hurt) };
                foreach (var it in kit) h.Gear.Add(new Gear { Item = it, Charges = Catalog.Charges(it.Kind, it.Rarity) }); if (!h.Gear.Any(g => g.Field)) foreach (var it in Catalog.Issue(who, Catalog.Belt(who))) h.Gear.Add(new Gear { Item = it, Charges = Catalog.Charges(it.Kind, it.Rarity) }); foreach (var g in h.Gear) if (g.Field) g.Charges += setup.BeltCharges; Hunters.Add(h);
            }
            if (Case.Occupant != null) Occupant = new Occupant { Def = Case.Occupant, Cell = Layout.Doorstep, Facing = 180 };
            Populate(); Vary(); PlaceMark(); Assign(setup); Seat(setup); SeenAtHome = setup.SeenAtHome; if (setup.Heard) Listened(); CheckHaunt(true); RelightTorches(); PlaceFacing();
            Emit(Ev.Greet, text: Occupant?.Name); Emit(Ev.PlayerTurn, value: Turn);
        }

        // ---- setup -------------------------------------------------------------------------------------------

        T Pick<T>(IList<T> l) => l[rng.Next(l.Count)];
        bool Chance(double p) => rng.NextDouble() < p;
        List<T> Shuffled<T>(IEnumerable<T> s) => s.OrderBy(_ => rng.Next()).ToList();
        Cell Free(Cell c) { if (Map.Walkable(c) && !Hunters.Any(h => h.Present && h.Cell == c)) return c; return Nearest(c, x => !Hunters.Any(h => h.Present && h.Cell == x)); }
        Cell Nearest(Cell c, Func<Cell, bool> ok)
        {
            Cell best = c; float bd = 1e9f;
            for (int x = c.X - 7; x <= c.X + 7; x++) for (int z = c.Z - 7; z <= c.Z + 7; z++)
            { var n = new Cell(x, z, c.L); float d = n.Flat(c) + (Map.RoomOf(n) == Map.RoomOf(c) ? 0 : 8); if (d < bd && Map.Walkable(n) && !TacticalMap.IsStair(n) && ok(n)) { bd = d; best = n; } }
            return best;
        }
        List<Cell> RoomCells(char room, int level) { var l = new List<Cell>(); for (int x = 0; x < Layout.W; x++) for (int z = 0; z < Layout.H; z++) { var c = new Cell(x, z, level); if (Map.RoomOf(c) == room && Map.Walkable(c)) l.Add(c); } return l; }
        public static string Pron(OccupantDef d, bool obj = false) => d.Female ? (obj ? "her" : "she") : (obj ? "him" : "he");

        Evidence Add(EvidenceKind k, Cell cell, Vector3 at, Vector3 normal, string title, string text, float yaw = 0, int variant = 0, int fits = 0, Expertise skill = Expertise.None, string code = null, bool onOccupant = false, float stress = 0)
        {
            var d = Catalog.Ev(k); var e = new Evidence { Id = nextId++, Kind = k, Cell = cell, At = at, Normal = normal, Yaw = yaw, Variant = variant, Fits = fits != 0 ? fits : d.Fits, Skill = skill != Expertise.None ? skill : d.Skill, Tool = d.Tool, Aggression = d.Aggression, Title = title, Text = text, OnOccupant = onOccupant, Stress = stress };
            if (code != null) codes[e.Id] = code; Evidence.Add(e); return e;
        }
        readonly Dictionary<int, string> codes = new();
        string Code(Evidence e) => codes.TryGetValue(e.Id, out var c) ? c : Catalog.Ev(e.Kind).Code;

        (Cell cell, Vector3 at) Floor(char room, int level, Cell? avoid = null)
        {
            var cells = RoomCells(room, level).Where(c => avoid == null || c.Flat(avoid.Value) > 2).ToList(); if (cells.Count == 0) cells = RoomCells(room, level);
            var c = Pick(cells); return (c, Layout.World(c) + new Vector3((float)rng.NextDouble() * .5f - .25f, .012f, (float)rng.NextDouble() * .5f - .25f));
        }
        readonly List<Layout.WallMark> walls = new();
        Layout.WallMark Wall(Func<Layout.WallMark, bool> prefer = null)
        {
            if (walls.Count == 0) walls.AddRange(Shuffled(Layout.SigilSpots)); var w = walls.FirstOrDefault(x => prefer == null || prefer(x)) ?? walls[0]; walls.Remove(w); return w;
        }

        void Populate()
        {
            foreach (var p in Map.Lamps) if (!p.Outdoor && Chance(.18)) p.On = !p.On;
            foreach (var d in Map.Doors) if (!d.Garage && d.Id != 0 && Chance(.25)) d.Open = !d.Open;
            Map.RelightLamps();
            var e = Entity; e.Kind = Case.Truth; var occ = Occupant?.Def; string who = Occupant?.First ?? "the owner", he = occ != null ? Pron(occ) : "he", He = char.ToUpper(he[0]) + he[1..];
            e.Cell = Occupant?.Cell ?? Layout.Doorstep;

            switch (e.Kind)
            {
                case EntityKind.Werewolf:
                {
                    var den = Pick(Site.Lairs); e.Lair = den.room; var a = Floor(den.room, den.level); Add(EvidenceKind.Fur, a.cell, a.at, Vector3.up, "Fur", $"Coarse grey fur caught in a split floorboard {den.hint}, a great deal of it. Far too long for any dog in the county.", rng.Next(360));
                    var (room, lvl) = Pick(Site.Nests); var b = Floor(room, lvl); Add(EvidenceKind.Fur, b.cell, b.at, Vector3.up, "Fur", $"Grey hairs ground into the floor of the {Layout.NameOf(b.cell)}, thick as wire. Somebody slept here, and shed.", rng.Next(360));
                    foreach (var k in Shuffled(new[] { 0, 1, 2 }).Take(2))
                        if (k == 0) { var w = Wall(x => x.Cell.L == 0); Add(EvidenceKind.ClawMarks, w.Cell, w.At, w.Normal, "Claw marks", "Four parallel gouges in the plaster, deeper at the top, as if whatever made them was standing upright."); }
                        else if (k == 1) Remains("A ewe, or what is left of one, dragged under the hedge. Opened by teeth, not a knife, and eaten from.");
                        else { var c = Floor(Pick(Site.Wet), 0); Add(EvidenceKind.BloodTrace, c.cell, c.at, Vector3.up, "Wiped blood", "Under ultraviolet the floor lights up: a broad smear somebody mopped with care, and paw prints through it.", rng.Next(360)); }
                    Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "Running hot", $"{who}'s forearms are crossed with half-healed scratches, and {he} is far too warm for someone standing still. The body of a man in a fever, or of something else.", fits: Catalog.Mask(EntityKind.Werewolf), skill: Expertise.Physician, code: "Subject's running hot. Way too hot.", onOccupant: true, stress: 30);
                    Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "Watching the window", $"{who} keeps turning to the window and the moon, and {he} never once turns {Pron(occ, true)} back on any of you.", fits: Catalog.Mask(EntityKind.Werewolf, EntityKind.Vampire), skill: Expertise.Detective, code: "Subject's watching us. And the sky.", onOccupant: true, stress: 18);
                    break;
                }
                case EntityKind.Vampire:
                {
                    var site = Pick(Layout.CoffinSites); e.Lair = site.room; foreach (var c in site.cells) Map.Block(c); Map.Seal(Hunters[0].Cell);
                    e.Coffin = Add(EvidenceKind.Coffin, site.cells[0], site.at, Vector3.up, "Coffin", $"An old coffin {site.where}, its lining pressed into the shape of a body. Earth in the bottom, and not from this county.", site.yaw);
                    var nb = Nearest(site.cells[0].Step(0, -2), c => !site.cells.Contains(c)); Add(EvidenceKind.BloodVials, nb, Layout.World(nb) + Vector3.up * .01f, Vector3.up, "Stored blood", "Milk bottles beside the coffin, washed and refilled with blood. Labelled by date in a neat, old-fashioned hand.");
                    foreach (var k in Shuffled(new[] { 0, 1, 2 }).Take(1 + rng.Next(2)))
                        if (k == 0) Trail("Damp clay with root threads, tracked in from outside toward the " + site.toward + ". The kind of earth you only find six feet down.");
                        else if (k == 1) { var c = Floor(Pick(Site.Stained), 0); Add(EvidenceKind.BloodTrace, c.cell, c.at, Vector3.up, "Wiped blood", "Under ultraviolet the floor lights up: drops in a line, then a careful smear where someone knelt to clean them.", rng.Next(360)); }
                        else Remains("A calf, dead and bloodless in the long grass. Two small wounds at the throat, and no blood on the ground at all.");
                    Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "No pulse", $"No pulse at {who}'s wrist when {he} shook hands, and {Pron(occ, true)} skin is the temperature of the room. A living man is warmer.", fits: Catalog.Mask(EntityKind.Vampire), skill: Expertise.Physician, code: "Shook his hand. Cold. No beat.", onOccupant: true, stress: 24);
                    Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "Never in the light", $"{who} never steps into lamplight and never turns {Pron(occ, true)} back on anyone. A man used to being hunted.", fits: Catalog.Mask(EntityKind.Werewolf, EntityKind.Vampire), skill: Expertise.Detective, code: "Subject keeps to the dark. Careful one.", onOccupant: true, stress: 16);
                    break;
                }
                case EntityKind.Possession:
                {
                    e.Lair = Site.HostLair;
                    foreach (var w in new[] { Wall(x => x.Cell.L == 1), Wall(x => x.Cell.L == 1) }) Add(EvidenceKind.Writing, w.Cell, w.At, w.Normal, "Writing on the wall", "Letters scratched into the plaster in a script nobody has used for a thousand years. They spell the same name, over and over. It is not a name anyone here has used.", variant: rng.Next(3));
                    Add(EvidenceKind.Emf, e.Cell, default, Vector3.up, "Field around the occupant", $"The needle climbs whenever {who} comes near, and holds. People do not have fields like that.", onOccupant: true, stress: 20);
                    Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "A dead language", $"{who} hums under {Pron(occ, true)} breath. The words are a liturgy in a tongue dead for a thousand years, and {he} does not know {he} is doing it.", fits: Catalog.Mask(EntityKind.Possession), skill: Expertise.Occultist, code: "Subject's talking in tongues. Old ones.", onOccupant: true, stress: 15);
                    Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "Fixed pupils", $"{who}'s pupils are wide and fixed, and {he} has not blinked since you arrived. The pulse is racing; the face is calm.", fits: Catalog.Mask(EntityKind.Possession, EntityKind.Vampire), skill: Expertise.Physician, code: "Subject's eyes are fixed. Doesn't blink.", onOccupant: true, stress: 28);
                    break;
                }
                case EntityKind.Revenant:
                {
                    e.Cell = Nearest(Layout.GraveSide, _ => true); e.Lair = ' '; PlaceKeepsakes(); e.Anchor = Keepsakes.First(k => k.Anchor);
                    var w = Wall(x => x.Cell.L == 0); Add(EvidenceKind.ClawMarks, w.Cell, w.At, w.Normal, "Claw marks", "Gouges in the plaster at shoulder height, made by fingers, not claws. The nails were broken off in the wall.");
                    Trail($"Damp clay with root threads, in the shape of a man's boots, walked in from the {Site.TrailDoor} and out again. The kind of earth you only find six feet down.");
                    Trail("More grave clay, ground into the floor, as if someone stood here a long time.");
                    var g = Nearest(Layout.GraveSide.Step(-3, -2), _ => true); Add(EvidenceKind.Emf, g, Layout.World(g), Vector3.up, "Field anomaly", "The needle climbs and holds by the fence, where the earth has been turned over and over. Something keeps coming back here.");
                    if (Occupant != null) Add(EvidenceKind.Innocent, e.Cell, default, Vector3.up, "Honest witness", $"{who} is frightened, grieving, and telling the truth. Whatever walks here, it is not {Pron(occ, true)}.", onOccupant: true, code: "Subject's clean. Scared stiff.");
                    break;
                }
                case EntityKind.Shapeshifter: case EntityKind.Banshee: case EntityKind.Shadow: PopulateThings(who, occ); break;
                default:
                {
                    var haunt = Pick(Layout.HauntRooms); e.Lair = Map.RoomOf(haunt); e.Haunt = Array.IndexOf(Layout.HauntRooms, haunt); e.Cell = Nearest(haunt, _ => true); PlaceKeepsakes();
                    var w = Wall(x => x.Cell.L == haunt.L); Add(EvidenceKind.Writing, w.Cell, w.At, w.Normal, "Writing on the wall", "Handwriting on the wallpaper, a child's, but too high for a child: the same date, over and over. 14 March 1931.", variant: rng.Next(3));
                    var a = Floor(e.Lair, haunt.L); Add(EvidenceKind.Emf, a.cell, a.at, Vector3.up, "Field anomaly", $"The needle climbs and holds at four in the {Layout.NameOf(a.cell)}, then drops, then climbs again, like breathing. It stays where it is: a field like this marks a place that something keeps returning to.").Returns = true;
                    var other = Pick(Layout.HauntRooms.Where(x => Map.RoomOf(x) != e.Lair).ToList()); var b = Floor(Map.RoomOf(other), other.L); Add(EvidenceKind.Emf, b.cell, b.at, Vector3.up, "Field anomaly", $"A cold field in the {Layout.NameOf(b.cell)} that moves when you follow it. It is only passing through; this is not where it stays.");
                    Add(EvidenceKind.Photograph, haunt, Layout.World(haunt) + Vector3.up, Vector3.up, "Figure on a plate", $"The plate shows the {Layout.NameOf(haunt)} as it is, and a girl in an old dress standing by the window who was not there. She was photographed where she stands every night.").Returns = true;
                    if (Occupant != null) Add(EvidenceKind.Innocent, e.Cell, default, Vector3.up, "Honest witness", $"{who} is frightened and telling the truth. Whatever is in here, it is not {Pron(occ, true)}.", onOccupant: true, code: "Subject's clean. Scared stiff.");
                    break;
                }
            }

            // caches: equipment, verses or money, in the places people hide things
            var finds = new List<int> { 0, 1, 2 }; if (e.Kind == EntityKind.Possession) finds.Add(1);
            foreach (var s in Shuffled(Layout.Caches).Take(2 + (Chance(.5) ? 1 : 0)))
            {
                var c = new Cache { Id = nextId++, Name = s.Name, Model = s.Model, Cell = s.Cell, At = s.At, Yaw = s.Yaw, Where = s.Where }; Map.Block(s.Cell); Map.Seal(Hunters[0].Cell);
                switch (Pick(finds))
                {
                    case 0: c.Item = new Item { Kind = Case.Pool == Catalog.Classic ? (ItemKind)rng.Next(8) : Hoard[rng.Next(Hoard.Length)], Rarity = RollRarity() }; break;
                    case 1: var unknown = Catalog.Verses.Where(v => !Verses.Contains(v.Id)).ToList(); if (unknown.Count > 0) { c.Verse = Pick(unknown).Id; break; } c.Cash = 60 + rng.Next(6) * 20; break;
                    default: c.Cash = 60 + rng.Next(8) * 20; break;
                }
                Caches.Add(c);
            }
        }
        static readonly ItemKind[] Hoard = Catalog.Items.Where(i => !Catalog.IsField(i.Kind)).Select(i => i.Kind).ToArray();
        Rarity RollRarity() { double r = rng.NextDouble(); return r < .38 ? Rarity.Common : r < .68 ? Rarity.Uncommon : r < .87 ? Rarity.Rare : r < .97 ? Rarity.Epic : Rarity.Legendary; }

        void Remains(string text) { var c = Nearest(Pick(Layout.Remains), _ => true); Add(EvidenceKind.Carcass, c, Layout.World(c) + Vector3.up * .01f, Vector3.up, "Animal remains", text, rng.Next(360)); }
        void Trail(string text)
        {   // a short run of marks from outside inward
            var from = Nearest(Site.TrailFrom, _ => true); var to = Floor(Pick(Site.TrailTo), 0).cell; var path = Map.Reach(from, 40).PathTo(to); if (path.Count < 2) path = new List<Cell> { from, to };
            var c = path[path.Count / 2]; var prev = path[Mathf.Max(0, path.Count / 2 - 1)]; float yaw = Mathf.Atan2(c.X - prev.X, c.Z - prev.Z) * Mathf.Rad2Deg;
            Add(EvidenceKind.GraveSoil, c, Layout.World(c) + Vector3.up * .012f, Vector3.up, "Grave soil", text, yaw);
        }
        void PlaceKeepsakes()
        {
            var slots = Shuffled(Layout.KeepsakeSlots.Where(s => !Layout.Caches.Any(c => c.Cell == s.Cell))).Take(8).ToList(); var kinds = Shuffled(KeepsakeKinds);
            for (int i = 0; i < slots.Count; i++) { var k = kinds[i]; Keepsakes.Add(new Keepsake { Id = i, Model = k.model, Name = k.name, Odd = k.odd, Plain = k.plain, Slot = slots[i], Cell = slots[i].Cell, At = slots[i].At }); }
            var special = Keepsakes[rng.Next(Keepsakes.Count)]; if (Entity.Kind == EntityKind.Revenant) special.Anchor = true; else special.Charged = true;
            string text = Entity.Kind == EntityKind.Revenant ? $"The {special.Name.ToLowerInvariant()}. {special.Odd} To an occultist it is unmistakable: someone dead is holding on to it. This is its anchor." : $"The {special.Name.ToLowerInvariant()}. {special.Odd} It belonged to her, and she keeps coming back to it.";
            var ev = Add(EvidenceKind.Keepsake, special.Cell, special.At, Vector3.up, "Charged keepsake", text); ev.Keepsake = special.Id;
        }

        // ---- bookkeeping -------------------------------------------------------------------------------------

        GameEvent Emit(Ev t, int id = 0, Cell from = default, Cell to = default, float value = 0, string text = null, int other = 0, bool seen = false, Vector3 at = default, string text2 = null)
        { var e = new GameEvent { Type = t, Id = id, From = from, To = to, Value = value, Text = text, Text2 = text2, Other = other, Seen = seen, At = at }; Events.Add(e); return e; }
        public List<GameEvent> Drain() { var l = new List<GameEvent>(Events); Events.Clear(); return l; }
        void Log(string title, string text, Cell where, bool key = false, EvidenceKind? kind = null, Finding finding = null) { Journal.Add(new JournalEntry { Turn = Turn, Title = title, Text = text, Where = Layout.NameOf(where), Key = key, Cell = where, Kind = kind, Finding = finding }); Emit(Ev.Journal, to: where, text: title); }
        /// <summary>Over the radio: the investigator's code, then the narrator's plain words. Who is -1 for the narrator alone.</summary>
        void Radio(int who, string code, string plain, bool urgent = false) { Comms.Add(new CommsLine { Turn = Turn, Who = who, Code = code, Plain = plain, Urgent = urgent }); Emit(Ev.Comms, who, text: code, text2: plain, value: urgent ? 1 : 0); }

        // ---- aggression --------------------------------------------------------------------------------------

        public string Mood => Entity.Hostile ? "Hostile" : Aggression >= Cfg.Edge ? "On the edge" : Aggression >= Cfg.Agitated ? "Agitated" : Aggression >= Cfg.Uneasy ? "Uneasy" : "Calm";
        /// <summary>Raises (or lowers) aggression by an amount already scaled to this entity, says why, and turns it hostile at 100.</summary>
        void Raise(float amount, string why, bool intrusion = false)
        {
            if (Entity.Neutralized || Entity.Hostile || amount == 0) return;
            amount *= amount > 0 ? Entity.Def.Tolerance * ((insight & Catalog.Bit(Entity.Kind)) != 0 ? Cfg.InsightCalm : 1) * (intrusion && Active.Any(h => h.Has(Expertise.Detective)) ? Cfg.DetectiveCalm : 1) : 1;
            float before = Aggression; Aggression = Mathf.Clamp(Aggression + amount, 0, 100); float d = Aggression - before; if (Mathf.Abs(d) < .05f) return;
            AggressionLog.Add((d, why, Turn)); Emit(Ev.Aggression, value: d, text: why);
            int now = Aggression >= Cfg.Edge ? 3 : Aggression >= Cfg.Agitated ? 2 : Aggression >= Cfg.Uneasy ? 1 : 0;
            if (now > band) { band = now; Radio(-1, null, now switch { 1 => Covert ? "It has noticed that something is different tonight. It will come to look at a noise." : $"Assessment: the presence in the {Noun} is uneasy. {Warn()}", 2 => Covert ? "It knows somebody is here, and it is looking. Stay out of its way, or leave with what you have." : $"Assessment: agitated. It knows why you are here. {Warn()}", _ => Covert ? "It has all but found you. One more sound, one more light, and it will. Leave now, or be ready." : "Warning: it is on the edge. One more provocation and it will turn on you, wherever you stand." }, now >= 2); }
            else if (now < band) band = now;
            if (Aggression >= 100) BecomeHostile(!Covert);
        }
        string Warn() => Occupant is { Present: true } o && o.Def.Role != OccupantRole.Innocent ? $"{o.First} has stopped smiling." : $"The {Noun} has gone very quiet.";
        void Provoked(float amount, string why) => Raise(amount, why, true);

        // ---- light and sight ---------------------------------------------------------------------------------

        public void RelightTorches()
        {
            Array.Clear(torchLight, 0, torchLight.Length);
            foreach (var h in Hunters) if (h.Torch) foreach (var c in Cone(h, Cfg.TorchRange, Cfg.TorchHalfAngle)) { byte v = (byte)(c.Flat(h.Cell) < Cfg.TorchRange * .85f ? 2 : 1); if (torchLight[c.L, c.X, c.Z] < v) torchLight[c.L, c.X, c.Z] = v; }
        }
        public Light3 LightAt(Cell c) => !TacticalMap.In(c) ? Light3.Dark : (Light3)Math.Max((int)Map.LampLight(c), torchLight[c.L, c.X, c.Z]);

        public IEnumerable<Cell> Cone(Hunter h, float range, float half)
        {
            int r = Mathf.CeilToInt(range);
            for (int l = 0; l < TacticalMap.Levels; l++)
            {
                if (l != h.Cell.L && !TacticalMap.IsStair(h.Cell) && Site.Stairs.Length == 0) continue;
                for (int x = h.Cell.X - r; x <= h.Cell.X + r; x++) for (int z = h.Cell.Z - r; z <= h.Cell.Z + r; z++)
                { var c = new Cell(x, z, l); if (TacticalMap.In(c) && InArc(h, c, range, half) && Map.Sight(h.Cell, c)) yield return c; }
            }
        }
        static bool InArc(Hunter h, Cell c, float range, float half)
        {
            float d = c.Flat(h.Cell); if (d > range) return false; if (d < 1.1f) return true;
            return Mathf.Abs(Mathf.DeltaAngle(h.Facing, Mathf.Atan2(c.X - h.Cell.X, c.Z - h.Cell.Z) * Mathf.Rad2Deg)) <= half + 14f / Mathf.Max(d, 1);
        }
        /// <summary>Can this investigator see someone standing at the cell? Light decides how far; a manifestation shows itself.</summary>
        public bool Sees(Hunter h, Cell c, bool glowing = false)
        {
            if (!h.Active || h.Hidden) return false; float d = h.Cell.Flat(c); var l = glowing ? Light3.Lit : LightAt(c);
            float r = l == Light3.Lit ? Cfg.SightLit : l == Light3.Dim ? Cfg.SightDim : Cfg.SightDark;
            return d <= r && InArc(h, c, r, Cfg.ViewHalfAngle) && Map.Sight(h.Cell, c);
        }
        public bool AnyoneSees(Cell c, bool glowing = false) => Hunters.Any(h => Sees(h, c, glowing));
        /// <summary>Is the entity's body on screen for the team right now?</summary>
        public bool EntityVisible { get { if (Entity.Neutralized || !EntityBody) return false; foreach (var h in Hunters) if (SeesIt(h)) return true; return false; } }
        /// <summary>Does the entity have a body to see at all? The ghost only while it manifests.</summary>
        public bool EntityBody => Entity.Kind switch { EntityKind.Ghost => Entity.Manifest > 0, EntityKind.Revenant => true, _ => Entity.Revealed };
        public bool OccupantVisible => Occupant is { Present: true } o && AnyoneSees(o.Cell);

        bool SeesItem(Hunter h, Cell c, float range) => h.Active && !h.Hidden && h.Cell.L == c.L && h.Cell.Flat(c) <= range && InArc(h, c, range, Cfg.ViewHalfAngle + 25) && LightNear(c) != Light3.Dark && Map.Sight(h.Cell, c);
        /// <summary>Has anyone a lit, clear view of this cell right now?</summary>
        public bool Noticed(Cell c) { foreach (var h in Hunters) if (SeesItem(h, c, 14)) return true; return false; }
        Light3 LightNear(Cell c)
        {
            var best = LightAt(c);
            for (int i = 0; i < 4 && best == Light3.Dark; i++) { var n = c.Step(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0); if (TacticalMap.In(n) && Map.Touching(c, n)) best = LightAt(n); }
            return best;
        }

        // ---- automatic investigation -------------------------------------------------------------------------

        float Range(Hunter h, ItemKind k) { var g = h.Find(k); return g == null ? 0 : Catalog.InstrumentRange(k, g.Rarity) + (h.Has(Expertise.Technician) ? Cfg.TechnicianBonus : 0); }

        /// <summary>
        /// What this investigator now notices without being told: evidence their expertise or instruments can read, within reason.
        /// Free of AP. Evidence they can see but not read gets a single remark so the player learns who would read it.
        /// </summary>
        void Perceive(Hunter h)
        {
            if (!h.Active || h.Hidden || !Arrived) return; Walked.Add(Layout.RoomAt(h.Cell.X, h.Cell.Z, h.Cell.L));
            foreach (var e in Evidence)
            {
                if (e.Found) continue; var at = e.OnOccupant ? Occupant?.Cell ?? e.Cell : e.Cell;
                if (e.OnOccupant && (Occupant is not { Present: true } || Entity.Hostile && e.Kind != EvidenceKind.Emf)) continue;
                bool read = false, saw = false;
                if (e.Tool is { } tool)
                {
                    float r = Range(h, tool); if (r <= 0 || at.L != h.Cell.L) continue;
                    if (e.OnOccupant && Aggression < e.Stress) continue;
                    read = tool switch { ItemKind.EmfMeter => at.Flat(h.Cell) <= r, ItemKind.CaptureCamera => at.Flat(h.Cell) <= 7 && Map.Sight(h.Cell, at), _ => at.Flat(h.Cell) <= r && Map.Sight(h.Cell, at) };
                }
                else if (e.OnOccupant) { saw = h.Cell.L == at.L && at.Flat(h.Cell) <= Cfg.BehaviourRange + 1.5f && Map.Sight(h.Cell, at); read = saw && at.Flat(h.Cell) <= Cfg.BehaviourRange && (h.Who.Skill & e.Skill) != 0 && Aggression >= e.Stress; }
                else
                {
                    float r = LightNear(at) == Light3.Lit ? Cfg.PerceptionLit : Cfg.Perception; saw = e.Physical && !(e.Kind == EvidenceKind.BloodTrace) && SeesItem(h, at, r);
                    read = saw && (h.Who.Skill & e.Skill) != 0 && (e.Kind != EvidenceKind.Keepsake || at.Flat(h.Cell) <= 2.3f);
                }
                if (read) Found(e, h);
                else if (saw && !e.Hinted && !e.OnOccupant) { e.Hinted = true; Emit(Ev.Hint, h.Id, to: at, text: $"{h.Name}: \"Something here I can't read. {Catalog.Ev(e.Kind).Name}?\" A {Catalog.Names(e.Skill).Replace(", ", " or ").ToLowerInvariant()} would know.", at: e.At); }
            }
            foreach (var k in Keepsakes)
            {
                if (k.Destroyed) continue; bool sees = SeesItem(h, k.Cell, 8);
                if (sees && !k.Seen) { k.Seen = true; Emit(Ev.Message, h.Id, h.Cell, k.Cell); }
                if (sees && h.Has(Expertise.Occultist) && !k.Known && k.Cell.Flat(h.Cell) <= 5 && !k.Anchor && !k.Charged) { k.Known = true; Emit(Ev.Message, h.Id, h.Cell, k.Cell, text: $"{h.Name}: the {k.Name.ToLowerInvariant()} is only an object."); }
            }
            foreach (var c in Caches) if (!c.Seen && SeesItem(h, c.Cell, 9)) { c.Seen = true; Emit(Ev.Message, h.Id, h.Cell, c.Cell, text: $"{h.Name} spots a {c.Name.ToLowerInvariant()} {c.Where}."); }
            Notice(h);
            if (EntersLair(h)) { lairsEntered.Add(Entity.Lair); Provoked(Cfg.Lair, $"{h.Name} went into the {Layout.NameOf(h.Cell)}, where it does not want anyone"); }
        }
        bool EntersLair(Hunter h) => Entity.Lair != ' ' && !Entity.Hostile && Map.RoomOf(h.Cell) == Entity.Lair && !lairsEntered.Contains(Entity.Lair);
        void PerceiveAll() { foreach (var h in Hunters) Perceive(h); }

        void Found(Evidence e, Hunter by)
        {
            if (e.Found) return; e.Found = true; if (e.Keepsake >= 0) Keepsakes[e.Keepsake].Known = true;
            string room = Layout.NameOf(e.OnOccupant && Occupant != null ? Occupant.Cell : e.Cell);
            var f = Conclude(e.Title, by, e.Fits, Catalog.Why(e.Kind, e.Fits), room);
            Log(e.Title, e.Text, e.Cell, true, e.Kind, f); Emit(Ev.Evidence, e.Id, to: e.Cell, other: by?.Id ?? -1, text: e.Title, at: e.At); Announce(f, e.Text);
            if (e.Aggression > 0) Provoked(e.Aggression * (Covert ? Cfg.CovertPerTurn : 1), $"{by?.Name ?? "The team"} found the {e.Title.ToLowerInvariant()}");
            Radio(by?.Id ?? -1, Code(e), $"{f.Title} {f.How.ToLowerInvariant()} by {f.By} in the {room}. {f.Summary}");
            if (f.Changed && Candidates == f.After) Assess(); CheckHaunt(); if (Patrons.IsMark(e.Kind)) KnowBound(by);
        }
        /// <summary>Narrows the candidates by what this fits, and keeps what that did and why.</summary>
        Finding Conclude(string title, Hunter by, int fits, string why, string where, bool supports = true, string how = "Discovered")
        {
            int before = Candidates; Narrow(fits); var f = new Finding { Turn = Turn, Title = title, By = by?.Name ?? "the team", How = how, Where = where, Fits = fits, Before = before, After = Candidates, Why = why, Supports = supports, Taught = Teaching }; Findings.Add(f); return f;
        }
        void Announce(Finding f, string text = null) => Emit(Ev.Finding, Findings.IndexOf(f), text: text);
        /// <summary>A test, not a trace: something was tried and the answer settles a question. Said once, and only if it does.</summary>
        void Tested(string title, Hunter by, int fits, string why, bool supports)
        {
            if ((Candidates & ~fits) == 0) return; var f = Conclude(title, by, fits, why, Layout.NameOf(by.Cell), supports, "Tested"); Log(title, why, by.Cell, true, finding: f); Announce(f);
        }
        void Narrow(int fits) { int next = Candidates & fits; if (next != 0) Candidates = next; }
        /// <summary>Called when the candidates change: says so, and on identification gives the countermeasure.</summary>
        void Assess()
        {
            if (Identified is { } k)
            {
                var d = Catalog.Def(k); Log($"Identified: {d.Name.ToLowerInvariant()}", $"{d.Lore} Countermeasure: {d.Counter} {d.Conditions}", Entity.Cell, true);
                Radio(-1, null, $"Assessment complete: a {d.Name.ToLowerInvariant()}. {d.Counter} Take your time and get into position; it will not attack until it is provoked.", true);
            }
            else Radio(-1, null, $"Assessment: {string.Join(", ", Catalog.In(Candidates).Select(x => Catalog.Def(x).Name.ToLowerInvariant()))} remain possible.");
        }
        /// <summary>Something seen with everyone's own eyes settles it.</summary>
        void Witnessed(string why) { if (Identified == Entity.Kind) return; var f = Conclude(why, Hunters.FirstOrDefault(SeesIt), Catalog.Bit(Entity.Kind), $"Seen with your own eyes. {Entity.Def.Lore}", Layout.NameOf(Entity.Cell), how: "Witnessed"); Log(why, Entity.Def.Lore, Entity.Cell, true, finding: f); Announce(f); Assess(); }

        // ---- turns -------------------------------------------------------------------------------------------

        /// <summary>The occupant lets the team in, or nobody answers. Investigation starts here.</summary>
        public void Arrive()
        {
            if (Arrived || Over) return; Arrived = true; if (Primary is Aim.Recon or Aim.Survive) { Begin(); return; } if (WayIn == null) SetDoor(Map.Doors.First(d => d.Id == 0), true, -1);
            if (Occupant != null) { Occupant.Inside = true; Occupant.Cell = Nearest(Layout.Hallway, c => !Hunters.Any(h => h.Cell == c)); Emit(Ev.Enter, to: Occupant.Cell); if (Occupant.Def.Role != OccupantRole.Innocent) Entity.Cell = Occupant.Cell; }
            else Emit(Ev.Enter, -1);
            int n = Hunters.Count; if (n > 2) Raise(Cfg.Arrival * (n - 2), $"A party of {n} at the door");
            Radio(-1, null, Occupant != null ? $"Arrival logged. {Occupant.Name} {(WayIn != null ? "was told to expect you" : "has let you in")}. Spread out: each of you reads what your training and equipment allow, without being told." : $"Arrival logged. Nobody home; {(WayIn != null ? $"you came in {WayInName}" : "the door was open")}. Spread out: each of you reads what your training and equipment allow, without being told.");
            PerceiveAll();
        }

        /// <summary>No knock on the door: either nobody is to know, or it is too late for that.</summary>
        void Begin()
        {
            if (Primary == Aim.Recon) { Radio(-1, null, $"Nobody knows you are here. {(Occupant != null ? $"{Occupant.Name} is somewhere inside. " : "")}Watch the presence: every light, every hurried step and every moment in plain view adds to it. Leave when you have enough."); PerceiveAll(); NoticeEntity(); return; }
            BecomeHostile(false); PerceiveAll(); NoticeEntity(); ResolvePending();
        }
        void PlaceFacing() { if (WayIn == null && Primary != Aim.Survive) return; foreach (var h in Hunters) h.Facing = Mathf.Repeat(Mathf.Atan2(Layout.Hallway.X - h.Cell.X, Layout.Hallway.Z - h.Cell.Z) * Mathf.Rad2Deg, 360); RelightTorches(); }

        public void EndTurn()
        {
            if (Over || !Arrived) return; Emit(Ev.WorldTurn);
            foreach (var h in Hunters.Where(h => h.State == Condition.Down && !h.Steadied && h.CarriedBy == null && !Entity.Neutralized).ToList())
            { h.Fade--; if (h.Fade <= 0) Lose(h); else Emit(Ev.Message, h.Id, text: $"{h.Name} is fading. {h.Fade} {(h.Fade == 1 ? "turn" : "turns")} left."); }
            if (!CheckOver())
            {
                float n = Active.Count(h => !Map.Outdoors(h.Cell) || h.Cell.Flat(Layout.Doorstep) < 20 || WayIn != null && h.Cell.L == 0 && h.Cell.Flat(WayIn[0]) < 8);
                if (Covert) { Raise(Cfg.PerTurn * Cfg.CovertPerTurn, $"Time spent in the {Noun}"); Unnoticed(); }
                else if (n > 0) Raise(Cfg.PerTurn + Cfg.PerExtraInvestigator * Mathf.Max(0, Active.Count() - 2), Active.Count() > 2 ? $"{Active.Count()} investigators going through the {Noun}" : $"Time spent in the {Noun}");
                else Raise(-4, "Nobody on the property");
                worldTurn = true; pendingStrike = false; if (Principal != null) Principal.Hushed = false; EntityTurn(); ResolvePending(); GuestTurn(); AudienceTurn(); worldTurn = false; CheckOver();   // one that turns hostile now strikes in its own turn, and only once
            }
            if (Over) return;
            Turn++;
            foreach (var h in Hunters)
            {
                if (h.TorchDead > 0 && --h.TorchDead == 0 && h.TorchOn && h.Active) Emit(Ev.Torch, h.Id, value: 1);
                if (h.Guard) { h.Guard = false; Emit(Ev.Guard, h.Id, to: h.Cell, value: 0); } h.Noise = 0;
                if (h.Struggling) { h.Ap = 0; h.Stride = 0; h.Entranced = h.Dazed = 0; } else if (h.Active) { h.Ap = Mathf.Max(1, Cfg.ActionPoints - h.Entranced - h.Dazed); h.Entranced = 0; h.Dazed = 0; h.Stride = 0; h.Ready = null; h.Braced = null; }
            }
            RelightTorches(); Emit(Ev.PlayerTurn, value: Turn); PerceiveAll(); NoticeEntity();
        }

        void Lose(Hunter h)
        {
            LoseHold(h); Spill(h, h.Cell, true); h.State = Condition.Lost; Emit(Ev.Lost, h.Id, to: h.Cell, text: $"{h.Name} is gone."); Log($"{h.Name} is gone", "We could not reach them in time.", h.Cell, true);
            Radio(-1, null, $"{h.Name} is lost.", true);
        }

        bool CheckOver()
        {
            if (Over) return true;
            if (!Hunters.Any(h => h.Active)) return Finish(Entity.Neutralized ? Outcome.Neutralized : Hunters.Any(h => h.State == Condition.Away) ? Outcome.Withdrawn : Outcome.Lost);
            return false;
        }
        bool Finish(Outcome o)
        {
            if (o == Outcome.Withdrawn && (Accomplished(Primary) && Primary is not (Aim.Neutralize or Aim.Anchor) || also.Any(Accomplished) || Principal is { } p && p.Asked.Count >= Questions.Length)) o = Outcome.Fulfilled;
            Outcome = o; foreach (var h in Hunters.Where(h => h.State is Condition.Down or Condition.Taken)) { if (o == Outcome.Neutralized) { h.State = Condition.Away; continue; } h.State = Condition.Lost; Emit(Ev.Lost, h.Id, to: h.Cell, text: $"{h.Name} was left behind."); }
            if (o is Outcome.Lost) { Haul.Clear(); Cash = 0; }
            Emit(Ev.End, (int)o); return true;
        }
        /// <summary>From the menu: everyone leaves at once. Nothing found is kept.</summary>
        /// <summary>A campaign can call its team back only while nothing is hunting them; after that they have to get out by themselves.</summary>
        public bool CanRecall => !Over && !Entity.Hostile && Hunters.All(h => h.State != Condition.Taken && h.State != Condition.Down);
        public void Abandon() { if (Over) return; foreach (var h in Hunters.Where(h => h.Present || h.State == Condition.Taken)) h.State = h.State == Condition.Taken ? Condition.Lost : Condition.Away; Haul.Clear(); Cash = 0; Outcome = Outcome.Abandoned; Emit(Ev.End, (int)Outcome); }

        public (int found, int total) EvidenceCount => (Evidence.Count(e => e.Found), Evidence.Count);
    }
}
