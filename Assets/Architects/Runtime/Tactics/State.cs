using System;
using System.Collections.Generic;
using Architects.World;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>Taken: alive, in the grip of a werewolf or vampire, and waiting for the others.</summary>
    public enum Condition { Active, Down, Lost, Away, Taken }

    /// <summary>One piece of equipment carried on this mission, with what is left of it.</summary>
    public sealed class Gear
    {
        public Item Item; public int Charges; public ItemKind Kind => Item.Kind; public Rarity Rarity => Item.Rarity; public Catalog.ItemSpec Spec => Catalog.Spec(Item.Kind);
        public string Name => Item.Name; public bool Field => Catalog.IsField(Item.Kind);
    }

    /// <summary>Equipment lying where somebody was taken or lost, was put down, or waiting in the van. Anyone who gets there can pick it up.</summary>
    public sealed class Pile { public int Id; public Cell Cell; public string From; public bool Van; public readonly List<Gear> Gear = new(); }

    /// <summary>An investigator on the property. Called a hunter in code for brevity.</summary>
    public sealed class Hunter
    {
        public int Id; public Catalog.Person Who; public string Name; public Cell Cell; public float Facing; public int Ap, Hp, Fade, TorchDead, Entranced, Dazed, ChantTurn = -1;
        public float Stride; public Condition State; public bool TorchOn = true, Hidden, Steadied; public readonly List<Gear> Gear = new(); public Hunter Carrying, CarriedBy; public ItemKind? Ready; public Door Braced;
        /// <summary>Guard: braced for its next turn. Struggling: it has hold of them, and they are fighting it off. Winded: the turn on which their arms have nothing left to brace with.</summary>
        public bool Guard, Struggling, Quiet; public int Winded = -1; /// <summary>Metres walked this turn without taking care.</summary>
        public float Noise;
        public bool Active => State == Condition.Active; public bool Present => State is Condition.Active or Condition.Down; public bool Torch => TorchOn && TorchDead == 0 && Active && !Hidden;
        /// <summary>Field tools ride on the belt and do not count against what somebody can carry.</summary>
        public int Load { get { int n = 0; foreach (var g in Gear) if (!g.Field) n++; return n; } }
        public string NoRoomFor(Gear g) { if (!g.Field) return Load >= Who.Capacity ? $"{Name}'s hands are full. Putting something down is free." : null; int n = 0; foreach (var x in Gear) { if (x.Field) n++; if (x.Field && x.Kind == g.Kind) return $"{Name} already carries one."; } return n >= Catalog.BeltRoom ? $"{Name}'s belt is full. Putting something down is free." : null; }
        public bool Has(Expertise e) => (Who.Skill & e) != 0;
        public Gear Find(ItemKind k) { Gear best = null; foreach (var g in Gear) if (g.Kind == k && (best == null || g.Rarity > best.Rarity)) best = g; return best; }
    }

    /// <summary>A physical piece of evidence in the house, or a behaviour that belongs to the occupant.</summary>
    public sealed class Evidence
    {
        public int Id; public EvidenceKind Kind; public Cell Cell; public Vector3 At, Normal; public float Yaw; public int Variant, Fits; public Expertise Skill; public ItemKind? Tool;
        public bool Found, Hinted, OnOccupant; public string Title, Text; public float Aggression, Stress; public int Keepsake = -1; /// <summary>A sign of the room a ghost returns to, not only of the ghost.</summary>
        public bool Returns;
        public bool Physical => !OnOccupant && Kind is not (EvidenceKind.Emf or EvidenceKind.Photograph or EvidenceKind.Innocent);
    }

    /// <summary>A personal object. In a revenant case one of them is its anchor; in a ghost case one is charged with its presence.</summary>
    public sealed class Keepsake
    {
        public int Id; public string Name, Model, Odd, Plain; public Layout.Slot Slot; public Cell Cell; public Vector3 At; public bool Anchor, Charged, Known, Destroyed, Seen;
    }

    public sealed class Cache
    {
        public int Id; public string Name, Model, Where; public Cell Cell, Stand; public Vector3 At; public float Yaw; public bool Opened, Seen; public Item Item; public int Verse = -1, Cash;
    }

    public sealed class Occupant
    {
        public OccupantDef Def; public Cell Cell; public float Facing; public bool Present = true, Inside, Freed; public int Quiet;
        public string Name => Def.Name; public string First => Def.Name.Split(' ')[0];
    }

    /// <summary>A civilian who is not the occupant: missing, or a witness. They stay where they are until somebody takes them along, and then walk behind.</summary>
    public sealed class Guest { public string Name, Avatar, Role; public bool Female, Met, Safe, Lost, Peril; public Cell Cell; public int With = -1; public string First => Name.Split(' ')[0]; public bool Here => !Safe && !Lost; }

    /// <summary>What a recovery is about. It lies somewhere on the property until somebody carries it.</summary>
    public sealed class Relic { public string Name, Text, Model; public Cell Cell; public Vector3 At; public bool Seen, Safe, Gone; public int By = -1; }

    /// <summary>The supernatural entity. For a werewolf, vampire or possession its body is the occupant until it shows itself.</summary>
    public sealed class Entity
    {
        public EntityKind Kind; public Cell Cell; public bool Hostile, Revealed, Neutralized, Lunged, CoffinSealed; public int Attachment = 100, Manifest, Strength, HostileTurns;
        public Plan Plan; public int Prey = -1; public bool Marked, Broken; public int Circled, Run, Captive = -1, Grip = -1, Doom, Fed;
        public Evidence Coffin; public Keepsake Anchor; public char Lair; public int Haunt; /// <summary>A shapeshifter in somebody else's face: whose card it shows and what they are called.</summary>
        public bool Masked; public string Face, FaceName; /// <summary>Where a banshee is in her breath.</summary>
        public Breath Breath;
        public Catalog.EntityDef Def => Catalog.Def(Kind);

        /// <summary>0: not on it. 1: lasts through its next turn. 2: put on it during its own turn, so it lasts until the team's next turn ends.</summary>
        readonly int[] on = new int[5]; readonly bool[] guard = new bool[5];
        public bool Is(Status s) => on[(int)s] != 0;
        public int Until(Status s) => on[(int)s];
        public void Put(Status s, int until = 1) => on[(int)s] = until;
        public void Drop(Status s) => on[(int)s] = 0;
        /// <summary>It does not fall for the same thing twice running.</summary>
        public bool Guards(Status s) => guard[(int)s];
        public void Guard(Status s, bool yes) => guard[(int)s] = yes;
        public bool Blinded { get => Is(Status.Disoriented); set => on[(int)Status.Disoriented] = value ? 1 : 0; }
        public bool Baited => Is(Status.Distracted);
        /// <summary>Anything the team has done to it with a tool or a light; loosens its hold on a captive.</summary>
        public bool Shaken => Is(Status.Staggered) || Is(Status.Disoriented) || Is(Status.Restrained) || Is(Status.Disrupted);
    }

    /// <summary>What the team can put on any entity for a turn. Being exposed is not on this list: it is what enough of them at once amount to.</summary>
    public enum Status { Distracted, Staggered, Disoriented, Restrained, Disrupted }

    /// <summary>What the entity means to do on its next turn.</summary>
    public enum Plan { None, Attack, Stalk, Snuff, Drag }
    /// <summary>A banshee's rhythm: at rest, drawing breath to cry on her next turn, or spent.</summary>
    public enum Breath { Calm, Drawing, Spent }
    /// <summary>One thing that makes the entity vulnerable, whether it holds now, and how to bring it about. Status is set for those the team puts on it.</summary>
    public sealed record Opening(string Name, bool On, string How, Status? Status = null);

    public sealed class JournalEntry { public int Turn; public string Title, Text, Where; public bool Key; public Cell Cell; public EvidenceKind? Kind; /// <summary>What it did to the assessment, if anything.</summary>
        public Finding Finding; }
    /// <summary>A radio message: the investigator's coded line and the narrator's plain explanation.</summary>
    public sealed class CommsLine { public int Turn, Who; public string Code, Plain; public bool Urgent; }
    public sealed class Scan { public Cell Centre; public float Radius; public int By; }

    public enum Ev
    {
        Step, Face, Torch, TorchFail, Door, Lamp, LampBlow, Flicker, Damage, Down, Lost, Up, Heal, Steady, Carry, Drop, HandOver, Away, Hide,
        Evidence, Hint, Comms, Journal, Aggression, Greet, Enter, OccupantStep, Say,
        Hostile, EntityStep, EntityBlink, EntitySeen, EntityGone, EntityAttack, Manifest, ManifestEnd, Throw, Entrance, Ready,
        Use, Chant, Scan, Destroy, Seal, Cache, Neutralized, Meddle, WorldTurn, PlayerTurn, Message, End,
        Plan, Blind, Draw, Brace, DoorBreak, Seize, Freed, Status, Spill, Recover, Finding, Dazed,
        Guard, Struggle, Mains, GuestMet, GuestStep, GuestAway, GuestLost, Relic, Haunt, Keen, Breath, Cry, Mask, Voice, Bound, Audience,
    }
    /// <summary>Results of using equipment against the entity, carried in <see cref="GameEvent.Value"/> of <see cref="Ev.Use"/>.</summary>
    public enum UseResult { Miss, Evaded, Deflected, Neutralized, Staggered, NoEffect, Captured, Underexposed, Blurred, Wounded, Disoriented, Restrained, Disrupted }

    /// <summary>One thing that happened, in order. The presentation replays these; the rules never wait for it.</summary>
    public sealed class GameEvent
    {
        public Ev Type; public int Id, Other; public Cell From, To; public float Value; public string Text, Text2; public bool Seen; public Vector3 At;
        public override string ToString() => $"{Type} {Id} {From}->{To} {Value} {Text}";
    }

    /// <summary>Something an investigator could do right now, including why not, and for risky actions the odds.</summary>
    public sealed class Interaction
    {
        public string Key, Label, Why, Help, Preview; public int Ap; public bool Ok; public Action Do; public Cell At; public Vector3 World; public bool Marker; public int Rank; /// <summary>The equipment this belongs to, if any, and whether it is thrown at a spot the player picks.</summary>
        public Gear Gear; public bool Aimed;
        public readonly List<(string what, float p)> Odds = new();
    }
    /// <summary>Fulfilled: the assignment is done and somebody came home with it, but whatever haunts the place is still there.</summary>
    public enum Outcome { None, Neutralized, Withdrawn, Lost, Abandoned, Fulfilled }
}
