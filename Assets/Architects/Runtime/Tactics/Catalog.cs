using System;
using System.Collections.Generic;

namespace Architects.Tactics
{
    public enum EntityKind { Werewolf, Vampire, Possession, Revenant, Ghost, Shapeshifter, Banshee, Shadow }
    [Flags] public enum Expertise { None = 0, Physician = 1, Naturalist = 2, Technician = 4, Occultist = 8, Detective = 16 }
    public enum ItemKind { SilverRevolver, StakeThrower, RiteBook, AnchorScanner, CaptureCamera, EmfMeter, UvLamp, MedicalBag, ServiceRevolver, Resonator, FlashGun, BindingLine, DisruptionCharge, Flashbang, FormStabiliser, PhaseRecorder, ArcLantern }
    public enum Rarity { Common, Uncommon, Rare, Epic, Legendary }
    public enum EvidenceKind { Fur, ClawMarks, Carcass, BloodVials, BloodTrace, Coffin, GraveSoil, Writing, Emf, Photograph, Keepsake, Behaviour, Innocent, ShedSkin, Likeness, OddTracks, Tremor, ShiveredGlass, FallenBirds, LooseShadow, DrainedLamp, WireTag, Suture }

    /// <summary>
    /// Everything fixed about the game: the entities, expertise, equipment and what rarity does to it, the roster, evidence and verses.
    /// All numbers are provisional and live here so they can be tuned in one place.
    /// </summary>
    public static partial class Catalog
    {
        public const int Kinds = 8, AllEntities = (1 << Kinds) - 1; /// <summary>The five the county knew before M009. Cases opened back then keep to them, so nothing in an old file changes.</summary>
        public const int Classic = 31;
        /// <summary>The ones that never hide in a person: an honest occupant leaves only these.</summary>
        public static readonly int Unhoused = Mask(EntityKind.Revenant, EntityKind.Ghost, EntityKind.Banshee, EntityKind.Shadow);
        public static int Bit(EntityKind k) => 1 << (int)k;
        public static int Mask(params EntityKind[] ks) { int m = 0; foreach (var k in ks) m |= Bit(k); return m; }
        public static IEnumerable<EntityKind> In(int mask) { for (int i = 0; i < Kinds; i++) if ((mask & (1 << i)) != 0) yield return (EntityKind)i; }
        public static int Count(int mask) { int n = 0; for (int i = 0; i < Kinds; i++) if ((mask & (1 << i)) != 0) n++; return n; }

        // ---- entities ----------------------------------------------------------------------------------------

