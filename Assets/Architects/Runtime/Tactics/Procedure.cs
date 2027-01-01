using System;
using System.Collections.Generic;
using System.Linq;
using Architects.World;

namespace Architects.Tactics
{
    /// <summary>One step towards ending an entity. Done, Now and Who are only filled in for a mission.</summary>
    public sealed record Step(string Title, string Text, bool Optional = false, bool Done = false, bool Now = false, string Who = null);

    /// <summary>
    /// How each entity is put down, in order, in one place: the compendium prints it, the journal repeats it, and on Easy the interface ticks it off as the night goes on.
    /// Numbers come from the configuration and conditions from the mission, so it says what the rules do.
    /// </summary>
    public static class Procedure
    {
        /// <summary>The steps as a reference, without looking at any mission.</summary>
        public static List<Step> For(EntityKind k, MissionConfig cfg, int need) => Build(k, cfg, need, null);
        /// <summary>The steps as they stand right now. Only for an entity the team has identified.</summary>
        public static List<Step> Now(Mission m)
        {
            var l = Build(m.Entity.Kind, m.Cfg, m.OpeningsNeeded, m); int next = l.FindIndex(s => !s.Done && !s.Optional); if (next < 0) next = l.Count - 1; if (m.Entity.Neutralized) next = -1;
            for (int i = 0; i < l.Count; i++) if (i == next) l[i] = l[i] with { Now = true }; return l;
        }

