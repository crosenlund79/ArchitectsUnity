# R002 — The Phoenix Point Vision

Date: 2026-11-29. Status: focused desk research; proposals not approved. Companion to [R001](R001_XCOM_DNA.md) and [Foundation](../FOUNDATION.md).

## Original vision versus delivered game

| Domain | Original ambition | Documented delivery / lesson |
| --- | --- | --- |
| World simulation | 4X-like factions with independent agendas, economies, resources and a simulated pre-campaign history (S1–S3). | Havens, faction research, attacks and diplomacy operate independently; the full proposed prehistory simulation is not verified (S4). For us, authored history plus a lightweight state model may suffice. |
| Diplomacy | Distinct ideologies and meaningful choices between alliance, trade and hostility (S2–S3). | Reputation thresholds and research access coexist with simultaneous alliances to warring factions (S4–S5). Consider event-specific memories, conflicting commitments and distinct trust/fear/interests. |
| Adaptive enemies | Changing forms and responses to player behavior (S2, S6). | Evolution points and variants; exact historical adaptive implementation not audited. Firebird removed evolution rewards for player victories and destroyed colonies (S7). Prefer comprehensible, causal progression rather than hidden punishment for success. |
| Tactical freedom | Physical ballistics, destructibility, inventory, granular decisions (S1, S6). | Four AP, fractional movement expenditure, free aim, geometric projectiles, body-part effects (S8). Strong fit for voxel tactical maps; validate camera, readability and performance before commitment. |
| Pacing | Dynamic campaign with multiple routes and escalating pressure (S6). | Reviews found repetition and management load; other reviews praised freedom (S9–S11). Firebird acknowledged campaign drag and shortened research and endgame construction (S7). Prioritize decisions over chores. |
| Horror | Mutation, strange biology and detailed lore (S2). | Community overhaul Terror from the Void expands psychological horror and reconnects DLC systems, including delirium, omens and returning fallen operatives (S12–S13). Study coherence rather than copying mechanics. |

## Proposed systems for The Architects

### Autonomous strategic actors

A small strategic state, not a fully simulated civilization: each actor has an authored identity, goals, knowledge, relations, capacity, current commitments, and ownership of relics. Incidents and rival operations continue when ignored. Resolve off-screen events abstractly and reserve detailed tactical simulation for the active mission. A faction may have incomplete intelligence or be wrong. The player should be able to infer important causes without seeing every hidden variable.

Example: A and B learn about a relic independently. A arrives first; B contests it. Humanity may intervene, extract, bargain, withdraw or observe. If A takes it, subsequent missions and relationships reflect that ownership. Failure changes the world rather than resetting it. Three parties is an illustrative encounter, not an approved global roster count.

### Meaningful diplomacy

Record consequential events (broken promises, aid, interference, gifts, recovered relics). Different Architects may interpret the same event differently. Consider limited agreements that can coexist with hostility elsewhere. Avoid reducing every interaction to a universal reputation grind. Do not prescribe a full diplomacy simulator before testing the core loop.

### Tactical action economy

Candidate: a four-point budget with divisible movement and different action costs. Example only: one tile .25 AP, door .5, handgun 1, rifle 2, reload 1. These are illustrative proposed values, NOT Phoenix Point's exact rules or locked balance. Compare to XCOM-style two actions and classic time units in equivalent scenarios. Investigation, observation, interaction and reaction actions should be considered alongside attacks. Physical projectile and anatomical damage are research candidates, not required for M001.

### Horror and progression

Make unknown enemies learnable through observation and evidence; allow changed behavior to follow explicit causes such as an Architect's intervention, a relic, environmental change or an observed adaptation. Avoid constant arbitrary escalation. Terror from the Void's delirium and revenants illustrate the potential of linking narrative to persistent system consequences; no analogous mechanic is approved yet.

### Depth without busywork

Automate routine administration where practical, group low-value alerts, surface meaningful threats and choices, and provide consequence-based reports. Reuse locations when changed context actually changes a decision; avoid repetitive missions just to accumulate resources. Prefer a limited roster of distinct actors and species before expanding quantity.

## Prototype boundary

The owner agreed to the proposed M001 — The First Encounter direction: four hunters, small rural furnished house, isometric camera with rotation and zoom, lighting and flashlights, unsettling ambience, basic turn-based movement/combat, one unknown creature. Goal: establish whether turn-based voxel horror feels eerie. Strategic map, base building, research and Architects excluded from this first slice. Details and technical mission brief are pending; no implementation authorized by this research pass. Do not expand M001 with R002 systems by default.

## Sources

- S1: [Snapshot Games, Geoscape, Ballistics and More, 2017-08-29](https://phoenixpoint.info/blog/2017/8/29/geoscape-ballistics-and-more)
- S2: [Julian Gollop interview, PC Gamer, 2017-09-26](https://www.pcgamer.com/how-x-coms-creator-is-reinventing-his-masterpiece-in-phoenix-point/)
- S3: [Gollop interview, bit-tech, 2018](https://www.bit-tech.net/features/gaming/pc/interview-julian-gollop-talks-phoenix-point-xcom-and-dynamic-systems/1/)
- S4: [Phoenix Point Wiki — Geoscape](https://wiki.phoenixpoint.com/Geoscape)
- S5: [Phoenix Point Wiki — Diplomacy](https://wiki.phoenixpoint.com/Diplomacy)
- S6: [Gollop Q&A, Snapshot Games, 2018-01-22](https://phoenixpoint.info/blog/2018/1/22/julians-live-question-and-answer-session-on-facebook-live); [GamesBeat 2019 interview](https://gamesbeat.com/how-phoenix-point-takes-turn-based-tactics-where-the-genre-hasnt-gone/)
- S7: [Official Firebird update, 2025-12-11](https://phoenixpoint.info/blog/2025/12/11/phoenix-point-the-firebird-update); [2026-02-05 patch](https://phoenixpoint.info/blog/2026/2/5/phoenix-point-the-firebird-patch)
- S8: [Phoenix Point Wiki — Combat](https://wiki.phoenixpoint.com/Combat)
- S9: [GameSpot launch review](https://www.gamespot.com/reviews/phoenix-point-review-the-life-aquatic/1900-6417382/)
- S10: [Film Stories review](https://filmstories.co.uk/reviews/phoenix-point-review-return-of-the-king/)
- S11: [PCGamesN review](https://www.pcgamesn.com/phoenix-point/review)
- S12: [Terror from the Void 1.0 release description](https://forums.snapshotgames.com/t/terror-from-the-void-1-0-has-been-released/15943)
- S13: [Terror from the Void wiki](https://wiki.phoenixpoint.com/Terror_from_the_Void)

## Limitations

No direct playtest or code inspection performed; community wiki entries may predate Firebird. Early interviews are intentions, not proof of implementation. Reviews describe experiences at release and do not establish current quality. Mod behavior can vary by version. No new design decisions are inferred from the owner's approval of the prototype. Next research: R003 — persistent adversaries and characterization.