        public sealed record EntityDef(EntityKind Kind, string Name, string Lore, string Counter, string Conditions, ItemKind Tool, float Tolerance, string Hostile);
        public static readonly EntityDef[] Entities =
        {
            new(EntityKind.Werewolf, "Werewolf", "A person by day. Something else when threatened, or when the moon is right. Fast, strong, and quick to dodge.",
                "A revolver loaded with silver bullets.", "One hit is not enough unless three openings hold at once. Field tools make them: stagger it, blind it, bind it, break off its attack, or have someone draw its eye. So do corners, its own attacks and an earlier silver wound. Better revolvers leave it less room to dodge.", ItemKind.SilverRevolver, 1.15f, "It is changing."),
            new(EntityKind.Vampire, "Vampire", "Passes for human, keeps odd hours, sleeps in its own earth. Moves faster than the eye and bends weak wills.",
                "A stake, driven home with a stake thrower.", "One stake is not enough unless enough openings hold at once: a sealed coffin, an earlier stake, lamplight, two of you beside it, or anything the field tools do to it. It heals if it feeds on someone alone. Better throwers are harder to step aside from or brush away.", ItemKind.StakeThrower, .85f, "It stops pretending."),
            new(EntityKind.Possession, "Possessing entity", "Something riding a human host. The host is innocent and must not be harmed.",
                "Exorcism: chant verses at the host from the book of rites.", "Each verse loosens its grip. Several voices together are harder to resist, and with two openings at once it cannot resist at all: hold the host, blind it, break its reach or draw its eye. Stronger books and discovered verses work faster.", ItemKind.RiteBook, 1f, "The host's face is no longer theirs."),
            new(EntityKind.Revenant, "Revenant", "The dead, walking, tied to the world by one object. It does not tire and it does not stop.",
                "Find and destroy its anchor. Shooting it only buys time.", "The anchor scanner marks an area; better scanners mark a smaller one. Its signal wakes the revenant, so be ready to slow it down. With two openings at once its tether shows and the area closes in, scanner or not. An occultist who handles the right object knows it.", ItemKind.AnchorScanner, 1f, "It is coming for you."),
            new(EntityKind.Ghost, "Ghost", "A presence that shows itself only now and then, and moves things around it.",
                "Photograph it with the capture camera while it manifests.", "Faint and short manifestations are hard to capture; better cameras catch them more often. Every opening the others make improves the plate. Hold the camera ready and it shoots the moment it appears.", ItemKind.CaptureCamera, .9f, "The place turns on you."),
            new(EntityKind.Shapeshifter, "Shapeshifter", "It wears people. The face is right, the voice is nearly right, and it has learned the rest by listening. Underneath there is something long and unfinished that does not like to be looked at.",
                "A form stabiliser, once it wears its own shape.", "Confronted, it fights on in a borrowed face. Two openings at once force it out of that. In its own shape one opening is yours already, and the stabiliser sets it when enough hold together. Out of everybody's sight it takes another face, so keep eyes on it.", ItemKind.FormStabiliser, 1f, "The face stays where it is. Nothing behind it does."),
            new(EntityKind.Banshee, "Banshee", "A grief with a voice. She stands in one place and mourns, and what she mourns has usually not happened yet. She does not touch anybody. She does not need to.",
                "A phase recorder: her own voice, played back against her.", "She draws breath for a whole turn, and then she cries. The recorder has to hear one cry through; a wall in between does it no harm. After that a resonance projector or a disruption charge breaks the next breath. Broken or cried out, she is out of breath: that is one opening, and the time to make the others and play her voice back. Until then get out of her sight, or brace.", ItemKind.PhaseRecorder, .95f, "She has turned to look at you, and she is breathing in."),
            new(EntityKind.Shadow, "Shadow", "Nothing casts it. It keeps to the unlit side of a building and it likes the building better with every lamp that fails. Light does not kill it. Light only leaves it nowhere to be.",
                "An arc lantern: light from which nothing falls away.", "It cannot cross lamplight, so lamps are walls. It puts them out when it can reach them. A flashlight beam, a lamp, a flash or a room with no dark left in it are all openings; the arc burns it out when enough hold at once. Left in the dark it mends.", ItemKind.ArcLantern, 1.05f, "The dark in the corner stands up."),
        };
        public static EntityDef Def(EntityKind k) => Entities[(int)k];

        // ---- expertise ---------------------------------------------------------------------------------------

        public static readonly (Expertise e, string name, string recognises)[] Expertises =
        {
            (Expertise.Physician, "Physician", "blood, bodies, pulse and temperature; treats wounds better"),
            (Expertise.Naturalist, "Naturalist", "fur, claw marks, animal remains, grave soil"),
            (Expertise.Technician, "Technician", "instrument readings at longer range; narrower anchor scans"),
            (Expertise.Occultist, "Occultist", "supernatural writing, coffins, anchors, possession; stronger verses"),
            (Expertise.Detective, "Detective", "how people behave, coffins, grave soil; keeps occupants calmer"),
        };
        public static string Names(Expertise x) { var l = new List<string>(); foreach (var (e, n, _) in Expertises) if ((x & e) != 0) l.Add(n); return string.Join(", ", l); }

        // ---- the roster --------------------------------------------------------------------------------------

