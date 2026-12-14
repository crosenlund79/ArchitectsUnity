# The Architects — Game Design

Single source of truth for design in this repository. Consolidated 2026-12-14 from the Godot project's design records ([`Docs/Archive`](Docs/Archive/README.md)), its M001–M003 prototypes, the owner's Unity initialization brief, and the M001 commission.

**Status labels**
- **Approved**: owner decision. `D###` refers to the archived decision log; *brief* is the Unity initialization brief; *M001* is the Farmhouse commission.
- **Exploring**: discussed, not approved. Do not implement without the owner's go-ahead.
- **Prototype**: a provisional choice made by Claude while building. Useful starting point, no authority.

## 1. Vision

A grounded, atmospheric turn-based tactical strategy game about supernatural mystery. The player leads a small group of hunters in and around a small town, investigates a world that exists without them, and lives with the consequences. The working title is *The Architects* (D006; availability not checked).

Curiosity first, dread second: horror is an accent, not the genre or an intensity target (D020).

## 2. Approved direction

### Tactical
- Pure turn-based throughout exploration, investigation and combat. No real-time mode or transition (D019). Ambience and cosmetic animation may continue while the player thinks; tactical danger may not advance.
- **Three AP per hunter per turn** (D023). Baseline for playtesting; individual action costs are open.
- **No conventional weapons**: no guns, ammunition, grenades or firearm overwatch (M001). Deferred until we establish whether future threats, including the Architects themselves, justify them. Hunters are investigators, not soldiers.
- Tactical depth comes from knowledge, positioning, protection, timing and cooperation, not damage output. No entity is neutralized by emptying a health bar or by one action after a checklist (M001).
- The central dilemma each turn: investigate, reposition, protect someone, or prepare to neutralize (M001).
- Players may act on incomplete knowledge and may provoke the entity for stronger evidence (M001).
- Entities are never omniscient, and explored places do not stay safe (M001).
- Evidence: UV prints, orbs, EMF anomalies and supernatural symbols. Gathering it identifies the entity (brief).
- Missions escalate from investigating to being hunted (brief).
- Each entity type has its own neutralization method; shooting is not the universal answer (brief).
- Hunters are vulnerable. Extraction and voluntary withdrawal are legitimate outcomes (brief, D013).
- Darkness is a tactical obstacle that items and abilities can counter. Selected areas may be almost black; orders and feedback stay readable without revealing unseen threats (D022).
- Fully rendered 3D encounters with a rotatable, zoomable tactical camera (brief, D021).

### Strategic
- Setting: a small town and the surrounding region (brief).
- Headquarters: **The Old Station**, a repurposed combined fire and police station (brief, D026).
- HQ management is **menu-driven and illustrated**, not a 3D walkable or simulated base (brief).
- Regional mission selection, personnel assignments, research, and **The Listening Room** (brief).
- Construction works from blueprints and is paid for mainly with personnel and time, not a material economy (brief). Someone building is someone not deployed.
- Persistent adversaries and competing supernatural factions (brief, D005).

### People and loss
- Hunters form genuine romantic relationships and become couples. Relationships stay lightweight and personally meaningful, not a social simulator (D024, D015). No automatic combat bonus for romance is approved.
- Loss is meaningful and comes from systemic pressure and difficult choices, never from a scripted death of a specific hunter (D013).
- Architects can have genuine feelings for individual hunters, independent of their stance toward humanity (D017).

### World
- Supernatural creatures and Architects inhabit a broader ecosystem; creatures need not serve Architects (D003). No angel/demon mythology (D002).
- Analog communications equipment and unexplained radio signals are part of the identity (brief).
- Grounded supernatural mystery rather than generic horror (brief, D020).

### Presentation
- Lighting, shadow and spatial audio are first-class from the start. Sound is both atmosphere and tactical information (brief, D004).
- Muted, SirensWentQuiet-aligned colours with strong light/shadow contrast (D004, D021).
- Believable human proportions and ordinary, lived-in places.

### Product
- Single-player first, offline-capable Windows builds (brief).
- Noncommercial hobby project for now, no release commitment (D018).

## 3. Superseded by the Unity brief

