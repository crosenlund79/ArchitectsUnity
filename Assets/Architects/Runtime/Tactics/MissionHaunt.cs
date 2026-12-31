using System.Collections.Generic;
using System.Linq;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>How sure the team is of the room a ghost keeps returning to.</summary>
    public enum Haunting { Suspected, Confirmed }
    /// <summary>The room, how sure we are, and the signs that say so.</summary>
    public sealed record Haunted(Cell Cell, string Room, Haunting State, IReadOnlyList<string> Signs);
    /// <summary>Where it was last seen to show itself. Provoked or raging it comes to people instead, and then the place says nothing about its room.</summary>
    public sealed record Sighting(Cell Cell, string Room, int Turn, int Strength, bool Drawn) { public string Clarity => Strength switch { 0 => "faint", 1 => "clear", _ => "full" }; }
    /// <summary>What an EMF meter says right now: 0 to 4, and roughly which way. Up and Down mean the floor above or below. Never a cell.</summary>
    public readonly struct Needle { public readonly int Level; public readonly Vector2 Way; public readonly bool Up, Down; public Needle(int level, Vector2 way, bool up, bool down) { Level = level; Way = way; Up = up; Down = down; } public bool Here => Level >= 4; }

    /// <summary>
    /// Working out where a ghost is to be waited for (M008). Its room is drawn with the case and never changes, not between turns and not between visits. This part only
    /// keeps what the team has seen of it apart: a room they suspect, a room they are sure of, and the place it last appeared.
    /// </summary>
    public sealed partial class Mission
    {
        public Sighting LastSeen { get; private set; } /// <summary>It has been seen in its room of its own accord, tonight or on an earlier night.</summary>
        public bool SeenAtHome { get; private set; }
        Haunting? hauntTold; /// <summary>The rooms somebody has stood in, by their letter in the layout: what the station can draw a plan of afterwards.</summary>
        public readonly HashSet<char> Walked = new();

        /// <summary>The room it returns to, as far as the team can tell, or null. A steady field, a figure on a plate and an appearance nobody asked for are the three signs; two of them settle it.</summary>
        public Haunted Haunt
        {
            get
            {
                if (Entity.Kind != EntityKind.Ghost && !Roomed || (Candidates & Catalog.Bit(Entity.Kind)) == 0) return null; var room = Layout.HauntRooms[Entity.Haunt]; var signs = new List<string>(); 
                foreach (var e in Evidence) if (e.Found && e.Returns) { signs.Add(e.Kind switch { EvidenceKind.Emf => "a field that stays where it is", EvidenceKind.Tremor => "a note that never quite stops there", EvidenceKind.LooseShadow => "a shadow on the wall that nobody casts", _ => "a figure on a plate taken there" }); }
                if (HeardAt != null) signs.Add("the Listening Room heard it there"); if (SeenAtHome) signs.Add(Entity.Kind switch { EntityKind.Banshee => "she was heard mourning there", EntityKind.Shadow => "the light goes out from there", _ => "it appeared there without being called" }); if (Teaching && signs.Count == 0) signs.Add("teaching mode shows it from the start"); if (signs.Count == 0) return null;
                bool sure = Teaching || signs.Count > 1 || Level == Difficulty.Easy && Identified == Entity.Kind; return new Haunted(room, Layout.NameOf(room), sure ? Haunting.Confirmed : Haunting.Suspected, signs);
            }
        }
        /// <summary>Writes it down once when a room comes under suspicion, and once when it is certain.</summary>
        void CheckHaunt(bool earlier = false)
        {
            if (Haunt is not { } h || hauntTold == h.State || hauntTold == Haunting.Confirmed) return; hauntTold = h.State; bool sure = h.State == Haunting.Confirmed; string title = sure ? $"Haunting room confirmed: {h.Room}" : $"Suspected haunting room: {h.Room}";
            string text = sure ? $"This is where it returns: {string.Join(", and ", h.Signs)}. Left to itself it shows itself here and nowhere else, tonight and on any other night. Only provoked or enraged does it come to somebody instead. Hold a capture camera ready with a view of the room."
                : $"If it is a ghost, it returns here: {string.Join(", and ", h.Signs)}. One more sign settles it: a figure on a plate taken in the room, a steady field, or an appearance nobody asked for.";
            if (Roomed) text = $"{(sure ? "This is where it keeps itself" : "If there is something here, it keeps to this room")}: {string.Join(", and ", h.Signs)}. {(Entity.Kind == EntityKind.Banshee ? "Called in there, she shows herself at once and you have the first move. Keep a wall between her and anybody who has nothing to do." : "Called in there, it shows itself at once and you have the first move. Bring light with you, and know where the switches are.")}{(sure ? "" : " One more sign settles it.")}";
            if (earlier) { Journal.Add(new JournalEntry { Turn = 0, Title = title, Text = text, Where = h.Room, Key = true, Cell = h.Cell }); return; }
            Log(title, text, h.Cell, true); Emit(Ev.Haunt, (int)h.State, to: h.Cell, text: title, text2: text); if (!Teaching) Radio(-1, null, $"{title}. {(sure ? "Left alone, it will show itself there." : "Another sign from the same room would settle it.")}", sure);
        }
        /// <summary>Somebody saw it. Of its own accord it only ever stands in its room, so that is a sign; called up or raging it is not.</summary>
        void Sighted(Cell at, bool drawn)
        {
            LastSeen = new Sighting(at, Layout.NameOf(at), Turn, Entity.Strength, drawn);
            Log($"Last seen: {LastSeen.Room}", $"A {LastSeen.Clarity} manifestation. {(drawn ? Entity.Hostile ? "It is enraged and goes where people are; this is not its room." : "It came because it was called, so this need not be its room." : "Nobody called it. This is where it comes by itself.")}", at);
            if (drawn || Entity.Hostile) return; SeenAtHome = true; CheckHaunt();
        }

        /// <summary>Where the Listening Room heard something, before anybody went. It does not say what.</summary>
        public Cell? HeardAt { get; private set; }
        void Listened()
        {
            var e = Entity; Cell? at = e.Kind switch { EntityKind.Ghost or EntityKind.Banshee or EntityKind.Shadow => Layout.HauntRooms[e.Haunt], EntityKind.Vampire => e.Coffin?.Cell, EntityKind.Revenant => e.Anchor?.Cell, _ => null }; at ??= Evidence.FirstOrDefault(x => x.Physical && !Map.Outdoors(x.Cell))?.Cell; if (at is not { } c) return; HeardAt = c;
            string text = $"The Listening Room heard something in the {Layout.NameOf(c)}: begin there. It could not say what."; Circumstances.Add(text); Journal.Add(new JournalEntry { Turn = 0, Title = $"Heard from the station: {Layout.NameOf(c)}", Text = text, Where = Layout.NameOf(c), Key = true, Cell = c });
        }

        // ---- the needle ------------------------------------------------------------------------------------------------

        /// <summary>What the meter in somebody's hands is doing, or null without one. It feels a disturbance much farther off than it can be read, but only roughly: eight directions and four strengths.</summary>
        public Needle? NeedleOf(Hunter h)
        {
            if (!h.Active || h.Hidden || !Arrived) return null; float read = Range(h, ItemKind.EmfMeter); if (read <= 0) return null; Cell? best = null; float near = 1e9f; bool fresh = false;
            void Source(Cell c, bool unread) { float d = c.Flat(h.Cell) + (c.L == h.Cell.L ? 0 : 5); if (d > read + 10 || fresh && !unread || !(unread && !fresh) && d >= near) return; best = c; near = d; fresh |= unread; }
            foreach (var e in Evidence) if (e.Kind == EvidenceKind.Emf) { if (e.OnOccupant) { if (Occupant is { Present: true } o && (Aggression >= e.Stress || Entity.Hostile)) Source(o.Cell, !e.Found); } else Source(e.Cell, !e.Found); }
            if (Entity.Kind == EntityKind.Ghost && Entity.Manifest > 0 && !Entity.Neutralized) Source(Entity.Cell, false);
            if (best is not { } at) return new Needle(0, default, false, false); int level = at.L == h.Cell.L && near <= read ? 4 : near <= read + 3 ? 3 : near <= read + 6 ? 2 : 1; var way = new Vector2(at.X - h.Cell.X, at.Z - h.Cell.Z);
            if (way.magnitude > .5f) { float a = Mathf.Round(Mathf.Atan2(way.y, way.x) / (Mathf.PI / 4)) * (Mathf.PI / 4); way = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); } else way = default;
            int up = Layout.Height(at.L) - Layout.Height(h.Cell.L); return new Needle(level, way, up > 0, up < 0);
        }
        public static string Says(Needle n)
        {
            if (n.Level == 0) return "The needle rests. No disturbance anywhere near."; string floor = n.Up ? " from the floor above" : n.Down ? " from the floor below" : "";
            string way = n.Way == default || n.Here ? "" : $", to the {Compass(n.Way)}"; return n.Level switch { 4 => "The needle is up: the disturbance is right here.", 3 => $"The needle climbs{floor}{way}. Close.", 2 => $"The needle stirs{floor}{way}.", _ => $"The needle trembles{floor}{way}. Something, a long way off." };
        }
        static string Compass(Vector2 w) { string ns = w.y > .3f ? "north" : w.y < -.3f ? "south" : "", ew = w.x > .3f ? "east" : w.x < -.3f ? "west" : ""; return ns != "" && ew != "" ? $"{ns}-{ew}" : ns + ew; }

        /// <summary>What a plate would be worth from the distances the camera likes, for each strength of manifestation. Said before anybody commits to waiting.</summary>
        public string PlateOdds(Gear g, bool ready)
        {
            float At(int s) => Mathf.Clamp(Catalog.CameraBase(g.Rarity) + (s == 0 ? -.3f : s == 2 ? .15f : 0) + (ready ? .1f : 0), .05f, .95f); return $"Within 5 m: {Pct(At(0))} faint, {Pct(At(1))} clear, {Pct(At(2))} full. Each opening adds {Pct(Cfg.PlateOpening)}, a fading one costs 10%";
        }
    }
}
