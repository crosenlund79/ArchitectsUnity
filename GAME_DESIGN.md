# The Architects — Game Design

Single source of truth for design in this repository. Consolidated 2026-12-14 from the Godot project's design records ([`Docs/Archive`](Docs/Archive/README.md)), its M001–M003 prototypes, the owner's Unity initialization brief, and the M001 commission. Revised 2026-12-15 for the M002 commission, *The Supernatural Hunters*, and 2026-12-19 for M003, *The Art of the Hunt*.

**Status labels**
- **Approved**: owner decision. `D###` refers to the archived decision log; *brief* is the Unity initialization brief; *M001* is the Farmhouse commission; *M002* is the Supernatural Hunters commission; *M003* is the Art of the Hunt commission.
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

**Development focus (M003).** Tactical gameplay is make-or-break. Until tactical encounters are established as genuinely enjoyable, all strategic development is frozen: no headquarters, relationships, construction, campaign progression, strategic economy, additional entity types or the Architects themselves. The aim is to make the existing encounters compelling through tactical decisions, cooperation, tension, improvisation and environmental interaction. The werewolf and the vampire are the first test encounters; the other encounter types are preserved.

## 2. Approved direction

### Tactical
- Pure turn-based throughout exploration, investigation and combat. No real-time mode or transition (D019). Ambience and cosmetic animation may continue while the player thinks; tactical danger may not advance.
- **Three AP per hunter per turn** (D023). Baseline for playtesting; individual action costs are open.
- **No conventional military arsenal.** Specialized projectile weapons return only where mythology justifies them: a revolver with silver bullets for a werewolf, a stake thrower for a vampire (M002, replacing M001's no-firearms rule). Investigators are not soldiers.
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
- Pre-mission research, squad preparation and equipment selection live in the prototype. No full strategic campaign or headquarters yet.

### Supernatural roster (M002)
| Entity | Approved characteristics | Countermeasure | Rarity improves |
| --- | --- | --- | --- |
| Werewolf | Can appear human; transforms to confront or attack; fast melee, supernatural reflexes | Revolver with silver bullets | Less room to dodge the shot |
| Vampire | Can appear human; supernatural movement, influence and defensive reflexes | Specialized stake thrower; stakes can be evaded or brushed aside | Less evasion and deflection |
| Possessing entity | Works through a human host | Ritual exorcism: verses chanted at the host, presented like a tactical psionic ability, with clear progress | Stronger verses break the attachment faster |
| Revenant | Relentless melee pursuer; conventional attacks never finish it | Find and destroy its anchor; a scanner shows an approximate search area | Narrower search area |
| Ghost | Manifests intermittently; supernatural environmental behaviour | Ghost capture camera | Better odds against weak or short manifestations |

Each has distinct evidence, behaviour, hostility transition and neutralization condition, on the farmhouse with seeded variation. Five coherent loops are preferred over depth within one entity.

### Equipment rarity (M002)
- Tiers **Common, Uncommon, Rare, Epic, Legendary**, inspired by Diablo but without damage inflation: rarity improves one specific effectiveness of one countermeasure.
- Common equipment stays viable with good preparation and positioning. No inflated health pools, mandatory rarity gates, piles of random modifiers or loot spam.
- A lightweight inventory and preparation screen; equipment and verses can be discovered in caches and special buildings; a basic store with valuable pieces priced accordingly. Economy values are provisional. No full strategic economy or procedural loot ecosystem yet.

### Strategic
- Setting: a small town and the surrounding region (brief).
- Headquarters: **The Old Station**, a repurposed combined fire and police station (brief, D026). Not built yet (M002).
- HQ management is **menu-driven and illustrated**, not a 3D walkable or simulated base (brief).
- Regional mission selection, personnel assignments, research, and **The Listening Room** (brief).
- Construction works from blueprints and is paid for mainly with personnel and time, not a material economy (brief). Someone building is someone not deployed.
- Persistent adversaries and competing supernatural factions (brief, D005).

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
| Voxels as the visual foundation (D001, D021) | Conventional 3D assets; voxels optional |
| Realistic-voxel characters, object-dependent smoothing (M001–M003) | Not carried over; purchased and AI-generated models are supported |
| 3D Old Station and voxel town as the HQ and region presentation (M002, M003) | Illustrated menus. The 3D prototypes are layout and mood reference |
| Visible workers carrying materials to a building site (D025, exploring) | Blueprints with personnel and time. Any visualization is illustration |
| M001 prototype's two actions per hunter | Three AP (D023) |
| No firearms at all (M001) | Mythologically justified projectile countermeasures only (M002) |
| The Guest and its refusal ritual as the mission foundation (M001) | Five familiar entities. The Guest is preserved only in the M001 checkpoint (tag and release `M001`) |
| Manual examination of each piece of evidence (M001) | Automatic expertise-based investigation (M002) |
| Hidden disturbance (M001) | Visible aggression meter with reasons (M002) |
| Unspecified era | The 1960s (M002) |

## 4. Future Architects (approved direction, not implemented)

Documented by the M002 commission; nothing of it is built.
- Architects are **ancient, physically frail humanoid entities**. Their danger is knowledge, intelligence, influence and supernatural minions.
- Each has an individual personality and preferred followers. Minions may include enhanced variants of familiar creatures, gargoyles, imps and other entities.
- Architect-bound entities are more capable than independent ones: they keep recognizable weaknesses but gain enhanced supernatural abilities, never inflated health pools.
- Not every creature serves an Architect; the independent supernatural ecosystem stays (D003).
- Architects have individual motivations and may develop meaningful attitudes toward particular investigators; they are not necessarily always hostile (D017).
- Familiar supernatural encounters come first; the Architects themselves later.

## 5. Deferred

| Item | Why | Source |
| --- | --- | --- |
| Shapeshifters | Until their countermeasure is agreed | M002 |
| The Architects as playable encounters | Familiar encounters first | M002 |
| Full strategic campaign, headquarters, regional map, relationships, construction | Frozen until tactical encounters are established as enjoyable | M003 |
| Additional entity types | Same freeze | M003 |
| Full strategic economy and procedural loot | Same freeze; store and caches stay as they are, provisional values | M002, M003 |
| Recorded voices for radio and narrator | Separate commission; no paid generation credits | M002 |

## 6. Exploring (not approved)

| Topic | Idea | Source |
| --- | --- | --- |
| The alignment | A rare alignment thins the veil and draws competing Architects. No countdown or forced defeat | D008 |
| Contested relics | Three-way missions with two rival factions; relic ownership persists | D009, R001, R002 |
| The Listening Room's rules | Intelligence gained by observing the other realm, against exposure, operator strain and unsolicited contact | D007 |
| Architect model ("Resonance") | Few authored identities with their own goals, limited knowledge, and a short memory of direct interactions | R003, R003A |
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

**Approved by the owner (M003 commission).** Three AP, purely turn-based. Cooperation, positioning, the surroundings and created opportunities before probability. Werewolves and vampires do not kill at once: they overpower and drag people away, and the others get one complete turn before the captive is killed or turned. Rescue, interruption and withdrawal must work without neutralising the entity. Captures emerge from play. Characters are illustrated cardboard tokens; the desired direction is detailed voxel environments with illustrated tokens. No new entity types.

Everything below is how Claude filled that in: provisional, for the werewolf and the vampire only. The rules of the other three encounters are unchanged. Rules in `Runtime/Tactics/MissionHunt.cs` and `MissionCapture.cs`, numbers in `MissionConfig.asset`.

**The problem.** With M002's rules a bot finished 30 werewolf and 30 vampire cases in 1.5 fight rounds on average, and more than half ended before the entity had attacked at all. A fight was one or two dice rolls.

**Openings.** A countermeasure only finishes the entity while enough openings hold at once: two for the werewolf, three for the vampire. Any other hit wounds it and it breaks away out of sight. Each opening also multiplies its chance to evade by 0.6; with enough openings it cannot evade at all, and within 5 m the hit is certain. There is no health bar; the panel at the top right lists every opening, whether it holds, and how to bring it about.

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

**Rescue.** Pull the captive free: 2 AP, right beside it, never a roll, once any one hold is loosened.

| Werewolf | Vampire |
| --- | --- |
| Two investigators beside it | Two investigators beside it |
| Blinded | In lamplight |
| Cornered | Cut off from its coffin |

A hit with silver or a stake also makes it let go. The freed investigator has 1 AP to get clear, and the entity backs off for a turn, so the team can leave instead of finishing it.

**Failed rescue.** The werewolf kills, the vampire turns. Its wounds close, it moves 2 m further a turn, and a vampire tears its sealed coffin open again.

**Measured with the bot, 14 cases each, per case:** werewolf 0.36 taken, 0.21 freed, 0.14 lost, 14 neutralised; vampire 1.43 taken, 1.29 freed, 0.07 lost, 12 neutralised and 2 unfinished.

**Tokens.** A die-cut card, 26 mm thick at figure scale, on a low wooden base. It shows its front when the figure faces the camera and its back when it faces away; the ring on the floor shows the exact direction. It moves only as a stiff object would: sliding, leaning, rocking, lunging, recoiling, tipping over. The living are printed on cream board and everything else on dark. A transformation turns the card on edge and another one, with a different outline, comes round.

**Voxel comparison.** The farmhouse's front hall exists as a 4 cm voxel copy at the same coordinates (`Runtime/Game/VoxelHall.cs`), opened from the main menu with the same tokens, lamps and camera. It exists to judge the direction; no rules run in it.

## 9. M001, The Farmhouse (archived prototype)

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

## 10. What the Godot prototypes taught us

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

## 11. Content seeds (prototype)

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

## 12. Visual identity: "Analog Investigation" (prototype, Godot M003)

Characters are illustrated cardboard tokens (approved, M003; see §8): ink line, gouache-like colour, muted period palette, no cartoon exaggeration. Movement is restrained. The interface below is unchanged.

| Role | Colour | | Role | Font |
| --- | --- | --- | --- | --- |
| Charcoal (ground) | `#202521` | | Logo, headings, places, missions | Barlow Condensed |
| Off-white (text) | `#D9DCD1` | | Interface and body text | IBM Plex Sans |
| Sage (analog equipment) | `#899C86` | | Frequencies, readouts, logs | IBM Plex Mono |
| Old paper (evidence only) | `#B3A58F` | | | |
| Evidence red (evidence only) | `#97574C` | | | |

Logo motif: a keyed burst in a quiet receiver trace, with one red point tied to the title.

## 13. Open questions

1. Who do the investigators answer to (the county is a placeholder), and what do they already know? The decade is the 1960s; which year?
2. What do the Architects want, how many are there, and what does the alignment permit?
3. Do M001's action costs and movement hold up in play?
4. Do the M002 aggression weights, perception ranges and countermeasure odds make cases readable and tense, and how long should a case take?
5. Is two research requests the right budget, and should research ever confirm a suspect?
6. What should be lost permanently when an investigator is lost, beyond rarer equipment?
7. What can the player learn or lose in the Listening Room?
8. How much does the region simulate when the player is not looking?
9. Are the M003 fights enjoyable: are the openings understandable, does the announced plan create tension, and is the vampire's third opening one too many?
10. Is one turn to save a captive the right pressure, and should a turned investigator come back as an enemy?
11. Do the tokens work better in the farmhouse as it is or in voxel surroundings, and if voxels, how fine?