        public sealed record Person(int Id, string Name, string Avatar, bool Female, Expertise Skill, int Capacity, string Title, string Bio)
        {   // what the campaign adds to somebody: experience, and wounds they have not got over
            public int Rank { get; init; } public int Hurt { get; init; }
        }
        public static readonly Person[] Roster =
        {
            new(0, "Ruth Calder", "Ruth", true, Expertise.Physician, 3, "Physician", "County surgeon until 1958. Steady hands, few words, a bag that clinks."),
            new(1, "Tomas Varga", "Tomas", false, Expertise.Naturalist, 3, "Naturalist", "Gamekeeper from the hill estates. Reads a trail like a newspaper."),
            new(2, "Ade Okafor", "Ade", false, Expertise.Technician, 3, "Technician", "Radio engineer. Builds the instruments, then trusts them more than people."),
            new(3, "Harald Nyberg", "Harald", false, Expertise.Occultist, 2, "Occultist", "Retired archivist. Has read the books nobody lends out. Travels light."),
            new(4, "Margaret Ellery", "Margaret", true, Expertise.Detective, 3, "Detective", "Twenty years with the county police. People tell her things."),
            new(5, "Evelyn Shaw", "Evelyn", true, Expertise.Occultist | Expertise.Naturalist, 2, "Folklorist", "Collects old stories in the hill villages, and the things the stories were about."),
            // not on the books at the start: they answer the county's advertisement
            new(6, "Nora Beckwith", "Nora", true, Expertise.Physician, 3, "Pathologist", "Signed one death certificate too many that she did not believe."),
            new(7, "Clara Osei", "Clara", true, Expertise.Detective, 3, "Reporter", "Fourteen years on the Courier's night desk. Knows who is lying, and who is only frightened."),
            new(8, "Wilma Hart", "Wilma", true, Expertise.Naturalist, 3, "Veterinarian", "Called to the farms when the animals will not go into the barn."),
            new(9, "Colm Reardon", "Colm", false, Expertise.Occultist, 2, "Former priest", "Left the church over something in a cellar. Kept the book."),
            new(10, "Jack Morrow", "Jack", false, Expertise.Detective | Expertise.Naturalist, 2, "Bail hunter", "Finds people who do not want to be found. Has started finding other things."),
            new(11, "Otto Brandt", "Otto", false, Expertise.Technician, 3, "Instrument maker", "Ground lenses for the observatory until the observatory asked him to stop."),
        };
        public static string First(Person p) => p.Name.Split(' ')[0];

        // ---- equipment ---------------------------------------------------------------------------------------

