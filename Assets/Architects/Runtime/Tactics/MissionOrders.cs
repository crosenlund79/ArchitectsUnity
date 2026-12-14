using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>What the player may order. Costs come from <see cref="MissionConfig"/>; anything refused says why.</summary>
    public sealed partial class Mission
    {
        // ---- movement ----------------------------------------------------------------------------------------

        public float StrideOf(Hunter h) => h.Carrying != null ? Cfg.StrideCarrying : h.Hp == 1 ? Cfg.StrideHurt : Cfg.StridePerAp;
        public TacticalMap.Field ReachOf(Hunter h) => Map.Reach(h.Cell, h.Stride + h.Ap * StrideOf(h), c => Guest.Cell == c && GuestVisible ? float.PositiveInfinity : 0);
        public int MoveCost(Hunter h, float metres) => Mathf.Max(0, Mathf.CeilToInt((metres - h.Stride - .01f) / StrideOf(h)));
        public bool Occupied(Cell c, Hunter except = null) => Hunters.Any(o => o != except && o.Present && o.CarriedBy == null && o.Cell == c);

        /// <summary>Walks as far as the order allows. Stops early when the Guest comes into view; unused stride is kept.</summary>
        public bool Move(Hunter h, Cell to)
        {
            if (Over || !h.Active || to == h.Cell || Occupied(to, h)) return false;
            var f = ReachOf(h); var path = f.PathTo(to); if (path.Count == 0) return false;
            if (h.Hidden) { h.Hidden = false; Emit(Ev.Hide, h.Id, to: h.Cell, value: 0); }
            bool saw = GuestVisible; float prev = 0, walked = 0;
            foreach (var c in path)
            {
                float step = f.Cost[c] - prev; prev = f.Cost[c]; walked += step;
                while (h.Stride + .001f < step) { if (h.Ap == 0) return true; h.Ap--; h.Stride += StrideOf(h); }
                h.Stride -= step;
                if (Map.DoorBetween(h.Cell, c) is { Open: false } d) SetDoor(d, true, h.Id);
                var from = h.Cell; h.Cell = c; if (from.L == c.L) h.Facing = Mathf.Repeat(Mathf.Atan2(c.X - from.X, c.Z - from.Z) * Mathf.Rad2Deg, 360);
                if (h.Carrying != null) h.Carrying.Cell = c;
                if (h.Held != null) h.Held.Cell = c;
                Emit(Ev.Step, h.Id, from, c); RelightTorches(); NoticeGuest(); RevealNearby(h);
                if (!saw && GuestVisible && !Occupied(c, h)) { Emit(Ev.Message, h.Id, c, c, text: $"{h.Name} stops."); break; }
                saw = GuestVisible;
            }
            Noise(h.Cell, walked > 10 ? 7 : 4); Disturb(walked * .04f); return true;
        }

        void SetDoor(Door d, bool open, int by)
        {
            foreach (var g in Map.Doors) if (g == d || d.Garage && g.Garage) { g.Open = open; Emit(Ev.Door, g.Id, g.A, g.B, open ? 1 : 0, other: by); }
            Map.RelightLamps(); RelightTorches(); if (by >= 0) Noise(d.A, 5);
        }

        public void Face(Hunter h, float yaw)
        {
            if (Over || !h.Active || h.Hidden) return;
            h.Facing = Mathf.Repeat(yaw, 360); Emit(Ev.Face, h.Id, value: h.Facing); RelightTorches(); NoticeGuest(); RevealNearby(h);
        }

        /// <summary>Physical things are noticed simply by looking at them in some light.</summary>
        void RevealNearby(Hunter h)
        {
            foreach (var k in Keepsakes)
                if (!k.Seen && k.Cell.Flat(h.Cell) < 9 && SeesItem(h, k.Cell)) { k.Seen = true; Emit(Ev.Message, h.Id, h.Cell, k.Cell, text: $"{k.Name}, {k.Slot.Where}. Somebody has set it apart."); }
            if (Disturbance > 62) foreach (var c in Clues)
                if (c.Kind == ClueKind.Sigil && !c.Revealed && c.Cell.Flat(h.Cell) < 6 && SeesItem(h, c.Cell)) { c.Revealed = true; Emit(Ev.Clue, c.Id, to: c.Cell, text: "Writing bleeds through the wall", at: c.At); }
        }
        /// <summary>Has anyone a lit, clear view of this cell right now?</summary>
        public bool Noticed(Cell c) { foreach (var h in Hunters) if (h.Active && !h.Hidden && SeesItem(h, c)) return true; return false; }
        bool SeesItem(Hunter h, Cell c) => h.Cell.L == c.L && InArc(h, c, 12, Cfg.ViewHalfAngle) && LightNear(c) != Light3.Dark && Map.Sight(h.Cell, c);
        /// <summary>Furniture cells are solid, so ask the open cells around them too.</summary>
        Light3 LightNear(Cell c)
        {
            var best = LightAt(c);
            for (int i = 0; i < 4 && best == Light3.Dark; i++) { var n = c.Step(i == 0 ? 1 : i == 1 ? -1 : 0, i == 2 ? 1 : i == 3 ? -1 : 0); if (TacticalMap.In(n) && Map.Touching(c, n)) best = LightAt(n); }
            return best;
        }

        // ---- the list of things a hunter can do ----------------------------------------------------------------

        delegate Interaction Adder(string key, string label, int ap, Action act, string why = null, string help = null, Cell? at = null, Vector3? world = null, int rank = 5);

        public List<Interaction> Options(Hunter h)
        {
            var list = new List<Interaction>(); if (Over || !h.Active) return list;
            Interaction Add(string key, string label, int ap, Action act, string why = null, string help = null, Cell? at = null, Vector3? world = null, int rank = 5)
            {
                if (why == null && h.Ap < ap) why = $"Needs {ap} AP, {h.Name} has {h.Ap}.";
                if (why == null && h.Hidden && key != "hide") why = "Leave the hiding place first.";
                var i = new Interaction { Key = key, Label = label, Ap = ap, Ok = why == null, Why = why, Help = help, At = at ?? h.Cell, World = world ?? Layout.World(at ?? h.Cell) + Vector3.up, Marker = at.HasValue, Rank = rank };
                i.Do = () => { if (!i.Ok || Over) return; i.Ok = false; h.Ap -= ap; act(); RelightTorches(); NoticeGuest(); CheckOver(); };
                list.Add(i); return i;
            }
            ToolOptions(h, Add); MedicalOptions(h, Add); ItemOptions(h, Add); RiteOptions(h, Add); PlaceOptions(h, Add);
            return list.OrderBy(i => i.Rank).ToList();
        }

        void ToolOptions(Hunter h, Adder add)
        {
            foreach (var t in h.Tools)
            {
                var s = Cfg.Spec(t.Tool); string none = t.Charges == 0 ? $"{s.Name}: none left." : null, n = t.Charges > 0 ? $" ({t.Charges})" : "";
                switch (t.Tool)
                {
                    case Tool.UVLamp: add("uv", "Sweep with UV", s.Ap, () => UseUv(h, s), none, s.Help, rank: 0); break;
                    case Tool.EmfDetector: add("emf", "Read the field", s.Ap, () => UseEmf(h), none, s.Help, rank: 0); break;
                    case Tool.SpiritCamera: add("photo", "Take photograph" + n, s.Ap, () => UseCamera(h, t, s), none, s.Help, rank: 0); break;
                    case Tool.Bell: add("bell", "Ring the bell", s.Ap, () => RingBell(h), none, s.Help, rank: 0); break;
                    case Tool.Wards:
                        add("ward", "Lay ward" + n, s.Ap, () => { t.Charges--; var w = new Ward { Id = nextId++, Cell = h.Cell, Strength = Cfg.WardStrength }; Wards.Add(w); Emit(Ev.WardPlace, w.Id, to: h.Cell, other: h.Id); },
                            none ?? (Wards.Any(w => w.Cell.L == h.Cell.L && w.Cell.Flat(h.Cell) < 2.9f) ? "Too close to another ring. They cancel out." : null), s.Help, rank: 0); break;
                    case Tool.Lanterns:
                        add("lantern", "Set down lantern" + n, s.Ap, () => { t.Charges--; var l = new Lantern { Id = nextId++, Cell = h.Cell }; Lanterns.Add(l); Emit(Ev.LanternPlace, l.Id, to: h.Cell, other: h.Id); },
                            none ?? (Lanterns.Any(l => l.Cell == h.Cell && l.Lit) ? "There is already a lantern here." : null), s.Help, rank: 0); break;
                    case Tool.RiteKit:
                        if (Circle is null or { Dead: true }) add("circle", "Draw the circle" + n, Cfg.CircleAp, () => DrawCircle(h, t), none ?? (TacticalMap.IsStair(h.Cell) ? "Not on the stairs." : null), s.Help, rank: 0); break;
                }
            }
            foreach (var l in Lanterns) if (!l.Lit && Map.Touching(h.Cell, l.Cell)) { var ll = l; add("relight:" + l.Id, "Relight the lantern", 0, () => { ll.Lit = true; ll.Strain = 0; Emit(Ev.LanternPlace, ll.Id, to: ll.Cell, value: 1, other: h.Id); }, at: l.Cell, rank: 3); }
            add("torch", h.TorchOn ? "Flashlight off" : "Flashlight on", 0, () => { h.TorchOn = !h.TorchOn; Emit(Ev.Torch, h.Id, value: h.Torch ? 1 : 0); },
                h.TorchDead > 0 ? $"The flashlight is dead for {h.TorchDead} more {(h.TorchDead == 1 ? "turn" : "turns")}." : null, "Being lit lets it see you from further away. Lighting it up stops it.", rank: 7);
        }

        void PlaceOptions(Hunter h, Adder add)
        {
            foreach (var c in Clues)
            {
                if (!c.Revealed || c.Logged || !Near(h, c.Cell)) continue; var cc = c;
                add("inspect:" + c.Id, $"Examine: {c.Title.ToLowerInvariant()}", Cfg.InspectAp, () => { Disturb(Cfg.Inspect); Record(cc); }, at: c.Cell, world: c.At, rank: 1);
            }
            foreach (var d in Map.Doors)
            {
                if (d.A != h.Cell && d.B != h.Cell) continue; var dd = d; var mid = (Layout.World(d.A) + Layout.World(d.B)) / 2 + Vector3.up;
                add("door:" + d.Id, (d.Open ? "Close " : "Open ") + d.Name, Cfg.DoorAp, () => SetDoor(dd, !dd.Open, h.Id), d.Open && GuestVisible && (Guest.Cell == d.A || Guest.Cell == d.B) ? "Something is standing in the way." : null, at: d.A == h.Cell ? d.B : d.A, world: mid, rank: 6);
            }
            foreach (var p in Map.Lamps)
            {
                if (p.Switch.Flat(h.Cell) >= 1.6f || !Map.Touching(h.Cell, p.Switch)) continue; var pp = p;
                add("lamp:" + p.Id, (p.On ? "Switch off " : "Switch on ") + p.Name, Cfg.SwitchAp, () => { pp.On = !pp.On; pp.Strain = 0; Map.RelightLamps(); Emit(Ev.Lamp, pp.Id, to: pp.Cell, value: pp.Shines ? 1 : 0, other: h.Id); }, p.Blown ? "The bulb is gone." : null, at: p.Switch, world: Layout.World(p.Switch) + Vector3.up * 1.2f, rank: 6);
            }
            foreach (var s in Layout.Hides)
            {
                if (HideCell(s) != h.Cell) continue; bool prep = s.Name.StartsWith("under") || s.Name.StartsWith("behind");
                if (h.Hidden) add("hide", "Come out of hiding", 0, () => { h.Hidden = false; Emit(Ev.Hide, h.Id, to: h.Cell, value: 0); }, rank: 2);
                else add("hide", prep ? $"Hide {s.Name}" : $"Hide in the {s.Name}", Cfg.HideAp, () => { h.Hidden = true; Emit(Ev.Hide, h.Id, to: h.Cell, value: 1); }, h.Carrying != null ? "Not while carrying someone." : null, "It loses track of a hidden hunter, unless it saw them hide. From inside they cannot see or act.", rank: 2);
            }
            if (h.Cell.L == 0 && Layout.Extraction.Contains(new Vector2Int(h.Cell.X, h.Cell.Z)))
                add("leave", h.Carrying != null ? $"Leave with {h.Carrying.Name}" : "Leave in the van", 0, () => Leave(h), help: "Takes this hunter off the property for the night.", rank: 8);
        }
        void Leave(Hunter h)
        {
            h.State = Condition.Away; Emit(Ev.Away, h.Id, to: h.Cell);
            if (h.Carrying is { } o) { o.State = Condition.Away; o.CarriedBy = null; h.Carrying = null; Emit(Ev.Away, o.Id, to: h.Cell); }
            if (h.Held != null) Drop(h);
        }

        public Cell HideCell(Layout.HideSpec s) => Nearest(s.Cell, _ => true);
        /// <summary>Within arm's reach, allowing for the furniture the thing is standing on.</summary>
        public bool Near(Hunter h, Cell c) => h.Cell.L == c.L && h.Cell.Flat(c) < (Map.Walkable(c) ? 1.6f : 2.3f) && Map.Sight(h.Cell, c);

        void MedicalOptions(Hunter h, Adder add)
        {
            var kit = h.Find(Tool.MedKit); int n = kit?.Charges ?? 0; string empty = n == 0 ? "The medical kit is empty." : null;
            if (kit != null && h.Hp < Cfg.Health) add("heal:" + h.Id, $"Treat own wounds ({n})", Cfg.TreatAp, () => Heal(h, h, kit), empty, rank: 2);
            if (h.Carrying != null) add("putdown", $"Put {h.Carrying.Name} down", 0, () => PutDown(h), rank: 1);
            foreach (var other in Hunters)
            {
                var o = other; if (o == h || !o.Present || o.CarriedBy != null || !Map.Touching(h.Cell, o.Cell)) continue;
                if (o.State == Condition.Down)
                {
                    if (kit != null) add("heal:" + o.Id, $"Revive {o.Name} ({n})", Cfg.TreatAp, () => Heal(h, o, kit), empty, at: o.Cell, rank: 1);
                    if (!o.Steadied) add("steady:" + o.Id, $"Steady {o.Name}", Cfg.SteadyAp, () => { o.Steadied = true; Emit(Ev.Steady, o.Id, to: o.Cell, other: h.Id); }, help: "Stops them fading. They still need a medical kit or a way out.", at: o.Cell, rank: 1);
                    add("carry:" + o.Id, $"Carry {o.Name}", Cfg.CarryAp, () => { h.Carrying = o; o.CarriedBy = h; o.Cell = h.Cell; h.Stride = 0; Emit(Ev.Carry, h.Id, to: h.Cell, other: o.Id); }, h.Carrying != null ? "Already carrying someone." : null, "Slow going, but they do not fade while carried.", at: o.Cell, rank: 2);
                }
                else if (kit != null && o.Hp < Cfg.Health) add("heal:" + o.Id, $"Treat {o.Name} ({n})", Cfg.TreatAp, () => Heal(h, o, kit), empty, at: o.Cell, rank: 2);

                if (o.Active) foreach (var t in h.Tools) { var tt = t; string name = Cfg.Spec(t.Tool).Name; add($"give:{o.Id}:{t.Tool}", $"Give {name} to {o.Name}", Cfg.HandOverAp, () => Hand(h, o, tt), o.Tools.Count >= 4 ? $"{o.Name} cannot carry more." : null, rank: 9); }
                foreach (var t in o.Tools) { var tt = t; string name = Cfg.Spec(t.Tool).Name; add($"take:{o.Id}:{t.Tool}", $"Take {name} from {o.Name}", Cfg.HandOverAp, () => Hand(o, h, tt), h.Tools.Count >= 4 ? $"{h.Name} cannot carry more." : null, rank: 9); }
                if (h.Held != null && o.Active && o.Held == null) add("passkeep:" + o.Id, $"Pass the {h.Held.Name.ToLowerInvariant()} to {o.Name}", Cfg.HandOverAp, () => { var k = h.Held; h.Held = null; o.Held = k; k.Holder = o; k.Cell = o.Cell; Emit(Ev.KeepTake, k.Id, to: o.Cell, other: o.Id); }, rank: 4);
            }
        }
        void Hand(Hunter from, Hunter to, ToolItem t) { from.Tools.Remove(t); to.Tools.Add(t); Emit(Ev.HandOver, from.Id, other: to.Id, text: Cfg.Spec(t.Tool).Name); }
        void PutDown(Hunter h)
        {
            var o = h.Carrying; h.Carrying = null; o.CarriedBy = null;
            var spot = h.Cell; foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1) }) { var c = h.Cell.Step(dx, dz); if (Map.Walkable(c) && Map.Touching(h.Cell, c) && !Occupied(c, o)) { spot = c; break; } }
            o.Cell = spot; Emit(Ev.Drop, h.Id, to: spot, other: o.Id);
        }
        void Heal(Hunter by, Hunter h, ToolItem kit)
        {
            kit.Charges--; bool up = h.State == Condition.Down;
            if (up) { h.State = Condition.Active; h.Hp = 1; h.Ap = 1; h.Stride = 0; h.Steadied = false; } else h.Hp++;
            Emit(up ? Ev.Up : Ev.Heal, h.Id, to: h.Cell, value: h.Hp, other: by.Id);
        }

        void ItemOptions(Hunter h, Adder add)
        {
            foreach (var item in Keepsakes)
            {
                var k = item; if (k.Holder != null || k.InCircle || !Near(h, k.Cell)) continue; string n = k.Name.ToLowerInvariant();
                if (!k.Inspected) add("look:" + k.Id, $"Examine the {n}", Cfg.InspectAp, () => Examine(k), help: "Handle it closely. If it belongs to the Guest, the Guest will know.", at: k.Cell, world: k.At, rank: 1);
                if (!k.RuledOut) add("take:" + k.Id, $"Take the {n}", Cfg.TakeAp, () => Take(h, k), h.Held != null ? $"Hands full: {h.Held.Name.ToLowerInvariant()}." : null, at: k.Cell, world: k.At, rank: 3);
            }
            if (h.Held != null) add("putkeep", $"Put down the {h.Held.Name.ToLowerInvariant()}", 0, () => Drop(h), rank: 6);
        }
        void Take(Hunter h, Keepsake k)
        {
            h.Held = k; k.Holder = h; k.Cell = h.Cell; if (k == Anchor) { Disturb(Cfg.TakeKeepsake); Emit(Ev.Flicker, -1, to: h.Cell, value: 1); }
            Emit(Ev.KeepTake, k.Id, to: h.Cell, other: h.Id);
        }
        void Drop(Hunter h) { var k = h.Held; h.Held = null; k.Holder = null; k.Cell = h.Cell; k.At = Layout.World(h.Cell) + new Vector3(.25f, 0, .25f); Emit(Ev.KeepPlace, k.Id, to: k.Cell, at: k.At); }
        void Examine(Keepsake k)
        {
            bool yes = k == Anchor; k.Inspected = k.Seen = true; Disturb(yes ? Cfg.InspectKeepsake : Cfg.Inspect);
            if (!yes && !k.Touched) k.RuledOut = true; else Emit(Ev.Flicker, -1, to: k.Cell, value: .6f);
            Log(ClueKind.Keepsake, k.Name, k.RuledOut ? k.Plain + " Just an object." : k.Odd + " The Guest has handled this. Whether it brought it is another matter: check the field here, or what gathers around it.", k.Cell, !k.RuledOut); Emit(Ev.Clue, -1, to: k.Cell, text: k.Name, at: k.At);
            if (yes && Clues.Any(c => c.Points && c.Logged)) Confirm(k);
        }

        // ---- equipment ---------------------------------------------------------------------------------------

        void UseUv(Hunter h, ToolSpec s)
        {
            Disturb(Cfg.Uv); Emit(Ev.Uv, h.Id, h.Cell, value: h.Facing); int found = 0;
            foreach (var c in Clues)
            {
                if (c.Logged || c.Kind is not (ClueKind.Print or ClueKind.Sigil) || c.Cell.L != h.Cell.L || !InArc(h, c.Cell, s.Range, 42) || !Map.Sight(h.Cell, c.Cell)) continue;
                found++;   // a trail is many prints but one finding: journal each distinct observation once
                if (c.Kind == ClueKind.Sigil || !Clues.Any(o => o.Logged && o.Text == c.Text)) Record(c);
                else { c.Logged = c.Revealed = true; Emit(Ev.Clue, c.Id, to: c.Cell, at: c.At); }
            }
            if (found == 0) Emit(Ev.Message, h.Id, h.Cell, h.Cell, text: "Nothing glows here.");
        }

        public int ReadEmf(Cell c)
        {
            float best = 0;
            void Src(Cell at, float strength, float reach)
            {
                float d = at.Flat(c) + (at.L == c.L ? 0 : 5); if (at.L == c.L && d > 1.5f && !Map.Sight(c, at)) d += 2.5f;
                best = Mathf.Max(best, strength * Mathf.Clamp01(1 - Mathf.Max(0, d - 1.5f) / reach));
            }
            if (!Anchor.InCircle) Src(Anchor.Cell, 5, 9);
            if (!Guest.Banished && Guest.Dormant == 0) Src(Guest.Cell, 4.5f, 8);
            foreach (var (cell, str, _) in Layout.Decoys) Src(cell, str, 4);
            return Mathf.RoundToInt(best);
        }
        void UseEmf(Hunter h)
        {
            Disturb(Cfg.Emf); int r = ReadEmf(h.Cell); string decoy = null;
            foreach (var d in Layout.Decoys) if (d.cell.L == h.Cell.L && d.cell.Flat(h.Cell) < 3.5f && Map.Sight(h.Cell, d.cell)) decoy = d.name;
            string text = r switch { 0 => "Flat.", 1 => "Barely a whisper.", 2 => "Weak, but there.", 3 => "A clear field.", 4 => "Strong. Something is close.", _ => "Off the scale." };
            if (decoy != null && r is > 1 and < 4) text += $" The {decoy} could explain it.";
            Emit(Ev.Emf, h.Id, to: h.Cell, value: r, text: text);
            foreach (var k in Keepsakes.Where(k => k.Inspected && !k.Confirmed && !k.RuledOut && k.Cell.L == h.Cell.L && k.Cell.Flat(h.Cell) < 2.4f).ToList())
                if (r == 5 && k == Anchor) Confirm(k); else if (r < 5) { k.RuledOut = true; text += $" Not enough for the {k.Name.ToLowerInvariant()} to be what it brought."; }
            Log(ClueKind.Emf, $"EMF {r} in the {Layout.NameOf(h.Cell)}", text, h.Cell, r >= 4);
        }
        void UseCamera(Hunter h, ToolItem t, ToolSpec s)
        {
            t.Charges--; Disturb(Cfg.Photo); int found = 0;
            bool guest = !Guest.Banished && Guest.Dormant == 0 && InArc(h, Guest.Cell, s.Range, 30) && Map.Sight(h.Cell, Guest.Cell);
            Emit(Ev.Photo, h.Id, h.Cell, value: h.Facing, other: guest ? 1 : 0);
            foreach (var c in Clues) if (c.Kind == ClueKind.Orbs && !c.Logged && InArc(h, c.Cell, s.Range, 32) && Map.Sight(h.Cell, c.Cell)) { Record(c); found++; }
            if (guest)
            {
                found++; Guest.Flash = 1; Disturb(Cfg.PhotoGuest); Emit(Ev.GuestHeld, to: Guest.Cell, value: 1);
                Log(ClueKind.Sighting, "Photograph", "Tall. A Sunday suit, decades old. Where the face should be the film is smooth. It was standing perfectly still, as if posing.", Guest.Cell, true);
                Learn("flash", "It holds still for the flash", "The camera flash pins it for a moment, even in the dark.", Guest.Cell);
            }
            if (found == 0) Emit(Ev.Message, h.Id, h.Cell, h.Cell, text: "An empty room, slightly out of focus.");
        }
        void RingBell(Hunter h)
        {
            Disturb(Cfg.Bell); Emit(Ev.Bell, h.Id, h.Cell, h.Cell); Guest.Noise = (h.Cell, Turn); called = true; if (Guest.Dormant > 0) Guest.Dormant = 1;
            Learn("bell", "It answers the bell", "The bell calls it to wherever it was rung. It comes annoyed.", h.Cell);
        }

        // ---- the refusal -------------------------------------------------------------------------------------

        void DrawCircle(Hunter h, ToolItem t) { t.Charges--; Disturb(Cfg.Circle); Circle = new Circle { Id = nextId++, Cell = h.Cell }; Emit(Ev.CirclePlace, Circle.Id, to: h.Cell, other: h.Id); }

        void RiteOptions(Hunter h, Adder add)
        {
            if (Circle is not { Dead: false } c || !Near(h, c.Cell)) return; var at = Layout.World(c.Cell) + Vector3.up * .4f;
            if (c.Keepsake == null)
            {
                add("seat", h.Held != null ? $"Set the {h.Held.Name.ToLowerInvariant()} in the circle" : "Set a keepsake in the circle", Cfg.SetKeepsakeAp, () => Seat(h, c), h.Held == null ? "Needs the object it brought with it." : null, at: c.Cell, world: at, rank: 0); return;
            }
            string why = c.LastTurn == Turn ? "One refusal each turn. Let it answer." : null;
            if (c.Element == null)
                for (int i = 0; i < 3; i++)
                {
                    var e = (Element)i; string know = Minds[i] == false ? $"The evidence says it does not mind {ElementName[i]}." : Minds[i] == true ? $"The evidence says it cannot stand {ElementName[i]}." : "Nothing known about this one yet. The wrong choice costs the circle.";
                    add("verse:" + i, $"First refusal, with {ElementName[i]}", Cfg.VerseAp, () => Verse(h, e), why, know, at: c.Cell, world: at, rank: 0);
                }
            else
            {
                bool last = c.Verses == Cfg.Verses - 1; if (last && why == null && !GuestNearCircle) why = $"It must be there to be refused: within {Cfg.PresenceRange:0} m, on this floor. Call it or wait for it.";
                add("verse", last ? "Refuse it, the last time" : $"Refusal {c.Verses + 1} of {Cfg.Verses}", Cfg.VerseAp, () => Verse(h, c.Element.Value), why, "Any hunter beside the circle can speak. It will try to reach the circle and undo a refusal.", at: c.Cell, world: at, rank: 0);
            }
            add("unseat", "Take the keepsake back", Cfg.TakeAp, () =>
            {
                var k = c.Keepsake; c.Keepsake = null; c.Element = null; c.Verses = 0; k.InCircle = false; k.Holder = h; h.Held = k; k.Cell = h.Cell; Emit(Ev.KeepTake, k.Id, to: h.Cell, other: h.Id);
            }, h.Held != null ? "Hands full." : null, "Abandons the refusals spoken so far.", at: c.Cell, world: at, rank: 8);
        }
        void Seat(Hunter h, Circle c) { var k = h.Held; h.Held = null; k.Holder = null; k.InCircle = true; k.Cell = c.Cell; k.At = Layout.World(c.Cell); c.Keepsake = k; Emit(Ev.KeepPlace, k.Id, to: c.Cell, value: 1, at: k.At); }
        public bool GuestNearCircle => Circle is { Dead: false } c && !Guest.Banished && Guest.Dormant == 0 && Guest.Cell.L == c.Cell.L && Guest.Cell.Flat(c.Cell) <= Cfg.PresenceRange;

        void Verse(Hunter h, Element e)
        {
            var c = Circle; var k = c.Keepsake; c.LastTurn = Turn;
            if (k != Anchor)
            {
                Disturb(Cfg.WrongKeepsake); k.RuledOut = true; k.InCircle = false; k.At = Layout.World(c.Cell) + new Vector3(.9f, 0, 0); c.Keepsake = null;
                Emit(Ev.Verse, 0, to: c.Cell, value: -1, other: h.Id); Emit(Ev.KeepPlace, k.Id, to: c.Cell, at: k.At);
                Log(ClueKind.Rite, $"Not the {k.Name.ToLowerInvariant()}", "The words fall flat. Nothing in the house is listening. This is not what it brought.", c.Cell, true); return;
            }
            Confirm(k);
            if (c.Element != null && c.Verses == 1 && e != Refuses)
            {
                Disturb(Cfg.WrongRite); Minds[(int)e] = false; Deduce(); c.Dead = true; k.InCircle = false; k.At = Layout.World(c.Cell);
                Emit(Ev.Verse, 0, to: c.Cell, value: -2, other: h.Id); Emit(Ev.CircleDead, c.Id, to: c.Cell); Emit(Ev.KeepPlace, k.Id, to: c.Cell, at: k.At);
                Log(ClueKind.Rite, $"It laughs at {ElementName[(int)e]}", $"The circle blows out from the inside. It does not mind {ElementName[(int)e]}.", c.Cell, true); BeginHunt(); return;
            }
            c.Element = e; c.Verses++; Disturb(Cfg.Verse); Emit(Ev.Verse, c.Verses, to: c.Cell, value: c.Verses, other: h.Id); Noise(c.Cell, 40);
            if (c.Verses >= Cfg.Verses)
            {
                Guest.Banished = true; Emit(Ev.GuestBanished, to: Guest.Cell, other: h.Id); Log(ClueKind.Rite, "Refused", "It sat down. It looked at all of us in turn. Then there were only four chairs.", c.Cell, true);
            }
            else if (c.Verses == 1) Emit(Ev.Message, h.Id, h.Cell, h.Cell, text: "Somewhere in the house, something stops what it was doing.");
        }

        /// <summary>One line describing what the team is after, from what it knows.</summary>
        public string Objective
        {
            get
            {
                if (Guest.Banished) return "The house is quiet.";
                if (Circle is { Dead: false, Verses: > 0 } c) return c.Verses == Cfg.Verses - 1 ? "Refuse it one last time while it is near the circle." : $"Protect the circle. {c.Verses} of {Cfg.Verses} refusals spoken.";
                var known = Keepsakes.Find(k => k.Confirmed); int mind = Array.IndexOf(Minds, true);
                if (known != null && mind >= 0) return $"Seat the {known.Name.ToLowerInvariant()} in a circle and refuse it with {ElementName[mind]}.";
                if (known != null) return "Learn what it cannot stand: salt, iron or flame.";
                if (Keepsakes.Any(k => k.Inspected && !k.RuledOut)) return "Corroborate a handled object: a field of 5 beside it, orbs around it, or a trail that ends at it.";
                return mind >= 0 ? $"It cannot stand {ElementName[mind]}. Find the object it brought into the house." : "Find what it brought into the house, and what it cannot stand.";
            }
        }
    }
}
