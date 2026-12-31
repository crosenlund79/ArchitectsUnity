using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// What the team was sent to do (M007), and going about it unseen. Every assignment uses the same night, the same entity and the same tools; it only changes
    /// what counts as having succeeded. A civilian walks behind whoever leads them and a recovered object is in somebody's pocket: neither is a new kind of unit.
    /// </summary>
    public sealed partial class Mission
    {
        public readonly Aim Primary; readonly List<Aim> also = new(); readonly Brief brief; readonly bool prepared, knewIt; readonly HashSet<int> known = new();
        public Guest Guest { get; private set; } public Relic Relic { get; private set; } /// <summary>Where to look for what is missing: the right room is one of these.</summary>
        public readonly List<string> Where = new(); public bool Roused { get; private set; }
        public bool Wants(Aim a) => Primary == a || also.Contains(a);

        static readonly (string name, string avatar, bool female, string role)[] People =
        {
            ("Peter Lund", "Guest", false, "a surveyor who was last seen going in"), ("Clara Moss", "Housewife", true, "who came to look for her brother"), ("Edwin Shaw", "Farmer", false, "who went in to read the meters"), ("Rose Tully", "Housewife", true, "from the parish office"),
        };
        static readonly (string name, string model, string text)[] Things =
        {
            ("Sealed tin box", "alarm_clock_01", "Soldered shut, and lighter than it should be. Something moves inside when nobody touches it."), ("Silver reliquary", "marble_bust_01", "A saint nobody can name. The county museum reported it missing in 1931."),
            ("Dead man's watch", "pocket_watch", "Stopped at twenty past two. It was buried with its owner."), ("Glass plate negative", "standing_picture_frame_02", "A group in front of this very building. One of them is standing where nobody stood."),
        };

        // ---- setting it up ---------------------------------------------------------------------------------------------

        void Assign(Setup s)
        {
            var from = Map.Reach(Map.Walkable(Layout.Starts[0]) ? Layout.Starts[0] : Hunters[0].Cell, 9999).Cost; bool lost = Wants(Aim.Rescue) || Wants(Aim.Protect);
            if (lost)
            {
                var who = People.Where(p => p.avatar != Case.Occupant?.Avatar).OrderBy(_ => fate.Next()).First(); Guest = new Guest { Name = brief?.Guest ?? who.name, Avatar = (brief?.Guest != null ? brief.GuestFemale : who.female) ? "LostWoman" : "LostMan", Female = brief?.Guest != null ? brief.GuestFemale : who.female, Role = brief?.Guest != null ? brief.GuestRole : who.role };
                bool Fits(Cell c, float lo) => Map.Walkable(c) && !Map.Outdoors(c) && !TacticalMap.IsStair(c) && Map.RoomOf(c) != Entity.Lair && !Hunters.Any(h => h.Cell == c) && Layout.Hallway.Flat(c) > 1.5f && from.TryGetValue(c, out float d) && d >= lo;
                var spots = Layout.HauntRooms.Concat(Layout.Haunts).Concat(Layout.Hides.Select(x => x.Cell)).Select(c => Nearest(c, x => Fits(x, 0))).Distinct().Where(c => Fits(c, Primary == Aim.Protect ? 8 : 18)).OrderBy(_ => fate.Next()).ToList();
                if (spots.Count == 0) spots = from.Keys.Where(c => Fits(c, 0)).OrderByDescending(c => from[c]).Take(3).ToList();
                Guest.Cell = spots[0]; Where.Add(Layout.NameOf(Guest.Cell)); if (!Wants(Aim.Protect) && !prepared) Mislead(spots);
            }
            if (Wants(Aim.Recover))
            {
                var t = Things[fate.Next(Things.Length)]; var slots = Layout.KeepsakeSlots.Where(x => !Keepsakes.Any(k => k.Cell == x.Cell) && !Caches.Any(c => c.Cell == x.Cell)).ToList(); if (slots.Count == 0) slots = Layout.KeepsakeSlots.ToList();
                float Way(Layout.Slot x) { float d = 0; foreach (var kv in from) if (kv.Key.L == x.Cell.L && kv.Key.Flat(x.Cell) < 1.6f) d = Mathf.Max(d, kv.Value); return d; }
                var spots = slots.OrderByDescending(Way).Take(Mathf.Max(3, slots.Count / 2)).OrderBy(_ => fate.Next()).ToList(); Relic = new Relic { Name = brief?.Relic ?? t.name, Text = brief?.RelicText ?? t.text, Model = t.model, Cell = spots[0].Cell, At = spots[0].At };
                Where.Add(Layout.NameOf(Relic.Cell)); if (!prepared) Mislead(spots.Select(x => x.Cell));
            }
            foreach (var e in Evidence) if (s.Known.Contains(e.Id)) { known.Add(e.Id); e.Found = true; if (e.Keepsake >= 0) Keepsakes[e.Keepsake].Known = Keepsakes[e.Keepsake].Seen = true; Journal.Add(new JournalEntry { Turn = 0, Title = e.Title, Text = e.Text, Where = Layout.NameOf(e.Cell) + ", an earlier night", Key = true, Cell = e.Cell, Kind = e.Kind }); }
            foreach (var c in Caches) if (s.Emptied.Contains(c.Id)) c.Opened = c.Seen = true;
            if (s.Visits > 0) { Aggression += Cfg.WaryPerVisit * s.Visits + Cfg.WaryRoused * s.Roused; Circumstances.Add(s.Roused > 0 ? "It has met us before, and it has not forgotten." : "We have been here before. What was read then is in the journal."); }
            if (prepared) Prepare();
            if (Wants(Aim.Protect)) Aggression += Cfg.Witness;
            if (Primary == Aim.Recon) { Aggression *= Cfg.CovertPerTurn; if (Occupant != null) { Occupant.Inside = true; Occupant.Cell = Inside(Hunters[0].Cell, 12); if (Occupant.Def.Role != OccupantRole.Innocent) Entity.Cell = Occupant.Cell; } }
            if (Primary == Aim.Survive) Trap();
            Aggression = Mathf.Clamp(Aggression, 0, Cfg.Edge - 5); band = Aggression >= Cfg.Agitated ? 2 : Aggression >= Cfg.Uneasy ? 1 : 0;
        }
        /// <summary>One more room it might be: whoever told us was not certain.</summary>
        void Mislead(IEnumerable<Cell> others) { var o = others.Select(Layout.NameOf).FirstOrDefault(n => !Where.Contains(n)); if (o == null) return; Where.Insert(fate.Next(Where.Count + 1), o); }
        Cell Inside(Cell away, float least) { var l = Layout.Haunts.Select(c => Nearest(c, x => !Occupied(x))).ToList(); return l.Where(c => c.Dist(away) >= least).OrderBy(_ => fate.Next()).DefaultIfEmpty(l.OrderByDescending(c => c.Dist(away)).First()).First(); }

        /// <summary>What days in the laboratory between two visits are worth on the ground.</summary>
        void Prepare()
        {
            Aggression = Mathf.Max(0, Aggression - Cfg.Prepared); string what = "The laboratory finished its work before you left. You know what to expect, and the place takes longer to grow restless.";
            if (Entity.Kind == EntityKind.Revenant) { var a = Entity.Anchor.Cell; Scans.Add(new Scan { Centre = a.Step(fate.Next(3) - 1, fate.Next(3) - 1), Radius = 4, By = 0 }); what = $"The laboratory traced the soil: what holds the dead man here is in or near the {Layout.NameOf(a)}. The area is marked."; }
            else if (Entity.Coffin is { Found: false } c) { c.Hinted = true; what = $"The laboratory placed the earth from the samples: its coffin is in the {Layout.NameOf(c.Cell)}."; }
            Circumstances.Add(what);
        }

        /// <summary>The team is already deep inside when it shows itself.</summary>
        void Trap()
        {
            var from = Map.Reach(Layout.Starts[0], 9999).Cost; var rooms = Layout.HauntRooms.Concat(Layout.Haunts).Select(c => Nearest(c, _ => true)).Where(c => from.ContainsKey(c)).OrderByDescending(c => from[c]).Take(4).ToList(); var at = rooms.Count > 0 ? rooms[fate.Next(rooms.Count)] : Layout.Hallway;
            foreach (var h in Hunters) h.Cell = new Cell(-1, -1); foreach (var h in Hunters) h.Cell = Free(at);
            var front = Map.Doors.First(d => d.Id == 0); int all = Map.Reach(Hunters[0].Cell, 9999).Cost.Count; front.Open = false; front.Nailed = true; if (Map.Reach(Hunters[0].Cell, 9999).Cost.Count == all) Circumstances.Add($"The {front.Name} has shut behind you and will not open. Find another way out, or break it down."); else front.Nailed = false;
            if (Entity.Kind is EntityKind.Revenant) return; var far = Inside(at, 9); Entity.Cell = far; if (Occupant != null) { Occupant.Inside = true; Occupant.Cell = far; }
        }

        // ---- objectives ------------------------------------------------------------------------------------------------

        public int NewEvidence { get { int n = 0; foreach (var e in Evidence) if (e.Found && !known.Contains(e.Id)) n++; return n; } }
        /// <summary>Is what the team has learned tonight worth the trip?</summary>
        public bool Useful => !knewIt && Identified != null || NewEvidence >= Cfg.IntelNeeded;
        public bool Thorough => Identified != null && NewEvidence > Cfg.IntelNeeded;
        bool Back => Hunters.Any(h => h.State == Condition.Away);
        public string Places => Where.Count == 0 ? "" : "the " + string.Join(" or the ", Where);

        bool Achieved(Aim a) => a switch
        {
            Aim.Recon => Useful && Back, Aim.Rescue or Aim.Protect => Guest is { Safe: true } || Entity.Neutralized && Guest is { Lost: false }, Aim.Recover => Relic is { Safe: true } || Entity.Neutralized && Relic is { Gone: false }, Aim.Survive => Back && !Hunters.Any(h => h.Present || h.State == Condition.Taken), _ => Entity.Neutralized,
        };
        /// <summary>Was this asked for, and has it been done?</summary>
        public bool Accomplished(Aim a) => Wants(a) && Achieved(a);
        Goal Describe(Aim a, bool primary) => a switch
        {
            Aim.Recon => new(Useful ? Thorough ? "Everything worth knowing is in hand. Get out" : "Enough to be useful. Get out, or stay for more" : $"Learn what is here: {Mathf.Min(NewEvidence, Cfg.IntelNeeded)} of {Cfg.IntelNeeded} traces", "Two new traces, or establishing what it is. It counts once somebody is off the property. Leave by the road, or the way you came in.", "recon", primary, Useful, Achieved(a)),
            Aim.Rescue => new(Guest.Lost ? $"{Guest.Name} is lost" : Guest.With >= 0 ? $"Bring {Guest.First} to the van" : Guest.Met ? $"Take {Guest.First} with you" : $"Find {Guest.Name}: {Places}", $"{Guest.Name}, {Guest.Role}. Walk up to them, take them along, and leave with them at the road.", "rescue", primary, Guest.With >= 0, Achieved(a), Guest.Lost),
            Aim.Protect => new(Guest.Lost ? $"{Guest.Name} is lost" : Guest.With >= 0 ? $"Get {Guest.First} out, or end it" : $"Reach {Guest.Name} in {Places}", $"{Guest.Name}, {Guest.Role}. It has come for them. Keep somebody within {Cfg.GuestCover:0} m. Leaving with them or ending it both count.", "witness", primary, Guest.With >= 0, Achieved(a), Guest.Lost),
            Aim.Recover => new(Relic.Gone ? $"The {Relic.Name.ToLowerInvariant()} is gone" : Relic.By >= 0 ? $"Get the {Relic.Name.ToLowerInvariant()} to the van" : Relic.Seen ? $"Take the {Relic.Name.ToLowerInvariant()}" : $"Find the {Relic.Name.ToLowerInvariant()}: {Places}", $"{Relic.Text} It counts once whoever carries it is off the property.", "artifact", primary, Relic.By >= 0, Achieved(a), Relic.Gone),
            Aim.Anchor => new("Find what the revenant is tied to and destroy it", "An anchor scanner narrows the search and wakes it. An occultist knows the right object on sight.", "anchor_stone", primary, false, Achieved(a)),
            Aim.Survive => new("Reach the van", "Anybody who gets away counts. Nothing here has to be finished tonight.", "survive", primary, false, Achieved(a)),
            _ => new(Identified == null ? "Find out what it is, and end it" : $"End it: {Catalog.Spec(Catalog.Def(Identified.Value).Tool).Name.ToLowerInvariant()}", Identified is { } k ? Catalog.Def(k).Counter : "Traces narrow it down. When one possibility is left you know what ends it.", "suspicion", primary, false, Achieved(a)),
        };
        /// <summary>What the team is after, what has to be done for it, and how far that has come.</summary>
        public List<Goal> Goals
        {
            get
            {
                var l = new List<Goal> { Describe(Primary, true) }; foreach (var a in also) l.Add(Describe(a, false)); if (Principal is { } who) l.Add(new($"Hear what it will say: {who.Asked.Count} of {Questions.Length}", "Somebody stands beside it and asks. It answers once a turn, and does not read meanwhile. Three answers are worth the night by themselves.", "listening", false, false, who.Asked.Count >= Questions.Length, who.Gone && who.Asked.Count < Questions.Length));
                if (Primary == Aim.Recon) l.Add(new("Leave without being found out", "It never has to know that anyone was here.", "sneak", false, false, Over && !Roused, Roused)); else if (Primary != Aim.Neutralize && Primary != Aim.Anchor) l.Add(new("End it, if you get the chance", "Whatever was asked for, ending the haunting closes the case.", "suspicion", false, false, Entity.Neutralized));
                bool gone = Hunters.Any(h => h.State == Condition.Lost); l.Add(new("Bring everyone home", "Nobody is left behind.", "exit_sign", false, false, Over && !gone, gone)); return l;
            }
        }

        // ---- somebody to bring home, something to bring back ----------------------------------------------------------------

        /// <summary>Off the property: the road, or for a team that came unannounced, the way it came in.</summary>
        public bool CanLeaveAt(Cell c) => c.L == 0 && (Layout.Extraction.Contains(new Vector2Int(c.X, c.Z)) || WayIn != null && WayIn.Any(w => w.Flat(c) <= 1.5f));

        void Notice(Hunter h)
        {
            if (Guest is { Here: true, Met: false } g && (h.Cell.L == g.Cell.L && h.Cell.Flat(g.Cell) <= 2 && Map.Sight(h.Cell, g.Cell) || SeesItem(h, g.Cell, 10))) { g.Met = true; Emit(Ev.GuestMet, h.Id, h.Cell, g.Cell); Log($"Found {g.Name}", $"{g.Name}, {g.Role}, in the {Layout.NameOf(g.Cell)}. Alive, and badly frightened.", g.Cell, true); Radio(h.Id, "Found somebody. Breathing.", $"{h.Name} has found {g.Name} in the {Layout.NameOf(g.Cell)}. Go to {(g.Female ? "her" : "him")} and bring {(g.Female ? "her" : "him")} out."); }
            Meet(h); if (Relic is { Seen: false, Safe: false, Gone: false } r && SeesItem(h, r.Cell, 8)) { r.Seen = true; Emit(Ev.Relic, h.Id, h.Cell, r.Cell, 0, at: r.At); Log($"Found: {r.Name.ToLowerInvariant()}", r.Text, r.Cell, true); Radio(h.Id, "That's it. That's the one.", $"{h.Name} has found the {r.Name.ToLowerInvariant()} in the {Layout.NameOf(r.Cell)}. {r.Text}"); }
        }
        void Follow(Hunter h, Cell from) { if (Guest is { Here: true } g && g.With == h.Id && g.Cell != from) { var was = g.Cell; g.Cell = from; Emit(Ev.GuestStep, 0, was, from); } }
        void LoseHold(Hunter h)
        {   // nobody can lead or carry from the floor
            if (Guest is { } g && g.With == h.Id) { g.With = -1; Emit(Ev.Message, h.Id, to: g.Cell, text: $"{g.First} is on {(g.Female ? "her" : "his")} own."); }
            if (Relic is { Safe: false } r && r.By == h.Id) { r.By = -1; r.Cell = h.Cell; r.At = Layout.World(h.Cell) + Vector3.up * .05f; Emit(Ev.Relic, h.Id, h.Cell, h.Cell, 2, at: r.At, text: $"The {r.Name.ToLowerInvariant()} is lying in the {Layout.NameOf(h.Cell)}."); }
        }
        void Depart(Hunter h)
        {
            if (Guest is { Here: true } g && g.With == h.Id) { g.Safe = true; g.With = -1; Noted(Tie.Shielded, h); Emit(Ev.GuestAway, 0, to: g.Cell, text: $"{g.Name} is in the van."); Log($"{g.Name} is safe", $"{h.Name} brought {(g.Female ? "her" : "him")} out.", h.Cell, true); }
            if (Relic is { Safe: false } r && r.By == h.Id) { r.Safe = true; Log($"Recovered: {r.Name.ToLowerInvariant()}", $"{h.Name} carried it off the property.", h.Cell, true); }
        }

        void AimOptions(Hunter h, Adder add)
        {
            if (Covert) add("sneak", h.Quiet ? "Walk normally" : "Move quietly", 0, () => { h.Quiet = !h.Quiet; Emit(Ev.Message, h.Id, text: h.Quiet ? $"{h.Name} slows down and watches every step." : $"{h.Name} stops being careful."); }, null, "Shorter steps, and nobody hears them. In the dark, with the flashlight off, it takes a closer look to be seen.", rank: 5);
            if (Guest is { Here: true } g && Map.Touching(h.Cell, g.Cell))
            {
                if (g.With == h.Id) add("lead", $"Tell {g.First} to wait here", 0, () => { g.With = -1; Emit(Ev.Message, h.Id, to: g.Cell, text: $"{g.First} stays put."); }, help: $"Then somebody should stay within {Cfg.GuestCover:0} m.", rank: 5);
                else add("lead", $"Take {g.First} with you", Cfg.LeadAp, () =>
                {
                    bool first = !told; told = true; g.Met = true; g.With = h.Id; Emit(Ev.Say, 2, to: g.Cell, text: $"{g.First}: \"{(g.Female ? "Don't let go of me. Please." : "I thought nobody was coming.")}\""); if (first && !Teaching) Testimony(h, g);
                }, h.Carrying != null ? "Not while carrying someone." : null, $"{g.First} walks right behind {h.Name}. It is slower than walking alone, and {h.Name} has to leave with {(g.Female ? "her" : "him")} at the road.", at: g.Cell, rank: 1);
            }
            AudienceOptions(h, add); if (Relic is { Safe: false, By: < 0, Seen: true, Gone: false } r && Near(h, r.Cell))
                add("relic", $"Take the {r.Name.ToLowerInvariant()}", Cfg.RelicAp, () => { r.By = h.Id; Emit(Ev.Relic, h.Id, h.Cell, r.Cell, 1, at: r.At, text: $"{h.Name} has the {r.Name.ToLowerInvariant()}."); Provoked(Cfg.RelicTaken, $"{h.Name} took the {r.Name.ToLowerInvariant()}"); VolumeTaken(h); }, help: $"{r.Text} It takes no room, and whatever is here will feel it go.", at: r.Cell, world: r.At + Vector3.up * .3f, rank: 1);
        }
        bool told;
        /// <summary>Somebody who was in there with it can say what it was not.</summary>
        void Testimony(Hunter h, Guest g)
        {
            var wrong = Catalog.In(Candidates).Where(k => k != Entity.Kind).ToList(); if (wrong.Count == 0) return; var k = wrong[fate.Next(wrong.Count)];
            Tested($"What {g.First} saw", h, Catalog.AllEntities & ~Catalog.Bit(k), $"{g.Name} was in there with it for hours, and nothing {(g.Female ? "she" : "he")} describes fits a {Catalog.Def(k).Name.ToLowerInvariant()}.", false); if (Identified != null) Assess();
        }

        /// <summary>After its turn: a civilian it can reach gets one warning's worth of time, and only if somebody stands with them do they get more.</summary>
        void GuestTurn()
        {
            if (Guest is not { Here: true } g || Entity.Neutralized) return; bool with = Active.Any(h => !h.Hidden && h.Cell.L == g.Cell.L && h.Cell.Flat(g.Cell) <= Cfg.GuestCover);
            if (!Entity.Hostile) { if (Wants(Aim.Protect) && !with) Raise(Cfg.WitnessAlone, $"Nobody is with {g.First}, and it knows"); g.Peril = false; return; }
            bool near = EntityBody && Entity.Captive < 0 && Entity.Grip < 0 && Entity.Cell.L == g.Cell.L && Entity.Cell.Flat(g.Cell) <= Cfg.GuestDanger; if (!near || with || CannotAct) { g.Peril = false; return; }
            if (!g.Peril) { g.Peril = true; Radio(-1, null, $"It has seen {g.Name}, and nobody is there. Get somebody within {Cfg.GuestCover:0} m this turn, or draw it off.", true); return; }
            g.Lost = true; g.With = -1; Emit(Ev.GuestLost, 0, Entity.Cell, g.Cell, text: $"It has taken {g.Name}.", seen: true); Log($"{g.Name} is lost", "Nobody was close enough.", g.Cell, true); Radio(-1, null, $"{g.Name} is gone. Nobody was close enough.", true);
        }

        // ---- going unnoticed ------------------------------------------------------------------------------------------------

        /// <summary>Nobody knows the team is here. Over the moment it turns on them.</summary>
        public bool Covert => Primary == Aim.Recon && !Entity.Hostile && !Entity.Neutralized && !Over;

        /// <summary>
        /// What would give each investigator away if the turn ended now, and by how much. Each entity notices in its own way: the wolf hears and smells, the vampire sees in the
        /// dark and hates a light, the host watches through somebody's eyes, the dead man only cares who comes close, and the ghost feels who is in its room.
        /// </summary>
        public List<(Hunter who, string why, float amount)> Exposures()
        {
            var l = new List<(Hunter, string, float)>(); if (!Covert) return l; var e = Entity; var at = e.Cell; bool known = Identified == e.Kind; string it = Occupant is { Present: true } o && o.Def.Role != OccupantRole.Innocent ? o.First : "something";
            foreach (var h in Active)
            {
                if (h.Hidden) continue; float d = h.Cell.Dist(at); bool sight = h.Cell.L == at.L && Map.Sight(h.Cell, at), lit = h.Torch || LightAt(h.Cell) != Light3.Dark && !Map.Outdoors(h.Cell) || LightAt(h.Cell) == Light3.Lit; float ear = e.Kind switch { EntityKind.Werewolf => 14, EntityKind.Vampire or EntityKind.Possession or EntityKind.Ghost or EntityKind.Shapeshifter => 8, EntityKind.Banshee => 18, _ => 0 };
                if (h.Noise > 2 && d <= ear) l.Add((h, $"{Cap(it)} heard {h.Name} walking", Cfg.Heard));
                switch (e.Kind)
                {
                    case EntityKind.Werewolf: if (d <= 4) l.Add((h, $"{Cap(it)} has caught {h.Name}'s scent", Cfg.Close)); else if (h.Hp < Cfg.Health && d <= 10) l.Add((h, $"{Cap(it)} smells blood on {h.Name}", Cfg.Close)); break;
                    case EntityKind.Vampire: if (sight && d <= (lit ? 13 : h.Quiet ? 4 : 7)) l.Add((h, lit ? $"{Cap(it)} saw the light on {h.Name}" : $"{Cap(it)} sees {h.Name} well enough in the dark", Cfg.Spotted)); break;
                    case EntityKind.Possession: if (sight && d <= (lit ? 10 : h.Quiet ? 3 : 6)) l.Add((h, $"{Cap(it)} is looking straight at {h.Name}", Cfg.Spotted)); if (d <= 6 && h.Find(ItemKind.RiteBook) != null) l.Add((h, $"Something recoils from the book {h.Name} carries", Cfg.Close)); break;
                    case EntityKind.Revenant: if (d <= 7) l.Add((h, $"{h.Name} came within its reach", Cfg.Spotted)); else if (known && e.Anchor is { Destroyed: false } a && a.Cell.Dist(h.Cell) <= 2.5f) l.Add((h, $"{h.Name} stood over what holds it here", Cfg.Close)); break;
                    case EntityKind.Shapeshifter: if (sight && d <= 9 && InArc(h, at, 9, Cfg.ViewHalfAngle)) l.Add((h, $"{Cap(it)} noticed {h.Name} watching", Cfg.Spotted)); break;
                    case EntityKind.Banshee: if (d <= 5) l.Add((h, $"{h.Name} is close enough for her to hear them breathe", Cfg.Spotted)); break;
                    case EntityKind.Shadow: if (!Map.Outdoors(h.Cell) && LightAt(h.Cell) == Light3.Dark && d <= 14) l.Add((h, $"{h.Name} is standing in the dark, and the dark knows", Cfg.Spotted)); break;
                    default: if (Map.RoomOf(h.Cell) == e.Lair && !Map.Outdoors(h.Cell)) { l.Add((h, $"{h.Name} is standing in its room", Cfg.Close)); if (h.Torch || Map.LampLight(h.Cell) == Light3.Lit) l.Add((h, $"{h.Name} brought a light into its room", Cfg.Close)); } break;
                }
            }
            return l;
        }
        static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];
        bool seenByOccupant;
        void Unnoticed()
        {
            foreach (var (_, why, amount) in Exposures()) { Raise(amount, why); if (!Covert) return; }
            if (!seenByOccupant && Occupant is { Present: true } o && o.Def.Role == OccupantRole.Innocent && Active.FirstOrDefault(h => !h.Hidden && h.Cell.L == o.Cell.L && h.Cell.Flat(o.Cell) <= 6 && Map.Sight(h.Cell, o.Cell) && LightAt(h.Cell) != Light3.Dark) is { } seen)
            { seenByOccupant = true; Emit(Ev.Say, 1, to: o.Cell, text: $"{o.First}: \"Who's there? What are you doing in here?\""); Raise(Cfg.OccupantSaw, $"{o.First} called out when {seen.Name} was seen"); }
        }
        /// <summary>It comes to see what that was: towards whoever made the most noise.</summary>
        Hunter Loudest => Covert && Aggression >= Cfg.Uneasy ? Active.Where(h => !h.Hidden && h.Noise > 2).OrderByDescending(h => h.Noise).FirstOrDefault() : null;

        string AimLine
        {
            get
            {
                string goal = Goals[0].Text; bool done = Describe(Primary, true).Met; if (Primary is Aim.Neutralize or Aim.Anchor && also.Count == 0) return null;
                if (!Arrived) return Primary switch { Aim.Recon => "Nobody knows you are here. Keep it that way.", Aim.Survive => "It is awake, and you are inside.", _ => null };
                return Primary == Aim.Recon ? Entity.Hostile ? $"You have been found out. {(Useful ? "You have enough: get out." : "Get out, or fight.")}" : $"{goal}." : Entity.Hostile && Primary != Aim.Survive ? null : $"{goal}.{(done && Entity.Hostile ? "" : "")}";
            }
        }
    }
}