        public sealed record ItemSpec(ItemKind Kind, string Name, string Short, string Help, int Price, int Charges, int Ap, float Range);
        public static readonly ItemSpec[] Items =
        {
            new(ItemKind.SilverRevolver, "Silver revolver", "Silver", "Six silver rounds. Puts down a werewolf. Against anything else with a body it is only a revolver.", 120, 6, 2, 12),
            new(ItemKind.StakeThrower, "Stake thrower", "Stakes", "A spring-loaded launcher with four ash stakes. The answer to a vampire.", 140, 4, 2, 8),
            new(ItemKind.RiteBook, "Book of rites", "Rites", "Verses for driving out a possessing entity. Anyone can read from it; an occultist reads better.", 110, -1, 2, 7),
            new(ItemKind.AnchorScanner, "Anchor scanner", "Scanner", "Valve receiver tuned to a revenant's anchor. Marks the area where the anchor lies.", 130, -1, 1, 99),
            new(ItemKind.CaptureCamera, "Capture camera", "Camera", "Plate camera with a treated lens. Takes evidence photographs by itself, and captures a manifesting ghost.", 130, 8, 2, 9),
            new(ItemKind.EmfMeter, "EMF meter", "EMF", "Needle meter. Picks up field anomalies by itself within its range, even through walls.", 60, -1, 0, 4),
            new(ItemKind.UvLamp, "Ultraviolet lamp", "UV", "Shows what was wiped away: blood, prints, writing. Works by itself as you walk.", 60, -1, 0, 5),
            new(ItemKind.MedicalBag, "Medical bag", "Medical", "Dressings and stimulants. Treats a wound or gets a fallen investigator back up.", 50, 2, 1, 1.5f),
            new(ItemKind.ServiceRevolver, "Service revolver", ".38", "A .38 with lead rounds. Knocks anything with a body off balance. Useless against a ghost, and never to be pointed at a host.", 0, 6, 1, 12),
            new(ItemKind.Resonator, "Resonance projector", "Resonator", "A horn, a coil and a valve amplifier on a shoulder strap. Its tone unsettles anything unnatural, body or no body.", 0, 4, 2, 10),
            new(ItemKind.FlashGun, "Flash gun", "Flash", "A press photographer's reflector with magnesium bulbs. Blinds whatever is looking.", 0, 3, 1, 8),
            new(ItemKind.BindingLine, "Binding line", "Line", "A spring line-thrower with steel cable and salted iron weights. Holds a thing in place for a moment.", 0, 2, 2, 6),
            new(ItemKind.DisruptionCharge, "Disruption charge", "Charge", "A capacitor and a coil in a tobacco tin, thrown by hand. Breaks an attack, or a grip on somebody, at once.", 0, 2, 2, 5),
            new(ItemKind.Flashbang, "Flashbang", "Flashbang", "Magnesium and perchlorate in a tin, thrown at a spot. Blinds and deafens everything within 2.5 m of where it lands, your own people included.", 0, 2, 2, 9),
            new(ItemKind.FormStabiliser, "Form stabiliser", "Stabiliser", "A hoop of tuned coils on a pistol grip. Fixes a changing body in the shape it is in, for good. Useless until that shape is its own.", 150, 4, 2, 7),
            new(ItemKind.PhaseRecorder, "Phase recorder", "Recorder", "A battery tape machine with a horn. Takes down a voice, and gives it back half a wave late until there is nothing left of it. It has to have heard her cry first.", 140, -1, 2, 10),
            new(ItemKind.ArcLantern, "Arc lantern", "Arc", "A carbon arc behind silvered glass, with the battery on a strap. For two seconds nothing it shines on has a dark side.", 150, 3, 2, 5),
        };
        public static ItemSpec Spec(ItemKind k) => Items[(int)k];

        public static readonly string[] RarityNames = { "Common", "Uncommon", "Rare", "Epic", "Legendary" };
        public static readonly string[] RarityColors = { "#C9CCC2", "#86A86F", "#6E93C4", "#A27BC0", "#D4924A" };
        static readonly float[] PriceScale = { 1, 2.6f, 6, 13, 28 };
        public static int Price(ItemKind k, Rarity r) => (int)(Math.Round(Spec(k).Price * PriceScale[(int)r] / 10f) * 10);
        public static string ItemName(ItemKind k, Rarity r) => r == Rarity.Common ? Spec(k).Name : $"{RarityNames[(int)r]} {Spec(k).Name.ToLowerInvariant()}";

        // what rarity improves: the one thing each piece of equipment is for, never a universal number
        public static float RevolverEvade(Rarity r) => new[] { .55f, .45f, .35f, .25f, .15f }[(int)r];
        public static float StakeEvade(Rarity r) => new[] { .40f, .32f, .24f, .16f, .09f }[(int)r];
        public static float StakeDeflect(Rarity r) => new[] { .30f, .24f, .18f, .12f, .06f }[(int)r];
        public static int VersePower(Rarity r) => new[] { 14, 17, 21, 25, 30 }[(int)r];
        public static float ScanRadius(Rarity r) => new[] { 7f, 5.5f, 4.5f, 3.5f, 2.5f }[(int)r];
        public static float CameraBase(Rarity r) => new[] { .40f, .50f, .60f, .70f, .80f }[(int)r];
        public static float StabiliserSlip(Rarity r) => new[] { .50f, .41f, .32f, .23f, .14f }[(int)r];
        public static float RecorderHold(Rarity r) => new[] { .40f, .49f, .58f, .67f, .76f }[(int)r];
        public static float ArcSlip(Rarity r) => new[] { .45f, .38f, .31f, .24f, .17f }[(int)r];
        /// <summary>How far a piece reaches. Only the arc lantern throws farther for being better made.</summary>
        public static float Reach(ItemKind k, Rarity r) => k == ItemKind.ArcLantern ? Spec(k).Range + (int)r : Spec(k).Range;
        public static float InstrumentRange(ItemKind k, Rarity r) => Spec(k).Range + (int)r;
        public static int Charges(ItemKind k, Rarity r) => k == ItemKind.MedicalBag ? 2 + ((int)r + 1) / 2 : k == ItemKind.CaptureCamera ? 8 + (int)r : k == ItemKind.ArcLantern ? 3 + ((int)r + 1) / 2 : Spec(k).Charges;