        static List<Step> Build(EntityKind k, MissionConfig cfg, int need, Mission m)
        {
            var d = Catalog.Def(k); var spec = Catalog.Spec(d.Tool); string tool = spec.Name.ToLowerInvariant(); var e = m?.Entity; var with = m?.Active.FirstOrDefault(h => h.Find(d.Tool) is { Charges: not 0 }); bool open = m != null && (e.Hostile || e.Revealed);
            string has = m == null ? null : with != null ? $"{with.Name} has it." : m.Piles.Any(p => p.Gear.Any(g => g.Kind == d.Tool && g.Charges != 0)) ? $"One lies on the ground{Lying(m, d.Tool)}." : "Nobody standing has one that works."; string count = m == null ? null : $"{m.OpeningCount()} of {need} now.{Makers(m, with)}"; var l = new List<Step>();
            void Add(string title, string text, bool done = false, string who = null, bool optional = false) => l.Add(new Step(title, text, optional, m != null && done, false, m == null ? null : who));
            switch (k)
            {
                case EntityKind.Werewolf:
                    Add("Carry silver", $"A {tool} with rounds in it. {Catalog.WhyNot(k)}", with != null, has); Add("Pair up", "Nobody farther than 3 m from somebody else. Alone, a person takes a double wound or is dragged away.", m != null && Paired(m), m == null || Paired(m) ? null : $"{Loner(m)} stands alone.");
                    Add("Bring it into the open", "Confront the occupant when everybody is in place. It is watching all of you at first, so a light in its eyes is the surest first opening.", open, m?.Occupant is { Present: true } o ? $"{o.First} is in the {Layout.NameOf(o.Cell)}." : null);
                    Add($"Put {need} openings on it in one turn", $"Stagger it, blind it, bind it, break off its attack or draw its eye. Its own attacks, corners and silver already in it count too.", m is { Exposed: true }, count);
                    Add($"Fire silver from within {cfg.SureRange:0} m", $"Exposed and this close, the shot cannot miss and finishes it. With fewer openings it only wounds: that wound is an opening until it has circled undisturbed for {cfg.WoundCloses} turns.", e is { Neutralized: true }, has); break;
                case EntityKind.Vampire:
                    Add("Carry stakes", $"A {tool} with stakes in it. {Catalog.WhyNot(k)}", with != null, has); Add("Seal its coffin", "If you find it. It can no longer flit or turn to mist, and that opening lasts all night.", e is { CoffinSealed: true }, m == null ? null : e.Coffin is { Found: true } ? $"It is in the {Layout.NameOf(e.Coffin.Cell)}." : "Not found yet.", true);
                    Add("Bring it into the open beside a lamp", "Confront the occupant in a lit room, two of you together. It puts out lamps when it can.", open, m?.Occupant is { Present: true } v ? $"{v.First} is in the {Layout.NameOf(v.Cell)}." : null);
                    Add($"Put {need} openings on it in one turn", "Lamplight on it and two of you right beside it are two. A field tool, a sealed coffin or an earlier stake make up the rest.", m is { Exposed: true }, count);
                    Add($"Launch the stake from within {cfg.SureRange:0} m", "Exposed and this close, it goes home. With fewer openings a stake only wounds: that is one opening, until it feeds on somebody alone.", e is { Neutralized: true }, has); break;
                case EntityKind.Possession:
                    Add("Bring a book of rites", "Anybody can read from it; an occultist's verses bite deeper. The host is innocent: never use a weapon on them.", with != null, has); Add("Look for stronger verses", "Old places sometimes keep them in chests and trunks.", m is { NewVerses: { Count: > 0 } }, null, true);
                    Add("Get within reach and in sight of the host", $"Verses carry {spec.Range:0} m. The first verse, or a confrontation, forces it into the open.", open, m?.Occupant is { Present: true } p ? $"{p.First} is in the {Layout.NameOf(p.Cell)}." : null);
                    Add($"Weaken its hold with {need} openings", "Hold the host with the binding line, blind it, break its reach or draw its eye. Then it cannot resist a verse, and each one bites deeper. Several voices in one turn help as well.", m is { Exposed: true }, count, true);
                    Add("Chant until its grip is gone", "Its grip recovers a little every turn that nobody chants. At 0% the host is free.", e is { Neutralized: true }, m == null ? null : $"Its grip is at {e.Attachment}%."); break;
                case EntityKind.Revenant:
                    Add("Bring an anchor scanner", $"{Catalog.WhyNot(k)} The scanner marks where to look; a technician gets a smaller area.", with != null || m is { Scans: { Count: > 0 } }, has); Add("Take a reading", "This wakes it, so have somebody ready with a field tool first.", m is { Scans: { Count: > 0 } }, m is { Scans: { Count: > 0 } } ? "The area is marked." : has);
                    Add("Keep it away from the searchers", "A bullet, the binding line or a disruption charge each cost it a turn, but not twice running. Never face it alone; hiding does not help.", false, m is { Exposed: false } && open ? count : null, true); Add($"Close the area in with {need} openings", "Its tether shows and the search area shrinks, scanner or not.", false, null, true);
                    Add($"Find the anchor and destroy it, {cfg.DestroyAp} AP", "An occultist who comes close to the right object recognises it. Breaking the wrong one only angers it.", e is { Neutralized: true }, m == null ? null : e.Anchor is { Known: true } a ? $"It is the {a.Name.ToLowerInvariant()}, {a.Slot.Where}." : "Not recognised yet."); break;
                case EntityKind.Shapeshifter:
                    Add("Carry the form stabiliser", $"With charge left. {Catalog.WhyNot(k)}", with != null, has); Add("Settle who it is", "Shed skin, a face that does not match its papers, two pulses. Never act on a guess: somebody who is only frightened is only frightened.", m is { Identified: { } }, null);
                    Add("Confront it with everybody in the room", "Shut the doors first. It turns on you in the face it is wearing, and nobody holding something ready will act against a face they know.", open, m?.Occupant is { Present: true } s ? $"{s.First} is in the {Layout.NameOf(s.Cell)}." : null);
                    Add($"Force it out of the face with {cfg.OtherOpenings} openings", "Any two at once, and what took the face off is spent on it: keep something back. Stagger it, blind it, bind it, break its attack, draw its eye or leave it no way out.", open && !e.Masked, m == null || !open ? null : e.Masked ? $"It looks like {e.FaceName}. {count}" : "It is in its own shape.");
                    Add("Keep it in sight", "Hidden from everybody for a moment, it takes another face and you begin again. The binding line and a shut room hold it.", false, null, true);
                    Add($"Set it with {need} openings", $"Its own face is one of them already. The stabiliser reaches {spec.Range:0} m and cannot miss within {cfg.SureRange:0}. With fewer, it half sets: one opening until the next face.", e is { Neutralized: true }, open && !e.Masked ? count : has); break;
                case EntityKind.Banshee:
                    Add("Bring a phase recorder", $"{Catalog.WhyNot(k)} A resonance projector or a disruption charge on somebody else's belt: nothing else breaks her breath.", with != null, has);
                    Add("Find the room she stands in", "She is heard from it, glass breaks around it, and water in it does not lie still.", m is { Haunt: { State: Haunting.Confirmed } } || open, m?.Haunt is { } her ? $"The {her.Room}." : m == null ? null : "Not known yet."); Add("Call her out in that room", "She turns to you at once, and you have the first move. She is watching all of you, so no tool takes hold yet: use it to get behind a wall, the recorder within earshot.", open);
                    Add("Let her cry once, on tape", $"The recorder runs by itself and needs one cry from beginning to end, within {cfg.VoiceRange:0} m. It hears through walls, so whoever carries it need not be in the room. Do not break this breath: a broken one leaves nothing on the tape.", m is { Voice: true }, m == null ? null : m.Voice ? "On the tape." : Earshot(m, with));
                    Add("Get her out of breath", "She draws breath for one turn and cries at the end of the next. A resonance projector or a disruption charge used while she draws it breaks the breath, and is two openings in one. Or sit the cry out behind a wall or a shut door, or braced: afterwards she is out of breath for your whole turn. A flash does not stop it, it halves how far it carries.", m is { Voice: true } && open && (e.Breath == Breath.Spent || m.Exposed), m == null || !open ? null : e.Breath switch { Breath.Drawing => m.Voice ? "She is drawing breath now: break it, or get out of her sight." : "She is drawing breath now. Let this one come.", Breath.Spent => "She is out of breath now.", _ => "She has not begun yet. That is not being out of breath." });
                    Add($"Play it back while {need} openings hold", "Being out of breath is one. Stagger her, blind her, bind her, disrupt her or draw her eye for the rest, all in the same turn, and use the recorder last. Then it silences her for good; with fewer it may stop her for a turn, and leaves one opening.", e is { Neutralized: true }, open ? m.Untaped ? "Nothing to play back yet." : count : has); break;
                case EntityKind.Shadow:
                    Add("Bring an arc lantern", $"{Catalog.WhyNot(k)} Everybody else brings a working flashlight.", with != null, has); Add("Find the room it keeps to", "Lamps die around it, and there is a shadow on the wall that nobody casts.", m is { Haunt: { State: Haunting.Confirmed } } || open, m?.Haunt is { } dark ? $"The {dark.Room}." : m == null ? null : "Not known yet.");
                    Add("Make sure of the light", "It cannot cross lamplight. Switch on what works, and if the mains are out find the fuse box. It can be done with flashlights alone, but not by one person.", m != null && !m.MainsOut, m == null ? null : m.MainsOut ? "The mains are out." : "The mains are on.", true);
                    Add("Call it out", "In its own room it comes at once, and you have the first move. Stand where a lamp reaches you.", open); Add($"Put {need} openings on it in one turn", "A flashlight beam is one and costs nothing. A lamp switched on over it is another; so are a flash, the binding line, a disruption charge, somebody drawing it off, and a room with no dark left in it.", m is { Exposed: true }, open ? count : null);
                    Add("Strike the arc", "Exposed, it burns out. With fewer openings it is scorched and driven off: one opening until it has mended in the dark.", e is { Neutralized: true }, has); break;
                default:
                    var room = m?.Haunt; bool sure = room is { State: Haunting.Confirmed }; bool waiting = m != null && m.Active.Any(h => h.Ready == ItemKind.CaptureCamera);
                    Add("Bring a capture camera", $"With plates left. {Catalog.WhyNot(k)}", with != null, has); Add("Find the room it returns to", "It is always the same room, on every visit. A field that stays in one place, a figure on a plate and an appearance nobody asked for are the signs; two of them settle it. The needle of an EMF meter leads the way.", sure, room == null ? "No sign of it yet." : sure ? $"The {room.Room}." : $"Probably the {room.Room}. One more sign settles it.");
                    Add("Hold the camera ready with a view of the room", $"Holding ready uses the rest of the turn. The camera then fires by itself the moment the ghost shows, 10% surer than by hand, from up to {spec.Range:0} m. Stand within 5 m.", waiting || e is { Manifest: > 0 }, m == null ? null : waiting ? $"{m.Active.First(h => h.Ready == ItemKind.CaptureCamera).Name} is waiting." : with != null ? $"{with.Name} has the camera." : has);
                    Add("Keep it there and make openings", $"The binding line keeps it manifested for another turn: another plate. Every opening improves a plate by {cfg.PlateOpening * 100:0}%. Restless ghosts appear more often and more clearly; provoking one brings it out at once, near somebody.", m is { Exposed: true }, m == null ? null : e.Manifest > 0 ? count : Has(m, ItemKind.BindingLine) is { } line ? $"{line.Name} has a binding line." : "Nobody has a binding line.", true);
                    Add("Expose the plate", "Clear and full manifestations hold better than faint ones, and one that is about to fade is harder. A failed plate costs nothing but the plate.", e is { Neutralized: true }, m != null && with != null && e.Manifest > 0 && m.CannotTarget(with, with.Find(d.Tool)) == null ? $"{with.Name}: {UnityEngine.Mathf.RoundToInt(m.OddsOf(with, with.Find(d.Tool)).Win * 100)}% from here." : null); break;
            }
            return l;
        }
        static Hunter Has(Mission m, ItemKind k) => m.Active.FirstOrDefault(h => h.Find(k) is { Charges: not 0 });
        static string Lying(Mission m, ItemKind k) { var p = m.Piles.First(x => x.Gear.Any(g => g.Kind == k && g.Charges != 0)); return p.Van ? " in the van" : $" in the {Layout.NameOf(p.Cell)}"; }
        static bool Close(Mission m, Hunter h) => m.Active.Any(o => o != h && o.Cell.L == h.Cell.L && o.Cell.Flat(h.Cell) <= 3); static bool Paired(Mission m) => m.Active.All(h => Close(m, h)); static string Loner(Mission m) => m.Active.First(h => !Close(m, h)).Name;
        static string Earshot(Mission m, Hunter with) { if (with == null) return "Nobody standing has a recorder that works."; float d = with.Cell.Dist(m.Entity.Cell); return !m.Entity.Hostile ? $"Not yet. {with.Name} has it." : d <= m.Cfg.VoiceRange ? $"Not yet. {with.Name} is {d:0} m from her: near enough." : $"Not yet. {with.Name} is {Math.Ceiling(d):0} m from her: too far, it hears {m.Cfg.VoiceRange:0}."; }
        /// <summary>Who could make openings with what is on their belt, leaving out whoever has to finish it.</summary>
        internal static string Makers(Mission m, Hunter with)
        {
            var l = new List<string>(); foreach (var h in m.Active) if (h != with) { var g = h.Gear.FirstOrDefault(x => x.Field && x.Charges != 0 && Catalog.Against(x.Kind, m.Entity.Kind) != null && !m.Entity.Is(Catalog.Gives(x.Kind))); if (g != null) l.Add($"{h.Name} ({g.Spec.Name.ToLowerInvariant()})"); }
            return l.Count == 0 ? "" : $" {string.Join(", ", l)} can add to it.";
        }
    }
}
