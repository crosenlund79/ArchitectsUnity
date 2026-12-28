# M005: The Old Station

The county has given you an old fire and police station, a van, a small allowance and six people. The telephone is already ringing in two places, and nobody can be in both.

This is the first campaign: a headquarters, a county map, cases that compete for the same few people, and consequences that stay. The encounters are those of M004, unchanged.

Unzip and run `TheArchitects.exe`. Windows x64, DirectX 12 with fallback to 11. Works offline.

## How it goes
**Station → case → team → encounter → debriefing → station.** A day passes when you end it, wait for news, or send a team out. Reading, planning and browsing never cost time.

- **Operations room.** The county map and the open cases, with who reported them, what has been seen, what it could be, and what happens if nobody goes. Left alone a case gets worse, then critical, and then goes quiet or ends badly. It says when. No case and no lost team ends the campaign.
- **Evidence archive.** Everything a team brings back is photographed and pinned to the board, tied with red thread to its case and, once you know, to what left it.
- **Research laboratory.** Exhibits from cases you understand become knowledge: entities that take offence more slowly, better countermeasures, faster healing.
- **Workshop and armory.** Buy, refit and prime equipment, and build improvements to the station. Common equipment is always for sale and is replaced when lost.
- **Infirmary and personnel.** Wounds come home and take days. People gain experience and rank. The dead stay dead; new people apply every Monday.
- **Listening Room.** Something is keying a carrier in the hills. Put somebody at the receivers and somebody at the recordings, and it may tell you something useful.

Everyone does one thing at a time. A technician at the receivers is not in the van.

## Four places
A farmhouse, St. Brendan's Chapel, the Old Mill and the closed east wing of the County Hospital, each with its own rooms, grounds and hiding places. All five entities can turn up in any of them. Harmon Quarry and the mast on Pine Ridge are on the map but cannot be visited yet.

## New people
Six recruits can join the first six: a pathologist, a reporter, a veterinarian, a former priest, a bail hunter and an instrument maker.

## Saving
The campaign saves itself after every day, before every drive and after every case. *Station menu* keeps three more copies. If you leave in the middle of an encounter you return to the evening before it. Funds and equipment from M004 are not carried over.

## Testing single encounters
*Test an encounter* on the main menu still goes straight into a case: choose the team size, the place and the entity. It has nothing to do with the campaign.

Command line: `-mission`, `-site Farmhouse|Chapel|Mill|Hospital`, `-entity Werewolf|Vampire|Possession|Revenant|Ghost`, `-team 2|3|4`, `-seed N`, `-station`, `-fps`, `-bench S`. Controls are as before, on the pause menu.

## Not in this version
Relationships, romance and souls; confronting Architects; rival factions; contested relics; watching the other realm. The Listening Room only listens.

## Known limitations
- Campaign balance was tuned against a scripted bot over three campaigns of 24 days. Money may be too easy for a careful player.
- The four buildings share the same outline and staircase position; rooms, walls inside, furniture and grounds differ.
- Recruits after the first twelve are generated and share faces with earlier ones.
- The station is still pictures with sound; nobody is seen moving about in it.
- Nothing new was recorded or generated for sound. The station uses existing ambience and radio sounds.
- It needs a real graphics card. On a Quadro P520 laptop with 2 GB of video memory encounters run at 5 to 10 frames per second at 1920x1080, with hitches; M004 does the same there. It has not been measured on a gaming GPU.
- Radio lines and the narrator are still subtitles.
- Some older recordings, carried over from the Godot project, have no recorded source; see `Licenses/ASSETS.md`.
