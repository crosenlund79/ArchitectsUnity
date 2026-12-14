# R003 — The Living Adversary

Date: 2026-11-29. Status: focused reference research and exploratory design. See [Foundation](../FOUNDATION.md), especially D005, D013 and D014, and [R002](R002_PHOENIX_POINT_VISION.md). This is not a build brief and introduces no approved mechanics.

## Reference findings

- XCOM 2: War of the Chosen: recurring authored enemies have distinct personalities, campaign-variable strengths and weaknesses, and knowledge that enables strategic interference. Captured soldiers can provide intelligence and become rescue objectives. The lesson is cross-layer persistence and recognizable characters, rather than copying the Chosen's progression or roster. [Official expansion overview](https://support.2k.com/hc/en-us/articles/115011824308--XCOM-2-War-of-the-Chosen-What-s-new); [Jake Solomon interview](https://gamesbeat.com/xcom-2-war-of-the-chosen-upgrades-design-enemies-and-cinematic-story/); [UFOpaedia: The Chosen](https://www.ufopaedia.org/The_Chosen_%28XCOM2%29).
- Middle-earth: Shadow of Mordor / Shadow of War: developer talks identify emotionally meaningful ongoing relationships and recalled encounters as key design goals. Take inspiration from the goal, not the specific patented implementation. [Chris Hoge's GDC talk](https://www.gdcvault.com/play/1025150/contactUs); [developer interview](https://www.gamespot.com/articles/shadow-of-wars-dev-on-new-nemesis-system-movie-con/1100-6448595/); [design analysis](https://www.gamedeveloper.com/design/designing-i-shadow-of-mordor-i-s-nemesis-system).
- Crusader Kings III: character memories, relationship history and personality-informed AI decisions make autonomous actors interpretable. [Developer diary archive, memories and relationships](https://store.steampowered.com/news/posts/?appids=1158310&enddate=1662637090&feed=steam_community_announcements); [AI diary archive](https://store.steampowered.com/news/posts/?appids=1158310&enddate=1662639233&feed=steam_community_announcements).
- Alien: Isolation: published technical analysis distinguishes a pacing director from the creature's local behavior. Player reception research identifies perceived omniscience and unfair proximity as potential problems. For us, separate tension pacing from an Architect's actual knowledge and capabilities. [AI analysis](https://www.gamedeveloper.com/design/the-perfect-organism-the-ai-of-alien-isolation); [Game Studies: Should the Monster Play Fair?](https://www.gamestudies.org/2002/articles/jaroslav_svelch).
- Wildermyth (new reference): personality/relationship-conditioned authored events and context-dependent character casting. Mortal Choice provides alternatives to death on the first incapacitation in a chapter, including permanent injury or a heroic death; sometimes another hero may intercede. Not proposing to adopt the same safety net. Its value lies in connecting loss, agency and attachment. [Developer interview](https://turnbasedlovers.com/10-turns-interview/with-wildermyth-developer/); [event design documentation](https://wildermyth.com/wiki/Event_Types); [Mortal Choice](https://wildermyth.com/wiki/Mortal_choice).

## Exploratory proposal: authored actors and emergent histories

Prefer a small number of authored Architects with stable identities, motivations, values, recognizable speech and constraints. Campaign histories vary because actors operate independently and remember consequential events. Exact roster size, identities, names and goals remain open. Illustrative archetypes only: Observer values knowledge; Collector values unique things; Sovereign values loyalty; Exile values freedom. Destruction of a relic may be interpreted as curiosity, loss, defiance or liberation depending on identity and context.

Candidate state:
- Identity and personality: stable authored traits, motives, priorities, behavioral limits.
- World state: commitments, capabilities, location or influence, relic ownership, alliances.
- Knowledge: source, confidence, time, known facts versus beliefs. An actor should not automatically know everything in the world state.
- Directed relationships: potentially distinct trust, respect, curiosity, fear and resentment. Values are internal candidates, not required UI or locked schema.
- Memories: significant events, participants, context, what the actor actually knows, interpretation and narrative relevance. Bound history and avoid collecting every routine action.
- Action choice: pursue own objective; respond to significant information; negotiate, intervene or withdraw according to motivation and capability. The player is not the center of the simulation.

Use a small collection of authored, condition-selected responses to meaningful events rather than trying to simulate full human psychology or generating dialogue with an external LLM. This is a proposed production approach, not a technical decision. Avoid repeated taunts, excessive popups, arbitrary betrayals and unexplained omniscience. Communicate consequences through observed behavior, intelligence files and occasional conversations. The player can be uncertain about motives while still recognizing cause and effect.

## Loss and ongoing involvement

D013 already establishes meaningful systemic pressure and sacrifice rather than predetermined scripted deaths of specific hunters. Wildermyth demonstrates that player agency and emotionally consequential loss can coexist. Consider difficult extraction choices, rescue, capture, voluntary sacrifice and permanent injury. No casualty quota, guaranteed fatality, invulnerability rule or exact sacrifice system is approved.

D014 remains exploratory: a dead hunter may become a subject of contact, an echo, a captive, a corrupted presence, or something else. Separate personnel status (missing, captured, confirmed dead) from evidence about post-mortem phenomena. Do not equate a familiar voice with proof of identity. Preserve uncertainty and the lasting cost of death. Authentic recovery or resurrection remains undecided. Avoid rewarding players for deliberately farming casualties; no mandatory losses just to unlock story content.

## Example emergent sequence (fictional, not scripted content)

A hunter recovers a relic, is involved in an important interaction, and later dies during a difficult extraction. An Architect learns of the death through a credible route. It may contact the organization to express curiosity, offer a deal, or exploit the loss depending on its identity and relationship. The Listening Room records the claim, not its truth. Surviving hunters react according to their own histories. The player may investigate or refuse the offer; the campaign can continue either way. No specific names or events are canonical.

## Tension and fairness

The pacing system can control opportunities for hints, disturbances and downtime without granting actors automatic knowledge. Fear should emerge through uncertainty and consistent rules, not unavoidable surprise attacks engineered solely to kill a valued hunter. Warn or foreshadow irreversible choices where the characters could reasonably perceive the danger. Capture and withdrawal can be meaningful alternatives to death. Exact balancing remains open.

## IP caution

The Shadow of War reference is subject to granted US patents, including [US10926179B2](https://patents.google.com/patent/US10926179B2/en), [US11660540B2](https://patents.google.com/patent/US11660540B2/en) and [US12201908B2](https://patents.justia.com/patent/12201908). Study general design aims, avoid treating the patented system as a blueprint, and obtain appropriate patent/legal review of the eventual implementation before commercialization. Independent design does not itself guarantee freedom to operate. This is a flagged issue, not a legal opinion or claim-by-claim clearance.

## Questions for design discussion

1. Should Architects be fixed authored individuals whose relationships vary, or should their roster itself vary by campaign?
2. Do all supernatural entities have the capacity to retain or capture a human consciousness, or only some?
3. Can an Architect form a genuine attachment to a person? Can it lie about doing so?
4. Is authentic recovery of a dead hunter possible, and how would it preserve the meaning of death?
5. How do we show character histories without turning them into a relationship spreadsheet?
6. What events qualify for lasting memories and what can be forgotten?
7. How do we balance scarce, meaningful encounters against a living world?

## Scope and limitations

No code audit, playtest, patent claim analysis or technical implementation undertaken. Source research is selective, not exhaustive. All state dimensions, names and scenarios above are exploratory. M001 remains unchanged; do not implement persistent Architect or post-mortem systems in the first prototype. Next research: R004 — The Art of Fear (Syndicate, Darkwood, Aliens: Dark Descent, Alien: Isolation; lighting, sound and tactical horror).
