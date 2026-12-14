# R001A — Star Wars Zero Company

2026-11-30 | Initial source-based reference study. The owner suggested examining this recent XCOM-like game both for tactical design and more broadly. No mechanics approved; no implementation authorized.

## Why this reference matters

Released 27 August 2026. Bit Reactor's creative director and lead designer previously worked on modern XCOM titles and Midnight Suns. Their design interviews explain deliberate choices around action economy, cooperative tactics, character attachment and presentation. A newer release is not inherently a superior design; compare against our goals.

## Observed systems and candidate lessons

| System | Zero Company | Implications for The Architects (proposals) |
| --- | --- | --- |
| Action economy | Three AP per operative per turn; variable action costs, shared squad turn | Add 3 AP to the planned comparison with classic time units, XCOM 2 and Phoenix Point. Compare actual movement and action prices rather than AP totals alone. |
| Teamwork | Assist attacks, support actions, cross-training benefits and developing bonds | Reward hunters cooperating; consider a restrained assist mechanic and significant relationship memories rather than stacking bonuses. |
| Shared resource | Advantage earned through damage, spent on powerful special actions | Study tradeoffs and cooperation, but avoid kill/damage-driven rewards becoming dominant in investigation-focused missions. |
| Combat | Cover, hit probabilities, overwatch, destructible arenas, ranged and melee attacks | Evaluate weapon identity, directional reaction zones, environmental interactions and consistent previews. |
| Personnel | Authored and customizable operatives, multiple specializations, optional permanent death, rallying downed characters | Compare modular weapon and role choices. Explore original critical moments; avoid universal three-strike protection by default. |
| Headquarters | The Den, an inhabited repurposed vessel with crew, facilities and conversations | Relevant to our Old Station: physical spaces and meaningful personnel can reinforce attachment. |
| Strategy | Cycle-based operations and tactical missions, intel and influence | Consider concise noncombat operations on regional map, while retaining our ambition for autonomous factions. |
| Narrative | Largely linear main campaign, some personal missions and conditional scenes | Useful character reference, not the desired model for our independent regional simulation. |
| Exploration | Third-person sequences in some story missions | Not appropriate for our pure turn-based tactical decision D019. |

## Patch 1.2 — October 15, 2026

Official notes acknowledge community demand for stronger difficulty and stricter injury/permadeath rules. Optional modifiers add immediate death or fewer tolerated defeats, optional death risk, reduced health progression and constraints on Advantage and assists. Balance changes address AP-transfer feedback loops and excessive Advantage generation. Upgrade prices and recruitment costs were reduced after player behavior indicated economic friction.

Lessons: protect the tension and meaning of loss; ensure cooperation cannot generate unlimited actions; avoid rewarding only aggression in a mystery game; keep facilities affordable enough to matter; prefer meaningful tactical difficulty to inflated health. Exact options remain undecided.

## Follow-up tactical workshop

Compare equivalent turns under 2-, 3- and 4-AP budgets and classic time units. Examine movement, basic attacks, reload, interaction, investigation, reaction reserve and weapon differentiation. Decide whether firing can end a turn and what granularity movement requires. Then examine ranged and melee weapons, grenades and other utility equipment, cover, line of sight, damage and faction turn order. Keep any initial implementation small.

## Sources

- [EA launch announcement](https://www.ea.com/news/star-wars-zero-company-now-available)
- [Xbox Wire developer interview, June 9](https://news.xbox.com/en-us/2026/06/09/star-wars-zero-company-tactics-interview/)
- [Official StarWars.com gameplay guide, August 27](https://www.starwars.com/news/star-wars-zero-company-guide)
- [EA developer FAQ, July 21](https://www.ea.com/games/starwars/zero-company/news/answering-biggest-questions)
- [EA patch 1.2 notes, October 15](https://www.ea.com/games/starwars/zero-company/news/patch-notes-1-2)
- [PC Gamer review, August 26](https://www.pcgamer.com/games/strategy/star-wars-zero-company-review/)
- [Guardian review, September 2](https://www.theguardian.com/games/2026/sep/02/star-wars-zero-company-review-joyfully-absurd-heroics-with-a-tight-knit-team-of-misfits)

## Limits

Initial documentation-based study only; not a hands-on playtest or exhaustive mechanics audit. Patch 1.2 is a specifically examined balance update, not a claim that no subsequent hotfix exists. No approved design rules or prototype scope are changed.