        public static string Effect(ItemKind k, Rarity r) => k switch
        {
            ItemKind.SilverRevolver => $"Werewolf dodges {RevolverEvade(r):P0} of hits",
            ItemKind.StakeThrower => $"Vampire steps aside {StakeEvade(r):P0}, brushes aside {StakeDeflect(r):P0}",
            ItemKind.RiteBook => $"Each verse loosens its grip by {VersePower(r)}",
            ItemKind.AnchorScanner => $"Marks an area within {ScanRadius(r):0.#} m of the anchor",
            ItemKind.CaptureCamera => $"Capture chance {CameraBase(r):P0} on a clear manifestation; {Charges(k, r)} plates",
            ItemKind.FormStabiliser => $"Shapeshifter squirms out of {StabiliserSlip(r):P0} of settings",
            ItemKind.PhaseRecorder => $"Matches a banshee's voice {RecorderHold(r):P0} of the time, and surely once she is exposed",
            ItemKind.ArcLantern => $"Reaches {Reach(k, r):0} m, {Charges(k, r)} arcs; a shadow slips out of {ArcSlip(r):P0}",
            ItemKind.EmfMeter or ItemKind.UvLamp => $"Range {InstrumentRange(k, r):0} m",
            ItemKind.MedicalBag => $"{Charges(k, r)} uses",
            _ when IsField(k) => $"{Gives(k)}, {Spec(k).Range:0} m, {Spec(k).Charges} uses",
            _ => "",
        };

        // ---- evidence ----------------------------------------------------------------------------------------

