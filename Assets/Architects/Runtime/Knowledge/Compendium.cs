using System.Collections.Generic;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;

namespace Architects.Knowledge
{
    /// <summary>
    /// The Field Compendium: general knowledge, as opposed to the journal of one case. Pages about things with rules are put together here from the same catalogues, configuration and lesson
    /// texts the game runs on, so it cannot say anything else than what happens; only lore, folklore and history are written for it (CompendiumLore). What a campaign has not found out is
    /// left open, with what it would take, and pages whose very existence would give something away are not there until they have been earned.
    /// </summary>
    public sealed partial class Compendium
    {
        public readonly List<Article> Articles = new(); public readonly Glossary Words; readonly Campaign C; readonly MissionConfig Cfg; /// <summary>Pages that exist but have not been earned.</summary>
        public int Unwritten { get; private set; }
        public Compendium(MissionConfig cfg, Campaign campaign = null)
        {
            C = campaign; Cfg = cfg; Entities(); Behind(); Equipment(); Traces(); Conditions(); Procedures(); Phenomena(); Dark(); Relics(); Places(); Words = new Glossary(Articles); foreach (var a in Articles) a.See.RemoveAll(s => s == a.Id || Words.Get(s) == null);
        }
        public Article Get(string id) => Words.Get(id);
        public static string Name(Shelf s) => s switch { Shelf.Equipment => "Equipment and ammunition", Shelf.Phenomena => "Supernatural phenomena", Shelf.Relics => "Artifacts and relics", Shelf.Conditions => "Conditions and effects", Shelf.Procedures => "Actions and procedures", _ => s.ToString() };
        public static string About(Standing s) => s switch { Standing.Observed => "Field observation: seen by our own people", Standing.Researched => "Researched: established in our laboratory", Standing.Theory => "Theory: unconfirmed", Standing.Folklore => "Folklore: told, never observed. Nothing in the field depends on it", _ => "Established" };

        /// <summary>Pages with all the words asked for, those that have them in the title first.</summary>
        public List<Article> Search(string text)
        {
            var words = text.ToLowerInvariant().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); if (words.Length == 0) return new List<Article>(); string All(Article a) => string.Join(" ", new[] { a.Title, a.Sub, a.Short }.Concat(a.Terms).Concat(a.Body.SelectMany(p => p.Lines.Append(p.Head).Concat(p.Rows.Select(r => r.left + " " + r.right))))).ToLowerInvariant();
            return Articles.Select(a => (a, title: a.Title.ToLowerInvariant(), all: All(a))).Where(x => words.All(w => x.all.Contains(w))).OrderByDescending(x => words.Count(w => x.title.Contains(w))).ThenByDescending(x => x.a.Terms.Any(t => t.ToLowerInvariant() == text.Trim().ToLowerInvariant())).ThenBy(x => x.a.Title).Select(x => x.a).ToList();
        }

        Article Add(string id, Shelf s, string title, string brief, string icon, params string[] terms) { var a = new Article(id, s, title, brief, icon, terms); Articles.Add(a); return a; }
        /// <summary>A page that only exists once something has been learned.</summary>
        Article Earned(bool yes, string id, Shelf s, string title, string brief, string icon, params string[] terms) { var a = new Article(id, s, title, brief, icon, terms); if (yes) Articles.Add(a); else Unwritten++; return a; }
        bool Studied(string id) => C != null && C.Studied(id);
        static string Low(string s) => char.ToLowerInvariant(s[0]) + s[1..];
        static string Up(string s) => char.ToUpperInvariant(s[0]) + s[1..];
        static string Join(IEnumerable<string> l) { var a = l.ToList(); return a.Count == 0 ? "" : a.Count == 1 ? a[0] : $"{string.Join(", ", a.Take(a.Count - 1))} and {a[^1]}"; }

        public static string Id(EntityKind k) => k.ToString().ToLowerInvariant(); public static string Id(ItemKind k) => "item-" + k.ToString().ToLowerInvariant(); public static string Id(EvidenceKind k) => "trace-" + k.ToString().ToLowerInvariant(); public static string Id(Status s) => "is-" + s.ToString().ToLowerInvariant(); public static string Id(World.Site s) => "place-" + s.Key.ToLowerInvariant();

