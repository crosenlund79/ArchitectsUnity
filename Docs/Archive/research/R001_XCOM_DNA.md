# R001 — The XCOM DNA

2026-11-29 | Status: initial desk research complete; detailed subsystem studies pending. All recommendations below are proposals, not decisions. See [Design Foundation](../FOUNDATION.md).

## Purpose

Inventory the mechanical families of the original X-COM, Terror from the Deep, Enemy Within, XCOM 2: War of the Chosen and Phoenix Point. Identify transferable design principles rather than copying IP, assets or code. This is a source-backed first pass, not an exhaustive playtest, code audit or balance study.

## Reference observations

### Classic X-COM (1994)

The Geoscape connects elapsed time, geographically situated bases, detection, funding, personnel, stocks, research, manufacture and interception. Recovery from missions feeds research and production. Battlescape uses a granular per-unit time budget, reactions, visibility, inventory and morale. Darkness reduces information available to soldiers. See S1–S4.

**Lesson:** A strategic simulation produces tactical circumstances; tactical outcomes alter strategic options. Preserve the two-way connection. Consider granular actions when they enable genuine choices, not merely extra clicks.

### Terror from the Deep (1995)

Retains the time-driven strategic and tactical structure while changing the operating environment to the oceans. The operating theatre affects base placement and the kinds of detection and response required. See S5.

**Lesson:** A familiar ruleset can feel radically different when the environment limits information and capabilities. For our game, investigate darkness, interference and otherworldly conditions rather than merely reskinning weapons.

### Enemy Unknown / Enemy Within (2012–2013)

The reboot prioritizes legible cover-based tactics and streamlined actions. Enemy Within introduces an additional adversarial human organization (EXALT), a new recovered resource (Meld), and competing biological and mechanical enhancement routes. See S6–S7.

**Lesson:** Competing acquisition objectives and research branches can produce interesting moral and mechanical choices. Human collaborators or independent occult groups are possible, not approved. Investigate whether supernatural enhancements should have risks and opportunity costs.

### XCOM 2 / War of the Chosen (2016–2017)

Concealment, objective-driven missions, scanning, resistance contacts and strategic enemy projects connect the layers. War of the Chosen adds resistance factions, covert actions, personnel bonds, fatigue and recurring Chosen who can interfere with strategic activity and return after tactical defeat. See S8–S10.

**Lesson:** Named adversaries gain meaning through repeated interactions across layers. Our Architects could have persistent memory and independent goals rather than being boss encounters on a predetermined schedule. Covert work should matter to the campaign and personnel should be valuable even away from combat.

### Phoenix Point (2019)

Faction relationships, autonomous faction research, settlement attacks and diplomacy give the world activity beyond the player. Combat uses a four-point action economy, partial movement expenditure, independently simulated projectiles and body-part targeting. The original developer interviews describe ambitions for a richly simulated world and changing enemy forms; distinguish those ambitions from the released mechanics. See S11–S15.

**Lesson:** The most promising strategic reference for independent Architects. The documented ability to remain allied with mutually hostile factions suggests a design issue to investigate: relations should respond coherently to meaningful actions. Do not equate faction autonomy with unlimited simulation complexity.

## Mechanical inventory and candidate transfer

| Domain | Reference family | Candidate for The Architects | Priority to investigate |
|---|---|---|---|
| Strategic time | Classic, Phoenix Point | Elapsed time, incident development, alignment | High |
| Geography and detection | Classic, modern | Region coverage, intelligence confidence, travel, response times | High |
| Base management | Classic, modern | Facilities, staffing, power, capacity, regional outposts | High |
| Resources and logistics | Classic, Phoenix Point | Funding, stocks, manufacture, recovery, upkeep | High |
| Independent factions | Phoenix Point, WotC | Architect agendas, rivals, artifact ownership, alliances | High |
| Strategic adversary pressure | WotC, XCOM 2 | Interference, threats, unsolicited contact and preparations | High |
| Research | All | Evidence, creature weaknesses, equipment and relics | High |
| Personnel | All | Recruitment, progression, injuries, fatigue, death, memorial | High |
| Relationships | WotC | Bonds, fears, loyalties, grudges | High |
| Non-combat agents | WotC, classic | Researchers, intelligence operators and covert assignments | High |
| Action economy | Classic / modern / Phoenix Point | Compare time units, two actions and divisible AP | High |
| Detection | Classic, XCOM 2 | Sight, concealment, sound, uncertainty | High |
| Reaction actions | Classic, modern | Overwatch or flexible reserved actions | High |
| Tactical objectives | Modern, Phoenix Point | Investigation, rescue, retrieval, containment, extraction | High |
| Third-party actors | Phoenix Point (strategy) | Multiple independently motivated tactical parties | High |
| Damage and cover | Classic, Phoenix Point, modern | Destructibility, geometry, targeted injuries, cover | High |
| Psychological systems | Classic, WotC, Phoenix Point | Stress, morale, fatigue and trauma; avoid redundant meters | High |
| Creature progression | Phoenix Point | Changes in capabilities; evidence-based countermeasures | Medium |
| Enhancement | Enemy Within, Phoenix Point | Optional, risky supernatural augmentation | Explore |
| Encyclopedia | Classic | Persistent case files, folklore and confirmed evidence | High |
| Endgame pressure | XCOM 2 | Alignment as a consequence-bearing milestone, not necessarily a failure timer | High |
| UFO interception | Classic | No mandatory equivalent; investigate surveillance and incident escalation | Open |

