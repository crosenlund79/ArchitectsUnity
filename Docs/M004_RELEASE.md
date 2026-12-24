# M004: Every Hunter Matters

Nobody waits for the one with the silver revolver any more. Every investigator now carries two field tools that work against whatever is in the house. They never finish it, but they stop it, hold it, blind it and break its grip, and that is what lets the specialist finish it.

Unzip and run `TheArchitects.exe`. Windows x64, DirectX 12 with fallback to 11. Works offline. *Test an encounter* on the main menu goes straight into a chosen entity's case, now with a team of two, three or four.

## Field tools
Standard issue, chosen per person on the team screen. They are free and take no carrying room.

| Tool | AP | Uses | Reach | Effect |
| --- | --- | --- | --- | --- |
| Service revolver | 1 | 6 | 12 m | Staggers anything with a body. No use on a ghost or a possessed host |
| Flash gun | 1 | 3 | 8 m | Disorients |
| Resonance projector | 2 | 4 | 10 m | Disrupts, also what has no body |
| Binding line | 2 | 2 | 6 m | Restrains |
| Disruption charge | 2 | 2 | 5 m | Disrupts, and makes it drop a captive at once |

## Working together
- **Conditions.** Distracted, staggered, disoriented, restrained and disrupted each cost the entity something on its next turn, and each is an opening until then. They float above it and light up in the panel at the top right.
- **Exposed.** Enough openings at once expose it: silver and stakes finish, verses cannot be resisted, the revenant's tether shows where its anchor is, and the capture camera is at its best.
- **Order matters.** Once something is on it, it cannot step aside: the line and the projector become certain.
- **No stun-locking.** After a condition wears off it is on its guard against that one for a turn, and it is never stopped outright two turns running.
- **All five entities** can be drawn in, and all five now show whom they are after.

## Rescue and equipment
- Any field tool that takes hold loosens a captor's grip, and pulling someone free costs 1 AP instead of 2. A tool held ready can spoil the attack that would have taken them.
- What a captive or a lost investigator carried stays on the floor for the others. Take equipment from people who are down, swap it, put it down, or fetch what somebody left in the van. 1 AP a piece; putting down is free.

## Reading it
- Hover an action for its cost, odds, effect, duration, what it opens for the others, and why it cannot end this entity by itself.
- *Field tools* in the case journal lists what each tool does to every entity still possible.

## Also changed
- The werewolf needs three openings, or two against a team of two. The revenant walks faster.
- The voxel comparison is gone; the farmhouse stays as it is.

## Controls
| | |
| --- | --- |
| Left click | select, walk, use |
| Right click, hold and drag | face a direction |
| 1 to 4, Tab | choose investigator |
| W A S D / Q E, middle drag / wheel | move, turn, zoom the view |
| R F | storey up, down |
| T / J / Space | flashlight / case journal / end turn, or hurry events |
| F3 / Esc | frame rate / menu (restart, abandon) |

Command line: `-mission`, `-entity Werewolf|Vampire|Possession|Revenant|Ghost`, `-team 2|3|4`, `-seed N`, `-fps`, `-bench S`.

## Known limitations
- Balance is tuned against a scripted bot, not people: 20 cases for each entity and team size. It closed 16 to 20 of each 20. It never lost to the possession, the revenant or the ghost, which may be too easy.
- The field tools reuse existing sounds and simple effects. Nothing new was recorded or generated.
- The tokens do not show which field tool somebody carries.
- Dropped equipment is always drawn as a small suitcase, whatever is in it.
- Radio lines and the narrator are still subtitles.
- Some older recordings, carried over from the Godot project, have no recorded source; see `Licenses/ASSETS.md`.
