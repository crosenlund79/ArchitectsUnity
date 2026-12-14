# The Architects — Design Foundation

Version 0.10 | 2026-11-30 | Initial design conversation record

**Status:** Pre-production / discovery. This document is not a build specification. No implementation is authorized by it. The game title is a working title; title availability has not been checked. Public design documentation is acceptable to the project owner for now.

## 1. Project vision

A grounded, atmospheric voxel-based tactical strategy game with eerie supernatural mystery, combining the full strategic and tactical experience of classic and modern XCOM with an independent supernatural ecosystem and persistent, personality-driven otherworldly intelligences.

The player should feel that they are investigating a world that already exists, not simply completing missions generated for their benefit. Fear, uncertainty, character attachment and the consequences of decisions are central to the intended experience.

## 2. Agreed creative direction

- **Working title:** The Architects (repository created under TheArchitects; name availability not researched).
- **Genre:** Turn-based tactical strategy with a substantial strategic layer; eerie supernatural mystery rather than an extraterrestrial invasion or a dedicated horror game.
- **Core reference:** Original X-COM games and XCOM 2, especially War of the Chosen. Retain the breadth of the experience, not merely tactical battles. Exact mechanics still require research and decisions.
- **Secondary reference:** Phoenix Point, particularly its ambitions for interconnected systems; the 1993 Syndicate is a major aesthetic reference.
- **Visual foundation:** Build upon the existing voxel technology, with colors closer to Sirens Went Quiet (SWQ) than a brightly colored arcade voxel style. Lighting is highly important; the intended atmosphere is eerie, mysterious and unsettling, with horror as an optional accent.
- **Audio:** Soundscape is a major creative priority from the outset, not a polish-only concern.
- **Mythology:** Supernatural creatures and Architects coexist as different inhabitants of a broader supernatural ecosystem. Creatures need not serve Architects. Avoid angels and demons as the foundation of the mythology.
- **Recurring adversaries:** Persistent boss-like beings should become recognizable characters, inspired by War of the Chosen rather than anonymous encounter bosses.

## 3. Ideas under exploration

### The Alignment

The Architects may be competing for Earth as a rare celestial alignment approaches, thinning the veil between realms. This may explain increasing supernatural disturbances and competition for artifacts. The purpose of Earth to each Architect, the nature of the alignment and its ultimate consequences remain open. No campaign countdown, automatic defeat or specific number of Architects is approved.

### Contested relic missions

A proposed encounter involves three autonomous parties: the player and two competing supernatural factions attempting to recover a relic or artifact. Each faction has its own objective and can oppose the others. Consider extraction, stealth, opportunistic intervention and persistent ownership of contested artifacts. The exact action economy, turn order, AI, mission victory conditions and artifact progression are open.

### The Architects as characters

Explore authored personalities, different ambitions, relationships, rivalries, evolving opinions of humanity and memory of prior encounters. Some may negotiate, manipulate, assist or oppose humans; not every Architect must be a final boss. Specific names, personalities, motives, powers and roster size are not approved.

### Other-realm surveillance (working name: The Listening Room)

The player could establish a communication/surveillance facility staffed by special agents using researched equipment to observe the other realm. Observing it risks discovery and confrontation by the Architects. Explore intelligence gain versus exposure, operator strain, unsolicited contact and recurring relationships. Exact facility progression, effects and numbers are not approved.

### Strategic layer

Investigate base management, recruitment, research, manufacture, funding, intelligence, autonomous factions, evolving incidents, artifacts, outposts and persistent personnel. An incident escalation system may replace parts of UFO detection/interception; a direct equivalent is not required. These are candidates, not a finalized feature checklist.

### Tactical layer

Investigate turn-based combat, cover, line of sight, concealment, overwatch, injuries, inventory, environmental interaction, destructibility and verticality. Consider investigation and uncertainty before combat, creature-specific weaknesses, and missions where recovery or extraction matters more than extermination. No specific ruleset or grid has been selected.

### Horror direction