Priority denotes research value, not implementation priority.

## Design implications: proposed, not locked

### A. A world that acts without the player

Model objectives, knowledge and ownership separately for each strategic actor. A relic exists even when the player is not looking at it; factions can discover, retrieve and lose it. Resolve unattended conflicts at a bounded abstract level; simulate detailed tactical actions only when a tactical map is active. The eventual state model must be validated in a small prototype, not assumed feasible.

### B. Research as revelation

Recover evidence -> establish a hypothesis -> investigate -> unlock a practical capability -> apply and refine it. Knowledge may precede manufacture; successful research can uncover questions instead of merely raising weapon damage. Distinguish an observed phenomenon from a confirmed weakness.

### C. Multi-party tactical encounters

A proposed test case is a single relic site, player squad and two independent factions. Compare three faction turns, initiative and interrupt rules before selecting a ruleset. Each actor has its own objective; extraction or withdrawal can matter more than extermination. Preserve relic ownership across tactical and strategic transitions.

### D. Make horror part of information design

Visibility and audibility should be meaningful even if no enemy is present. Distinguish player camera visibility, unit perception, inferred location, and confirmed contact. Consider pacing between investigation and contact; avoid turning suspense into repeated end-turn clicks.

### E. Make recurring entities characters

Each Architect may possess a stable identity, agenda, knowledge, relations, memories and limited capabilities. Strategic and tactical encounters can update these. Authored dialogue should be supported by events, not arbitrary threats. No roster or behavior rules are approved.

## Decisions to explore before tactical implementation

1. Compare classic time units, modern two-action economy and Phoenix Point's divisible AP through a single equivalent example.
2. Compare probability-based shooting and physically simulated trajectories with an emphasis on readability, performance and tactical fairness.
3. Define how a three-faction mission begins, advances and ends, including non-combat and partial-success outcomes.
4. Define the minimal campaign state needed for autonomy: time, actors, objectives, intelligence, ownership, locations and consequences.
5. Define the relationship between light, sound, line of sight, concealment and AI knowledge.
6. Establish what persists when personnel or supernatural entities leave a mission.
7. Decide whether and how the alignment creates pressure without a mandatory game-over countdown.

## Research sources

S1. [UFOpaedia: X-COM index](https://www.ufopaedia.org/X-COM) — classic system inventory.
S2. [UFOpaedia: Geoscape](https://www.ufopaedia.org/Geoscape_%28EU%29) and [Research](https://www.ufopaedia.org/index.php/Research).
S3. [UFOpaedia: Time Units](https://ufopaedia.org/Time_Units), [Line of sight](https://www.ufopaedia.org/Line_of_sight), [Reactions](https://www.ufopaedia.org/Reactions).
S4. [OpenXcom repository](https://github.com/OpenXcom/OpenXcom) — GPL-3.0 source reference; no code imported or audited in this pass.
S5. [UFOpaedia: Terror from the Deep Geoscape](https://www.ufopaedia.org/index.php/Geoscape_%28TFTD%29).
S6. [Enemy Within publisher store description](https://store.steampowered.com/app/225340/XCOM%3A%20Enemy%20Within).
S7. [Developer interview on Enemy Within, PlayStation Blog](https://blog.playstation.com/?p=118739).
S8. [XCOM 2 manual, Feral Interactive](https://www.feralinteractive.com/en/manuals/xcom2/latest/steam/).
S9. [2K Support: War of the Chosen changes](https://support.2k.com/hc/en-us/articles/115011824308--XCOM-2-War-of-the-Chosen-What-s-new).
S10. [UFOpaedia: War of the Chosen](https://www.ufopaedia.org/XCOM_2%3A_War_of_the_Chosen).
S11. [Phoenix Point Wiki: Geoscape](https://wiki.phoenixpoint.com/Geoscape).
S12. [Phoenix Point Wiki: Combat](https://wiki.phoenixpoint.com/Combat).
S13. [Phoenix Point Wiki: Diplomacy](https://wiki.phoenixpoint.com/Diplomacy).
S14. [Julian Gollop interview, PC Gamer, September 2017](https://www.pcgamer.com/how-x-coms-creator-is-reinventing-his-masterpiece-in-phoenix-point/).
S15. [Julian Gollop interview, Wireframe / Film Stories](https://filmstories.co.uk/gaming/julian-gollop-interview-phoenix-point-x-com-rebelstar-and-more/).

## Limitations and follow-up

Community documentation can be version-dependent. No hands-on playtesting, source-level audit, exhaustive mechanical parity table or systematic player sentiment study was performed. Tactical details of classic and modern rules need a dedicated comparison. Add X-COM: Apocalypse to a future faction/autonomy study, given its relevance to Gollop's later work. R002 should investigate Phoenix Point's original vision, delivered systems, faction dynamics and shortcomings, including its community overhaul. No code, assets or builds were produced.
