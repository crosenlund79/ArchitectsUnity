using UnityEngine;

namespace Architects.Tactics
{
    /// <summary>How forgiving the nights are and how much the game says. Normal is zero, so campaigns saved before there was a choice are Normal.</summary>
    public enum Difficulty { Normal, Easy, Hard, Expert }

    public static class DifficultyRules
    {
        public static readonly Difficulty[] InOrder = { Difficulty.Easy, Difficulty.Normal, Difficulty.Hard, Difficulty.Expert };
        public static string About(this Difficulty d) => d switch
        {
            Difficulty.Easy => "Guidance all the way: what to look for, which equipment helps, how to make openings and get people back. Nights are very forgiving. The challenge is running the organisation.",
            Difficulty.Hard => "Less guidance, a shorter temper and faster entities. Mistakes cost more.",
            Difficulty.Expert => "Almost no guidance. The entity does not announce whom it wants, equipment is not rated, and there is little room for error.",
            _ => "Everything found is explained. What to do about it is up to you.",
        };
        /// <summary>The same numbers, bent for this difficulty. Normal is the configuration itself; the others get a copy, so nothing leaks from one mission into the next.</summary>
        public static MissionConfig For(this MissionConfig c, Difficulty d)
        {
            if (d == Difficulty.Normal) return c; var k = Object.Instantiate(c); k.hideFlags = HideFlags.DontSave; k.name = c.name + d; float temper = d switch { Difficulty.Easy => .6f, Difficulty.Hard => 1.2f, _ => 1.4f };
            k.PerTurn *= temper; k.PerExtraInvestigator *= temper; k.Arrival *= temper; k.Lair *= temper; k.CacheOpen *= temper; k.WrongAnchor *= temper; k.FailedConfront *= temper; k.Heard *= temper; k.Spotted *= temper; k.Close *= temper; k.RelicTaken *= temper;
            switch (d)
            {
                case Difficulty.Easy:
                    k.Health++; k.FadeTurns += 3; k.LoneRespite++; k.Respite++; k.WolfSpeed -= 2; k.VampireBlink -= 2; k.RevenantSpeed -= 2; k.ThrowHit *= .6f; k.ResonatorHold = .95f; k.LineHold = .9f; k.WolfDodge *= .5f; k.VampireDodge *= .5f; k.OpeningEvade *= .75f; k.WoundCloses += 2; k.ChantResist *= .5f; k.GuardHold = .92f; k.GuardAlone = 0; k.ShifterSpeed -= 2; k.ShadowSpeed -= 2; k.CryWounds -= 2; k.RecorderOpening += .06f; break;
                case Difficulty.Hard: k.WolfSpeed += 1; k.VampireBlink += 1; k.RevenantSpeed += 1; k.ThrowHit += .08f; k.FadeTurns -= 1; k.ChantResist += .06f; k.LineHold -= .05f; k.ResonatorHold -= .05f; k.GuardHold -= .05f; k.ShifterSpeed += 1; k.ShadowSpeed += 1; k.CryWounds += 1; break;
                default: k.WolfSpeed += 2; k.VampireBlink += 2; k.RevenantSpeed += 2; k.ThrowHit += .15f; k.FadeTurns -= 2; k.ChantResist += .1f; k.LineHold -= .1f; k.ResonatorHold -= .1f; k.WolfDodge += .1f; k.VampireDodge += .1f; k.LoneRespite = 0; k.GuardHold -= .1f; k.ShifterSpeed += 2; k.ShadowSpeed += 2; k.CryWounds += 2; break;
            }
            return k;
        }
    }
}
