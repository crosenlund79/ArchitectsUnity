using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// Things in the dark (M009). Three encounters with a rhythm of their own on the common rules for openings: the shapeshifter has to be forced out of a borrowed face
    /// and kept in sight, the banshee takes a turn to draw breath and a turn to cry and then has nothing left, and the shadow cannot cross lamplight.
    /// </summary>
    public sealed partial class Mission
    {
        /// <summary>The two that keep to one room and are called out of it, and all three of these.</summary>
        bool Roomed => Entity.Kind is EntityKind.Banshee or EntityKind.Shadow; public bool Uncanny => Roomed || Entity.Kind == EntityKind.Shapeshifter;
        /// <summary>A phase recorder on this team has taken her voice down.</summary>
        public bool Voice { get; private set; }

        /// <summary>Can this investigator see it? She gives off a light of her own; a shadow shows as movement a little way into the dark.</summary>
        public bool SeesIt(Hunter h)
        {
            var e = Entity; if (Sees(h, e.Cell, e.Manifest > 0 || e.Kind == EntityKind.Banshee && e.Revealed)) return true;
            return e.Kind == EntityKind.Shadow && h.Active && !h.Hidden && h.Cell.Flat(e.Cell) <= Cfg.SightDim && InArc(h, e.Cell, Cfg.SightDim, Cfg.ViewHalfAngle) && Map.Sight(h.Cell, e.Cell);
        }

        // ---- their traces --------------------------------------------------------------------------------------------------

        void PopulateThings(string who, OccupantDef occ)
        {
            var e = Entity; string he = occ != null ? Pron(occ) : "he", him = occ != null ? Pron(occ, true) : "him"; string Room(Cell c) => Layout.NameOf(c);
            if (e.Kind == EntityKind.Shapeshifter)
            {
                var den = Pick(Site.Lairs); e.Lair = den.room; var a = Floor(den.room, den.level); Add(EvidenceKind.ShedSkin, a.cell, a.at, Vector3.up, "Shed skin", $"The skin of a hand {den.hint}, whole to the wrist and turned inside out like a glove. The nails are still in it. It is quite dry.", rng.Next(360));
                var (room, lvl) = Pick(Site.Nests); var b = Floor(room, lvl); Add(EvidenceKind.Likeness, b.cell, b.at, Vector3.up, "False likeness", $"A driving licence and four photographs under the mattress in the {Room(b.cell)}. It is {who}'s name on all of them. It is not {who}'s face on any of them.", rng.Next(360));
                Tracks("Bare footprints in the dust. They start narrow and end broad, eleven steps later, and there is only one set."); if (Chance(.6)) { var c = Floor(Pick(Site.Wet), 0); Add(EvidenceKind.ShedSkin, c.cell, c.at, Vector3.up, "Shed skin", "A strip of something thin and pale, folded and put away behind the pipe. It has eyebrows.", rng.Next(360)); }
                Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "Two pulses", $"There is a pulse in each of {who}'s wrists, and they do not agree. {char.ToUpper(he[0]) + he[1..]} has two, or {he} has copied one twice.", fits: Catalog.Bit(EntityKind.Shapeshifter), skill: Expertise.Physician, code: "Subject's got two pulses. Out of step.", onOccupant: true, stress: 22);
                Add(EvidenceKind.Behaviour, e.Cell, default, Vector3.up, "Learned by heart", $"Ask {who} the same thing twice and the same words come back, with the same pause in the same place. {char.ToUpper(he[0]) + he[1..]} is not remembering. Somebody taught {him} the answer, or {he} taught it to {him}self.", fits: Catalog.Mask(EntityKind.Shapeshifter, EntityKind.Possession), skill: Expertise.Detective, code: "Subject's reciting. Word for word.", onOccupant: true, stress: 14);
                return;
            }
            var haunts = Layout.HauntRooms; var haunt = Pick(haunts); e.Lair = Map.RoomOf(haunt); e.Haunt = System.Array.IndexOf(haunts, haunt); e.Cell = Nearest(haunt, _ => true); var at = Floor(e.Lair, haunt.L);
            if (e.Kind == EntityKind.Banshee)
            {
                Add(EvidenceKind.Tremor, at.cell, at.at, Vector3.up, "Standing tone", $"A tumbler of water on the floor of the {Room(at.cell)}, and rings in it that never reach the edge. The glass gives a note when you bend over it: high, and going on.").Returns = true;
                var w = Wall(x => x.Cell.L == haunt.L); Add(EvidenceKind.ShiveredGlass, w.Cell, Foot(w), Vector3.up, "Shivered glass", "Glass on the floor below the frame, all of it outward, in a star. Nothing was thrown. It went from the middle.", rng.Next(360));
                var v = Wall(x => x.Cell.L != haunt.L || x.Cell.L == 0); Add(EvidenceKind.ShiveredGlass, v.Cell, Foot(v), Vector3.up, "Shivered glass", $"A mirror, cracked from the centre in eleven rays. {(occ != null ? $"{who} says it went in the night, and that somebody was crying when it did." : "The screws in the frame have worked themselves out.")}", rng.Next(360)); Birds("Seven starlings under the wall, wings half open. No wound on any of them, and a thread of blood at the ear.");
            }
            else
            {
                var w = Wall(x => Map.RoomOf(x.Cell) == e.Lair); bool own = Map.RoomOf(w.Cell) == e.Lair; var s = own ? (w.Cell, w.At) : at; Add(EvidenceKind.LooseShadow, s.Item1, s.Item2, own ? w.Normal : Vector3.up, "Loose shadow", $"The shadow of somebody standing, in the {Room(s.Item1)}. Walk past it with a light and it does not turn. It was not cast by anything. It is only waiting there.").Returns = own;
                foreach (var p in Shuffled(Map.Lamps.Where(p => !p.Outdoor && Map.RoomOf(p.Cell) != e.Lair)).Take(1 + rng.Next(2))) { p.Blown = true; var c = Nearest(p.Cell, _ => true); Add(EvidenceKind.DrainedLamp, c, Layout.World(c) + Vector3.up * .012f, Vector3.up, "Drained lamp", $"The {p.Name}: the filament is whole and there is current at the socket. It gives no light at all. The glass is cold enough to stick to a finger.", rng.Next(360)); }
                Map.RelightLamps(); Birds("Swallows on the ground below the eaves, frozen, on a night with no frost."); if (Chance(.5)) { var p = Layout.HauntRooms.Where(x => Map.RoomOf(x) != e.Lair).ToList(); if (p.Count > 0) { var q = Pick(p); var c = Floor(Map.RoomOf(q), q.L); Add(EvidenceKind.LooseShadow, c.cell, c.at, Vector3.up, "Loose shadow", "A long shadow across the boards, from a window that is on the other side of the building. It was here and has moved on.", rng.Next(360)); } }
            }
            if (occ != null) Add(EvidenceKind.Innocent, e.Cell, default, Vector3.up, "Honest witness", $"{who} is frightened and telling the truth. Whatever is in here, it is not {him}.", onOccupant: true, code: "Subject's clean. Scared stiff.");
            void Birds(string text) { var c = Nearest(Pick(Layout.Remains), _ => true); Add(EvidenceKind.FallenBirds, c, Layout.World(c) + Vector3.up * .01f, Vector3.up, "Fallen birds", text, rng.Next(360)); }
            Vector3 Foot(Layout.WallMark w) => new Vector3(w.At.x, Layout.World(w.Cell).y + .012f, w.At.z) + w.Normal * .45f;
        }
        void Tracks(string text)
        {
            var from = Nearest(Site.TrailFrom, _ => true); var to = Floor(Pick(Site.TrailTo), 0).cell; var path = Map.Reach(from, 40).PathTo(to); if (path.Count < 2) path = new List<Cell> { from, to }; int i = path.Count * 2 / 3; var c = path[i]; var prev = path[Mathf.Max(0, i - 1)];
            Add(EvidenceKind.OddTracks, c, Layout.World(c) + Vector3.up * .012f, Vector3.up, "Mismatched tracks", text, Mathf.Atan2(c.X - prev.X, c.Z - prev.Z) * Mathf.Rad2Deg);
        }

        // ---- before anybody has shown themselves -----------------------------------------------------------------------------

        /// <summary>Called out of the room it keeps to, it comes at once and the team has the first move.</summary>
        bool Calls(Hunter h) => Roomed && (Map.RoomOf(h.Cell) == Entity.Lair && !Map.Outdoors(h.Cell) || h.Cell.L == Entity.Cell.L && h.Cell.Flat(Entity.Cell) <= 5 && Map.Sight(h.Cell, Entity.Cell));

        void BansheeCalm() { if (Chance(Cfg.KeenChance + Aggression / 400f)) Keen(); }
        /// <summary>She is heard. It gives away the room, and a recorder within earshot takes it down.</summary>
        void Keen()
        {
            var e = Entity; Emit(Ev.Keen, 0, to: e.Cell, text: Pick(new[] { $"Somewhere in the {Layout.NameOf(e.Cell)}, a woman is crying.", $"One low note from the {Layout.NameOf(e.Cell)}. The glasses take it up.", $"Somebody is singing somebody to sleep in the {Layout.NameOf(e.Cell)}. It is not that kind of sleep." }));
            if (Listening() is { } rec) Once("Mourning, on tape", rec, Catalog.Bit(EntityKind.Banshee), "Played back it makes the glasses ring, and there is no breath in it anywhere. Only a banshee sounds like that."); if (Active.FirstOrDefault(h => h.Cell.Dist(e.Cell) <= Cfg.VoiceRange) is { } ear) Once("A voice in an empty room", ear, Catalog.Mask(EntityKind.Banshee, EntityKind.Ghost, EntityKind.Possession), "Voices without anybody to go with them: a ghost, a banshee, or what speaks through a host."); if (!SeenAtHome && Active.Any(h => h.Cell.Dist(e.Cell) <= Cfg.VoiceRange)) { SeenAtHome = true; Log($"Heard: {Layout.NameOf(e.Cell)}", "A voice, where nobody is. It always comes from the same place.", e.Cell); CheckHaunt(); }
        }
        /// <summary>Whoever carries a phase recorder within earshot. Walls do not matter to it.</summary>
        Hunter Listening() => Active.FirstOrDefault(h => h.Cell.Dist(Entity.Cell) <= Cfg.VoiceRange && h.Find(ItemKind.PhaseRecorder) != null);
        void Hears()
        {
            if (Voice || Listening() is not { } h) return; Voice = true; Emit(Ev.Voice, h.Id, to: h.Cell);
            Radio(h.Id, "Tape's rolling. I have all of it.", $"{h.Name}'s phase recorder has taken the cry down. Now it can be played back against her.", true);
        }
        readonly HashSet<string> noted = new();
        /// <summary>Something that happened in front of them, counted as a finding the first time.</summary>
        void Once(string what, Hunter by, int fits, string why) { if (Identified == null && noted.Add(what)) { int was = Candidates; Tested(what, by, fits, why, true); if (Candidates != was) Assess(); } }
        void ShadowCalm()
        {
            if (!Chance(Cfg.DimChance + Aggression / 400f)) return; var e = Entity; var p = Map.Lamps.Where(l => l.Shines && !l.Outdoor && l.Cell.L == e.Cell.L && l.Cell.Flat(e.Cell) < 14).OrderBy(l => l.Cell.Flat(e.Cell)).FirstOrDefault(); if (p == null) return;
            p.On = false; Map.RelightLamps(); Emit(Ev.Flicker, p.Id, to: p.Cell); Emit(Ev.Lamp, p.Id, to: p.Cell, other: -1); Emit(Ev.Meddle, -1, to: p.Cell, text: $"The {p.Name} goes brown, then red, then out. Nobody touched it."); if (Active.FirstOrDefault(h => h.Cell.Dist(p.Cell) <= 16) is { } w) Once("A lamp that was put out", w, Catalog.Mask(EntityKind.Ghost, EntityKind.Shadow), "The switch is still on and the bulb is whole. Ghosts empty a lamp in passing, and a shadow does it on purpose."); if (Map.RoomOf(p.Cell) == e.Lair && Noticed(p.Cell)) { SeenAtHome = true; CheckHaunt(); }
        }

        // ---- plans ----------------------------------------------------------------------------------------------------------

        void PlanThing(Plan was)
        {
            var e = Entity;
            if (e.Kind == EntityKind.Shapeshifter) e.Plan = e.Prey < 0 || !e.Masked && was != Plan.Stalk && !Cornered ? Plan.Stalk : Plan.Attack;
            else if (e.Kind == EntityKind.Banshee) e.Plan = Plan.Attack;
            else { e.Prey = Active.Where(h => !h.Hidden).OrderBy(h => h.Cell.Dist(e.Cell) - (LightAt(h.Cell) == Light3.Dark ? 6 : 0) - (Alone(h) ? 4 : 0) + (Map.LampLight(h.Cell) == Light3.Lit ? 5 : 0)).FirstOrDefault()?.Id ?? -1; e.Plan = e.Prey < 0 ? Plan.Stalk : Map.LampLight(Hunters[e.Prey].Cell) == Light3.Lit ? Plan.Snuff : Plan.Attack; }
        }
        string ThingPlan
        {
            get
            {
                var e = Entity; var p = Prey; bool off = e.Is(Status.Disrupted), held = e.Is(Status.Restrained);
                if (e.Kind == EntityKind.Banshee) return e.Breath switch
                {
                    Breath.Drawing => $"She is drawing breath. When this turn ends she cries: everybody in her sight within {Range():0} m is stunned, and wounded within {Deadly:0}. {(Voice ? "Break her breath with a resonance projector or a disruption charge, put a wall or a shut door between you, or brace." : "Her cry is not on the tape yet, and it is needed once, so let it come: put a wall or a shut door between you, or brace.")}",
                    Breath.Spent => $"She is out of breath, and silent. {(off ? "Disrupted, she cannot draw another next turn either." : "Next turn she draws breath again.")} {(Voice ? "This is the moment." : "Her cry is not on the tape yet, so the next one has to come.")}",
                    _ => off ? "She has turned to you, and cannot draw breath next turn." : "She has turned to you and has not begun: this is not being out of breath, and no opening. Next turn she draws breath, and a turn later she cries.",
                };
                if (off) return e.Kind == EntityKind.Shapeshifter ? "Its skin is crawling. It can neither strike nor change next turn." : "It is thin as smoke. It will not strike or touch a lamp next turn.";
                if (held) return "It is held where it stands. It can only strike someone right beside it.";
                if (e.Kind == EntityKind.Shapeshifter) return e.Masked ? p == null ? $"It is wearing {e.FaceName}'s face and looking for somebody." : $"It is walking towards {p.Name} with {e.FaceName}'s face on. Nobody holding something ready will act in time." : e.Plan == Plan.Stalk ? "It wants to be out of your sight, and somebody else. Keep it in view, corner it, or hold it." : p != null ? $"It is coming for {p.Name} as it is." : "It is looking for a way out of your sight.";
                return p == null ? "It is spreading through the dark." : e.Plan == Plan.Snuff ? $"It cannot reach {p.Name} through the lamplight. It means to put the lamp out." : $"It is coming for {p.Name} along the dark side of the room{(Alone(p) ? ", and nobody is near" : "")}.";
            }
        }

        // ---- the shapeshifter -------------------------------------------------------------------------------------------------

        void ShifterTurn()
        {
            var e = Entity; if (Stopped("tears at")) return; float speed = Cfg.ShifterSpeed * Slowed;
            if (!e.Masked && e.Plan == Plan.Stalk) { if (EntityVisible && !Cornered) Slip(speed); if (!EntityVisible) { WearFace(); return; } }
            var t = Quarry(); if (t == null) return; Approach(t, speed); if (StillOn(t)) Strike(t, e.Masked ? "turns on" : "tears at");
        }
        void WearFace()
        {
            var e = Entity; var l = Active.Select(h => (h.Who.Avatar, h.Name)).ToList(); if (Case.Occupant is { } o) l.Add((o.Avatar, o.Name.Split(' ')[0])); l.RemoveAll(x => x.Name == e.FaceName); if (l.Count == 0) l.Add(("Guest", "a stranger")); (e.Face, e.FaceName) = l[rng.Next(l.Count)]; bool lost = e.Marked; e.Masked = true; e.Marked = false;
            Emit(Ev.Mask, 1, to: e.Cell, text: e.Face, text2: e.FaceName, seen: false); Radio(-1, null, $"Nobody had eyes on it. It is somebody else now: it looks like {e.FaceName}.{(lost ? " What the stabiliser had set came off with the old face." : "")}", true);
        }
        /// <summary>The face will not stay on. From here it can be set, for as long as somebody keeps it in view.</summary>
        void Unmask(Hunter by)
        {
            var e = Entity; e.Masked = false; /* what took the face off goes with it */ string was = e.FaceName; foreach (var s in AllStatus) if (s != Status.Restrained && e.Is(s)) { e.Drop(s); Emit(Ev.Status, (int)s, to: e.Cell, value: 0); }
            Emit(Ev.Mask, 0, to: e.Cell, text: was, seen: true, other: by?.Id ?? -1); Log("Its own shape", $"{was}'s face came off it. Underneath it is long, unfinished and the colour of candle wax.", e.Cell, true);
            Radio(by?.Id ?? -1, "That's not a person. That was never a person.", $"{was}'s face slides off. This is what it looks like, and in this shape the form stabiliser can set it. Keep it in sight: hidden from everybody, it puts on another.", true);
        }

        // ---- the banshee --------------------------------------------------------------------------------------------------------

        /// <summary>How far the cry carries: half as far when she has been blinded.</summary>
        /// <summary>Not one charge left on anybody's belt.</summary>
        public bool Spent { get { foreach (var h in Hunters) if (h.Active) foreach (var g in h.Gear) if (g.Field && g.Charges != 0) return false; return true; } }
        public float Range() => (Cfg.CryRange + Mathf.Min(Cries, Cfg.CryGrowth) * Cfg.CryGrows) * (Entity.Blinded ? .5f : 1);
        /// <summary>Within this she wounds. Every cry carries farther than the one before.</summary>
        float Deadly => Cfg.CryWounds + Mathf.Min(Cries, Cfg.CryGrowth) * Cfg.CryGrows; public int Cries { get; private set; }
        void BansheeTurn()
        {
            var e = Entity;
            if (e.Breath == Breath.Drawing) { if (e.Is(Status.Disrupted)) Spend("The breath goes out of her with no sound in it."); else Cry(); return; }
            if (e.Is(Status.Disrupted)) { Emit(Ev.Message, -1, to: e.Cell, text: "She opens her mouth, and closes it again."); return; }
            if (!e.Is(Status.Restrained)) Glide(); e.Breath = Breath.Drawing; Emit(Ev.Breath, 1, to: e.Cell, seen: true, text: "She draws a breath that goes on far too long.");
            Radio(-1, null, $"She is drawing breath in the {Layout.NameOf(e.Cell)}. You have this turn: {(Voice ? "break it, " : "")}get out of her sight, or brace.{(Voice ? "" : " The recorder needs to hear this one.")}", true); Reactions();
        }
        /// <summary>To wherever she has most of them before her, and nobody at her elbow.</summary>
        void Glide()
        {
            var e = Entity; var f = Map.Reach(e.Cell, Cfg.BansheeGlide * Slowed, Barred); Cell best = e.Cell; float bs = float.MinValue; var all = Active.Where(h => !h.Hidden).ToList();
            foreach (var kv in f.Cost) { var c = kv.Key; if (TacticalMap.IsStair(c) || Occupied(c) && c != e.Cell) continue; float s = -kv.Value * .06f; foreach (var h in all) { float d = h.Cell.Flat(c); if (h.Cell.L == c.L && d <= Cfg.CryRange && Map.Sight(c, h.Cell)) s += d < 2 ? .4f : 1; else s -= h.Cell.Dist(c) * .02f; } if (s > bs) { bs = s; best = c; } }
            foreach (var c in f.PathTo(best)) { StepEntity(c); if (Halted) return; }
        }
        void Cry()
        {
            var e = Entity; float reach = Range(); Emit(Ev.Cry, 0, to: e.Cell, value: reach, seen: true); Hears(); if (!Voice && Active.FirstOrDefault(h => h.Find(ItemKind.PhaseRecorder) != null) is { } deaf) Radio(deaf.Id, "Too far off. I have nothing.", $"{deaf.Name} was {Math.Ceiling(deaf.Cell.Dist(e.Cell)):0} m away, and the recorder hears {Cfg.VoiceRange:0}. There is nothing of that cry on the tape.", true); bool soft = e.Is(Status.Staggered), any = false;
            foreach (var h in Active.ToList())
            {
                float d = h.Cell.Flat(e.Cell); if (h.Hidden || d > reach || !Map.Sight(e.Cell, h.Cell)) { if (!h.Hidden && h.Cell.Dist(e.Cell) <= reach + 4) Emit(Ev.Message, h.Id, to: h.Cell, text: $"{h.Name} feels it through the wall, and no worse than that."); continue; }
                any = true; if (h.Guard) { h.Guard = false; Emit(Ev.Guard, h.Id, to: h.Cell, value: 2, text: $"{h.Name} has both hands over {(h.Who.Female ? "her" : "his")} ears, and keeps on {(h.Who.Female ? "her" : "his")} feet."); if (d <= Deadly) { h.Dazed = Mathf.Max(h.Dazed, 1); Emit(Ev.Dazed, h.Id, to: h.Cell, text: $"{h.Name} is still on both feet, and hears nothing but one note."); } continue; }
                h.Dazed = Mathf.Max(h.Dazed, d <= Deadly ? 2 : 1); bool dropped = h.Ready != null; h.Ready = null; h.Braced = null; Emit(Ev.Dazed, h.Id, to: h.Cell, text: $"{h.Name} cannot hear, and cannot think.{(dropped ? $" What {(h.Who.Female ? "she" : "he")} was holding ready is on the floor." : "")}"); if (h.TorchOn && h.TorchDead == 0 && d <= Deadly) { h.TorchDead = 1; Emit(Ev.TorchFail, h.Id, to: h.Cell); }
                if (d <= Deadly && !soft) Wound(h, 1, $"The cry goes through {h.Name} like cold water.");
            }
            foreach (var p in Map.Lamps) if (p.Shines && p.Cell.L == e.Cell.L && p.Cell.Flat(e.Cell) < reach) Emit(Ev.Flicker, p.Id, to: p.Cell); RelightTorches(); e.Marked = false; Cries++; Spend(any ? "Then it is over, and she has nothing left." : "She cries at an empty room, and has nothing left.");
        }
        void Spend(string how) { var e = Entity; e.Breath = Breath.Spent; Emit(Ev.Breath, 0, to: e.Cell, text: how, seen: true); Radio(-1, null, $"{how} She is out of breath: one opening, until she moves again.", true); }

        // ---- the shadow ---------------------------------------------------------------------------------------------------------

        /// <summary>Every step it could take ends in lamplight or a flashlight.</summary>
        public bool NowhereDark { get { var e = Entity; if (!e.Hostile) return false; foreach (var c in Map.Reach(e.Cell, 3, Barred).Cost.Keys) if (c != e.Cell && LightAt(c) == Light3.Dark) return false; return !Map.Outdoors(e.Cell); } }

        void ShadowTurn()
        {
            var e = Entity; if (Stopped("closes on")) return;
            if (e.Marked) { if (EntityVisible) e.Circled = 0; else if (++e.Circled >= Cfg.WoundCloses) { e.Marked = false; e.Circled = 0; Radio(-1, null, "It has lain in the dark long enough. Where the arc caught it, it has mended.", true); } }
            float speed = Cfg.ShadowSpeed * Slowed * (torchLight[e.Cell.L, e.Cell.X, e.Cell.Z] > 0 ? .7f : 1);
            if (Map.LampLight(e.Cell) == Light3.Lit) { bool gone = Slip(speed); Emit(Ev.Message, -1, to: e.Cell, text: gone ? "The lamp drives it off along the wall." : "It folds up small under the lamp, and cannot get out from under it."); return; }
            if (Prey is not { Active: true, Hidden: false } t && (t = Target(false)) == null) return;
            if (Map.LampLight(t.Cell) == Light3.Lit) { Snuff(t, speed); return; }
            Creep(c => Map.Touching(c, t.Cell), t.Cell, speed); if (e.Neutralized || e.Broken || !StillOn(t)) return; bool guarded = t.Guard; Strike(t, "closes on"); if (!guarded && t.Active && t.TorchOn && t.TorchDead == 0) { t.TorchDead = 2; Emit(Ev.TorchFail, t.Id, to: t.Cell); RelightTorches(); }
        }
        void Snuff(Hunter t, float speed)
        {
            var e = Entity; var lamp = Map.Lamps.Where(p => p.Shines && p.Cell.L == t.Cell.L && p.Cell.Flat(t.Cell) <= p.Radius).OrderBy(p => p.Cell.Flat(e.Cell)).FirstOrDefault(); if (lamp == null) return;
            Creep(c => c.L == lamp.Cell.L && c.Flat(lamp.Cell) <= lamp.Radius + 1.5f && Map.Sight(c, lamp.Cell), lamp.Cell, speed); if (Halted) return;
            if (e.Cell.L == lamp.Cell.L && e.Cell.Flat(lamp.Cell) <= lamp.Radius + 1.5f && Map.Sight(e.Cell, lamp.Cell)) { lamp.On = false; Map.RelightLamps(); Emit(Ev.Lamp, lamp.Id, to: lamp.Cell, other: -1); Radio(-1, null, $"It leans on the edge of the light, and the {lamp.Name} goes out. The switch still works.", true); }
        }
        /// <summary>As near as it can come without touching lamplight.</summary>
        void Creep(System.Func<Cell, bool> there, Cell to, float speed)
        {
            var e = Entity; if (there(e.Cell)) return; var f = Map.Reach(e.Cell, 60, c => Barred(c) + (Occupied(c) && c != e.Cell ? float.PositiveInfinity : 0)); Cell best = e.Cell; float bc = float.MaxValue, bd = e.Cell.Dist(to); bool goal = false;
            foreach (var kv in f.Cost) { if (there(kv.Key) && kv.Value < bc) { bc = kv.Value; best = kv.Key; goal = true; } else if (!goal && kv.Key.Dist(to) < bd) { bd = kv.Key.Dist(to); best = kv.Key; } }
            foreach (var c in f.PathTo(best)) { if (f.Cost[c] > speed + .01f) break; StepEntity(c); if (Halted) return; }
        }

        // ---- what the team does to them -------------------------------------------------------------------------------------------

        /// <summary>Something has just been put on it: a face may slip, a breath may break.</summary>
        void ThingShaken(Status s, Hunter by)
        {
            var e = Entity; if (!Uncanny || !e.Hostile) return;
            if (e.Kind == EntityKind.Banshee && e.Breath == Breath.Drawing && s == Status.Disrupted) Spend(Voice ? "Her breath breaks." : "Her breath breaks. There was no cry, and nothing is on the tape.");
            if (e.Kind == EntityKind.Shapeshifter && e.Masked && AllStatus.Count(x => e.Is(x)) + (Cornered ? 1 : 0) >= Cfg.OtherOpenings) Unmask(by);
        }
        /// <summary>Why its own countermeasure would be wasted on it right now, or null.</summary>
        string ThingRefuses(Gear g)
        {
            var e = Entity; if (!e.Hostile) return null;
            if (g.Kind == ItemKind.FormStabiliser && e.Masked && e.Kind == EntityKind.Shapeshifter) return $"It is wearing {e.FaceName}'s face, and that is the shape it would keep. Force it out first: {Cfg.OtherOpenings} openings at once.";
            return g.Kind == ItemKind.PhaseRecorder && e.Kind == EntityKind.Banshee && !Voice ? $"Her cry is not on the tape yet. The recorder has to hear one all the way through, within {Cfg.VoiceRange:0} m; a wall in between does no harm." : null;
        }
        void ThingOdds(Hunter h, Gear g, bool reaction, Odds o)
        {
            int n = OpeningCount(reaction, h); bool done = n >= OpeningsNeeded; float room = Mathf.Pow(Cfg.OpeningEvade, n); if (!done) o.OnHit = UseResult.Wounded; o.Note = ThingNote(reaction, h);
            switch (g.Kind)
            {
                case ItemKind.PhaseRecorder: o.Hit = done ? 1 : Mathf.Min(.95f, Catalog.RecorderHold(g.Rarity) + n * Cfg.RecorderOpening); break;
                case ItemKind.ArcLantern: o.Hit = 1; o.Evade = done ? 0 : Catalog.ArcSlip(g.Rarity) * room; break;
                default: if (done && h.Cell.Dist(Entity.Cell) <= Cfg.SureRange) o.Hit = 1; o.Evade = done ? 0 : Catalog.StabiliserSlip(g.Rarity) * room; break;
            }
        }
        string ThingNote(bool reaction, Hunter h)
        {
            var on = Openings(reaction, h).Where(o => o.On).Select(o => o.Name.ToLowerInvariant()).ToList(); string have = on.Count == 0 ? "No opening" : $"Openings: {string.Join(", ", on)}"; if (on.Count >= OpeningsNeeded) return have;
            return $"{have}. This would {Entity.Kind switch { EntityKind.Banshee => "silence her for a turn and leave one opening", EntityKind.Shadow => "scorch it and drive it off, which is one opening", _ => "half set it and drive it off, which is one opening" }}; it takes {OpeningsNeeded} at once to finish it";
        }
        /// <summary>The countermeasure of one of these three has been used on it. True when that has been told and dealt with here.</summary>
        bool ThingUsed(Hunter h, UseResult r)
        {
            var e = Entity; var k = e.Kind;
            switch (r)
            {
                case UseResult.Miss: Radio(h.Id, k == EntityKind.Banshee ? "Tape's slipping. Lost her." : "Missed. Missed!", k == EntityKind.Banshee ? $"The tape is a hair out of step, and the two voices only sound like two voices. {OpeningsNeeded} openings at once hold her still for it, and then it cannot miss." : $"{h.Name} misses."); return true;
                case UseResult.Evaded: Radio(h.Id, k == EntityKind.Shadow ? "It went round the light." : "It won't hold still.", k == EntityKind.Shadow ? "The shadow slides out along the edge of the arc. A beam, a lamp or a flash leaves it less room to go to." : "It squirms out of the field, joint by joint. Every opening leaves it less to squirm with."); return true;
                case UseResult.Wounded:
                    e.Marked = true; e.Circled = 0; if (k == EntityKind.Banshee) { e.Breath = Breath.Spent; Emit(Ev.Breath, 0, to: e.Cell, seen: true); }
                    Radio(h.Id, k switch { EntityKind.Banshee => "That shut her up. Not for long.", EntityKind.Shadow => "Burned a piece out of it.", _ => "Part of it's set. It's dragging that." }, $"{k switch { EntityKind.Banshee => "Her own voice stops her mouth: she is spent for now, and out of tune until she has cried again.", EntityKind.Shadow => $"The arc has burned a hole in it. It mends if it lies in the dark for {Cfg.WoundCloses} turns.", _ => "One arm has gone hard as plaster. That lasts until it takes another face." }} That is one opening. Finishing it takes {OpeningsNeeded} at once.", true);
                    if (k == EntityKind.Banshee) Announce(); else BreakAway(); return true;
                case UseResult.Neutralized:
                    Neutralize(h, k switch { EntityKind.Banshee => $"{h.Name} plays her voice back at her. The two notes meet, and there is no sound at all, and then there is no one there.", EntityKind.Shadow => $"{h.Name} strikes the arc. For two seconds nothing in the {Layout.NameOf(e.Cell)} has a dark side, and then the lamps are only lamps again.", _ => $"{h.Name} closes the field. It stops halfway through becoming somebody, and stays like that." }); return true;
            }
            return false;
        }
    }
}
