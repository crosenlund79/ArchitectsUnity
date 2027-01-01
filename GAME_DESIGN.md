# The Architects — Game Design

Single source of truth for design in this repository. Consolidated 2026-12-14 from the Godot project's design records ([`Docs/Archive`](Docs/Archive/README.md)), its M001–M003 prototypes, the owner's Unity initialization brief, and the M001 commission. Revised 2026-12-15 for the M002 commission, *The Supernatural Hunters*,, 2026-12-19 for M003, *The Art of the Hunt*, and 2026-12-24 for M004, *Every Hunter Matters*, 2026-12-28 for M005, *The Old Station*, 2026-12-29 for M006, *Bonds and Sacrifice*, 2026-12-30 for M006.2 and M007, *Beyond the Farmhouse*, 2026-12-31 for M008, *Beyond the Veil*, M009, *Things in the Dark*, and M010, *The Architects*.

**Status labels**
- **Approved**: owner decision. `D###` refers to the archived decision log; *brief* is the Unity initialization brief; *M001* is the Farmhouse commission; *M002* is the Supernatural Hunters commission; *M003* is the Art of the Hunt commission; *M004* is the Every Hunter Matters commission; *M005* is the Old Station commission; *M006* is the Bonds and Sacrifice commission; *M006.2* and *M007* are the combined commission Clarity and Atmosphere and Beyond the Farmhouse; *M008* is the Beyond the Veil commission; *M009* and *M010* are the combined commission Things in the Dark and The Architects.
- **Exploring**: discussed, not approved. Do not implement without the owner's go-ahead.
- **Prototype**: a provisional choice made by Claude while building. Useful starting point, no authority.
- **Deferred**: approved to come later, or explicitly held back by the owner. Do not implement yet.

## 1. Vision

A grounded, atmospheric turn-based tactical strategy game about supernatural mystery, set in the **1960s** (M002). The player commands a small team of trained investigators in and around a small town, investigates a world that exists without them, and lives with the consequences. The working title is *The Architects* (D006; availability not checked).

Curiosity first, dread second: horror is an accent, not the genre or an intensity target (D020).

**Design philosophy (M002).** M001 showed that too much unfamiliarity makes investigation and neutralization hard to understand. So:
- Lean into familiar supernatural mythology; originality comes from how familiar mechanics combine.
- Introduce complexity gradually.
- The player commands trained investigators rather than performing every investigative task personally.
- Tactical depth comes from preparation, positioning, knowledge, risk management and cooperation.
- Countermeasure effectiveness replaces conventional damage scaling.

**Development focus (M005).** The strategic freeze of M003 is lifted. The tactical encounters now sit inside a first persistent campaign: a headquarters, a county, competing cases, people who can be spared for only one thing at a time, and consequences that stay. Tactical combat is not being overhauled, and direct testing of single encounters stays. The aim is a complete, playable loop that shows whether strategic choices change how a night in the field feels.

## 2. Approved direction