        // ---- entities -------------------------------------------------------------------------------------------------------

        void Entities()
        {
            foreach (var d in Catalog.Entities)
            {
                var k = d.Kind; var lore = Lore[(int)k]; string tool = Catalog.Spec(d.Tool).Name; int need = k switch { EntityKind.Werewolf => Cfg.WolfOpenings, EntityKind.Vampire => Cfg.VampireOpenings, EntityKind.Shapeshifter or EntityKind.Banshee or EntityKind.Shadow => Cfg.ThingOpenings, _ => Cfg.OtherOpenings };
                var a = Add(Id(k), Shelf.Entities, d.Name, $"{d.Lore.Split(". ")[0].TrimEnd('.')}. {d.Counter} {Catalog.WhyNot(k)}", "suspicion", lore.terms).Under(lore.sub).Shown(null, lore.caption, k == EntityKind.Possession ? "PossessedFarmer" : k.ToString()); a.Icon = IconOf(k);
                a.Say("What it is", d.Lore, lore.nature); a.Say("How it behaves", Lesson.Behaviour(k, Cfg)); a.Order("Neutralisation procedure", Procedure.For(k, Cfg, need).Select(s => $"{s.Title}{(s.Optional ? " (if you can)" : "")}. {s.Text}")); if (k == EntityKind.Werewolf) a.Say("Fewer hands", $"A team of two needs only {Cfg.WolfOpeningsPair} openings."); if (k is EntityKind.Shapeshifter or EntityKind.Banshee or EntityKind.Shadow) a.Say("Fewer hands", $"A team of two needs only {Cfg.ThingOpeningsPair} openings.", $"Nobody carries a {Low(tool)}? Then it can still be held off, understood and left alone for a night. Everything found stays found, and the store has common ones for any later visit.");
                a.Table("Openings of its own", Special(k)); a.Table("What the field tools do to it", Catalog.FieldTools.Select(t => (Catalog.Spec(t).Name, Catalog.Against(t, k) ?? "Nothing at all."))); a.Table("Evidence it leaves", Catalog.Evidence.Where(e => Catalog.Tells(e.Kind) && (e.Fits & Catalog.Bit(k)) != 0).Select(e => (e.Name, (Catalog.Count(e.Fits) == 1 ? "Settles it. " : "") + Reads(e))));
                if (C != null)
                {
                    var seen = C.Incidents.Where(i => i.Established && i.Truth == k && i.Visits > 0).ToList(); if (seen.Count > 0) a.Say(Standing.Observed, "Our own cases", seen.TakeLast(5).Select(i => $"{Campaign.Short(i.Opened)}, {C.File(i).Title}: {i.State switch { IncidentState.Closed => "ended by us", IncidentState.Tragedy => "ended badly, without us", IncidentState.Open => "still there", IncidentState.Faded => "went quiet", _ => "led on to another place" }}.").ToArray());
                    foreach (var id in new[] { StrategyCatalog.Notes(k), StrategyCatalog.Method(k) }) { var s = StrategyCatalog.Research(id); if (Studied(id)) a.Say(Standing.Researched, s.Name, s.Finding, s.Gives); else a.Missing(Standing.Researched, s.Name, $"{s.Question} {C.CanStudy(id) ?? "The laboratory can begin whenever somebody can be spared"}."); }
                }
                a.Say(Standing.Folklore, "What is told about it", lore.tales); a.With(Id(d.Tool), "openings", "exposed").With(lore.see); foreach (var e in Catalog.Evidence) if (e.Fits == Catalog.Bit(k)) a.With(Id(e.Kind));
            }
        }
        static string IconOf(EntityKind k) => k switch { EntityKind.Werewolf => "silver_revolver", EntityKind.Vampire => "coffin", EntityKind.Possession => "rite_book", EntityKind.Revenant => "anchor_stone", EntityKind.Shapeshifter => "form_stabiliser", EntityKind.Banshee => "phase_recorder", EntityKind.Shadow => "arc_lantern", _ => "capture_camera" };
        static string Reads(Catalog.EvidenceDef e) => e.Kind == EvidenceKind.Behaviour ? "Read by a physician or a detective." : e.Tool is { } t ? $"Read by anybody with {(t == ItemKind.EmfMeter ? "an EMF meter" : t == ItemKind.UvLamp ? "an ultraviolet lamp" : "a capture camera")}." : $"Read by {Join(Catalog.Names(e.Skill).ToLowerInvariant().Split(", ").Select(n => (n[0] == 'o' ? "an " : "a ") + n)).Replace(" and ", " or ")}.";
        IEnumerable<(string, string)> Special(EntityKind k) => Mission.OwnOpenings(k, Cfg);

