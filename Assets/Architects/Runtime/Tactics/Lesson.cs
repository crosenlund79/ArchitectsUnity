using System.Collections.Generic;
using System.Linq;

namespace Architects.Tactics
{
    /// <summary>
    /// Teaching mode's words: a short hint for the situation the team is in, and the full guide to one entity. It reads the mission and changes nothing.
    /// Evidence, equipment and openings are listed from the catalogue and the rules, so the guide cannot disagree with them.
    /// </summary>
    public static class Lesson
    {
        // ---- the hint for right now ----------------------------------------------------------------------------------

        /// <summary>For anything but a lesson: nothing here may depend on what the entity is until the team has established it.</summary>
        static (string title, string text) Searching(Mission m)
        {
            if (m.Hunters.FirstOrDefault(h => h.State == Condition.Down && !h.Steadied && h.CarriedBy == null) is { } down) return ($"{down.Name} is down", $"{down.Fade} turns to reach them. Steady them, treat them with a medical bag, or carry them out.");
            if (m.Aggression >= m.Cfg.Agitated) return ("It is losing patience", "Bring people together, keep everybody within 3 m of somebody, and stop searching through belongings. Leaving now is a sound result: what you have learned is kept.");
            if (m.Evidence.FirstOrDefault(e => e.Hinted && !e.Found) is { } seen) { var by = m.Active.FirstOrDefault(h => (h.Who.Skill & seen.Skill) != 0); return ("Somebody saw something", $"There is something in the {World.Layout.NameOf(seen.Cell)} that needs {Or(Catalog.Names(seen.Skill))} to read. {(by != null ? $"Bring {by.Name} close to it, with a light." : "Nobody here can read it, so look for other traces.")}"); }
            var lines = new List<string>(); foreach (var d in Catalog.Evidence)
            {   // evidence that would tell the remaining suspects apart, and who here could read it
                int hit = d.Fits & m.Candidates; if (hit == 0 || hit == m.Candidates || d.Kind is EvidenceKind.Behaviour or EvidenceKind.Innocent) continue; var by = m.Active.Where(h => d.Tool is { } t ? h.Find(t) != null : (h.Who.Skill & d.Skill) != 0).Select(h => h.Name).ToList(); if (by.Count == 0) continue;
                lines.Add($"{d.Name} would point to {Finding.AnyOf(hit)}: {by[0]} can read it."); if (lines.Count == 3) break;
            }
            return ("Find out what it is", $"Walk through lit rooms and stand close to things; reading is automatic. {string.Join(" ", lines)}{(m.Occupant is { Present: true } o ? $" A physician or detective within 2.5 m of {o.First} notices how {Mission.Pron(o.Def)} behaves." : "")}");
        }
        /// <summary>What comes before anything about the entity: somebody holding on, going unseen, and what the team was sent for.</summary>
        static (string title, string text)? Tonight(Mission m)
        {
            var e = m.Entity; if (e.Neutralized || m.Captive != null) return null; bool wolf = e.Kind == EntityKind.Werewolf;
            if (m.Struggler is { } s) return ($"Get it off {s.Name}", $"{s.Name} braced and is holding it with bare hands. This is the turn to help: walk up and pull {s.Name} clear for {m.Cfg.PullAp} AP, or use a field tool on it from where you are. After this turn it finishes what it began.");
            if (m.Hunters.Any(h => h.State == Condition.Down && !h.Steadied && h.CarriedBy == null)) return null;
            if (m.Covert)
            {
                var risk = m.Exposures(); if (risk.Count > 0) return ("You are about to be noticed", $"{risk[0].why}. Before you end the turn: step out of its sight, put the flashlight off, move quietly, or hide. The presence meter shows what this turn would cost.");
                if (m.Aggression >= m.Cfg.Edge) return ("Leave now", "One more mistake and it finds you. What you have read is kept, and somebody can come back.");
                if (m.Useful) return ("Enough to be useful", "Leave by the road or the way you came in, and the night is a success. Every trace more makes the next visit easier, and every turn makes it more likely that you are found.");
                return ("Look without being seen", $"Two new traces, or knowing what it is, are enough. {Senses(e.Kind, m.Teaching || m.Identified == e.Kind)} Moving quietly costs distance, not action points.");
            }
            if (m.Primary == Aim.Recon) return ("You have been found out", $"That is not a failure. {(m.Useful ? "You have enough: get off the property." : "Get off the property, or fight if you are equipped for it.")} Brace when it comes for somebody and there is no way out of reach.");
            if (m.Primary == Aim.Survive) return ("Get out", "Stay together and make for the van. Field tools stop it for a moment, a shut and braced door holds it for one attack, and somebody who braces may hold it off until the others can help.");
            if (e.Hostile && m.Prey is { Guard: false, Ap: >= 2 } p && e.Plan == Plan.Attack && m.Hunts && !m.Exposed) return ($"It is coming for {p.Name}", $"{p.Name} can brace for {m.Cfg.GuardAp} AP: {UnityEngine.Mathf.RoundToInt(m.GuardChance(p) * 100)}% to hold, and more with somebody near. If it holds, the others get a whole turn to break it up. Or put somebody beside {p.Name} with a field tool ready.");
            if (e.Hostile && m.Primary is Aim.Neutralize or Aim.Anchor) return null; if (m.Guest is { Here: true } g) return g.Met ? g.With >= 0 ? ($"Bring {g.First} out", $"{m.Hunters[g.With].Name} leads the way at a slower pace; the others keep it busy. {g.First} counts as safe once they leave together at the road. Or end it with {g.First} alive.") : ($"Reach {g.First}", $"Walk up and take {g.First} along for {m.Cfg.LeadAp} AP. With it near and nobody within {m.Cfg.GuestCover:0} m, {g.First} has one turn.") : ($"Find {g.Name}", $"Look in {m.Places}. Reading traces on the way narrows down what you are up against.");
            if (m.Relic is { Safe: false } r) return r.By >= 0 ? ("Get it out", $"{m.Hunters[r.By].Name} has the {r.Name.ToLowerInvariant()}. It counts once {m.Hunters[r.By].Name} is off the property. If they fall, somebody else has to pick it up.") : ($"Find the {r.Name.ToLowerInvariant()}", $"Look in {m.Places}, with a light. Taking it will not go unnoticed, so have everybody ready to leave."); return null;
        }
        /// <summary>How each entity notices people who would rather not be noticed.</summary>
        static string Senses(EntityKind k, bool known) => !known ? "What gives you away depends on what is here: assume it hears, and sees a light." : k switch
        {
            EntityKind.Werewolf => "A werewolf hears people walking within 14 m and smells blood. Move quietly, and keep your distance.", EntityKind.Vampire => "A vampire sees in the dark, and a flashlight or a lit room from much farther. Put lights out and stay out of its line of sight.", EntityKind.Possession => "The host watches with ordinary eyes. Stay out of sight, and keep a rite book well away.",
            EntityKind.Revenant => "The dead man does not listen and does not look. He notices whoever comes within 7 m.", _ => "A ghost feels who is standing in its room, and a light there twice as much. Read what you need and step out again.",
        };
        public static (string title, string text) Now(Mission m)
        {
            if (Tonight(m) is { } first) return first; if (!m.Teaching && m.Identified != m.Entity.Kind && !m.Entity.Neutralized) return Searching(m);
            var e = m.Entity; var k = e.Kind; string tool = Catalog.Spec(e.Def.Tool).Name.ToLowerInvariant(); var with = m.Active.FirstOrDefault(h => h.Find(e.Def.Tool) is { Charges: not 0 }); string who = with != null ? $"{with.Name} has the {tool}." : $"Nobody standing has a usable {tool}: pick it up, or take it from whoever fell.";
            if (e.Neutralized) return ("It is over", "Nobody fades any more. Close the case, or walk everyone back to the van.");
            if (m.Captive is { } c) return ($"Rescue {c.Name}", $"Get somebody beside it with 1 AP left, loosen its hold in one of the ways above, then choose Pull {c.Name} free. A disruption charge, or a hit with {(k == EntityKind.Vampire ? "a stake" : "silver")}, makes it let go by itself. A flashbang loosens it too.");
            if (m.Hunters.FirstOrDefault(h => h.State == Condition.Down && !h.Steadied && h.CarriedBy == null) is { } down) return ($"{down.Name} is down", $"{down.Fade} turns to reach them. Steadying stops the clock, a medical bag gets them up, and carrying them keeps them alive. Somebody else should keep it busy meanwhile.");
            if (e.Hostile)
            {
                if (k == EntityKind.Revenant) return m.Scans.Count > 0
                    ? ("Find the anchor", "Search the marked area and destroy the right object; a wrong one only angers it, and an occultist can tell them apart. Another reading, or two openings at once, marks a new area. The others hold it off.")
                    : ("Locate the anchor", $"Shooting only buys time. {who} Take a reading, or put two openings on it at once so its tether shows.");
                if (m.Exposed) return ("Finish it now", $"{Catalog.ExposedGives(k)} {who} Openings the team made end with your turn.");
                if (k == EntityKind.Possession) return ("Chant, and hold it off", $"{who} Every verse lowers its grip, {e.Attachment}% now, and a turn without one gives some back. Flash the host and what it throws goes wide; a disruption charge stops the throwing. Never shoot the host.");
                if (k == EntityKind.Ghost) return ("Photograph it while it shows", $"{who} Expose a plate now, or hold the camera ready for its next appearance. Other tools improve the plate. If it is too much, leave the building: it calms down.");
                if (m.Hunts && e.Plan == Plan.Attack && m.Prey is { } p) return ($"It is coming for {p.Name}", $"Put somebody within 3 m of {p.Name}, or hold a field tool ready there to spoil the attack. Draw it in with somebody safer, or brace a shut door. {who}");
                return ("Make openings", $"{who} {(k == EntityKind.Vampire ? "Light the lamps, stay in pairs, and seal the coffin if you can reach it." : "Close up, shut doors, and draw it in. Left alone, a silver wound closes.")} It takes {m.OpeningsNeeded} openings at once to finish it.");
            }
            int found = m.Evidence.Count(x => x.Found); var left = m.Evidence.Where(x => !x.Found && !(x.Kind == EvidenceKind.Innocent)).GroupBy(x => x.Kind == EvidenceKind.Behaviour ? x.Title : Catalog.Ev(x.Kind).Name).Select(g => g.First()).ToList();
            if (m.Teaching && found < 2 && m.Aggression < m.Cfg.Agitated && left.Count > 0) return ("Look for its traces", $"Walk the right people through lit rooms; reading is automatic. {string.Join(" ", left.Take(4).Select(x => $"{(x.Kind == EvidenceKind.Behaviour ? "The occupant's behaviour" : Catalog.Ev(x.Kind).Name)}: {Reader(m, x)}.").Distinct())}");
            return k switch
            {
                EntityKind.Werewolf => ("Set the trap", $"{who} Keep the others in pairs near {m.Occupant?.First}, in a room with doors you can shut, then confront {m.Occupant?.First}. You get the first move."),
                EntityKind.Vampire => e.Coffin is { Found: true } && !e.CoffinSealed ? ("Seal the coffin first", "It costs 1 AP beside the coffin and is one opening for the rest of the night: no flitting, no mist. It will notice.")
                    : ("Choose the room", $"{who} Meet {m.Occupant?.First} beside working lamps with two investigators close, then confront. {(e.CoffinSealed ? "The coffin is sealed: one opening already." : "Finding and sealing its coffin first gives you a lasting opening.")}"),
                EntityKind.Possession => ("Prepare the rite", $"{who} Bring everyone who can help within sight of {m.Occupant?.First}, then chant or confront. Either forces it into the open."),
                EntityKind.Revenant => ("Before you wake it", $"{who} A reading marks the anchor's area and wakes the revenant. Post somebody with a field tool toward the fence first, and the others where they can search."),
                _ => ("Wait for it", $"{who} Hold the camera ready {(m.Teaching ? $"in the {World.Layout.NameOf(World.Layout.HauntRooms[e.Haunt])}, where it returns most" : "where its traces were found")}, or provoke it to bring it out. Restless ghosts show themselves more often and more clearly."),
            };
        }
        /// <summary>Who on this team can read it, by training or by instrument.</summary>
        static string Reader(Mission m, Evidence x)
        {
            var l = m.Active.Where(h => x.Tool is { } t ? h.Find(t) != null : (h.Who.Skill & x.Skill) != 0).Select(h => h.Name).ToList(); string needs = x.Tool is { } tool ? Tool(tool) : Or(Catalog.Names(x.Skill));
            return l.Count > 0 ? $"{string.Join(" or ", l)}" : $"needs {needs}, not on this team";
        }
        static string Or(string names) => string.Join(" or ", names.Split(", ").Select(n => (n[0] == 'O' ? "an " : "a ") + n.ToLowerInvariant()));
        static string Tool(ItemKind k) => k switch { ItemKind.EmfMeter => "an EMF meter", ItemKind.UvLamp => "an ultraviolet lamp", _ => "a " + Catalog.Spec(k).Name.ToLowerInvariant() };

