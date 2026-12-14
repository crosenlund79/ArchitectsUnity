using System;
using System.Collections.Generic;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    public enum Condition { Active, Down, Lost, Away }
    public sealed class ToolItem { public Tool Tool; public int Charges; }

    public sealed class Hunter
    {
        public int Id; public string Name; public Cell Cell; public float Facing; public int Ap, Hp, Fade, TorchDead, Gaze;
        public float Stride; public Condition State; public bool TorchOn = true, Hidden, Steadied; public readonly List<ToolItem> Tools = new();
        public Keepsake Held; public Hunter Carrying, CarriedBy;
        public bool Active => State == Condition.Active; public bool Present => State is Condition.Active or Condition.Down; public bool Torch => TorchOn && TorchDead == 0 && Active && !Hidden;
        public ToolItem Find(Tool t) => Tools.Find(i => i.Tool == t);
    }

    public sealed class Keepsake
    {
        public int Id; public string Name, Model; public Layout.Slot Slot; public Cell Cell; public Vector3 At; public bool Seen, Inspected, RuledOut, Confirmed, Touched; public Hunter Holder; public bool InCircle;
        public string Odd, Plain;
    }
    public enum ClueKind { Print, Sigil, Trace, Orbs, Note, Emf, Keepsake, Sighting, Behaviour, Rite }
    public sealed class Clue
    {
        public int Id; public ClueKind Kind; public Cell Cell; public Vector3 At, Normal; public float Yaw; public int Variant; public bool Revealed, Logged, Faint; public string Title, Text;
        public Element Element; public bool Refuses, Points;   // Points: says where the keepsake is
    }
    public sealed class Ward { public int Id; public Cell Cell; public int Strength; }
    public sealed class Lantern { public int Id; public Cell Cell; public bool Lit = true; public int Strain; }
    public sealed class Circle { public int Id; public Cell Cell; public Keepsake Keepsake; public Element? Element; public int Verses, LastTurn = -1; public bool Dead; }
    public enum GuestMode { Roam, Observe, Stalk, Hunt, Recede, Dormant }
    public sealed class Guest
    {
        public Cell Cell; public GuestMode Mode; public int Dormant, HuntTurns, Flash; public bool Banished, Omen; public Temper Temper;
        public readonly Dictionary<int, (Cell cell, int turn)> Beliefs = new(); public (Cell cell, int turn)? Noise;
    }
    public sealed class JournalEntry { public int Turn; public ClueKind Kind; public string Title, Text, Where; public bool Key; public Cell Cell; }

    public enum Ev
    {
        Step, Face, Torch, TorchFail, Door, Lamp, LampBlow, Flicker, Uv, Emf, EmfPassive, Photo, Clue, Journal, Note, Hide, Damage, Down, Lost, Up, Heal, Steady, Carry, Drop, HandOver, Away,
        WardPlace, WardHit, WardBreak, LanternPlace, LanternOut, CirclePlace, CircleDead, KeepTake, KeepPlace, Verse, VerseBroken, Bell,
        GuestStep, GuestSeen, GuestGone, GuestHeld, GuestLoose, GuestAttack, GuestOmen, GuestBanished, Heard, Meddle, WorldTurn, PlayerTurn, Message, End,
    }
    /// <summary>One thing that happened, in order. The presentation replays these; the rules never wait for it.</summary>
    public sealed class GameEvent
    {
        public Ev Type; public int Id, Other; public Cell From, To; public float Value; public string Text; public bool Seen; public Vector3 At;
        public override string ToString() => $"{Type} {Id} {From}->{To} {Value} {Text}";
    }

    /// <summary>Something a hunter could do right now, including why not.</summary>
    public sealed class Interaction
    {
        public string Key, Label, Why, Help; public int Ap; public bool Ok; public Action Do; public Cell At; public Vector3 World; public bool Marker; public int Rank;
    }
    public enum Outcome { None, Banished, Withdrawn, Lost }
}
