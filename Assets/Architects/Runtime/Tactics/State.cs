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
        public string Name => Item.Name;
    }

    /// <summary>An investigator on the property. Called a hunter in code for brevity.</summary>
    public sealed class Hunter
    {
        public int Id; public Catalog.Person Who; public string Name; public Cell Cell; public float Facing; public int Ap, Hp, Fade, TorchDead, Entranced, ChantTurn = -1;
        public float Stride; public Condition State; public bool TorchOn = true, Hidden, Steadied; public readonly List<Gear> Gear = new(); public Hunter Carrying, CarriedBy; public ItemKind? Ready; public Door Braced;
        public bool Active => State == Condition.Active; public bool Present => State is Condition.Active or Condition.Down; public bool Torch => TorchOn && TorchDead == 0 && Active && !Hidden;
        public bool Has(Expertise e) => (Who.Skill & e) != 0;
        public Gear Find(ItemKind k) { Gear best = null; foreach (var g in Gear) if (g.Kind == k && (best == null || g.Rarity > best.Rarity)) best = g; return best; }
    }

    /// <summary>A physical piece of evidence in the house, or a behaviour that belongs to the occupant.</summary>
    public sealed class Evidence
    {
        public int Id; public EvidenceKind Kind; public Cell Cell; public Vector3 At, Normal; public float Yaw; public int Variant, Fits; public Expertise Skill; public ItemKind? Tool;
        public bool Found, Hinted, OnOccupant; public string Title, Text; public float Aggression, Stress; public int Keepsake = -1;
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

    /// <summary>The supernatural entity. For a werewolf, vampire or possession its body is the occupant until it shows itself.</summary>
    public sealed class Entity
    {
        public EntityKind Kind; public Cell Cell; public bool Hostile, Revealed, Neutralized, Lunged, CoffinSealed; public int Attachment = 100, Manifest, Strength, Staggered, HostileTurns;
        public Plan Plan; public int Prey = -1; public bool Marked, Blinded, Dazzled, Baited, Broken; public int Circled, Run, Captive = -1, Doom, Fed;
        public Evidence Coffin; public Keepsake Anchor; public char Lair; public int Haunt;
        public Catalog.EntityDef Def => Catalog.Def(Kind);
    }

    /// <summary>What a werewolf or vampire means to do on its next turn.</summary>
    public enum Plan { None, Attack, Stalk, Snuff, Drag }
    /// <summary>One condition that makes a werewolf or vampire vulnerable, whether it holds now, and how to bring it about.</summary>
    public sealed record Opening(string Name, bool On, string How);

    public sealed class JournalEntry { public int Turn; public string Title, Text, Where; public bool Key; public Cell Cell; public EvidenceKind? Kind; }
    /// <summary>A radio message: the investigator's coded line and the narrator's plain explanation.</summary>
    public sealed class CommsLine { public int Turn, Who; public string Code, Plain; public bool Urgent; }
    public sealed class Scan { public Cell Centre; public float Radius; public int By; }

    public enum Ev
    {
        Step, Face, Torch, TorchFail, Door, Lamp, LampBlow, Flicker, Damage, Down, Lost, Up, Heal, Steady, Carry, Drop, HandOver, Away, Hide,
        Evidence, Hint, Comms, Journal, Aggression, Greet, Enter, OccupantStep, Say,
        Hostile, EntityStep, EntityBlink, EntitySeen, EntityGone, EntityAttack, Manifest, ManifestEnd, Throw, Entrance, Ready,
        Use, Chant, Scan, Destroy, Seal, Cache, Neutralized, Meddle, WorldTurn, PlayerTurn, Message, End,
        Plan, Blind, Draw, Brace, DoorBreak, Seize, Freed,
    }
    /// <summary>Results of using equipment against the entity, carried in <see cref="GameEvent.Value"/> of <see cref="Ev.Use"/>.</summary>
    public enum UseResult { Miss, Evaded, Deflected, Neutralized, Staggered, NoEffect, Captured, Underexposed, Blurred, Wounded }

    /// <summary>One thing that happened, in order. The presentation replays these; the rules never wait for it.</summary>
    public sealed class GameEvent
    {
        public Ev Type; public int Id, Other; public Cell From, To; public float Value; public string Text, Text2; public bool Seen; public Vector3 At;
        public override string ToString() => $"{Type} {Id} {From}->{To} {Value} {Text}";
    }

    /// <summary>Something an investigator could do right now, including why not, and for risky actions the odds.</summary>
    public sealed class Interaction
    {
        public string Key, Label, Why, Help, Preview; public int Ap; public bool Ok; public Action Do; public Cell At; public Vector3 World; public bool Marker; public int Rank;
        public readonly List<(string what, float p)> Odds = new();
    }
    public enum Outcome { None, Neutralized, Withdrawn, Lost, Abandoned }
}