        /// <summary>Who can read a piece of evidence: an expertise, or anyone carrying an instrument.</summary>
        public sealed record EvidenceDef(EvidenceKind Kind, string Name, Expertise Skill, ItemKind? Tool, int Fits, float Aggression, string Code);
        public static readonly EvidenceDef[] Evidence =
        {
            new(EvidenceKind.Fur, "Fur", Expertise.Naturalist, null, Mask(EntityKind.Werewolf), 4, "Trace seven. Organic. Non-human."),
            new(EvidenceKind.ClawMarks, "Claw marks", Expertise.Naturalist, null, Mask(EntityKind.Werewolf, EntityKind.Revenant), 2, "Trace four. Gouges, fresh."),
            new(EvidenceKind.Carcass, "Animal remains", Expertise.Naturalist | Expertise.Physician, null, Mask(EntityKind.Werewolf, EntityKind.Vampire), 3, "Stock down by the fence. Opened up."),
            new(EvidenceKind.BloodVials, "Stored blood", Expertise.Physician, null, Mask(EntityKind.Vampire), 7, "Red pantry. Samples, labelled."),
            new(EvidenceKind.BloodTrace, "Wiped blood", Expertise.None, ItemKind.UvLamp, Mask(EntityKind.Vampire, EntityKind.Werewolf), 2, "Glow on the boards. Somebody mopped."),
            new(EvidenceKind.Coffin, "Coffin", Expertise.Occultist | Expertise.Detective, null, Mask(EntityKind.Vampire), 8, "Long box. Slept in."),
            new(EvidenceKind.GraveSoil, "Grave soil", Expertise.Naturalist | Expertise.Detective, null, Mask(EntityKind.Revenant, EntityKind.Vampire), 3, "Churchyard dirt. Indoors."),
            new(EvidenceKind.Writing, "Supernatural writing", Expertise.Occultist, null, Mask(EntityKind.Possession, EntityKind.Ghost), 3, "Script on the plaster. Old hand."),
            new(EvidenceKind.Emf, "Field anomaly", Expertise.None, ItemKind.EmfMeter, Mask(EntityKind.Ghost, EntityKind.Possession, EntityKind.Revenant), 1, "Needle's up. Steady four."),
            new(EvidenceKind.Photograph, "Figure on a plate", Expertise.None, ItemKind.CaptureCamera, Mask(EntityKind.Ghost), 2, "Plate's got a passenger."),
            new(EvidenceKind.Keepsake, "Charged keepsake", Expertise.Occultist, null, Mask(EntityKind.Revenant, EntityKind.Ghost), 4, "Keepsake. Somebody's still holding it."),
            new(EvidenceKind.Behaviour, "Behaviour", Expertise.None, null, 0, 3, "Subject's wrong. Watch him."),
            new(EvidenceKind.Innocent, "Honest witness", Expertise.Detective, null, Mask(EntityKind.Revenant, EntityKind.Ghost, EntityKind.Banshee, EntityKind.Shadow), 0, "Subject's clean. Scared stiff."),
            new(EvidenceKind.ShedSkin, "Shed skin", Expertise.Physician | Expertise.Naturalist, null, Mask(EntityKind.Shapeshifter), 7, "Got a glove here. It isn't a glove."),
            new(EvidenceKind.Likeness, "False likeness", Expertise.Detective, null, Mask(EntityKind.Shapeshifter, EntityKind.Vampire), 3, "Papers don't match the party."),
            new(EvidenceKind.OddTracks, "Mismatched tracks", Expertise.Naturalist | Expertise.Detective, null, Mask(EntityKind.Shapeshifter, EntityKind.Werewolf), 3, "One set of prints. Two sizes."),
            new(EvidenceKind.Tremor, "Standing tone", Expertise.Technician | Expertise.Occultist, null, Mask(EntityKind.Banshee), 4, "Water's shaking. Nothing's near it."),
            new(EvidenceKind.ShiveredGlass, "Shivered glass", Expertise.Technician | Expertise.Detective, null, Mask(EntityKind.Banshee, EntityKind.Possession), 2, "Pane's gone. No stone, no blow."),
            new(EvidenceKind.FallenBirds, "Fallen birds", Expertise.Naturalist | Expertise.Physician, null, Mask(EntityKind.Banshee, EntityKind.Shadow), 2, "Birds down. Not a mark on them."),
            new(EvidenceKind.LooseShadow, "Loose shadow", Expertise.Occultist | Expertise.Detective, null, Mask(EntityKind.Shadow), 5, "Shadow on the wall. Nobody's in it."),
            new(EvidenceKind.DrainedLamp, "Drained lamp", Expertise.Technician | Expertise.Detective, null, Mask(EntityKind.Shadow, EntityKind.Ghost), 2, "Bulb's whole. Bulb's dead."),
            new(EvidenceKind.WireTag, "Brass tag on copper wire", Trained, null, AllEntities, 0, "Got a number here. Somebody's keeping count."),
            new(EvidenceKind.Suture, "Silver suture", Trained, null, AllEntities, 0, "Stitches. Good ones. On the wrong patient."),
        };
        /// <summary>Anybody with any training at all.</summary>
        const Expertise Trained = (Expertise)31;
        /// <summary>What tells one entity from another. A maker's mark does not: it says whose it is, never what.</summary>
        public static bool Tells(EvidenceKind k) => !Patrons.IsMark(k);
        public static EvidenceDef Ev(EvidenceKind k) => Evidence[(int)k];

        // ---- verses ------------------------------------------------------------------------------------------

        public sealed record Verse(int Id, string Name, int Power, string Line);
        public static readonly Verse[] Verses =
        {
            new(0, "The Loosening", 4, "Let go the hand that is not yours."),
            new(1, "Words of the Empty Room", 7, "This house has no chair for you."),
            new(2, "The Severing", 10, "What was tied is cut. What was taken is returned."),
            new(3, "Canticle of the Open Door", 14, "The door stands open. Go through it."),
        };
    }
}
