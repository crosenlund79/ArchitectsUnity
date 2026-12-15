# M002: The Supernatural Hunters

County of Ashby, the 1960s. A team of two to four trained investigators answers the calls nobody else will take. Research the case, choose the team and its equipment, drive out, and find out what is in the house before it finds out why you came.

Unzip and run `TheArchitects.exe`. Windows x64, DirectX 12 with fallback to 11. Works offline. *Test an encounter* on the main menu drops a standard team straight into a chosen entity's case.

## How a case goes
1. **Case file.** Read the report and the statements. Up to two research requests can each rule out one suspect; they never confirm one.
2. **Team and equipment.** Two to four investigators. Each one's expertise decides what evidence they can read, and each carries only a few pieces of equipment. *Quick kit* packs sensibly for the suspects. A bigger team has more hands, but the presence notices a crowd.
3. **Arrival.** The occupant meets you at the door, or nobody does. They may be exactly who they say. They may not.
4. **Investigate.** Walk people through the house. They read evidence by themselves, without spending action points, and radio it in: a short coded line, then the plain meaning. The assessment (top right) narrows by itself.
5. **Watch the presence meter** (top centre). It says why it rises. Knowing what it is does not make it attack; pushing it too far does, wherever your people happen to be.
6. **Confront.** Once it is identified, the assessment says how to finish it. Every countermeasure shows its cost and odds before you commit.
7. **Extract.** Withdrawing with everyone alive is a legitimate result. Investigators who go down can be steadied, carried or revived.

| Entity | Countermeasure |
| --- | --- |
| Werewolf | Silver revolver. It dodges less just after it attacks, or when it charges into a held shot |
| Vampire | Stake thrower. Seal its coffin first; point-blank is surer |
| Possessing entity | Book of rites: chant verses at the host, together if you can. The host must not be harmed |
| Revenant | Find and destroy its anchor. The scanner marks the area and wakes it. Bullets only stagger it |
| Ghost | Capture camera, while it manifests. Hold it ready and it fires the moment the ghost shows |

Equipment comes in five tiers, Common to Legendary. A better tier improves one thing about one countermeasure; common equipment is enough. Caches in the house hold equipment, verses or cash, and the supply store sells the rest at provisional prices. The county re-issues common equipment lost with the fallen.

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

Command line: `-mission`, `-entity Werewolf|Vampire|Possession|Revenant|Ghost`, `-seed N`, `-fps`, `-bench S`.

## Known limitations
- No recorded voices: radio lines and the narrator are subtitles with radio static. Entity sounds reuse M001 clips. The list for an audio commission is in `Docs/ASSETS.md`.
- The werewolf and vampire stay human figures with a darkened, changed look when they turn hostile; there is no creature model. The ghost and revenant are tinted human figures.
- Investigators wear the Rocketbox library's clothes, chosen to read as plausible for the period but not tailored to it. The farmhouse was cleared of the most modern props; some furniture is still generic.
- Balance is tuned against a scripted bot, not people. A case usually takes 5 to 15 turns.
- The fund and equipment are saved between sessions; a case in progress is not. No headquarters or campaign yet.