| Was | Now |
| --- | --- |
| Voxels as the visual foundation (D001, D021) | Conventional 3D assets; voxels optional |
| Realistic-voxel characters, object-dependent smoothing (M001–M003) | Not carried over; purchased and AI-generated models are supported |
| 3D Old Station and voxel town as the HQ and region presentation (M002, M003) | Illustrated menus. The 3D prototypes are layout and mood reference |
| Visible workers carrying materials to a building site (D025, exploring) | Blueprints with personnel and time. Any visualization is illustration |
| M001 prototype's two actions per hunter | Three AP (D023) |

## 4. Exploring (not approved)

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

## 5. M001, The Farmhouse (prototype, in the game)

The first mission. Every number lives in `Assets/Architects/Settings/MissionConfig.asset`.

**The Guest.** A house guest that counts itself one of the family: five places laid for four people. Tall, faceless, in old Sunday clothes; seen only in still poses.
- **It cannot move while a hunter watches it in light.** Watching it takes the place of overwatch. Each light lasts about two turns on it before failing, so hunters must take turns.
- It knows only what it sees, hears or stands next to. It roams, observes, stalks whoever is alone, hunts and recedes. Its temper (patient, restless, jealous) changes each night.
- **The refusal:** find the object it brought into the house, learn which of salt, iron or flame it cannot stand, seat the object in a circle and refuse it four times, one refusal a turn. It comes to undo them, and must be close by for the last.

**Evidence** stands in the house: UV prints and writing, EMF 0 to 5 with mundane decoys, orbs on photographs, what the family tried, and notes. Nine candidate objects, three handled by it, one of them its own. The journal records everything; nothing is required before acting.

**Disturbance** is hidden and shown only through lights, sound, readings and behaviour. It rises with time, noise, equipment and provocation, and falls after the Guest has been driven off.

**Costs.** 6 m of walking 1 AP (unused metres are kept), equipment 1, examine 1, ward 1, treat 1, draw the circle 2, each refusal 2; doors, switches, flashlight and facing free. Three wounds put a hunter down; they fade in five turns unless steadied, carried or revived.

**Seeded each night:** the object, the element, the temper, where it starts, prints, orbs, writing, lamps and doors.

Open for playtesting: length (aimed at 20 to 30 minutes), difficulty, and whether the rule about light is learned early enough.

## 6. What the Godot prototypes taught us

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

## 7. Content seeds (prototype)

Authored placeholder fiction, all open to change. The town is deliberately unnamed.

- **Hunters:** Ruth Calder (rifle), Tomas Varga (shotgun), Ade Okafor (rifle; works the receivers), Harald Nyberg (revolver).
- **The Old Station:** built 1958, closed 1991; 1980s analog equipment. Engine bays and workshop, hose tower with the antenna feed, lobby, former police office, Listening Room (old dispatch), infirmary (old interview room), armory, cells (one foil-lined), dormitory, kitchen, operations room, laboratory, evidence archive, shelter, and a **bricked-up basement room** with a scorched ring, a chair and a copper coil.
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

## 8. Visual identity: "Analog Investigation" (prototype, M003)

| Role | Colour | | Role | Font |
| --- | --- | --- | --- | --- |
| Charcoal (ground) | `#202521` | | Logo, headings, places, missions | Barlow Condensed |
| Off-white (text) | `#D9DCD1` | | Interface and body text | IBM Plex Sans |
| Sage (analog equipment) | `#899C86` | | Frequencies, readouts, logs | IBM Plex Mono |
| Old paper (evidence only) | `#B3A58F` | | | |
| Evidence red (evidence only) | `#97574C` | | | |

Logo motif: a keyed burst in a quiet receiver trace, with one red point tied to the title.

## 9. Open questions

1. Who do the hunters answer to, and what do they already know? What year is it?
2. What do the Architects want, how many are there, and what does the alignment permit?
3. Do M001's action costs and movement hold up in play?
4. How does evidence combine into an identification, and what happens when the player is wrong?
5. What triggers the shift from investigating to being hunted, and how is it telegraphed?
6. How do neutralization methods differ between entities?
7. What can the player learn or lose in the Listening Room?
8. How much does the region simulate when the player is not looking?
