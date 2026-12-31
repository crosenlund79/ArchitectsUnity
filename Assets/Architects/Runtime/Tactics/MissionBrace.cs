using System.Linq;
using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>
    /// Bracing yourself (M007): two action points now for a better chance in the entity's next turn. It wards off nothing for good. Against a werewolf or a vampire,
    /// holding on when it would have taken or felled somebody becomes a struggle: the others have one whole turn to break it up before it finishes what it began.
    /// </summary>
    public sealed partial class Mission
    {
        /// <summary>Whoever is fighting it off with their bare hands, or null.</summary>
        public Hunter Struggler => Entity.Grip >= 0 ? Hunters[Entity.Grip] : null;

        /// <summary>Chance that somebody braced holds against a blow or a grab.</summary>
        public float GuardChance(Hunter h) => Mathf.Clamp(Cfg.GuardHold - (Alone(h) ? Cfg.GuardAlone : 0) + (Entity.Blinded ? .15f : 0), .05f, .95f);

        void GuardOptions(Hunter h, Adder add)
        {
            var e = Entity; if (e.Neutralized) return; string why = !e.Hostile && Aggression < Cfg.Agitated ? "Nothing here is about to attack." : h.Guard ? "Already braced. It does not add up." : h.Winded == Turn ? $"{h.Name}'s arms have nothing left after that struggle. Next turn." : null;
            var i = add("guard", "Brace yourself", Cfg.GuardAp, () => { h.Guard = true; h.Ready = null; h.Braced = null; Emit(Ev.Guard, h.Id, to: h.Cell, value: 1, text: $"{h.Name} sets {(h.Who.Female ? "her" : "his")} feet and braces."); }, why, $"{GuardHelp} Lasts through its next turn; walking or raising a weapon gives it up.", rank: 5);
            if (why == null && Identified is EntityKind.Werewolf or EntityKind.Vampire or EntityKind.Revenant or EntityKind.Shapeshifter or EntityKind.Shadow && Identified == e.Kind) { float p = GuardChance(h); i.Odds.Add(("Holds", p)); i.Odds.Add(("Broken through", 1 - p)); i.Preview = $"Holds {Pct(p)} of the time{(Alone(h) ? ", less because nobody is near" : "")}."; }
        }
        string GuardHelp => Identified switch
        {
            EntityKind.Werewolf or EntityKind.Vampire => Active.Count() > 1 ? "Softens a blow by one. If it would have dragged somebody off or put them down, they grapple with it instead: they cannot act next turn, and the others have that turn to break it up." : "Softens a blow by one, and tears you loose if it would have finished you. Nobody else is here to help.",
            EntityKind.Banshee => "Hands over the ears, back to the wall: her cry does not wound you and nothing you hold is dropped. Close by it still costs you an action point.",
            EntityKind.Shapeshifter => "You keep it at arm's length, whoever it looks like: a blow does one less.",
            EntityKind.Shadow => "Cold hands, but you keep your feet: a blow does one less, and your flashlight stays lit.",
            EntityKind.Revenant => "Its hands are heavy but slow: a blow does one less.",
            EntityKind.Possession or EntityKind.Ghost => "Head down, arms up: what is thrown at you misses far more often. Nothing here can grab you.",
            _ => "Better odds against whatever it does next.",
        };

        /// <summary>The blow lands on somebody braced for it. True when that settles it; otherwise the damage may have been reduced.</summary>
        bool Withstands(Hunter t, ref int dmg)
        {
            var e = Entity; t.Guard = false; if (!Chance(GuardChance(t))) { Emit(Ev.Guard, t.Id, to: t.Cell, value: 0, text: $"{t.Name} was braced for it, and it comes through all the same."); return false; }
            if (Hunts && (Seizes(t, dmg) || dmg >= t.Hp)) { if (Active.Any(h => h != t)) Grapple(t); else TearLoose(t); return true; }
            dmg--; Emit(Ev.Guard, t.Id, to: t.Cell, value: 2, text: dmg <= 0 ? $"{t.Name} was braced for it, and holds." : $"{t.Name} was braced for it. It could have been worse."); return dmg <= 0;
        }

        void Grapple(Hunter t)
        {
            var e = Entity; if (t.Carrying != null) PutDown(t); t.Struggling = true; t.Ap = 0; t.Stride = 0; t.Ready = null; t.Winded = Turn + 2; e.Grip = t.Id; e.Plan = Plan.Attack; e.Prey = t.Id; e.Drop(Status.Distracted);
            Emit(Ev.Struggle, t.Id, e.Cell, t.Cell, 1, text: $"{t.Name} has it by the {(e.Kind == EntityKind.Vampire ? "wrists" : "throat")} and will not let it through.", seen: true);
            Radio(t.Id, "Get it off me! Get it off!", $"{t.Name} is holding the {e.Def.Name.ToLowerInvariant()} off with bare hands, and cannot do anything else. You have this turn: pull {t.Name} clear, or use anything that shakes, holds or wounds it. After that it finishes what it began.", true);
        }
        /// <summary>With nobody left to help, holding on once is a way out and not a way to stay.</summary>
        void TearLoose(Hunter t)
        {
            t.Winded = Turn + 1; t.Dazed = Mathf.Max(t.Dazed, 1); Entity.Plan = Plan.Stalk; Emit(Ev.Guard, t.Id, to: t.Cell, value: 2, text: $"{t.Name} tears loose. That will not work twice."); if (Hunts) Slip(Cfg.StalkSpeed * .6f);
        }

        void EndStruggle(Hunter by, string how)
        {
            if (Struggler is not { } t) return; Entity.Grip = -1; t.Struggling = false; if (!t.Active) return; t.Ap = worldTurn ? 0 : 1; t.Stride = 0; if (by != null) Did(DeedKind.Freed, by, t);
            Emit(Ev.Struggle, t.Id, Entity.Cell, t.Cell, 0, text: how, other: by?.Id ?? -1, seen: true); if (how != null) Radio(t.Id, "I'm clear. I'm all right.", $"{how}{(worldTurn ? "" : $" {t.Name} has one action point to get away with.")}");
        }

        /// <summary>Its turn, and nobody came: it goes on where it left off, against somebody with nothing left to stop it.</summary>
        void Resume(string verb)
        {
            var t = Struggler; Entity.Grip = -1; t.Struggling = false; Emit(Ev.Struggle, t.Id, Entity.Cell, t.Cell, 0, text: $"{t.Name} cannot hold it any longer.", other: -1, seen: true);
            if (StillOn(t)) Strike(t, verb);
        }

        void StruggleOptions(Hunter h, Adder add)
        {
            if (Struggler is not { } t || t == h) return; bool beside = Map.Touching(h.Cell, Entity.Cell) || Map.Touching(h.Cell, t.Cell);
            add("pull", $"Pull {t.Name} clear", Cfg.PullAp, () => { EndStruggle(h, $"{h.Name} hauls {t.Name} out from under it."); Entity.Plan = Plan.Stalk; Entity.Prey = -1; Entity.Drop(Status.Distracted); Announce(); },
                beside ? null : "Get right beside them first.", "No roll. It backs off for a turn. Shaking, holding or wounding it breaks the struggle as well, from a distance.", at: Entity.Cell, rank: 0);
        }
    }
}