        // ---- equipment ------------------------------------------------------------------------------------------------------

        void Equipment()
        {
            foreach (var s in Catalog.Items)
            {
                bool field = Catalog.IsField(s.Kind); var a = Add(Id(s.Kind), Shelf.Equipment, s.Name, $"{s.Help} {(s.Ap > 0 ? $"{s.Ap} AP, {(s.Range > 50 ? "works anywhere" : $"{s.Range:0.#} m")}." : "Works by itself.")}", null, ItemTerms(s.Kind)).Under(field ? "Field tool, standard issue" : "Specialised equipment"); a.Icon = ItemIcon(s.Kind);
                var facts = new List<(string, string)> { ("Cost to use", s.Ap == 0 ? "None. It works by itself as people move" : $"{s.Ap} AP"), ("Range", s.Range > 50 ? "The whole property" : $"{s.Range:0.#} m"), ("Uses", s.Charges < 0 ? "No limit" : $"{Catalog.Charges(s.Kind, Rarity.Common)} on a mission") }; if (field) facts.Add(("Effect", $"{Catalog.Gives(s.Kind)}. {Catalog.StatusHelp(Catalog.Gives(s.Kind))}")); else facts.Add(("Price", $"${s.Price} for a common one")); a.Say("What it is", s.Help).Table("In use", facts);
                if (field) a.Table("Against each entity", Catalog.Entities.Select(e => (e.Name, Catalog.Against(s.Kind, e.Kind) ?? "No effect.")));
                else
                {
                    if (Catalog.Entities.FirstOrDefault(e => e.Tool == s.Kind) is { } foe) { a.Say("What it ends", $"{foe.Counter} {foe.Conditions}"); a.With(Id(foe.Kind)); } a.Table("What quality changes", System.Enum.GetValues(typeof(Rarity)).Cast<Rarity>().Select(r => (Catalog.RarityNames[(int)r], $"{Catalog.Effect(s.Kind, r)}. ${Catalog.Price(s.Kind, r)}.")));
                    if (C != null) { var best = C.Supplies(s.Kind); a.Say(Standing.Researched, "What the store can supply", best == Rarity.Common ? $"Common ones only. {C.WhatUnlocks(s.Kind, Rarity.Uncommon)}." : $"Up to {Catalog.RarityNames[(int)best].ToLowerInvariant()}."); }
                }
                foreach (var l in Notes(s.Kind)) a.Say(l.head, l.lines); a.With(field ? new[] { "openings", Id(Catalog.Gives(s.Kind)), "ready" } : new[] { "ready", "quality" });
            }
            Add("quality", Shelf.Equipment, "Quality", "Common, uncommon, rare, epic or legendary. Better pieces do their one job better; no quality replaces an opening.", "worth_supportive", "~(?:un)?common ones", "legendary").Say("What it means", "Every piece of specialised equipment comes in five qualities. Each step improves the one thing that piece is for: how often a werewolf dodges, how tight the anchor search is, how often a plate catches.", "Field tools are standard issue and come in one quality.").Table("Where they come from", new[] { ("Common", "The store, at any time."), ("Uncommon", "The store, once there are field notes on what it is meant for."), ("Rare", "The store or a refit, once the countermeasure has been studied."), ("Epic", "The same, with a machine shop."), ("Legendary", "Nobody makes these any more. They are found, not bought.") });
            Add("silver", Shelf.Equipment, "Silver rounds", "Six to a revolver. The only thing a werewolf does not heal from. A hit wounds; with enough openings it finishes.", "silver_revolver", "silver rounds", "silver round", "silver bullets", "silver").Under("Ammunition").Say("What they do", "Silver burns a werewolf and keeps on burning: a wound with silver in it is an opening for everybody until the thing has circled undisturbed for " + Cfg.WoundCloses + " turns.", "Against a vampire or a revenant it is a bullet like any other: it knocks the thing off balance and no more. It does nothing at all to a ghost.").With(Id(ItemKind.SilverRevolver), "werewolf", "openings");
            Add("lead", Shelf.Equipment, ".38 lead rounds", "Ordinary police ammunition. Knocks anything with a body off balance (staggered). Kills nothing we deal with.", "service_revolver", "~(?<![\\d.])\\.38s?", "lead rounds").Under("Ammunition").Say("What they do", "A .38 staggers a werewolf or a vampire, and puts a revenant on the ground for a turn. That is what it is for: time, and an opening for whoever has the countermeasure.", "Never at a host: the person is innocent, and the thing riding them does not feel it.").With(Id(ItemKind.ServiceRevolver), Id(Status.Staggered));
            Add("ash", Shelf.Equipment, "Ash stakes", "Four to a thrower. A hit wounds a vampire; with enough openings it goes home.", "stake_thrower", "ash stakes", "~(?<!at )stakes?", "ash").Under("Ammunition").Say("What they do", "Ash, turned along the grain. One stake in it is an opening until it feeds on somebody alone. The one that finishes it has to be launched while enough openings hold at once.").With(Id(ItemKind.StakeThrower), "vampire", "openings");
            Add("plates", Shelf.Equipment, "Treated plates", "Glass plates for the capture camera. Every exposure uses one, whether it catches anything or not.", "capture_camera", "treated plates", "treated plate", "~plates?(?! holder)").Under("Ammunition").Shown("photo_Photograph", "Exposed at the farmhouse. Nobody was standing there.", null, "camera").Say("What they do", "The emulsion is treated to keep what an ordinary plate lets through. Eight to a camera, one more for every step in quality.").With(Id(ItemKind.CaptureCamera), "manifestation", "ghost");
        }
        static string ItemIcon(ItemKind k) => k switch { ItemKind.EmfMeter => "emf_meter", ItemKind.UvLamp => "uv_lamp", ItemKind.RiteBook => "rite_book", ItemKind.Resonator => "resonator", _ => Catalog.Spec(k).Name.ToLowerInvariant().Replace(' ', '_') };
        static string[] ItemTerms(ItemKind k) => k switch
        {
            ItemKind.SilverRevolver => new[] { "silver revolver", "silver revolvers" }, ItemKind.StakeThrower => new[] { "stake thrower", "stake throwers" }, ItemKind.RiteBook => new[] { "book of rites", "books of rites", "rite book" }, ItemKind.AnchorScanner => new[] { "anchor scanner", "anchor scanners", "scanner" }, ItemKind.CaptureCamera => new[] { "capture camera", "capture cameras", "the camera" },
            ItemKind.EmfMeter => new[] { "EMF meter", "EMF meters", "EMF", "the needle" }, ItemKind.UvLamp => new[] { "ultraviolet lamp", "ultraviolet lamps", "ultraviolet" }, ItemKind.MedicalBag => new[] { "medical bag", "medical bags" }, ItemKind.ServiceRevolver => new[] { "service revolver", "service revolvers" }, ItemKind.Resonator => new[] { "resonance projector", "resonator" },
            ItemKind.FlashGun => new[] { "flash gun", "flash guns" }, ItemKind.BindingLine => new[] { "binding line", "binding lines" }, ItemKind.DisruptionCharge => new[] { "disruption charge", "disruption charges" }, ItemKind.FormStabiliser => new[] { "form stabiliser", "form stabilisers", "the stabiliser" }, ItemKind.PhaseRecorder => new[] { "phase recorder", "phase recorders", "the recorder" }, ItemKind.ArcLantern => new[] { "arc lantern", "arc lanterns", "the arc" }, _ => new[] { "flashbang", "flashbangs" },
        };
        IEnumerable<(string head, string[] lines)> Notes(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.CaptureCamera: yield return ("Strength of the manifestation", new[] { "A faint one takes 30% off the plate, a full one adds 15%, and one that is about to fade takes off 10%. Beyond 5 m each metre costs 3%.", $"Every opening the others make adds {Cfg.PlateOpening * 100:0}%." }); yield return ("Holding it ready", new[] { "Uses the rest of the turn. The camera then fires by itself the moment something shows in view, 10% surer than by hand. That is usually the only way to catch a brief one." }); break;
                case ItemKind.EmfMeter: yield return ("Reading the needle", new[] { "Within its range it reads a disturbance by itself, through walls, on the same floor. Farther off the needle only stirs: the arrow beside the investigator shows roughly which way, and whether it comes from the floor above or below. The stronger the arrow, the closer.", "A field that stays in one place marks where something keeps returning. One that moves off when it is followed is only passing through.", $"A technician reads {Cfg.TechnicianBonus:0} m farther." }); break;
                case ItemKind.BindingLine: yield return ("On a ghost", new[] { "There is iron in the line. A manifesting ghost that is caught in it stays for another turn, which is time for another plate." }); yield return ("Taking hold", new[] { $"{Cfg.LineHold * 100:0}% on something with nothing else on it, and certain once anything else is." }); break;
                case ItemKind.Resonator: yield return ("Taking hold", new[] { $"{Cfg.ResonatorHold * 100:0}% on something with nothing else on it, and certain once anything else is." }); break;
                case ItemKind.Flashbang: yield return ("Your own people", new[] { $"Everybody within {Cfg.BangRadius:0.#} m of where it lands is dazed, and loses an action point next turn. Throw it past the thing, not at your feet." }); break;
                case ItemKind.AnchorScanner: yield return ("The search area", new[] { $"The circle is somewhere around the anchor, never centred on it. A technician gets a smaller one. Two openings on the revenant close it in further, down to {Cfg.TetherMin:0.#} m.", "Every reading wakes the revenant." }); break;
                case ItemKind.FormStabiliser: yield return ("Which shape it holds", new[] { "The one it is in. Used on a borrowed face it would make the loan permanent, so nobody pulls the trigger until the face is off." }); yield return ("Without enough openings", new[] { "Part of it sets and the rest gets away. The set part is an opening until it takes another face.", $"Within {Cfg.SureRange:0} m, with enough openings, it cannot miss." }); break;
                case ItemKind.PhaseRecorder: yield return ("Getting her on tape", new[] { $"It runs by itself, and hears through walls for {Cfg.VoiceRange:0} m. Her mourning on tape settles what she is. To be used against her it needs one cry, from the first note to the last: a breath that is broken leaves nothing on the tape." }); yield return ("Playing it back", new[] { $"With enough openings it always works, as long as she is in sight and a cry is on the tape. Before that each opening adds {Cfg.RecorderOpening * 100:0}%, and a match only stops her mouth for a turn and leaves her out of tune, which is an opening." }); break;
                case ItemKind.ArcLantern: yield return ("What it does to a shadow", new[] { "Scorches it, which is an opening until it has mended in the dark; with enough openings, burns it out. A flashlight or a lamp only moves it along." }); yield return ("The battery", new[] { "Three arcs on a common one. Better mirrors throw farther and waste less." }); break;
                case ItemKind.RiteBook: yield return ("Reading aloud", new[] { $"An occultist's verse is {Cfg.OccultistVerse:0} points stronger, and a second voice in the same turn adds {Cfg.ChorusBonus:0}. The host may resist, less so with every opening." }); break;
            }
        }

        // ---- evidence -------------------------------------------------------------------------------------------------------

        void Traces()
        {
            foreach (var e in Catalog.Evidence.Where(e => Catalog.Tells(e.Kind)))
            {
                bool own = e.Kind == EvidenceKind.Behaviour; var a = Add(Id(e.Kind), Shelf.Evidence, e.Name, own ? "How the occupant acts, for whoever is trained to notice. What it means depends on what is noticed." : $"Points to {Finding.AnyOf(e.Fits)}. {Reads(e)}", "evidence", TraceTerms(e.Kind)).Shown("photo_" + e.Kind, "From the archive.");
                if (own) a.Say("What it is", "Pulse, temperature, eyes, appetite, the way somebody answers. The occupant has to be uneasy enough to show it, and the investigator close by.").Say("Who reads it", $"A physician or a detective within {Cfg.BehaviourRange:0.#} m."); else { a.Say("What it proves", Catalog.Why(e.Kind, e.Fits)).Table("Points to", Catalog.Entities.Select(x => (x.Name, (e.Fits & Catalog.Bit(x.Kind)) != 0 ? Catalog.Count(e.Fits) == 1 ? "Yes, and to nothing else" : "Possible" : "Ruled out"))); a.Say("Who reads it", Reads(e) + (e.Tool == null ? $" It takes light and a distance of {Cfg.Perception:0.#} m, or {Cfg.PerceptionLit:0} m in a lit room. Anybody else can only say that there is something there." : "")); }
                if (e.Kind is EvidenceKind.Emf or EvidenceKind.Photograph) a.Say("What it says about the room", e.Kind == EvidenceKind.Emf ? "A steady field that breathes marks the room a ghost returns to. A field that moves is only passing. The journal says which it was." : "A ghost is photographed where it stands every night: the room on the plate is the room it returns to.").With("hauntroom");
                if (e.Kind is EvidenceKind.Tremor or EvidenceKind.LooseShadow) a.Say("What it says about the room", "This is the room it keeps to, tonight and on any later night. Called there, it comes at once and the team has the first move.").With("hauntroom", "provoke");
                if (C != null) { int n = C.Exhibits.Count(x => x.Kind == e.Kind && x.Piece > 0); if (n > 0) { var l = C.Exhibits.Last(x => x.Kind == e.Kind && x.Piece > 0); a.Say(Standing.Observed, "In our archive", $"{n} {(n == 1 ? "exhibit" : "exhibits")}. The latest from {Campaign.Short(l.Day)}: \"{l.Text}\""); } }
                foreach (var x in Catalog.In(e.Fits)) a.With(Id(x)); a.With("reading");
            }
        }
        static string[] TraceTerms(EvidenceKind k) => k switch
        {
            EvidenceKind.Fur => new[] { "fur", "wolf hair" }, EvidenceKind.ClawMarks => new[] { "claw marks" }, EvidenceKind.Carcass => new[] { "animal remains" }, EvidenceKind.BloodVials => new[] { "stored blood" }, EvidenceKind.BloodTrace => new[] { "wiped blood" }, EvidenceKind.Coffin => new[] { "coffin", "coffins" }, EvidenceKind.GraveSoil => new[] { "grave soil" }, EvidenceKind.Writing => new[] { "supernatural writing" },
            EvidenceKind.Emf => new[] { "field anomaly", "field anomalies", "a steady field" }, EvidenceKind.Photograph => new[] { "figure on a plate" }, EvidenceKind.Keepsake => new[] { "charged keepsake", "keepsake", "keepsakes" }, EvidenceKind.Innocent => new[] { "honest witness" }, EvidenceKind.ShedSkin => new[] { "shed skin" }, EvidenceKind.Likeness => new[] { "false likeness" }, EvidenceKind.OddTracks => new[] { "mismatched tracks" }, EvidenceKind.Tremor => new[] { "standing tone", "standing tones" }, EvidenceKind.ShiveredGlass => new[] { "shivered glass" }, EvidenceKind.FallenBirds => new[] { "fallen birds" }, EvidenceKind.LooseShadow => new[] { "loose shadow", "loose shadows" }, EvidenceKind.DrainedLamp => new[] { "drained lamp", "drained lamps" }, _ => new string[0],
        };
    }
}
