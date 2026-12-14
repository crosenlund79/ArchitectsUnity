# M001: The Farmhouse

A supernatural investigation for four hunters, entirely turn-based, without conventional weapons. A family of four left their house on foot. There were five places at the table.

Unzip, run `TheArchitects.exe`. Windows x64, DirectX 12 with fallback to 11. Works offline. *Go straight in* skips the preparation.

## How it works
- **Find the object it brought into the house**, and **learn which of salt, iron or flame it cannot stand**. Draw a circle, seat the object, and refuse it four times.
- **It cannot move while one of you is looking at it in light.** No light lasts long against it. Take turns.
- Stay together, or be quick. Hunters go down; they can be steadied, carried and brought back.
- The van is always there. Leaving is a valid result.
- Every night differs. The same night number gives the same night.

## Controls
| | |
| --- | --- |
| Left click | select, walk, use |
| Right click, hold and drag | face a direction |
| 1 to 4, Tab | choose hunter |
| W A S D / Q E, middle drag / wheel | move, turn, zoom the view |
| R F | storey up, down |
| T / J / Space | flashlight / journal / end turn, or hurry events |
| F3 / Esc | frame rate / menu |

Command line: `-mission`, `-seed N`, `-fps`, `-bench S`.

## Known limitations
- Balance is tuned against a bot that already knows the house, not against people. Length and difficulty need playtesting.
- Several sounds are placeholders or synthesised; see `Docs/ASSETS.md`.
- Progress within a night is not saved. The strategic game does not exist yet.
- Replacement sounds can be placed in `custom/audio/<logical name>.ogg` or `.wav` beside the executable.