### Tactical
- Pure turn-based throughout exploration, investigation and combat. No real-time mode or transition (D019). Ambience and cosmetic animation may continue while the player thinks; tactical danger may not advance.
- **Three AP per hunter per turn** (D023). Baseline for playtesting; individual action costs are open.
- **No conventional military arsenal.** Specialized projectile weapons return only where mythology justifies them: a revolver with silver bullets for a werewolf, a stake thrower for a vampire (M002, replacing M001's no-firearms rule), and as the conventional sidearm of M004. Investigators are not soldiers.
- **Universal field equipment** (M004): every investigator carries something that works against every supernatural entity: a conventional revolver, resonance projector, flash device, binding device or disruption charge. It creates openings, interrupts and rescues, and never permanently neutralizes. Specialized countermeasures stay necessary.
- **Conditions** (M004): distracted, staggered, disoriented, restrained, exposed, disrupted. Understandable benefits, durations and limits; no excessive stacking and no permanent stun-locking.
- **Equipment is recoverable** (M004): it can be exchanged and taken from incapacitated colleagues for AP. Losing whoever carries the countermeasure must not automatically make a mission unwinnable, and rare equipment is never required.
- No enemy health bars and no universal damage statistic. Neutralization comes from applying the right countermeasure under suitable circumstances (M001, M002).
- Every countermeasure shows a preview before it is used: cost, requirements and understandable outcome probabilities. Evasion, deflection, failed capture, resistance and success are each communicated (M002).
- The central dilemma each turn: investigate, reposition, protect someone, or prepare to neutralize (M001).
- Players may act on incomplete knowledge and may provoke the entity (M001).
- Entities are never omniscient, and explored places do not stay safe (M001).
- Evidence: physical traces in the environment (fur, claw marks, coffins, blood, grave soil, writing, EMF, photographs, behaviour). Gathering it identifies the entity (brief, M002).
- Missions escalate from investigating to being hunted (brief). Investigation starts peaceful; the entity does not attack at once (M002).
- Each entity type has its own neutralization method; shooting is not the universal answer (brief).
- Investigators are vulnerable: wounds, incapacitation, rescue and extraction stay. Withdrawal is a legitimate outcome when the team is badly prepared. A mission can be completed, abandoned or restarted without friction (brief, D013, M002).
- Darkness is a tactical obstacle that items and abilities can counter. Selected areas may be almost black; orders and feedback stay readable without revealing unseen threats (D022).
- Fully rendered 3D encounters with a rotatable, zoomable tactical camera (brief, D021).

### The M002 loop
**Research → Prepare → Arrive → Investigate → Identify → Confront → Neutralize → Extract.** Every stage should be intuitive to a first-time player; the mystery is what the entity is and how it behaves, not how to operate the game (M002).
- **Research**: a case report with witness statements, incidents and possible threats. Preliminary research narrows the possible entity types without guaranteeing an identification.
- **Prepare**: two, three or four investigators with complementary expertise and limited equipment capacity. Expertise and equipment decide which evidence each one recognizes. A larger team brings more AP, expertise and flexibility but more intrusion and aggression; a smaller one is discreet, vulnerable and less versatile.
- **Arrive**: the organization is authorized to request access. Depending on the case an apparently ordinary occupant greets the team (and may secretly be the entity; never revealed automatically), an occupant is innocent or possessed, or the property seems abandoned. The team then spreads out through the property.
- **Investigate automatically**: investigators who come within reasonable range of evidence they are equipped and trained for recognize and interpret it without spending AP. Without the right expertise or equipment they may overlook it. No manual evidence combination, no arbitrary checklist. The player decides whom to send where, how to position the squad and how much risk to accept.
- **Shared case journal and entity assessment** update automatically and communicate discoveries, interpretations and likely countermeasures.
- **Communications**: investigators report automatically with a hand to the earpiece, a short coded professional line, then a plain narrated explanation; readable subtitles and a persistent log. Communications never interrupt gameplay unnecessarily. Voice assets come later; no paid voice generation.
- **Aggression** is visible, with reasons. It rises with team size, time, intrusive actions, sensitive locations, particularly incriminating discoveries, displayed countermeasures and provocation. Entity types have different tolerances. Identification alone does not trigger hostility, so the team can reposition and prepare before confronting deliberately. Too much aggression causes a premature transformation, manifestation or attack while the team is badly placed. Nothing progresses while the player thinks.
- Pre-mission research, squad preparation and equipment selection happen in the case folder, opened from the station (M005).

### Supernatural roster (M002)
| Entity | Approved characteristics | Countermeasure | Rarity improves |
| --- | --- | --- | --- |
| Werewolf | Can appear human; transforms to confront or attack; fast melee, supernatural reflexes | Revolver with silver bullets | Less room to dodge the shot |
| Vampire | Can appear human; supernatural movement, influence and defensive reflexes | Specialized stake thrower; stakes can be evaded or brushed aside | Less evasion and deflection |
| Possessing entity | Works through a human host | Ritual exorcism: verses chanted at the host, presented like a tactical psionic ability, with clear progress | Stronger verses break the attachment faster |
| Revenant | Relentless melee pursuer; conventional attacks never finish it | Find and destroy its anchor; a scanner shows an approximate search area | Narrower search area |
| Ghost | Manifests intermittently; supernatural environmental behaviour | Ghost capture camera | Better odds against weak or short manifestations |
| Shapeshifter (M009) | Convincing in a borrowed face; has to be brought to show its own shape first, never by attacking somebody unidentified | Form stabiliser | Less room to squirm out of the field |
| Banshee (M009) | Mourns in one room; a cry with a warning before it and a silence after it | Phase recorder: her own voice, half a wave apart | A steadier match |
| Shadow (M009) | Lives in the dark, cannot cross lamplight, puts lamps out | Arc lantern | Less edge for it to slip round |

Each has distinct evidence, behaviour, hostility transition and neutralization condition, on the farmhouse with seeded variation. Five coherent loops are preferred over depth within one entity.

### Equipment rarity (M002)
- Tiers **Common, Uncommon, Rare, Epic, Legendary**, inspired by Diablo but without damage inflation: rarity improves one specific effectiveness of one countermeasure.
- Common equipment stays viable with good preparation and positioning. No inflated health pools, mandatory rarity gates, piles of random modifiers or loot spam.
- A lightweight inventory and preparation screen; equipment and verses can be discovered in caches and special buildings; a basic store with valuable pieces priced accordingly. Economy values are provisional. Simple finances only (M005); no procedural loot ecosystem.

### Strategic
- Setting: a small town and the surrounding region (brief). Regional incidents compete for attention; the player chooses which to answer and when (M005).
- Headquarters: **The Old Station**, a repurposed combined fire and police station (brief, D026), with an operations room, evidence archive, research laboratory, workshop and armory, infirmary, personnel management and the Listening Room (M005).
- HQ management is **menu-driven and illustrated**, not a 3D walkable or simulated base (brief, M005). Atmospheric rooms, case folders, photographs, analog instruments, and a corkboard whose photographs are tied together with red thread.
- **The loop** (M005): headquarters → choice of case → preparation → tactical encounter → debriefing → persistent consequences → headquarters. Time passes only through deliberate choices, never while menus are read. It can be saved and continued.
- **Unattended incidents** may escalate or resolve, with understandable consequences. No universal countdown and no arbitrary campaign defeat (M005).
- **No pretended places** (M005): a location is playable only when it has its own site. Others may be on the map as seeds, and say so.
- **People are the scarce resource** (M005): deployment, research, construction, equipment work, recovery and listening each take a person and time. Whoever works is not available for deployment until reassigned or finished.
- Investigators persist with experience, basic progression, injuries, recovery and permanent loss; replacements can be hired (M005).
- Evidence from missions feeds research; research gives understanding, equipment and better countermeasures. Common equipment always stays accessible (M005).
- Construction works from blueprints and is paid for mainly with personnel and time, not a material economy (brief). Someone building is someone not deployed.
- **The Listening Room** monitors and interprets mysterious, systematic radio transmissions that yield leads and research opportunities (brief, M005).
- Persistent adversaries and competing supernatural factions come later (brief, D005).

### People and loss
- Hunters form genuine romantic relationships and become couples. Relationships stay lightweight and personally meaningful, not a social simulator (D024, D015). No automatic combat bonus for romance is approved.
- Loss is meaningful and comes from systemic pressure and difficult choices, never from a scripted death of a specific hunter (D013).
- Architects can have genuine feelings for individual hunters, independent of their stance toward humanity (D017).

### World
- **The 1960s** (M002): a convincing, grounded period across the whole game. Period architecture, wallpaper, furniture, appliances, rotary telephones, radios, televisions, lighting, vehicles, signage and outdoor objects; nothing conspicuously modern.
- Investigators are distinct individuals with believable anatomy in period clothes (coats, jackets, shirts, trousers, dresses, practical footwear), not modern military operators, with convincing movement and investigation animations.
- Equipment is analog: mechanical switches, dials and meters, period cameras and revolvers, discreet wired earpieces and portable radios. Fictional supernatural instruments look built from period technology.
- Supernatural creatures and Architects inhabit a broader ecosystem; creatures need not serve Architects (D003). No angel/demon mythology (D002).
- Analog communications equipment and unexplained radio signals are part of the identity (brief).
- Grounded supernatural mystery rather than generic horror (brief, D020).

### Presentation
- Lighting, shadow and spatial audio are first-class from the start. Sound is both atmosphere and tactical information (brief, D004).
- Muted, SirensWentQuiet-aligned colours with strong light/shadow contrast (D004, D021).
- Believable human proportions and ordinary, lived-in places.
- Case folders, typewritten reports, photographs and analog readouts. Keep the established logo, typography and muted identity, and excellent readability. No artificial VHS filters, exaggerated retro effects or campy monster-hunter aesthetics. Historical styling never excuses poor fidelity: aim for attractive realistic or semi-realistic visuals (M002).
- Audio: radio interference, relay clicks, analog equipment, period environment and vehicle sounds, a restrained eerie atmosphere. Missing audio never blocks play (M002).
- Usability: a new player understands the loop without external documentation. Briefing and objectives, readable aggression and assessment, automatic interpretation, equipment explanations, action previews, reasons for unavailable or failed actions, neutralization conditions once identified, extraction instructions, immediate restart and optional encounter selection for testing (M002).

### Product
- Single-player first, offline-capable Windows builds (brief).
- Noncommercial hobby project for now, no release commitment (D018).

## 3. Superseded decisions

| Was | Now |
| --- | --- |
| Voxels as the visual foundation (D001, D021); voxel surroundings as the desired direction (M003) | Detailed non-voxel surroundings with illustrated cardboard tokens; no further voxel experiments (M004) |
| Realistic-voxel characters, object-dependent smoothing (M001–M003) | Not carried over; purchased and AI-generated models are supported |
| 3D Old Station and voxel town as the HQ and region presentation (M002, M003) | Illustrated menus. The 3D prototypes are layout and mood reference |
| Visible workers carrying materials to a building site (D025, exploring) | Blueprints with personnel and time. Any visualization is illustration |
| M001 prototype's two actions per hunter | Three AP (D023) |
| No firearms at all (M001) | Mythologically justified projectile countermeasures only (M002) |
| The Guest and its refusal ritual as the mission foundation (M001) | Five familiar entities. The Guest is preserved only in the M001 checkpoint (tag and release `M001`) |
| Manual examination of each piece of evidence (M001) | Automatic expertise-based investigation (M002) |
| Hidden disturbance (M001) | Visible aggression meter with reasons (M002) |
| Unspecified era | The 1960s (M002) |

## 4. The Architects (approved direction, first part in the game with M010)

Set out by the M002 commission, begun by M010. What is built is described under M010 below; everything here is direction.
- Architects are **ancient, physically frail humanoid entities**. Their danger is knowledge, intelligence, influence and supernatural followers. No angel or demon mythology, and their origin is not explained in full.
- Each has an individual personality, interests, ways of communicating and preferred followers.
- Architect-bound entities are more capable than independent ones: they keep recognizable weaknesses but gain altered abilities or behaviour, never inflated health pools.
- Not every creature serves an Architect; the independent supernatural ecosystem stays (D003).
- They may develop attitudes toward particular investigators, from what they have met with themselves. They are never given unexplained knowledge, and there are no hierarchies, promotions or revenge ladders (D017, M010).
- Later, not commissioned: more Architects, factions that compete, contested relics, gargoyles, imps and other minions, the alignment, an ending.

## 5. Deferred

| Item | Why | Source |
| --- | --- | --- |
| Fighting or ending an Architect | A first meeting only; no death, no combat framework | M010 |
| Soul mechanics | Relationships came first, in M006 | M005, M006 |
| Competing Architect factions, contested relics, surveillance of the other realm | Not in the first campaign | M005 |
| Additional entity types | None unless necessary | M005 |
| Full strategic economy and procedural loot | Simple finances only | M002, M005 |
| Recorded voices for radio and narrator | Separate commission; no paid generation credits | M002 |

## 6. Exploring (not approved)

| Topic | Idea | Source |
| --- | --- | --- |
| The alignment | A rare alignment thins the veil and draws competing Architects. No countdown or forced defeat | D008 |
| Contested relics | Three-way missions with two rival factions; relic ownership persists | D009, R001, R002 |
| The Listening Room beyond M005 | Observing the other realm, against exposure, operator strain and unsolicited contact. M005 implements only monitoring and interpreting transmissions | D007 |
| Consequential choices | Original situational choices about injury, staying behind, capture and rescue. Inspired by Wildermyth, not copied | D016 |
| The fallen | Echoes, captured souls, contact through the Listening Room. Resurrection undecided; death must keep its weight | D014 |
| Autonomous strategic world | Factions act off-screen at an abstract level; failure changes the world | R001, R002 |
| Perception model | Separate illumination, visibility and awareness; a sound implies a place, not an exact cell | R004 |
| Research as revelation | Evidence → hypothesis → investigation → practical capability | R001 |

**Patent caution.** The Nemesis patents (US10926179B2, US11660540B2, US12201908B2) cover more than promotion ladders. Keep authored identities, direct relationships and knowledge-limited decisions; avoid hierarchies and automatic parameter changes to *other* NPCs after an encounter. Review before any public release (D018). Not a legal clearance. Details: [R003A](Docs/Archive/research/R003A_RESONANCE_AND_CHOICES.md).

## 7. M002, The Supernatural Hunters (prototype, in the game)

Provisional implementation choices. Every tactical number lives in `Assets/Architects/Settings/MissionConfig.asset` (reset to code defaults with `AgentScripts/ResetConfig.cs`); equipment and entity tables live in `Runtime/Tactics/Catalog.cs`.

**Investigators.** Six on the roster, two to four per case:

| Investigator | Expertise | Reads | Carries |
| --- | --- | --- | --- |
| Ruth Calder | Physician | blood, bodies, pulse and temperature; treats wounds better | 3 |
| Tomas Varga | Naturalist | fur, claw marks, animal remains, grave soil | 3 |
| Ade Okafor | Technician | instruments at longer range; narrower anchor scans | 3 |
| Harald Nyberg | Occultist | writing, coffins, anchors, possession; stronger verses | 2 |
| Margaret Ellery | Detective | behaviour, coffins, grave soil; keeps occupants calmer | 3 |
| Evelyn Shaw | Folklorist (occultist and naturalist) | both lists | 2 |

**Case file.** The case is seeded: the truth, four suspects (the truth always among them), witness statements, the occupant and their role (entity, host, innocent or absent). Two research requests each can rule one suspect out and never confirm one.

**Arrival.** The team waits at the van; the occupant greets them on the porch (or the house is open and empty). *Go in* starts the investigation; *Back to the van* abandons the case.

**Automatic investigation.** Perception about 4.5 m (7 m in light) with line of sight; behaviour tells need 2.6 m and enough pressure on the occupant (a calm entity hides them). EMF meters read through walls within range, UV lamps and cameras by line of sight; a technician adds 2 m. A reading without the right expertise produces a hint that someone else could read it. Each find goes to the journal, raises aggression by its weight, narrows the assessment and is radioed in code with a plain explanation.

**Aggression** starts at 4. Per turn +1, plus 1.1 for each investigator beyond two; arrival +2; entering the entity's sensitive room +6; opening a cache +5; showing a countermeasure in its sight +2.5; provoking +15; a wrong anchor destroyed +22; sealing a coffin +12; a failed confrontation +6. A detective on site softens intrusions to 75 %. Bands: calm, uneasy (35), agitated (65), on the edge (90), hostile (100). Tolerance scales everything: werewolf 1.15, possession and revenant 1.0, ghost 0.9, vampire 0.85.

**Countermeasures.**

| Entity | Neutralized by | Common → Legendary |
| --- | --- | --- |
| Werewolf | Silver revolver, 2 AP, 12 m, 6 rounds. Needs openings since M003 (§8) | Dodge 55 % → 15 % |
| Vampire | Stake thrower, 2 AP, 8 m, 4 stakes. Sealing its coffin costs 1 AP. Needs openings since M003 (§8) | Evade 40 → 9 %, brush aside 30 → 6 % |
| Possession | Book of rites, 2 AP a verse within 7 m, one verse per reader per turn; grip starts at 100. Several readers in one turn are harder to resist. Occultists and discovered verses add power. The host is never harmed | 14 → 30 per verse |
| Revenant | Anchor scanner (1 AP) marks a circle; wakes the revenant. Destroying an object costs 2 AP; the wrong one angers it. Shots only stagger it | Radius 7 → 2.5 m |
| Ghost | Capture camera, 2 AP, 9 m, while it manifests; held ready it fires when the ghost appears. Weak or fading manifestations are harder | 40 → 80 % on a clear manifestation |

Holding a weapon ready spends the remaining AP and fires as a reaction. Supporting kit: EMF meter, UV lamp (passive), medical bag (treat or revive, 1 AP).

**Costs.** 6 m of walking 1 AP (unused metres are kept; 5 m hurt, 4 m carrying), treat, steady, carry, hide, hand over, open a cache, confront, seal 1 AP; destroy an anchor 2 AP. Three wounds put an investigator down; they fade in five turns unless steadied, carried or revived. Lost investigators lose their equipment; the county re-issues common pieces.

**Economy (provisional).** Fund starts at $600 with one common piece of every kind (two EMF meters, two medical bags). A closed case pays $400; caches hold equipment, verses or cash. Prices scale 1 / 2.6 / 6 / 13 / 28 by tier from common prices of $50–140. Test encounters use the standard kit and change nothing.

**Seeded per case:** the entity, suspects, statements, occupant and role, evidence placement, coffin site, anchor and charged keepsakes, haunt room, cache contents, lamps and doors.

## 8. M003, The Art of the Hunt (prototype, in the game)

**Approved by the owner (M003 commission).** Three AP, purely turn-based. Cooperation, positioning, the surroundings and created opportunities before probability. Werewolves and vampires do not kill at once: they overpower and drag people away, and the others get one complete turn before the captive is killed or turned. Rescue, interruption and withdrawal must work without neutralising the entity. Captures emerge from play. Characters are illustrated cardboard tokens; the desired direction was then detailed voxel environments (superseded by M004). No new entity types.

Everything below is how Claude filled that in: provisional, for the werewolf and the vampire only. The rules of the other three encounters are unchanged. Rules in `Runtime/Tactics/MissionHunt.cs` and `MissionCapture.cs`, numbers in `MissionConfig.asset`.

**The problem.** With M002's rules a bot finished 30 werewolf and 30 vampire cases in 1.5 fight rounds on average, and more than half ended before the entity had attacked at all. A fight was one or two dice rolls.

**Openings.** A countermeasure only finishes the entity while enough openings hold at once: two for the werewolf (since M004 three, unless only two came), three for the vampire. Any other hit wounds it and it breaks away out of sight. Each opening also multiplies its chance to evade by 0.6; with enough openings it cannot evade at all, and within 5 m the hit is certain. There is no health bar; the panel at the top right lists every opening, whether it holds, and how to bring it about.

| Werewolf | Brought about by |
| --- | --- |
| Overextended | It has just attacked, or slammed into a braced door |
| Blinded | A flashlight in its eyes (1 AP, 7 m); its next move is at half speed |
| Cornered | Every way out of the room shut or guarded. It cannot flee, and it hits for two |
| Silver in it | One silver hit. Closes if it circles undisturbed for two turns |

| Vampire | Brought about by |
| --- | --- |
| Cut off | Its coffin sealed. No more flitting or mist |
| In lamplight | A lit lamp where it stands; flashlights are not enough |
| Crowded | Two investigators right beside it |
| Staked once | One stake hit. Closes if it feeds on someone alone |

A weapon held ready that catches it coming in counts as one more opening.

**Plans.** After its turn the entity settles on a plan and the team is told: whom it means to take, that it is circling in the dark (werewolf), or that it will put out the lamps and slip away (vampire). It prefers people who are alone or badly hurt. A wounded werewolf will not walk into a raised silver revolver unless someone draws it in.

**Answers.** Draw it in (1 AP, 16 m): it drops its plan and comes for the caller. Brace a closed door (1 AP): if that door is its quickest way in, the door takes its attack and leaves it overextended; it holds once, and the second time it gives way and hurts whoever is behind it. Closed doors slow the werewolf by 4 m each. Whoever stands in the only way to its prey takes the attack instead.

**Measured with the same bot, 30 cases each:**

| | Fight rounds, before → now | Ended before it attacked | Wounds per case | Neutralised |
| --- | --- | --- | --- | --- |
| Werewolf | 1.5 → 3.0 | 16 → 4 | 0.8 → 2.1 | 26 → 30 |
| Vampire | 1.5 → 3.7 | 18 → 12 | 0.5 → 0.9 | 28 → 28 |

The bot knows the rules and cannot say whether a fight is enjoyable; that needs the owner's playtest.

**Capture.** It takes whoever it strikes if they are alone or the blow would put them down, as long as someone else is still standing. The captive loses one health but always keeps one, cannot act, and is dragged up to 8 m (werewolf) or 6 m (vampire) a turn towards the lair or coffin, or away from the team. Closed doors cost it 3 m; braced doors and people in the way stop it. Taken in the entity's turn: the team has one complete turn. Taken in the middle of the team's turn: the rest of that turn and one complete turn. A sealed coffin buys one more against the vampire.

**Rescue.** Pull the captive free: 2 AP (1 since M004), right beside it, never a roll, once any one hold is loosened.

| Werewolf | Vampire |
| --- | --- |
| Two investigators beside it | Two investigators beside it |
| Blinded | In lamplight |
| Cornered | Cut off from its coffin |

A hit with silver or a stake also makes it let go. The freed investigator has 1 AP to get clear, and the entity backs off for a turn, so the team can leave instead of finishing it.

**Failed rescue.** The werewolf kills, the vampire turns. Its wounds close, it moves 2 m further a turn, and a vampire tears its sealed coffin open again.

**Measured with the bot, 14 cases each, per case:** werewolf 0.36 taken, 0.21 freed, 0.14 lost, 14 neutralised; vampire 1.43 taken, 1.29 freed, 0.07 lost, 12 neutralised and 2 unfinished.

**Tokens.** A die-cut card, 26 mm thick at figure scale, on a low wooden base. It shows its front when the figure faces the camera and its back when it faces away; the ring on the floor shows the exact direction. It moves only as a stiff object would: sliding, leaning, rocking, lunging, recoiling, tipping over. The living are printed on cream board and everything else on dark. A transformation turns the card on edge and another one, with a different outline, comes round.

**Voxel comparison.** M003 also had a voxel copy of the front hall for judging the direction. The owner chose the detailed non-voxel farmhouse (M004); the comparison was removed and survives in the tag `M003`.

## 9. M004, Every Hunter Matters (prototype, in the game)

**Approved by the owner (M004 commission).** Every investigator can act usefully against every entity with at least one universally effective tool, in a grounded 1960s analog style. Universal equipment never neutralizes anything; the specialized countermeasures keep that. Conditions are clear and short, without permanent stun-locking. Equipment can be recovered from colleagues, and losing the specialist does not by itself lose the case. Balanced for two, three and four investigators. Detailed non-voxel surroundings and illustrated tokens stay; voxel experiments are abandoned.

Everything below is how Claude filled that in: provisional. Rules in `Runtime/Tactics/MissionTools.cs`, texts and the tool table in `CatalogField.cs`, numbers in `MissionConfig.asset`.

**The belt.** Everyone is issued two different field tools, chosen on the team screen. They are free, never lost for good, refilled between cases and take none of the ordinary carrying capacity; there is belt room for a third picked up on the way. Only the service revolver has targets it cannot touch (a ghost, and a host who is innocent), so any two different tools include one that works.

| Tool | AP | Uses | Reach | Leaves it | How sure |
| --- | --- | --- | --- | --- | --- |
| Service revolver, .38 | 1 | 6 | 12 m | Staggered | Aimed shot; the werewolf dodges 20 %, the vampire 30 % |
| Flash gun, press reflector and magnesium bulbs | 1 | 3 | 8 m | Disoriented | Certain |
| Resonance projector, horn, coil and valve amplifier | 2 | 4 | 10 m | Disrupted | 80 % |
| Binding line, spring thrower with steel cable and salted iron | 2 | 2 | 6 m | Restrained | 70 % |
| Disruption charge, capacitor and coil in a tobacco tin | 2 | 2 | 5 m | Disrupted, and drops a captive at once | Certain |

Once anything else is on the entity it can no longer step aside: the projector and the line become certain, and nothing dodges the .38. That rewards acting in order rather than all doing the same.

**Conditions.** Each lasts through the entity's next turn, costs it something then, and is an opening until then.

| Condition | From | What it costs the entity |
| --- | --- | --- |
| Distracted | *Draw it in*, 1 AP, now against all five | It comes for whoever drew it. An opening for everyone except them |
| Staggered | .38; silver or a stake on the wrong body | Cannot overpower anyone, one wound at most. A revenant loses its turn |
| Disoriented | Flash gun; a flashlight still does it to a werewolf | Half speed; thrown things miss; no stare, shorter flit |
| Restrained | Binding line | Cannot chase, flee or overpower. It can still strike someone beside it. A ghost stays manifested |
| Disrupted | Projector, charge | No attack and no powers. A captor's countdown stands still for that turn |

**Limits.** When a condition wears off the entity is on its guard against that condition for one turn. Restrained and Disrupted (and Staggered for a revenant) share that guard, so it is never stopped two turns running. In the first round after a deliberate confrontation it is watching everyone and cannot be stopped or drawn. Distracted has no guard otherwise, because the price is paid by whoever draws it. While it holds somebody nothing is guarded: a rescue is never refused.

**Exposed** is not a separate effect but what enough openings at once amount to: three for the werewolf (two when only two investigators came) and the vampire, two for the others. The places and moments of M003 (cornered, in lamplight, overextended and so on) count together with the conditions.

| Entity | What being exposed gives the specialist | Why field tools cannot end it |
| --- | --- | --- |
| Werewolf | A silver hit finishes it | It heals from everything but silver |
| Vampire | A stake finishes it | It closes every wound but a stake's |
| Possession | Verses cannot be resisted and loosen 6 more | The host is not the enemy; only the rite drives it out |
| Revenant | Its tether shows: the search area closes in on the anchor, with or without a scanner | It gets up for as long as its anchor is whole |
| Ghost | Every opening adds 12 % to the plate, up to 95 % | It only scatters; only a treated plate holds it |

All five now announce what they are after, and the revenant walks 9 m a turn (6 in M002), because everyone has something to answer it with.

**Rescue.** Any field condition loosens a captor's hold, so one person beside it can pull the captive free, now for 1 AP (2 in M003, which one rescuer alone could hardly ever afford); a disruption charge makes it let go by itself from 5 m. A tool held ready goes off as it attacks and spoils that very attack, which prevents the capture. If only one investigator is left standing the team gets one more turn.

**Equipment changes hands.** What a captive carried, apart from the belt, falls where they were seized; what a lost investigator carried stays where they were lost. Picking up, giving and taking cost 1 AP a piece, from people who are down as well; putting something down is free. Whoever leaves in the van leaves their kit there for the others. Finishing the case recovers everything that was lying about.

**On screen.** Hovering an action shows cost, odds, effect, duration, how many openings it makes, who has the countermeasure, and why this alone does not end it. Conditions float above the entity and light up in the openings panel; faded ones are on guard. The journal page *Field tools* lists what each tool does to every entity still possible.

**Measured with the bot, 20 cases for each entity and team size** (same seeds with and without the field tools; "stopped" are cases it withdrew from, lost, or did not finish within 45 turns):

| | Team of 2 | Team of 3 | Team of 4 | Wounds per case at 2 / 3 / 4, without → with tools |
| --- | --- | --- | --- | --- |
| Werewolf | 17 closed, 3 stopped | 16 closed, 4 stopped | 19 closed, 1 stopped | 0.9 → 0.7 / 1.2 → 2.0 / 1.3 → 1.1 |
| Vampire | 18, 2 | 19, 1 | 20, 0 | 1.4 → 0.5 / 1.3 → 0.7 / 1.0 → 0.6 |
| Possession | 20, 0 | 20, 0 | 20, 0 | 3.1 → 2.4 / 3.1 → 0.4 / 4.1 → 1.0 |
| Revenant | 20, 0 | 20, 0 | 20, 0 | 1.2 → 0.7 / 0.7 → 0.4 / 0.4 → 0.3 |
| Ghost | 20, 0 | 20, 0 | 20, 0 | 0.4 → 0.5 / 0.1 → 0.1 / 1.0 → 0.5 |

The tools mostly buy safety: far fewer wounds against the possession and the vampire. Against the werewolf the bot gains nothing clear from them, and 20 cases are too few to tell small differences from chance. The revenant, the possession and the ghost are never lost by the bot and may be too easy. The bot knows the rules and cannot say whether any of it is enjoyable.

## 10. M005, The Old Station (prototype, in the game)

The first campaign. Rules are plain C# in `Runtime/Strategy/` and use the tactical rules without changing them; every number is in `StrategyCatalog.cs` and provisional. Everything here is a provisional implementation of the approved direction in §2. What was deliberately left out is in §5.

**The station.** A cutaway of the building leads to seven illustrated rooms. All pictures are painted by project tools from a stage set built with the game's own assets (`Editor/StationSet.cs`, `Tools/station_art.py`); the set never ships.

**The county map** shows Ashby on a 1957 survey sheet. Four sites could be visited in M005 (six since M007), each with its own floor plan, rooms, grounds and wording: a farmhouse, St. Brendan's Chapel with its rectory, the Old Mill, and the closed east wing of the County Hospital. The four share a building shell of the same outline. Harmon Quarry and the Pine Ridge mast are only marked.

**Calendar.** The campaign starts on Monday, 1 October 1962. A day passes when the player ends it, waits for news, or sends a team out. Nothing else moves the clock.

**Incidents.** At most four open cases. A new one is reported every two to four days, at a place that has none. Each has a seeded truth, four suspects, a source and statements, and goes from *reported* to *getting worse* to *critical* every three to five days if nobody comes. Each step adds a statement, raises the fee, and makes the entity easier to provoke. After critical it ends by itself: it goes quiet, or it ends badly and costs the county's confidence. What a team establishes on a visit stays in the file. The case file always says how long is left and what will happen.

**Confidence and money.** Confidence (0 to 10) sets the county's weekly stipend and is moved by closed, faded and tragic cases. Income is the stipend and case fees; costs are wages, trips, equipment, materials and hiring. The fund cannot end the campaign: standard equipment lost in the field is re-issued, and if fewer than three people are left the county pays for the next one.

**People.** Six at the start, six more written recruits, then generated ones. Two to four go out.
- Experience comes from nights in the field. *Seasoned* carries one more piece; *veteran* also walks a metre further per AP.
- Wounds from the encounter come home. Two or more keep somebody at home; one lets them go out already hurt. A bed roughly doubles healing. Two beds, four with the second ward.
- The dead stay dead and are remembered in Personnel. Nobody's death is scripted.

| Duty | Places | What it gives |
| --- | --- | --- |
| Research | 2 (3) | Progress on one study; suited expertise works half as fast again |
| Construction | 3 | Progress on one improvement |
| Workshop | 2 | Primed field tools (one more use each on the next case), or one piece refitted to the next quality |
| Receivers | 1 | A recording every two or three days |
| Interpretation | 1 | What a recording means |
| Infirmary | 2 (4) | Faster healing |

Taking somebody off work begun on an earlier day costs a day of handing over, so a team is not free just because it is needed.

**Research.** Exhibits count once the entity that left them is established. For each entity: *field notes* (3 exhibits) make it slower to take offence and allow an uncommon countermeasure; the *countermeasure* study (7 exhibits) allows a rare one. Epic pieces need the machine shop; legendary ones are only found. Four general studies cover instruments, medicine and the radio signal.

**Improvements.** Card index, exchange line, second ward, spectrograph bench, machine shop, directional aerial. Two plans exist from the start; the others come out of research.

**The Listening Room.** Recordings are carriers, voices, numbers or tones. Interpreted, one can rule out a suspect in an open case, report an incident before the county does, or advance a study. Two studies follow the signal itself: it can be placed on a bearing toward Pine Ridge that stops short of the mast, and it turns out to be a list of places. Nothing answers yet.

**Debriefing.** Outcome, people, evidence, account, equipment, and what changed. A team can be called back only until the presence turns on it; after that it has to get itself out. Being called back teaches nobody anything. The campaign is saved after every day, before every drive and after every case; leaving in the middle of an encounter returns to the evening before it. Three further copies can be kept.

**Tested with** `CampaignTests` (rules, saves, and a bot that plays weeks of campaign on three seeds), `SiteTests` (every site can be played and finished), and `AgentScripts/CampaignPlay.cs`, which plays nights through the real application.

## 11. M006, Bonds and Sacrifice (prototype, in the game)

The people of the campaign. Rules are plain C# in `Runtime/Strategy/` (`CampaignPeople.cs`, `CampaignBonds.cs`); texts and numbers are in `PersonnelCatalog.cs` and provisional. Encounters are played by the same rules as before.

**Who they are.** Each of the twelve written investigators has an age, an origin, a history, a manner, something they do off duty, something they keep, a temper, and one *strength* apart from their profession. Later recruits get a file put together from pieces. Strengths work at the station and in preparation, never in a fight:

| Strength | What it gives | Who |
| --- | --- | --- |
| Steady hands | Others in bed heal faster | Ruth |
| Hardy | Own wounds close sooner | Tomas, Wilma |
| Night owl | More from a day at the receivers | Ade |
| Patient reader | Reads recordings faster | Harald |
| A good ear | One more preliminary research request; does not add up | Margaret, Clara |
| Unshaken | Carries a loss half as long | Nora, Jack |
| Good company | The others get over things sooner | Evelyn, Colm |
| Clever hands | More done in the workshop | Otto |

**Careers.** Twelve days at a kind of work make somebody as good at it as one trained for it. A veteran who has spent five nights in the field beside a colleague learns that colleague's field, once. Which way somebody develops follows from how they have been used.

**Bonds.** Every pair has one, from colleagues through friends and close friends to walking out together and being a couple. They grow from nights in the field, rescues, hard nights and evenings at the station, faster between people who have something in common. Working at the same bench only goes so far: it never makes friends by itself. Each step takes days as well as warmth. Romance needs more: two adults of a similar age who could each care for somebody like the other, both free, close already, and something between them that is fixed when they meet and that nobody can see. Most pairs never have it. Nothing is arranged by the player and there is nothing to press. A couple may take rooms together.

**Strain.** Tempers that grate (plain-spoken and private, orderly and restless, devout and sceptical) can fall out, and people can blame each other after a loss. Two people who are not speaking get less done on the same job. It passes in one to two weeks, or on the way home from a night together. A couple of whom one has the night receivers hardly meets; after a week it is remarked on, after two it is a quarrel. Changing the duty mends it.

**What stays.** Events are written into the memory of those they happened to: rescues from both sides, first nights, wounds, long weeks in bed and who came to visit, promotions, quarrels, love, losses. A loss weighs on people for days, by how close they were: a month for a partner. So do captivity and going down. While it lasts they do a little less work, and each such person in a team makes the presence two points more restless, which is shown before the team leaves. Leave or a bed shortens it. Nobody is ever unavailable because of it: sending them is the player's choice. Whoever was closest keeps what the dead one carried.

**No deaths are scripted**, and no bond changes a roll, an action point or a wound. A colleague who cares may say something in the field when a friend is taken, falls or is freed; it is a line of text.

**Where it is seen.** The personnel dossier (particulars, service record, the others, what is not forgotten), *Who knows whom* (portraits on cork, joined by thread), *In memoriam* (portrait, record, who is left), a line now and then in the day book about something noticed, the team screen and the debriefing. Every figure in a service record comes from the campaign's own books.

**Saves** from M005 are brought up to date when loaded: nights shared, promotions, rescues and losses are read from the old debriefings. Counts that M005 did not keep start at zero.

**Sound** was overhauled in the same milestone: every creature has its own attacks and wounds, the field tools have their own sounds, footsteps follow the floor, and doors and walls decide what is heard and from where. See `Docs/ASSETS.md`.

**Tested with** `PeopleTests` (pace and limits of bonds, no combat effect, grief, careers, saves and the M005 upgrade) and `SoundTests` (what doors do to sound on every site).

## 12. M001, The Farmhouse (archived prototype)

The first mission, kept only in the `M001` tag and release.

**The Guest.** A house guest that counts itself one of the family: five places laid for four people. Tall, faceless, in old Sunday clothes; seen only in still poses.
- **It cannot move while a hunter watches it in light.** Watching it takes the place of overwatch. Each light lasts about two turns on it before failing, so hunters must take turns.
- It knows only what it sees, hears or stands next to. It roams, observes, stalks whoever is alone, hunts and recedes. Its temper (patient, restless, jealous) changes each night.
- **The refusal:** find the object it brought into the house, learn which of salt, iron or flame it cannot stand, seat the object in a circle and refuse it four times, one refusal a turn. It comes to undo them, and must be close by for the last.

**Evidence** stands in the house: UV prints and writing, EMF 0 to 5 with mundane decoys, orbs on photographs, what the family tried, and notes. Nine candidate objects, three handled by it, one of them its own. The journal records everything; nothing is required before acting.

**Disturbance** is hidden and shown only through lights, sound, readings and behaviour. It rises with time, noise, equipment and provocation, and falls after the Guest has been driven off.

**Costs.** 6 m of walking 1 AP (unused metres are kept), equipment 1, examine 1, ward 1, treat 1, draw the circle 2, each refusal 2; doors, switches, flashlight and facing free. Three wounds put a hunter down; they fade in five turns unless steadied, carried or revived.

**Seeded each night:** the object, the element, the temper, where it starts, prints, orbs, writing, lamps and doors.

Open for playtesting: length (aimed at 20 to 30 minutes), difficulty, and whether the rule about light is learned early enough.

## 13. What the Godot prototypes taught us

Reference values only (prototype status). None were confirmed by an owner playtest on record.

- **Light as a rule.** A creature was seen at up to 22 m when lit, 2.6 m in the dark; it saw hunters at 7 m in the dark, 22 m if lit or carrying a lit flashlight. Turning the flashlight off became a real choice.
- **Combat numbers.** Rifle 72 aim / 4–6 damage / optimal 12 cells; shotgun 74 / 5–8 / 4; revolver 66 / 3–5 / 6. Cover −20, unlit −10, clamped 5–95%. Hunters 8–11 HP, creature 16.
- **Free interactions.** Doors, switches, flashlight and facing cost nothing. Reconsider under three AP.
- **Movement stops when a threat comes into view.**
- **Camera.** Pitch followed zoom (−30° close, −62° far). Roof and wall cutaway must never reveal unseen actors.
- **Audio listener at the squad's focus, not the camera**, so panning does not grant omniscient hearing.
- **Cost drivers.** Shadow-casting lights re-rendering foliage and small props dominated frames. Budget shadowed lights; keep most practicals unshadowed.
- **Evaluate perception on events** (step, switch, door, turn), not per frame.

Known limitations not to inherit: no campaign state (mission results were forgotten), one deployable location, no investigation mechanics, ~27 s first HQ load from runtime voxel building, no recorded measurement on a real GPU.

## 14. Content seeds (prototype)

Authored placeholder fiction, all open to change. The town is deliberately unnamed.

- **Investigators:** see §7 for the M002 roster. The Godot prototypes had Ruth (rifle), Tomas (shotgun), Ade (rifle; works the receivers), Harald (revolver).
- **The Old Station:** built 1958, closed 1991; 1980s analog equipment (written before the 1960s setting; to be revised). Engine bays and workshop, hose tower with the antenna feed, lobby, former police office, Listening Room (old dispatch), infirmary (old interview room), armory, cells (one foil-lined), dormitory, kitchen, operations room, laboratory, evidence archive, shelter, and a **bricked-up basement room** with a scorched ring, a chair and a copper coil.
- **The signal:** a keyed carrier repeating every 23 minutes, bearing 047 toward Pine Ridge but not at the mast. First heard by local radio hams.
- **Places and leads:**
  - Farmhouse: lights on since dusk, nobody answers, the dog's chain snapped.
  - Wren Lake: a hum over the water and a light under it.
  - Pine Ridge transmitter; the council denies any fault.
  - St. Brendan's: the bell rang twice at night.
  - County Hospital: three admissions for "sleep disturbance".
  - Consolidated School: every radio tuned itself to one frequency.
  - The Old Mill: the wheel turns on still nights.
  - Harmon Quarry: closed after a 1974 collapse.
  - Starlite Drive-In: the screen was lit with no power.
  - Chapel: fresh flowers on an unmarked grave every Sunday.
  - The Holloway place: a light in an empty house.
  - Rail Depot: the night freight stopped for no reason.

## 15. Visual identity: "Analog Investigation" (prototype, Godot M003)

Characters are illustrated cardboard tokens (approved, M003; see §8): ink line, gouache-like colour, muted period palette, no cartoon exaggeration. Movement is restrained. The interface below is unchanged.

| Role | Colour | | Role | Font |
| --- | --- | --- | --- | --- |
| Charcoal (ground) | `#202521` | | Logo, headings, places, missions | Barlow Condensed |
| Off-white (text) | `#D9DCD1` | | Interface and body text | IBM Plex Sans |
| Sage (analog equipment) | `#899C86` | | Frequencies, readouts, logs | IBM Plex Mono |
| Old paper (evidence only) | `#B3A58F` | | | |
| Evidence red (evidence only) | `#97574C` | | | |

Logo motif: a keyed burst in a quiet receiver trace, with one red point tied to the title.

## 16. Open questions

1. Who do the investigators answer to (the county is a placeholder), and what do they already know? The decade is the 1960s; which year?
2. What do the Architects want, how many are there, and what does the alignment permit?
3. Do M001's action costs and movement hold up in play?
4. Do the M002 aggression weights, perception ranges and countermeasure odds make cases readable and tense, and how long should a case take?
5. Is two research requests the right budget, and should research ever confirm a suspect?
6. What should be lost permanently when an investigator is lost, beyond rarer equipment?
7. What can the player lose in the Listening Room? M005 only lets them learn.
8. How much does the region simulate when the player is not looking?
9. Are the M003 fights enjoyable: are the openings understandable, does the announced plan create tension, and is the vampire's third opening one too many?
10. Is one turn to save a captive the right pressure, and should a turned investigator come back as an enemy?
11. Do the five field tools each earn their place, and is choosing two of them a real decision?
12. Do the conditions read at a glance, and is a guard of one turn enough to keep an entity dangerous against four people?
13. Is an investigator without the countermeasure now as interesting to play as the one who carries it?
14. Do competing cases force real choices, or can a careful player simply do everything? How many open cases feel right?
15. Is a day the right unit, and is three to five days per stage the right pressure?
16. Is losing a whole team survivable and still painful?
17. Are the six sites different enough in play? (M007 gave each its own footprint, storeys and grounds.)
18. How much should the station explain about the signal, and when should something answer?
19. Do bonds grow at a believable pace over a campaign of ordinary length, and are couples rare enough to matter?
20. Is a burdened investigator a real dilemma, or simply sent on leave every time?
21. Should a loss change anything the player cannot see coming, such as somebody asking to resign?
22. Is the first letter in the fourth or fifth week early enough, and do answers feel as if they matter?
23. After the meeting, what should the two Architects want next?

### M006.1, investigation feedback and teaching mode (prototype, in the game)

**Findings.** Each discovery keeps what it did to the assessment (`Finding.cs`): which entities it supports, which it rules out, and why. It is worked out from the masks the rules narrow by; the sentences in `CatalogFindings.cs` explain them and decide nothing. An entity is *possible* until something found speaks for it, then *supported*; *ruled out* when something found does not fit it; *confirmed* when it is the only one left. A test that only excludes supports nobody.

**Teaching mode** replaces *Test an encounter* on the menu and runs beside the campaign in the same way. The entity is known from the start, the team and kit suit it (`Setup.Lesson`), and `Lesson.cs` gives a hint for the situation and a guide in the journal. It reads the mission and never changes it. The unguided test encounter with an unknown entity remains.

### M006.2, clarity and atmosphere (prototype, in the game)

**Difficulty (approved: four levels; the numbers are a prototype).** `Difficulty.cs` bends a copy of `MissionConfig` for the mission; Normal is the configuration itself. Easy adds the guidance of teaching mode to campaign nights (`Mission.Guided`). Expert withholds the entity's announced plan and the equipment ratings. What evidence means is explained on every level. It can be changed between missions and is stored in the campaign.

**Equipment ratings.** `CatalogWorth.cs` answers from the rules what a piece does against each entity, and combines the answers over the entities still possible. If they differ, the rating is *unknown* and the reasons are listed per entity. Its only input is the assessment every player can see.

**Flashbang.** The only tool aimed at a spot (`MissionBang.cs`). It never misses, catches friend and foe within 2.5 m in line of sight, gives *disoriented*, and costs those of ours it catches one AP next turn. A ghost has nothing to blind.

**Interface.** Icon first, words on hovering; text stays for story, evidence, reports and decisions. All drawings come from `Tools/icon_art.py`. Important notices queue and wait for the player; tooltips and room names are transient.

**Visibility.** The floor shown follows the selected investigator. Hiding a roof, tree, pole or wire is a matter of the picture only; sight in the rules never changes.

**The station's outside** is part of the photographed set (`StationFront.cs`); vehicles are modelled in `Vehicles.cs`.

### M007, beyond the farmhouse (prototype, in the game)

Commissioned: six distinct sites, bracing, reconnaissance, objective variants, connected investigations, all with the existing entities. The numbers and wording are a prototype. Not in it, by the owner's decision: new entities, Architects, more Listening Room, new relationship mechanics, economy or construction.

**Sites.** Each `Site*.cs` has its own footprint, room plan and grounds, and may have a storey below ground (`Layout.Below`), sheds and raised ground. Farmhouse: cellar, workshop, barn. Hospital: long corridors, mortuary and boiler room, two staircases. Mill: a machine hall and service passages. Chapel: nave, graveyard, crypt and ossuary. Transmitter: one storey, mast compound, woodland. Quarry: crusher house, terraces, tunnels.

**Circumstances** (`MissionVariation.cs`). Drawn from the case number with dice of their own: way in, mains, boarded doors. A door is only boarded if every place stays reachable. They never change what haunts the place or what its traces say.

**Assignments** (`Assignment.cs`, `MissionAims.cs`). One primary objective, optional ones beside it. The same night, entity and tools; only what counts as success differs. Neutralizing always closes the case. A led civilian steps into the leader's last cell and a recovered object is carried without taking room: neither is a new kind of unit.

**Reconnaissance.** Uses presence as suspicion, at half pace. `Exposures()` is the single source for detection, for the forecast on the meter and for the hints. At 100 the normal confrontation begins, with the team moving first. Two new traces or an identification, and one person off the property, make a success. The county pays for it once per case.

**Bracing** (`MissionBrace.cs`). 2 AP, 75% to hold (92, 70 and 65 on Easy, Hard and Expert; 10 points less alone). It takes one off a blow; against a werewolf or vampire, what would have captured or felled becomes a struggle. That lasts exactly one turn of the team, then the attack resumes undefended. The same person cannot brace on the turn after. With nobody left to help it is an escape and not a struggle. Throws at somebody braced hit 40% as often.

**Connected investigations** (`InquiryCatalog.cs`, `CampaignInquiries.cs`). Written as data: place, assignment, reason, what is found and where it points. One runs at a time. Missing a part opens the next one later and worse; ending the entity early closes it. A return visit uses the first visit's case number, evidence and searched places. The laboratory needs two days; a team that waits knows the room, the coffin or the anchor's area and starts calmer.

**What a case remembers.** Evidence read, places searched, visits, and how often it has turned on a team; the last two raise the starting presence. At a critical case where it has already met a team, the night may begin as *get out alive*.

**Tested with** `AssignmentTests`, `InquiryTests`, and the site, sound, mission and campaign tests on all six sites.

### M008, beyond the veil (prototype, in the game)

Commissioned: field compendium and linked vocabulary, neutralization guidance, clearer ghost investigations, three activities in the Listening Room with understandable risk, observation windows, intelligence before a case, a connected board, and one investigation that begins at the receivers. The numbers and wording are a prototype. Not in it, by the owner's decision: new entities, Architects as characters or rivals, factions, souls, a celestial simulation, a new economy.

**Knowledge** (`Runtime/Knowledge`). `Compendium` writes its articles from the catalogs and the configuration, so there is no second set of numbers. A passage has a standing: established, researched, observed, theory, folklore. What a campaign has not found out is left out and counted as unwritten; Teaching Mode shows every mechanic. `Glossary` links whole words, longest first, each article once per text; ambiguous words ("open", "finish", "turn") only count in company.

**Guidance** (`Procedure.cs`). The steps to end each entity, read from the state of the night. The journal has them on every difficulty as soon as the entity is known; the live checklist is for Easy and Teaching Mode. Rules are never hidden to make the game harder.

**A ghost's room** (`MissionHaunt.cs`). Fixed with the case. Signs: a steady field, a figure on a plate, an appearance nobody called for, the Listening Room. One sign is a suspicion, two are certain; on Easy, identifying the ghost is enough. The meter's needle gives four strengths and eight directions, never a cell.

**Listening back** (`SurveillanceState.cs`, `SurveillanceCatalog.cs`, `CampaignSurveillance.cs`). Its dice are separate, so that older saves continue as they would have. One, two or three nights: 40, 65 or 85% to hear clearly, 6, 18 or 34% to be noticed, 0, 3 or 6 days of strain, before equipment, expertise and windows. `Weigh` is both the forecast and the roll. Attention, 0 to 10, adds 4 points of notice each and fades by one every three days. Being noticed leads to one of four consequences, each explained before and after. Strain is the existing burden. Nobody can be wounded or killed by it.

**Windows.** Two nights each, announced three days ahead, one at a time. Authored texts, seeded order. A missed one only costs its recording.

**The Counted List.** Interception, location, the mill, a question to the voice, the chapel. Hearing the mill at its hour, asking, and how long somebody asks change what the team knows and how it ends. If nobody asks for 24 days it goes on without us. The source stays unnamed: something keeps a list, and knows when it is overheard.

**Intelligence** (`PrepIntelligence.cs`, `SitePlan.cs`). Uses the player's candidates, exhibits and recordings and never the truth of the case. The plan shows only rooms somebody has stood in.

**Tested with** `BeyondTests` and the earlier tests.

### M009, things in the dark (prototype, in the game)

Commissioned: shapeshifter, banshee and shadow with their own countermeasures, evidence and behaviour; a roadside motel and a country estate; authored cases and connected investigations; better art and sound. The numbers and wording are a prototype.

**On the common rules** (`MissionThings.cs`). All three use the existing conditions, openings, bracing and field tools; what differs is the rhythm. Finishing one takes three openings at once, two for a team of two. Its own countermeasure used too early is worth one opening and drives it off.
- **Shapeshifter.** Fights in a borrowed face. Two openings at once force the face off; only then can the form stabiliser set it. Whenever nobody sees it, it puts on somebody else's, an investigator's included, and what had been set is lost. The card on the table is the borrowed person's until it is forced out. Nobody has to attack a person who has not been identified: the stabiliser refuses, and so does the procedure.
- **Banshee.** Keeps to one room. One turn she draws breath, the next she cries, then she is spent, which is an opening. The cry stuns within its reach and wounds near her; a wall, a shut door or bracing helps, and breaking her breath prevents it. The phase recorder has to have heard one whole cry, through walls if need be. Every cry carries two metres farther than the last.
- **Shadow.** Cannot enter lamplight. A flashlight slows it and gives it away; a lit lamp drives it off, so it means to put lamps out. Where every step it could take is lit it has nowhere to go, which is an opening. The arc lantern finishes it and works without mains, so a house with a blown fuse can still be won.

**Evidence.** Eight new traces. Together the traces of a night always settle what it is (tested for every place and seed range). Cases from before M009 keep to the five entities they were opened with (`Incident.Edition`).

**Places.** *The Halfway Motel*: an office with a flat over it, five rooms with connecting doors, a pipe passage behind them and a tunnel below, a pool, a garage and a cabin. *Aldermoor House*: two wings round a hall, a library, a glasshouse, dormitories from its years as a school, attics' worth of trunks and a cellar.

**Cases** (`CaseCatalog.cs`). Reports written out in full, met once each, when their entity turns up and their place is free. Connected: *The Same Hand* (motel, hospital, estate) follows somebody who signs for other people; *The Last Term at Aldermoor* (estate, transmitter, estate) follows a tune nobody taught.

**People to be brought out** wear a grey county blanket with a red stripe and have cards of their own, so that nobody mistakes them for the household.

**Tested with** `ThingTests`, `SiteTests` and the earlier tests; `AgentScripts/Balance.cs` lets the test bot play every entity at every place.

### M010, the Architects (prototype, in the game)

Commissioned: two authored Architects, contact through the Listening Room, personal attitudes, bound variants of existing creatures, and a connected investigation that ends in a meeting. Names, wording and numbers are a prototype.

**Two of them** (`Patron.cs`, `ContactCatalog.cs`). The names are the station's own.
- **The Cataloguer** keeps a list of everybody. Courteous, exact, and unable to see what is wrong with that. Writes on readers' slips and through the carrier. Thinks that a person who is written down is safe.
- **The Grafter** mends what is broken, whether or not it wants mending. Warm, impatient, proud of the work. Writes in haste, through other people.

**Contact** (`CampaignArchitects.cs`). Nothing before day 18 and four closed cases, and, up to day 45, four interpreted recordings; in practice the first message comes in week four or five. Twelve letters in a loose order, each waiting for its own reason, plus remarks about particular people. Every message states how the sender could know what it says: an open receiver, a county file, something of its own that was there. Answers are chosen in the Listening Room and cannot be taken back. A few of them do something: a sample for the laboratory, a wound closed, a month without its creatures, the volume returned or kept.

**Attitudes.** Seven, from curiosity to hostility, toward single investigators. They are worked out from a short list of dealings, and a dealing is only entered where the Architect was present, was written to, or had something of its own there that saw it. The dossier shows the list and the attitude. They choose tone and a few decisions; they change nothing about other characters.

**What belongs to them.** About one case in six after first contact. Health and damage are those of the ordinary creature, and so is what ends it.
- **The clerk**, a revenant of the Cataloguer's. Goes for whoever is nearest to its anchor, which gives the anchor away, and is called back there when somebody comes close. The wire hums a turn ahead; holding, staggering or disrupting it breaks the call.
- **The grafted wolf**, a werewolf of the Grafter's. Whatever worked on it does not work again for two turns, and it goes for whoever touched it last. Silver wounds stay open.
- Their marks, a brass tag and a silver suture, say whose a thing is and never what it is.

**The reading room** (`MissionAudience.cs`). An invitation opens three connected parts: transmitter, chapel, estate. In the library sits the Cataloguer, who has no strength and does not fight. Found, it stays for twelve turns; after a turn the clerk gets up. Each turn it reads out a name, and the clerk is called to that person. Somebody within 3 m can put a question to it for 1 AP: it answers and drops the name, then reads on for a turn, and never answers the same person twice running. Three answers or the volume count as success, and so does ending the clerk; leaving with less is allowed. It cannot be killed, and nobody has to be lost.

**Afterwards** it writes about the volume, asks for it back, and remembers who spoke to it. Ordinary cases go on throughout.

**Teaching Mode** has a row for bound creatures and starts the meeting by itself.

**Tested with** `PatronTests`, `ArchitectTests` and the earlier tests. In twenty meetings the test bot fulfilled the assignment every time in about eight turns, with somebody lost on five of the nights.

### M010.1, refinements (prototype, in the game)

From the owner's playtest of M010. No rules were changed.

- **The fuse box is never searched for.** Its marker ignores darkness, stays at the edge of the view and names room and floor when it is elsewhere.
- **Escape** puts away whatever is on top; with nothing open at the station it is the station menu.
- **Developer scenarios** (`Strategy/CampaignScenarios.cs`): six campaigns brought to a point by playing the real rules day by day with a fixed seed. They are in the main menu, run on `volatileRun` and are never written to disk.
- **The banshee.** Her recording needs one unbroken cry; only *disrupted* breaks a breath, and that is two openings in one. A flashbang blinds her and does not break it. `Mission.Worth` and `Lesson.Mourning` say what an opening is worth and what this turn is for.
- **Keywords.** Tooltips are coloured in one place (`Tooltip.Show`); texts on the station's paper and in the mission panel go through `Lexicon.Say`.