Proposed techniques include practical lighting, darkness, flashlights, electrical failure, sound propagation, silence, distant sounds and environmental evidence. Study how to create fear without needing a visible enemy. Distinguish atmosphere from mechanical effects and assess accessibility. No specific palette or graphical treatment is finalized beyond the broad direction.

### Loss, sacrifice and the fate of fallen hunters

Agreed design direction: make meaningful personnel loss a natural part of the campaign, without predetermined scripted deaths of specific characters. Explore difficult rescue/extraction choices, missions where saving everyone may be nearly impossible, player-selected sacrifices, strategic trade-offs involving personnel, capture, and voluntary sacrifices arising from established personalities and relationships. Loss should follow intelligible circumstances and systemic consequences, rather than a cutscene arbitrarily removing a valued hunter. Whether any sacrifice is strictly unavoidable, and the precise fairness rules, remain open.

The owner also expressed strong interest in the souls of lost soldiers remaining relevant to the campaign. Explore post-mortem contact, echoes, trapped or captured souls, corruption, and possible recovery through the Listening Room or other-realm activity. These are exploratory possibilities, not approved mechanics or established metaphysical facts. Preserve the emotional and strategic significance of death; resurrection, its authenticity, costs and availability remain open. No expansion of M001 is authorized.

### Lightweight relationships and consequential choices

Owner direction: retain the emotional experience of recurring relational adversaries in Shadow of Mordor/War, without copying the Nemesis system or adopting the complexity of Crusader Kings III. Favor a bounded character model, authored personalities and a small set of significant interactions. The exact model is open. Wildermyth's Mortal Choice is a particularly promising reference for injury, withdrawal, intervention and sacrifice; investigate an original implementation rather than adopting its exact rules.

Architects can genuinely feel for individual hunters, including attachment and affection, not merely manipulate them. Their personal feelings need not align with their stance toward humanity. Specific emotions, consequences and relationship rules remain open.

Proposed working label: Resonance System. Prefer independent strategic actors, stable identities, direct relationship histories and knowledge-limited decisions over a promotion hierarchy or automatic cross-enemy character changes triggered by player combat outcomes. This proposal is not an approved architecture or a legal clearance. See R003A for patent cautions.

### Development and release posture

Owner direction: treat The Architects as a noncommercial hobby/design project for now, with no release commitment. Do not let speculative commercialization concerns dominate creative research or prototyping. Continue independently designing Resonance rather than copying the Nemesis system; retain the patent caution and proposed design distinctions in R003A. When implementation is eventually authorized, keep relationship rules and event interpretation reasonably modular and documented so that details can be revised without rebuilding the game. This is a practical design preference, not a requirement for speculative abstractions in M001.

Noncommercial intent is not blanket patent immunity; applicable law and territory matter, and the repository is public. Revisit relevant patent claims, jurisdictions, current legal status and the actual implementation before public distribution (including free builds), commercialization, or adopting a potentially conflicting design. Obtain qualified advice when needed. No legal clearance is asserted.

### Tactical pacing — pure turn-based

Owner decision: retain a pure turn-based tactical experience throughout exploration and combat, consistent with XCOM. Reject real-time exploration followed by a switch into turn-based combat. Exploration, investigation, ambushes and multi-party encounters use the same tactical rules. Continuous ambience and cosmetic animation may support atmosphere without advancing tactical time. Group selection, movement convenience and optional automation remain open usability questions; no automatic multi-turn resolution or separate presentation mode is approved. M001 retains its agreed scope.

### Tone clarification — mystery first

Owner clarification: The Architects is primarily a tactical strategy game about supernatural mystery, not specifically a horror game. Eerie atmosphere, uncertainty, unsettling discoveries, lighting and sound remain central. Horror can arise naturally in suitable encounters but is not a mandatory intensity target or a reason to compromise tactical gameplay. The player should be drawn by curiosity as well as occasional dread; quiet, strange or even wondrous moments are compatible with the direction. R004 remains useful as a reference study, not a requirement to frighten the player constantly. M001's approved features are unchanged; evaluate whether it feels atmospheric, mysterious and intriguing as well as eerie.

