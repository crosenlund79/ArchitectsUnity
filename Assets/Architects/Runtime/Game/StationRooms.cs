using System;
using System.Linq;
using Architects.Strategy;
using Architects.Tactics;
using UnityEngine;
using UnityEngine.UIElements;

namespace Architects.Game
{
    /// <summary>The working rooms: laboratory, workshop, infirmary, personnel and the Listening Room.</summary>
    public sealed partial class Station
    {
        void Laboratory()
        {
            Side($"{C.Places(Duty.Research)} places. {C.Exhibits.Count} exhibits in the archive, {C.Readings} recordings interpreted.", Duty.Research); var p = Paper("work-paper"); Tabs(p, ("open", "Lines of research"), ("done", "Findings")); var v = p.Scroll("grow");
            if (tab == "done") { bool any = false; foreach (var w in C.Studies.Where(w => w.Finished).Reverse()) { any = true; var s = StrategyCatalog.Research(w.Id); var c = v.Box("job"); c.Text(s.Name, "job-name"); c.Text(s.Question, "job-ask"); c.Text(s.Finding, "type"); c.Text($"{s.Gives}  Finished {Campaign.Short(w.FinishedOn)}.", "type fine"); } if (!any) v.Text("Nothing finished yet.", "type"); return; }
            foreach (var s in StrategyCatalog.Studies.Where(s => !C.Studied(s.Id)).OrderBy(s => C.CanStudy(s.Id) != null).ThenBy(s => s.Needs != null && !C.Studied(s.Needs)))
            {
                if (s.Needs != null && !C.Studied(s.Needs)) continue; string no = C.CanStudy(s.Id); var c = v.Box(no == null ? "job" : "job off"); c.Text(s.Name, "job-name"); c.Text(s.Question, "job-ask"); c.Text(s.Gives, "type fine");
                if (no != null) { if (s.Kind is { } k) Track(c, C.Samples(k), s.Exhibits, $"{C.Samples(k)} of {s.Exhibits} exhibits"); else c.Text(no + ".", "type fine bad"); continue; }
                Track(c, C.Progress(s.Id), s.Work, $"{C.Progress(s.Id)} of {s.Work}"); c.Text("Goes faster with " + Suited(s.Skill) + ".", "type fine"); Crew(c, Duty.Research, s.Id, s.Skill);
            }
        }
        static string Suited(Expertise e) => string.Join(" or ", Catalog.Expertises.Where(x => (x.e & e) != 0).Select(x => { string n = x.e.ToString().ToLowerInvariant(); return (n[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "an " : "a ") + n; }));

        void Workshop()
        {
            Side(C.Primed > 0 ? $"{C.Primed} set{(C.Primed == 1 ? "" : "s")} of primed field tools ready: the next team out has one more use in each." : null, Duty.Workshop, Duty.Construction); var p = Paper("work-paper"); Tabs(p, ("bench", "At the bench"), ("build", "Improvements"), ("store", "Supply store")); var v = p.Scroll("grow");
            if (tab == "build")
            {
                v.Text("Materials are paid for once. After that it takes people and days; up to three can work at the same time, and a technician does more.", "type fine");
                foreach (var f in StrategyCatalog.Facilities.OrderBy(f => C.Built(f.Id)).ThenBy(f => !C.Drawn(f)))
                {
                    string no = C.CanBuild(f.Id); bool done = C.Built(f.Id), begun = C.Buildings.Any(b => b.Id == f.Id); var c = v.Box(done || begun || no == null ? "job" : "job off"); var h = c.Box("row"); h.Text(f.Name, "job-name grow"); h.Text(done ? "built" : f.Room, "job-side"); c.Text(f.Plan, "job-ask"); c.Text(f.Gives, "type fine"); if (done) continue;
                    if (begun) { Track(c, C.Progress(f.Id), f.Work); Crew(c, Duty.Construction, f.Id, Expertise.Technician); } else if (no != null) c.Text(no + ".", "type fine bad"); else c.Press($"Order the materials, ${f.Cost}", "ink-button", () => { app.Click(); C.Break(f.Id); app.Autosave(); Draw(); });
                }
                return;
            }
            if (tab == "store") { Store(v); return; }
            var pr = v.Box("job"); pr.Text("Prime the field tools", "job-name"); pr.Text("New cells, new bulbs, line tested to breaking. Every belt tool gets one more use on the next case.", "type fine"); Track(pr, C.Priming, StrategyCatalog.PrimeWork, $"{C.Primed} of {StrategyCatalog.MaxPrimed} sets ready"); if (C.Primed < StrategyCatalog.MaxPrimed) Crew(pr, Duty.Workshop, Campaign.Prime, Expertise.Technician);
            v.Text("REFIT EQUIPMENT", "type head"); v.Text("Raises one piece by one quality, for less than buying it. It stays on the bench, and out of the field, while somebody is working on it.", "type fine");
            foreach (var i in C.Stores.Sorted)
            {
                string id = i.Id.ToString(), no = C.CanRefit(i); bool begun = C.Refits.Any(w => w.Id == id); if (no != null && i.Rarity > Rarity.Common && !begun) continue; var o = v.Box(no == null ? "job slim row" : "job slim row off"); o.Box("gear-card shop").Icon(A, Icons.Of(i.Kind), "gear-draw"); var c = o.Box("ptext"); var h = c.Box("row"); var nm = h.Text(i.Name, "sname grow"); nm.style.color = Hud.Ink(i.Rarity); if (no != null) { h.Text(no, "job-side"); continue; }
                h.Text(begun ? "parts paid for" : $"parts ${C.RefitCost(i)}", "job-side"); c.Text($"Would become: {Catalog.Effect(i.Kind, i.Rarity + 1)}", "type fine"); if (begun) Track(c, C.Progress(id), C.RefitWork(i)); var it = i; Crew(c, Duty.Workshop, id, Expertise.Technician, a => C.Refit(a, it));
            }
        }
        /// <summary>What the county's supplier will sell. Common equipment always; the rest once the laboratory has done its part.</summary>
        void Store(VisualElement v)
        {
            v.Text("Common equipment is always for sale, closes any case, and is replaced free of charge when a team loses it. Better pieces are made to our own drawings.", "type fine");
            foreach (ItemKind k in Enum.GetValues(typeof(ItemKind)))
            {
                if (Catalog.IsField(k)) continue; var o = v.Box("job slim row"); var ic = o.Box("gear-card shop"); ic.Icon(A, Icons.Of(k), "gear-draw"); var kk = k; ic.Hover(t => Hud.About(t, kk, Rarity.Common, Catalog.Spec(kk).Name, null)); var c = o.Box("ptext"); var h = c.Box("row"); h.Text(Catalog.Spec(k).Name, "job-name grow"); h.Text($"{C.Stores.Items.Count(i => i.Kind == k)} on the shelf", "job-side"); var best = C.Supplies(k);
                for (var r = Rarity.Common; r <= best; r++) { var rr = r; int price = Catalog.Price(k, r); var b = c.Box("row store-row"); var n = b.Text(Catalog.RarityNames[(int)r], "store-tier"); n.style.color = Hud.Ink(r); b.Text(Catalog.Effect(k, r), "type fine grow"); b.Press($"${price}", price <= C.Stores.Funds ? "buy" : "buy off", () => { if (C.Buy(k, rr)) { app.Click(); app.Autosave(); Draw(); } }); }
                if (best < Rarity.Epic) c.Text($"{Catalog.RarityNames[(int)best + 1]}: {C.WhatUnlocks(k, best + 1).Replace("Needs ", "needs ")}.", "type fine");
            }
        }

        void Infirmary()
        {
            int beds = C.Places(Duty.Recovery), used = C.On(Duty.Recovery).Count(); Side($"{used} of {beds} beds taken.", Duty.Recovery); var p = Paper("work-paper"); p.Text("ON THE SICK LIST", "type head"); p.Text("A light wound does not keep anybody at home, but they go out already hurt. In bed people heal about twice as fast.", "type fine"); var v = p.Scroll("grow"); var hurt = C.Living.Where(a => a.Wounds > 0).OrderByDescending(a => a.Wounds).ToList(); if (hurt.Count == 0) v.Text("Nobody is hurt. Long may it last.", "type");
            foreach (var a in hurt)
            {
                var aa = a; var c = v.Box("job row"); c.Box("sick-face").style.backgroundImage = A.Face(a.Avatar); var t = c.Box("ptext"); t.Text(a.Name, "job-name"); t.Text($"{a.Wounds} {(a.Wounds == 1 ? "wound" : "wounds")}. {(a.Wounds >= StrategyCatalog.WoundsToGround ? "Cannot be sent out." : "Could be sent out, one wound down.")}", "type"); t.Text($"Well again in {Days(C.DaysToHeal(a, true))} in bed, {Days(C.DaysToHeal(a, false))} without.", "type fine");
                if (a.Duty == Duty.Recovery) c.Press("Leave the bed", "ink-button", () => { app.Click(); C.Assign(aa, Duty.Standby); Draw(); }); else { string no = C.Refuse(a, Duty.Recovery); if (no == null) c.Press("Put to bed", "ink-button", () => { app.Click(); C.Assign(aa, Duty.Recovery); Draw(); }); else c.Text(no, "job-side"); }
            }
            var low = C.Living.Where(a => a.Burdened).OrderByDescending(a => a.Burden).ToList(); if (low.Count == 0) return; v.Text("NOT ILL, BUT NOT THEMSELVES", "type head"); v.Text("They get less done, and a house feels it when they walk in. It passes by itself, and faster on leave or in bed. Whether they go out is still for you to say.", "type fine");
            foreach (var a in low)
            {
                var aa = a; var c = v.Box("job row slim"); c.Box("sick-face").style.backgroundImage = A.Face(a.Avatar); var t = c.Box("ptext"); t.Text(a.Name, "job-name"); t.Text($"{a.Weighs}. About {Days(a.Burden)} yet{(a.Duty == Duty.Leave ? "" : $", {Days((a.Burden + PersonnelCatalog.EaseOnLeave - 1) / PersonnelCatalog.EaseOnLeave)} on leave")}.", "type fine"); t.Text(C.Doing(a), "type fine");
                if (a.Duty == Duty.Leave) c.Press("Call back", "ink-button", () => { app.Click(); C.Assign(aa, Duty.Standby); Draw(); }); else if (a.Duty != Duty.Recovery) c.Press("Send on leave", "ink-button", () => { app.Click(); C.Assign(aa, Duty.Leave); Draw(); });
            }
        }

        void Personnel()
        {
            int wages = StrategyCatalog.Wage * C.Living.Count(), stipend = StrategyCatalog.StipendBase + StrategyCatalog.StipendPerStanding * C.Standing; Side($"Every Monday the county sends ${stipend} and we pay ${wages} in wages. How much it sends depends on how much it trusts us."); var p = Paper("work-paper"); if (file != null) { stage.Clear(); Dossier(); return; } Tabs(p, ("roster", "On the books"), ("circle", "Who knows whom"), ("hire", $"Applicants ({C.Candidates.Count})"), ("lost", "In memoriam")); if (tab == "circle") { Circle(p); return; } var v = p.Scroll("grow");
            if (tab == "hire")
            {
                v.Text(C.HirePrice == 0 ? "The county will pay for the next signature: the station cannot run on this few." : "New names every Monday.", "type fine"); if (C.Candidates.Count == 0) v.Text("Nobody else has answered this week.", "type");
                foreach (var a in C.Candidates.ToList()) { var c = v.Box("job row"); Card(c, a); bool can = C.HirePrice <= C.Stores.Funds; c.Press(C.HirePrice == 0 ? "Sign on" : $"Sign on, ${C.HirePrice}", can ? "ink-button" : "ink-button off", () => { if (!C.Hire(a)) return; app.Click(); app.Autosave(); Draw(); }); }
                return;
            }
            if (tab == "lost") { Memorial(v); return; }
            foreach (var a in C.Living.OrderBy(a => a.Duty != Duty.Standby)) { var aa = a; var c = v.Box("job row"); var t = Card(c, a); string no = C.Unfit(a); t.Text(C.Doing(a), no == null ? "duty free" : "duty"); if (Mood(a) is { } mood) t.Text(mood, "type fine bad"); var b = c.Box("card-buttons"); b.Press("Open the file", "ink-button", () => OpenFile(aa)); if (a.Duty != Duty.Standby) b.Press("Recall", "ink-button", () => { app.Click(); C.Assign(aa, Duty.Standby); Draw(); }); }
        }
        VisualElement Card(VisualElement c, Agent a)
        {
            c.Box("sick-face").style.backgroundImage = A.Face(a.Avatar); var t = c.Box("ptext"); var h = t.Box("row"); h.Text(a.Name, "job-name"); h.Text($"{a.Title}  ·  {StrategyCatalog.Ranks[a.Rank]}  ·  carries {a.Carries}", "pskill grow card-side"); t.Text($"{a.Bio} {a.Manner}", "type fine"); if (PersonnelCatalog.Of(a.Strength) is { name: { Length: > 0 } } st) t.Text($"{st.name}: {char.ToLowerInvariant(st.help[0])}{st.help[1..]}", "type fine"); t.Text("Reads: " + string.Join("; ", Catalog.Expertises.Where(e => (a.Skill & e.e) != 0).Select(e => e.recognises)), "type fine");
            if (a.Missions > 0 || a.Wounds > 0) { int next = a.Rank == 0 ? StrategyCatalog.SeasonedXp : StrategyCatalog.VeteranXp; t.Text($"{a.Missions} {(a.Missions == 1 ? "night" : "nights")} out, {a.Closed} closed. Experience {a.Xp}{(a.Rank < 2 ? $" of {next}" : "")}.{(a.Wounds > 0 ? $" {a.Wounds} {(a.Wounds == 1 ? "wound" : "wounds")}." : "")}", "type fine"); } return t;
        }

        void Listening()
        {
            Side("Something is keying a carrier in the hills. It is regular, it is patient, and now and then it mentions somewhere we know.", Duty.Monitoring, Duty.Interpretation); var p = Paper("work-paper"); var two = p.Box("row two-jobs");
            var a = two.Box("job"); a.Text("At the receivers", "job-name"); a.Text("Somebody sits up with the headphones on. A recording every two or three days; a technician hears more.", "type fine"); Track(a, C.Listened, StrategyCatalog.RecordingWork, "next recording"); Crew(a, Duty.Monitoring, "", Expertise.Technician);
            var b = two.Box("job"); b.Text("Reading the recordings", "job-name"); b.Text("What it says about our cases, or for the laboratory. Occultists and detectives are quicker at it.", "type fine"); var next = C.Unread.FirstOrDefault(); if (next != null) Track(b, next.Progress, StrategyCatalog.ReadingWork, $"{C.Unread.Count()} waiting"); if (next != null) Crew(b, Duty.Interpretation, "", Expertise.Occultist | Expertise.Detective); else b.Text("No recordings waiting.", "type fine bad");
            p.Text("RECORDINGS", "type head"); var v = p.Scroll("grow"); if (C.Recordings.Count == 0) v.Text("None yet.", "type");
            foreach (var r in C.Recordings.AsEnumerable().Reverse()) { var c = v.Box("job slim"); var h = c.Box("row"); h.Text($"{Campaign.Short(r.Day)}  {r.Kind.ToString().ToLowerInvariant()}", "sname grow"); h.Press("Play", "ink-button tight", () => app.Sound.Ui(Signal(r.Kind), .5f)); c.Text(r.Text, "type"); if (r.Read) c.Text(r.Meaning, "meaning"); else c.Text("Not interpreted.", "type fine"); }
        }
    }
}
