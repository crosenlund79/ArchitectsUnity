# M006: Bonds and Sacrifice

They came for the wages, or because nobody else believed them. By November some of them sit together without being told to.

This milestone is about the people of the campaign: who they are, what they become to each other, and what it costs when one of them does not come back. The encounters, the cases and the station work as they did in M005.

Unzip and run `TheArchitects.exe`. Windows x64, DirectX 12 with fallback to 11. Works offline.

## The people
- **Everybody is somebody.** Age, origin, history, manner, what they do off duty, what they keep in a pocket. Each has a personal strength besides the profession, useful at the station and in preparation, never in a fight.
- **They develop by what they do.** Enough days at the receivers make a doctor a decent radio operator. A veteran learns a colleague's trade after enough nights beside them.
- **They come to know each other.** Colleagues, friends, close friends, and now and then a couple. It comes from nights in the field, rescues and evenings at the station, and it takes weeks. You cannot arrange it, and there is no button for it.
- **They also fall out.** Some tempers grate. It passes, sooner after a night out together.
- **What happens stays with them.** Who pulled whom away from what. Who came every evening to the infirmary. Who is missing.
- **Loss.** A death weighs on those who were close, for days or weeks. They work a little slower, and a house is a little more restless when they walk in. You can send them on leave, or send them out anyway. The game never forbids it, never scripts a death, and gives no bonus in a fight for being in love.

## Where to find it
In **Personnel**: *Open the file* for the dossier, *Who knows whom* for the board, *In memoriam* for those who are gone. Leave is given in the **Infirmary**. The day book sometimes notes something it did not have to.

## Sound
- Each creature now has attacks and wounds of its own. The field tools, medical bag, chests, doors and breaking anchors have theirs, and footsteps follow the floor.
- Walls, floors and doors matter. A sound behind a shut door is dull; open the door and it is not. Round a corner it comes from the doorway.
- The station has a boiler, a telephone, typing, and people on the stairs. The archive and the infirmary are left quiet.
- There is less background noise and more silence. A new *Atmosphere* slider lowers it further without touching anything that tells you something.
- All recordings of unknown origin have been removed from the game.

## Saves
Campaigns from M005 continue. Nights together, rescues, promotions and losses are read from the old debriefings; everything else about people starts from the day you load. A campaign saved by this version cannot be opened by M005.

## Fixed
- A coffin could close off the ground behind it, and the vampire could then step out of mist into a place nobody could reach, leaving the night without an end. This was already possible in M005.

## Command line
As before: `-mission`, `-site Farmhouse|Chapel|Mill|Hospital`, `-entity Werewolf|Vampire|Possession|Revenant|Ghost`, `-team 2|3|4`, `-seed N`, `-station`, `-fps`, `-bench S`.

## Not in this version
Souls; new entities; Architects; rival factions; voices and music.

## Known limitations
- **Nobody has listened to the new sounds.** They were chosen and mixed by measurement and spectrogram. Please listen critically.
- The sound budget was barely used: the ElevenLabs account had 708 credits left, and 652 of the 10,000 authorised were spent. A list of 26 more takes is ready for when the account renews on 2 January 2027.
- When an investigator is hurt or dies there is now a short wordless cry. Those clips come from ChicagoUnity.
- The pace of friendships and romances was tuned on simulated campaigns of 150 days, not on people playing.
- Later recruits share faces, and their files are put together from a small set of pieces.
- Things said between investigators in the field are captions; there are no voices.
- It needs a real graphics card. On an RTX 3070 Ti at 1920x1080 encounters average 107 to 183 frames per second in the measured views of the farmhouse and the hospital. M005 ran at 5 to 10 on a laptop with a Quadro P520, and nothing in M006 is meant to change that.
- Relationship lines and the new sounds were checked in automated nights, not in a whole campaign played by a person.