### Visual identity — realistic voxels and meaningful darkness

Owner-approved direction: realistic voxel environments, rotatable and zoomable tactical camera (exact angle and limits remain open), SWQ-aligned colors and strong light/shadow contrast, and realistic human characters with a target detail level potentially above SWQ's newer detailed models. Some selected areas may approach near-total darkness (roughly 90% black as a visual ambition, not a measured rendering target); this does not apply to the entire map. Darkness should be a meaningful tactical obstacle that players can compensate for using items and abilities. Keep essential orders and tactical feedback readable without automatically revealing unseen information or flattening the atmosphere. Exact visibility rules, light sources, equipment, abilities, costs and character resolution are open. Flashlights and working lights are already in M001; additional items and abilities are not automatically in scope. Prioritize establishing and evaluating this look in the visual prototype before further expansion of investigation and strategic systems.

### Tactical action economy — initial playtest baseline

Owner decision: use three action points per hunter per turn as our initial tactical ruleset. Validate through actual playtesting in The Architects rather than selecting a system solely from comparisons with other games. Individual action costs, fractional movement, weapon behavior, reaction rules, turn-ending actions and balancing remain open. This is a revisable prototype baseline, not a permanent constraint.

### Hunter relationships

Owner direction: hunters can develop genuine romantic relationships and become couples. Preserve the lightweight relationship philosophy of D015; explore friendships and romance through meaningful shared experiences and consequences rather than a deep social simulator. Romantic relationships should create personal stakes in deployment, separation, injury, rescue, sacrifice and loss. Exact formation rules, player control, relationship effects and presentation remain open. No automatic combat bonus for romance is approved.

### Headquarters construction and staffing (exploring)

Investigate reusing SirensWentQuiet's building system for the Old Station, while avoiding a material-gathering/crafting economy or detailed construction logistics. Owner's proposed approach: construction is an ordinary ability/task; assign one or more people to build while others deploy. The primary trade-off is personnel availability and time. A specialist assigned to a needed facility may therefore be unavailable for an urgent field mission, and personal relationships can make those decisions emotionally consequential. Investigate physical room/facility construction or repurposing with a simple staffing/time model. Flat worker contribution, job durations, interruption, optional resources, placement freedom, and exact reuse are exploratory; no code audit of SWQ construction is claimed here.

Owner's follow-up construction concept: freely design a prospective build as a template/blueprint before committing it; on commitment, assigned personnel physically work on the planned construction, visibly walking between storage and the worksite carrying tools and materials. Explore visible staged completion of walls, fixtures and equipment. Keep the existing lightweight staffing/time approach; visual deliveries need not imply a detailed stockpile economy. Proposed implementation: a persistent progress counter and committed blueprint orders drive completion, with worker routes and carrying/work animations representing those jobs rather than requiring exact material accounting. Allow reassignment and resumed progress as a candidate rule. Exact construction simulation, pathfinding, scheduling, and facility validity rules remain open; no implementation authorized by this note.

### Recent visual and setting work

M002 visual direction: an old combined fire/police station repurposed as HQ and a town/region overview, using SWQ city visualization where practical. The regional setting near an approaching alignment and discovery of systematic strange radio waves by technically minded locals using repurposed equipment and a modified antenna are leading narrative concepts, not finalized campaign rules. The latest hybrid selective smoothing direction is preferred for visual evaluation; exact asset-level treatment remains revisable. AI-assisted 3D asset creation from hand-drawn sketches (Meshy/Tripo comparison and GLB/voxel integration) is deferred to a future experiment, not an implementation requirement.

## 4. Research backlog

These are candidate sources and research questions, not completed deep dives. Links were identified in the design conversation and should be checked when research begins. Verify licenses before any code reuse; use independent implementations unless reuse is specifically authorized and compatible.

