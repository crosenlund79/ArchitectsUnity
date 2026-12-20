# M003: The Art of the Hunt

The werewolf and the vampire are now hunted by positioning and cooperation rather than by a lucky shot, and neither of them kills you where you stand. They take you. Everyone in the house has become an illustrated cardboard figure.

Unzip and run `TheArchitects.exe`. Windows x64, DirectX 12 with fallback to 11. Works offline. *Test an encounter* on the main menu goes straight into a chosen entity's case; *Werewolf* and *Vampire* are the ones to try.

## New in the hunt
- **Openings.** A hit only finishes a werewolf with two openings at once, and a vampire with three. With enough of them in place, a shot from within five metres cannot miss. The panel at the top right lists them and says how to bring each about.
- **It tells you what it will do.** Whom it means to take, that it is circling, or that it is about to put out the lamps. Draw it in, blind it, brace a door or stand in its way.
- **Capture.** Someone caught alone, or too badly hurt to resist, is overpowered and dragged towards its lair. The others always have at least one complete turn. A countdown is shown on the captive, on their card and in the objective.
- **Rescue without a roll.** Stand beside it and pull the captive free once its hold is loosened: two of you beside it, or for a werewolf a flashlight in its eyes or no way out of the room, or for a vampire lamplight on it or its coffin sealed. Any silver or stake hit also makes it let go. A braced door or someone in the way stops the dragging.
- **You do not have to win.** After a rescue it backs off for a turn, which is enough to reach the van. Getting everyone out is a legitimate result.
- **If nobody comes,** the werewolf kills its captive and the vampire turns theirs. Either way its wounds close and it is faster for the rest of the night.

## New to look at
- Fifteen original figures, each drawn front and back and cut out of thick card: six investigators, three occupants, and the werewolf, vampire, revenant, ghost and two possessed hosts. People are printed on cream board, everything else on dark.
- Transformations swap the card for one of another shape and size in front of you.
- The tokens rock, lean, lunge, recoil, are dragged, tip over and stand up again as stiff objects on a base.
- *Compare voxel surroundings* on the main menu plays one short scene with the same tokens, lamps and camera in the farmhouse and in a voxel copy of its front hall. Space switches. It is a visual test and not part of any case.

## New to hear
118 new effects: transformations, footsteps and growls, attacks, capture and dragging, countermeasures, the radio, the house at night. No generated voices or music.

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

Command line: `-mission`, `-entity Werewolf|Vampire|Possession|Revenant|Ghost`, `-seed N`, `-compare`, `-fps`, `-bench S`.

## Known limitations
- Balance is tuned against a scripted bot, not people. Over 14 simulated cases each, the bot neutralised the werewolf 14 times and the vampire 12 times; 2 vampire cases did not finish within its turn limit. Whether the fights are enjoyable needs playing.
- Possession, the revenant and the ghost have the new tokens and sounds but their M002 rules.
- The new sounds were checked for level and silence by measurement only; nobody has listened through all of them yet.
- Each figure has one pose, front and back. Equipment drawn on an investigator does not change with the kit they carry.
- Radio lines and the narrator are still subtitles.
- The voxel hall is one room for comparison. The game's environment is unchanged.
- Some older recordings, carried over from the Godot project, have no recorded source; see `Licenses/ASSETS.md`.