        // ---- the guide -------------------------------------------------------------------------------------------------

        public static List<(string title, List<string> lines)> Guide(Mission m)
        {
            var k = m.Entity.Kind; var d = Catalog.Def(k); var cfg = m.Cfg; var g = new List<(string, List<string>)>(); g.Add(("Tonight", new List<string> { Aims.About(m.Primary) }.Concat(m.Circumstances).Concat(m.Primary == Aim.Recon ? new[] { Senses(k, true), "The presence meter names what would give you away if the turn ended now. Doors, digging through belongings and hurried steps count as well.", "Being found out does not end the night. You have the first move: leave, hide or fight." } : new string[0]).ToList()));

            var ev = new List<string>(); foreach (var x in Catalog.Evidence)
            {
                if ((x.Fits & Catalog.Bit(k)) == 0) continue; int others = x.Fits & ~Catalog.Bit(k);
                ev.Add($"{x.Name}. Read by {(x.Tool is { } t ? $"anyone with {Tool(t)}" : Or(Catalog.Names(x.Skill)))}. {Catalog.Why(x.Kind, x.Fits)}{(others == 0 ? " On its own it settles the case." : $" So it does not settle the case: {Finding.AnyOf(others)} would fit too.")}");
            }
            foreach (var x in m.Evidence.Where(x => x.Kind == EvidenceKind.Behaviour)) ev.Add($"{x.Title}. Read by {Or(Catalog.Names(x.Skill))} standing close to the occupant once the presence is uneasy enough. {Catalog.Why(x.Kind, x.Fits)}");
            g.Add(("Characteristic evidence", ev));

            g.Add(("How it behaves", new List<string> { d.Lore }.Concat(k switch
            {
                EntityKind.Werewolf => new[] { $"It hides in the occupant until it is confronted, or until the presence meter reaches 100 and it strikes first.", $"It covers {cfg.WolfSpeed:0} m a turn and breaks through shut doors, which only slows it. It prefers somebody alone or badly hurt.", "With a loaded silver revolver near, it circles in the dark between attacks. Somebody alone takes a double wound or is dragged away." },
                EntityKind.Vampire => new[] { "It hides in the occupant until it is confronted, or until the presence meter reaches 100 and it strikes first.", $"It flits up to {cfg.VampireBlink:0} m on the same floor, turns to mist when hurt, and puts out lamps when it is lit or crowded.", "Its stare costs one action point next turn, unless somebody stands at the victim's shoulder. Feeding on somebody alone closes a stake wound." },
                EntityKind.Possession => new[] { "It rides the occupant, who is innocent. Verses or a confrontation force it into the open.", "It throws whatever is loose at people it can see, and its scream kills flashlights nearby.", "Its grip starts at 100% and recovers a little every turn nobody chants." },
                EntityKind.Revenant => new[] { "It stands by the fence outside until somebody goes too close, provokes it, or takes an anchor reading.", $"Then it walks {cfg.RevenantSpeed:0} m a turn toward its victim, finds people who hide, and hits twice as hard when they are alone.", "Shots put it on the ground for a turn. It always gets up while its anchor is whole." },
                _ => new[] { "It shows itself now and then, faint, clear or full. The more restless it is, the more often and the more clearly.", "Between appearances it flickers lamps, slams doors and kills flashlights.", $"Enraged, it appears every turn beside somebody and throws things. It calms down after {cfg.GhostCalmAfter} turns, or when nobody is left in the building." },
            }).ToList()));

            var kit = new List<string> { $"{Catalog.Spec(d.Tool).Name}: the only thing that ends it. {Catalog.Spec(d.Tool).Help}" }; foreach (var t in Catalog.FieldTools) kit.Add($"{Catalog.Spec(t).Name}: {Catalog.Against(t, k) ?? "no use at all."}"); kit.Add($"Medical bag: {Catalog.Spec(ItemKind.MedicalBag).Help}");
            g.Add(("Equipment", kit));

            var op = new List<string> { $"An opening is something that makes it vulnerable for a moment. At {m.OpeningsNeeded} at once it is exposed: {char.ToLowerInvariant(Catalog.ExposedGives(k)[0])}{Catalog.ExposedGives(k)[1..]}", "What the team puts on it lasts until your turn ends, so let the others act first and the countermeasure last. It is on its guard afterwards: the same tool does not work two turns running." };
            foreach (var o in m.Openings()) op.Add($"{o.Name}. {o.How}"); g.Add(("Creating openings", op));

            g.Add(("Neutralising it", new List<string> { Catalog.WhyNot(k) }.Concat(k switch
            {
                EntityKind.Werewolf => new[] { "Get the silver revolver within 5 m and the others in pairs, then confront the occupant. It is watching everyone at first, so the light in its eyes is the surest first opening.", $"Put {m.OpeningsNeeded} openings on it in one turn, then fire. Exposed and within {cfg.SureRange:0} m, the shot cannot miss.", $"With fewer openings a hit only wounds it, but that wound is an opening too, until it circles undisturbed for {cfg.WoundCloses} turns." },
                EntityKind.Vampire => new[] { "Seal the coffin if you find it. That opening lasts all night.", $"Fight beside lamps with two investigators next to it. Add a field tool to reach {m.OpeningsNeeded} openings, then launch the stake from within {cfg.SureRange:0} m.", "With fewer openings a stake only wounds it. That is one opening, until it feeds on somebody alone." },
                EntityKind.Possession => new[] { $"Chant within {Catalog.Spec(ItemKind.RiteBook).Range:0} m and in sight of the host. An occultist's verses bite deeper.", "Several people with books chanting in the same turn are harder to resist. With two openings it cannot resist at all.", "Search chests: old houses sometimes keep stronger verses. At 0% the host is free." },
                EntityKind.Revenant => new[] { "Take a reading with the anchor scanner. A technician gets a smaller area. This wakes the revenant.", "Search the marked area and destroy the anchor, 2 AP. An occultist who comes close recognises it.", "Meanwhile the others stagger, bind or disrupt it. Two openings at once show its tether and close the area in." },
                _ => new[] { "Hold the capture camera ready where it appears; it fires by itself the moment the ghost shows, with a better chance.", "Strong manifestations are easier to capture than faint ones. Every opening the others make improves the plate.", "The binding line keeps it manifested for another turn, which is another plate." },
            }).ToList()));

            var safe = new List<string> { $"Brace yourself ({cfg.GuardAp} AP): {(m.Hunts ? "a blow is softened, and what would have taken or felled somebody becomes a struggle. The one struggling cannot act for a turn; the others have that turn to pull them clear or shake it. Nobody can do it twice running, and alone it only buys a way out." : k == EntityKind.Revenant ? "its blow does one less." : "what is thrown misses far more often.")} It is no guarantee." };
            if (m.Hunts)
            {
                safe.Add("Stay within 3 m of somebody. Alone, or on the last of your strength, you can be overpowered and dragged off."); safe.Add("A field tool held ready goes off as it attacks and stops anyone being taken. A braced door takes one attack."); safe.Add($"When somebody is taken you have at least one full turn. Get beside it and loosen its hold: two of you beside it, any field tool that takes hold, {(k == EntityKind.Werewolf ? "a flashlight in its eyes, or every way out shut" : "lamplight on it, or its coffin sealed")}. Then pull them free, without a roll.");
                safe.Add($"A disruption charge, or a hit with {(k == EntityKind.Vampire ? "a stake" : "silver")}, makes it let go at once. Take the freed one out of reach: it does not have to be finished the same turn.");
            }
            else safe.Add(k switch { EntityKind.Possession => "Stay out of the host's sight when you have nothing to do there. Blinded, whatever it throws goes wide; disrupted, it throws nothing.", EntityKind.Revenant => "Keep away from it and never face it alone. Hiding does not help. Hold a tool ready between it and those who are searching.", _ => "Stay out of its sight after your plate is taken. Blinded, what it throws goes wide. If it is too much, take everyone outside until it calms." });
            safe.Add($"Somebody at zero is down and fades in {cfg.FadeTurns} turns. Steadying stops the clock, a medical bag gets them up, and they can be carried to the van."); safe.Add("What somebody drops can be picked up, and investigators beside each other can hand equipment over."); g.Add(("Protecting and rescuing people", safe));
            return g;
        }
    }
}