| Priority | Source | Research focus |
| --- | --- | --- |
| High | Original X-COM / [OpenXcom](https://github.com/OpenXcom/OpenXcom) / [UFOpaedia](https://www.ufopaedia.org/) | Tactical and strategic mechanics inventory; time units, inventories, visibility, campaign simulation |
| High | XCOM 2: War of the Chosen / [Community Highlander](https://github.com/X2CommunityCore/X2WOTCCommunityHighlander) | Persistent adversaries, soldier progression, bonds, concealment, tactical rules and modding interfaces |
| High | Phoenix Point / [wiki](https://wiki.phoenixpoint.com/) / early developer interviews / [Terror from the Void](https://github.com/Voland163/TFTV) | Original vision versus shipped game; autonomous factions, enemy evolution, anatomical targeting and strategic trade-offs |
| High | [The X-Com Files](https://github.com/SolariusScorch/XComFiles) | Supernatural investigation and progression in an X-COM-like framework |
| High | Syndicate (1993) | Isometric presentation, environment proportions, civilians, grounded urban atmosphere |
| High | Aliens: Dark Descent; Darkwood; Alien: Isolation | Squad horror, uncertainty, lighting, sound and tension without constant combat |
| High | Control; Phasmophobia | Supernatural research, otherworldly entities, evidence and identification |
| Medium | Shadow of War; Jagged Alliance 3; Darkest Dungeon | Recurring personalities, grudges, character relationships and psychological effects |
| Medium | Phantom Doctrine; Invisible, Inc. | Surveillance, covert operations, strategic intelligence and escalating danger |
| Medium | Xenonauts 2; Othercide; The Lamplighters League | Alternate tactical rules and supernatural tactical design |
| Medium | The Thaumaturge; F.E.A.R. | Folklore and paranormal atmosphere |
| Technical | Teardown; [GDC Vault](https://gdcvault.com/) | Voxel destruction, performance and documented development lessons |

For each research pass, distinguish observed mechanics, developer-stated intentions, player feedback, proposed lessons and explicit project decisions. Avoid feature accumulation merely because a reference contains an interesting mechanic.

## 5. Technology reuse backlog

Existing project candidates (not audited):

- SirensWentQuiet: primary visual reference; voxel architecture, characters, props, lighting and destruction.
- VoxelRacing / HyperCars: voxel model pipelines, vehicle assets, destruction and recurring personality systems.
- Crusoe: terrain and vegetation performance experiments.
- Wolf of the Deep: intelligence, detection, time progression and soundscape concepts.
- Chicago, 1932: urban environments and persistent NPC concepts.
- DragonLands: overworld and fog-of-war concepts.
- _StarterGodotPack: engineering conventions and replaceable asset architecture.

Audit actual code and licenses before importing any module. Existing voxel technology is the intended foundation, not proof that all required systems exist or are performant. Specific engine version, rendering architecture and implementation scope remain open.

## 6. Open decisions

1. What organization does the player lead, and what does it already know?
2. What is the starting time period and geographic scope?
3. What is the true nature of the other realm and the veil?
4. Why do the Architects want Earth, and how many are active?
5. What does the alignment permit, and can it be altered?
6. What do artifacts do, and how does ownership affect the campaign?
7. How do independent supernatural species interact with each other and humanity?
8. What is the tactical ruleset (movement, action economy, cover, detection, time)?
9. How much simulation runs autonomously on the strategic map?
10. How does the Listening Room function, and what consequences can contact have?
11. Which visual, audio and performance targets define the first prototype?
12. What is the smallest meaningful playable slice, once we choose to implement?

## 7. Decision log

| ID | Status | Decision / proposal |
| --- | --- | --- |
| D001 | Agreed direction | Full XCOM-inspired tactical and strategic experience in voxels. |
| D002 | Agreed direction | Supernatural horror; no angel/demon-centric mythology. |
| D003 | Agreed direction | Independent supernatural ecosystem; Architects need not command all creatures. |
| D004 | Agreed direction | SWQ-aligned colors, eerie atmosphere, lighting and soundscape prioritized. |
| D005 | Agreed direction | Persistent, recognizable antagonist characters as a design goal. |
| D006 | Working title | The Architects. Title availability pending. |
| D007 | Exploring | Special agents and researched equipment for risky two-way other-realm surveillance. |
| D008 | Exploring | Celestial alignment, thinning veil and competing Architects. |
| D009 | Exploring | Three-way contested relic missions and autonomous strategic competition. |
| D010 | Research | Study reference games and audit existing technology before selecting implementation scope. |
| D011 | Agreed direction | Public repository documentation is acceptable for now. |
| D012 | Agreed direction | M001 — The First Encounter: bounded atmospheric tactical prototype (see below). |
| D013 | Agreed direction | Meaningful losses through systemic pressure, difficult choices, capture or character-driven sacrifice; no predetermined scripted death of a specific hunter. |
| D014 | Exploring | Fallen hunters' souls or echoes may continue to affect the campaign; recovery and resurrection remain open. |
| D015 | Agreed direction | Lightweight relational adversaries; avoid CK3-scale simulation and copying Nemesis. |
| D016 | Exploring (high interest) | Original consequential choice mechanics inspired by Wildermyth's Mortal Choice. |
| D017 | Agreed direction | Architects can have genuine feelings toward individual hunters, independent of their broader stance toward humanity. |
| D018 | Agreed direction | Noncommercial hobby project for now; prioritize creative exploration, preserve independent and revisable relationship design, and review IP risks before release. |
| D019 | Agreed direction | Pure turn-based tactical gameplay throughout exploration and combat; no real-time-to-turn-based transition. |
| D020 | Agreed direction | Eerie supernatural mystery is the primary tone; horror is an accent, not the defining genre or a mandatory intensity target. |
| D021 | Agreed direction | Realistic voxel environments and characters; SWQ color direction, strong light/shadow contrast, rotatable and zoomable camera. Character detail may exceed newer SWQ models. |
| D022 | Agreed direction | Selected areas may be extremely dark; players can compensate through items and abilities. Preserve tactical readability without revealing unknown threats. |
| D023 | Agreed prototype baseline | Three AP per hunter per turn; tune through playtesting, with individual action costs still open. |
| D024 | Agreed direction | Hunters can form genuine romantic relationships and become couples; keep relationships lightweight and personally meaningful. |
| D025 | Exploring | SWQ-style HQ construction with editable templates before commitment, simple worker assignments and time, visible trips carrying tools/materials, rather than a deep materials economy. |
| D026 | Agreed visual prototype direction | M002: old combined fire/police station and town/region visual prototypes; final regional campaign scope remains open. |
| D027 | Research backlog | AI-assisted 3D assets from owner sketches, including Meshy/Tripo and potential voxel integration. |

## 8. First prototype — M001: The First Encounter

Owner approved the proposed direction on 2026-11-29. A small rural environment with a furnished house, four controllable hunters, isometric camera with rotation and zoom, darkness, working lights and flashlights, unsettling ambient audio, basic turn-based movement and combat, and one unknown supernatural creature. Primary question: can a turn-based voxel tactical game feel genuinely eerie, mysterious and compelling?

Exclude the strategic map, base building, research tree and Architects from M001. This is approval of prototype direction, not authorization to begin implementation or approval of a specific technical mission brief. The initial action economy is now three AP per hunter (D023); exact action costs, combat rules, creature, assets and performance targets remain open. No gameplay numbers or final art specifications are approved.

## 9. Research records

- [R001 — The XCOM DNA](research/R001_XCOM_DNA.md)
- [R001A — Star Wars Zero Company](research/R001A_ZERO_COMPANY.md)
- [R002 — The Phoenix Point Vision](research/R002_PHOENIX_POINT_VISION.md)
- [R003 — The Living Adversary](research/R003_THE_LIVING_ADVERSARY.md)
- [R003A — Resonance and Consequential Choices](research/R003A_RESONANCE_AND_CHOICES.md)
- [R004 — The Art of Fear](research/R004_THE_ART_OF_FEAR.md)
