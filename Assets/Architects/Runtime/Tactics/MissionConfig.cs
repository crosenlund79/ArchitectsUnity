using System;
using UnityEngine;

namespace Architects.Tactics
{
    public enum Tool { UVLamp, EmfDetector, SpiritCamera, Wards, MedKit, RiteKit, Bell, Lanterns }
    public enum Element { Salt, Iron, Flame }
    public enum Temper { Patient, Restless, Jealous }

    [Serializable]
    public sealed class ToolSpec { public Tool Tool; public string Name; [TextArea] public string Help; public int Charges; public int Ap = 1; public float Range = 6; }

    /// <summary>Every number worth tuning. Edit Assets/Architects/Settings/MissionConfig.asset; no code change needed.</summary>
    [CreateAssetMenu(menuName = "Architects/Mission Config")]
    public sealed class MissionConfig : ScriptableObject
    {
        [Header("Hunters")]
        public int ActionPoints = 3;
        public int Health = 3;
        public float StridePerAp = 7, StrideHurt = 5, StrideCarrying = 4;
        public float ViewHalfAngle = 65, TorchHalfAngle = 27, TorchRange = 10, SightLit = 26, SightDim = 8, SightDark = 2.3f;
        public int FadeTurns = 5;
        [Header("Action costs")]
        public int InspectAp = 1, TakeAp = 1, HandOverAp = 1, TreatAp = 1, SteadyAp = 1, CarryAp = 1, HideAp = 1, DoorAp = 0, SwitchAp = 0, CircleAp = 2, VerseAp = 2, SetKeepsakeAp = 0;
        [Header("Equipment")]
        public ToolSpec[] Tools =
        {
            new() { Tool = Tool.UVLamp, Name = "UV lamp", Help = "Sweeps the facing cone for prints and writing that ordinary light misses.", Charges = -1, Range = 7 },
            new() { Tool = Tool.EmfDetector, Name = "EMF detector", Help = "Reads the field where you stand, 0 to 5. Walls and floors weaken it. Also chirps by itself when something strong comes close.", Charges = -1, Range = 10 },
            new() { Tool = Tool.SpiritCamera, Name = "Spirit camera", Help = "Photographs the facing cone. Shows orbs, and catches the Guest even in the dark. The flash holds it still for one turn.", Charges = 8, Range = 11 },
            new() { Tool = Tool.Wards, Name = "Wards", Help = "A chalk and salt ring on your cell. It cannot enter the ring or touch anyone inside. Each attempt wears the ring down.", Charges = 4, Range = 1.5f },
            new() { Tool = Tool.MedKit, Name = "Medical kit", Help = "Heals one wound, or brings a fallen hunter back to their feet.", Charges = 3, Range = 1 },
            new() { Tool = Tool.RiteKit, Name = "Rite kit", Help = "Chalk for two circles, with salt, iron and candles. Needed to lay a circle; anyone can perform the refusal.", Charges = 2, Ap = 2 },
            new() { Tool = Tool.Bell, Name = "Hand bell", Help = "Calls it. Provokes stronger evidence and draws it toward the sound. Dangerous.", Charges = -1, Range = 99 },
            new() { Tool = Tool.Lanterns, Name = "Lanterns", Help = "Sets down a lantern that lights the area around it until something puts it out.", Charges = 3, Range = 4.2f },
        };
        public int WardStrength = 2;
        public ToolSpec Spec(Tool t) { foreach (var s in Tools) if (s.Tool == t) return s; throw new ArgumentException(t.ToString()); }

        [Header("The Guest")]
        public float GuestRoam = 6, GuestStalk = 8, GuestHunt = 11, GuestDarkSight = 7, GuestLitSight = 17;
        public int HoldTurns = 2, DamageLit = 1, DamageDark = 2, HuntMin = 2, HuntMax = 4;
        public float LitPenalty = 4, WatchedPenalty = 8;

        [Header("Disturbance (0-100)")]
        public float DisturbStart = 6, PerTurn = 1.5f, Near = 1, Uv = 2, Emf = 1, Photo = 2, PhotoGuest = 6, Inspect = 2, InspectKeepsake = 7, TakeKeepsake = 12, Bell = 16, Circle = 5, Verse = 9, WrongRite = 18, WrongKeepsake = 6;
        public float HuntFrom = 38, HuntSpan = 75, AttackRelief = 12, RecedeRelief = 16;

        [Header("The refusal")]
        public int Verses = 4;
        public float PresenceRange = 8;

        public static MissionConfig Default() => CreateInstance<MissionConfig>();
    }
}
