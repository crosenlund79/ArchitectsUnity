using Architects.Strategy;
using Architects.Tactics;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>Which drawing stands for what. The drawings are made by Tools/icon_art.py; a missing one leaves an empty card, never an error.</summary>
    static class Icons
    {
        public static VisualElement Icon(this VisualElement p, ViewAssets a, string name, string cls) { var e = p.Box("icon " + cls); var t = a.Texture(name); if (t) e.style.backgroundImage = t; return e; }
        public static string Of(ItemKind k) => k switch
        {
            ItemKind.SilverRevolver => "silver_revolver", ItemKind.StakeThrower => "stake_thrower", ItemKind.RiteBook => "rite_book", ItemKind.AnchorScanner => "anchor_scanner", ItemKind.CaptureCamera => "capture_camera", ItemKind.EmfMeter => "emf_meter", ItemKind.UvLamp => "uv_lamp", ItemKind.MedicalBag => "medical_bag",
            ItemKind.ServiceRevolver => "service_revolver", ItemKind.Resonator => "resonator", ItemKind.FlashGun => "flash_gun", ItemKind.BindingLine => "binding_line", ItemKind.DisruptionCharge => "disruption_charge", ItemKind.FormStabiliser => "form_stabiliser", ItemKind.PhaseRecorder => "phase_recorder", ItemKind.ArcLantern => "arc_lantern", _ => "flashbang",
        };
        public static string Of(Status s) => s switch { Status.Distracted => "distracted", Status.Staggered => "staggered", Status.Disoriented => "disoriented", Status.Restrained => "restrained", _ => "disrupted" };
        public static string Of(Worth w) => w switch { Worth.Effective => "worth_effective", Worth.Supportive => "worth_supportive", Worth.Ineffective => "worth_ineffective", _ => "worth_unknown" };
        /// <summary>The token whose portrait stands for an entity on the assessment.</summary>
        public static string Face(EntityKind k) => k switch { EntityKind.Werewolf => "Werewolf", EntityKind.Vampire => "Vampire", EntityKind.Possession => "PossessedFarmer", EntityKind.Revenant => "Revenant", EntityKind.Shapeshifter => "Shapeshifter", EntityKind.Banshee => "Banshee", EntityKind.Shadow => "Shadow", _ => "Ghost" };
        public static string Of(Duty d) => d switch { Duty.Research => "research", Duty.Construction => "construction", Duty.Workshop => "workshop", Duty.Monitoring or Duty.Interpretation => "listening", Duty.Observation => "observe", Duty.Recovery => "infirmary", Duty.Leave => "leave_days", _ => "standby" };
        /// <summary>The drawing for an order, by its key.</summary>
        public static string Of(Interaction o)
        {
            string k = o.Key.Split(':')[0]; return k switch
            {
                "confront" or "provoke" or "destroy" or "hide" or "leave" or "steady" or "give" or "take" or "drop" or "blind" or "draw" or "pull" or "ready" => k,
                "use" or "scan" or "chant" => o.Gear != null ? Of(o.Gear.Kind) : "question", "seal" => "coffin", "cache" => "search", "close" => "leave", "heal" => "bandage", "carry" => "carried", "putdown" => "drop", "pick" => "take", "brace" => "brace_door", "guard" => "brace_self", "sneak" => "sneak", "fuse" => o.Label.StartsWith("Put") ? "lamp_off" : "lamp_on", "pry" => "door_barred", "lead" => o.Label.StartsWith("Tell") ? "witness" : "rescue", "relic" => "artifact",
                "door" => o.Label.StartsWith("Close") ? "door_open" : "door_closed", "lamp" => o.Label.StartsWith("Switch off") ? "lamp_on" : o.Ok || o.Why == null || !o.Why.Contains("bulb") ? "lamp_off" : "lamp_dead", "torch" => o.Label.EndsWith("off") ? "torch_on" : "torch_off", _ => "question",
            };
        }
    }
}
