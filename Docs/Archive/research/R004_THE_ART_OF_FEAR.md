# R004 — The Art of Fear

2026-11-29 | Focused desk research and exploratory design. See [Foundation](../FOUNDATION.md) and [R003](R003_THE_LIVING_ADVERSARY.md). M001 is unchanged; proposals below are not approved additions or implementation instructions.

## Design objective

Dread (anticipation and uncertainty) rather than constant combat or jump scares. Make familiar environments feel unsafe through incomplete information, environmental changes, lighting and sound. Maintain tactical readability and meaningful decisions. The player's camera is not an omniscient sensor.

## Reference findings

- Syndicate (1993): elevated isometric view and illusion of a functioning city. Study scale, recognizable streets, buildings and ordinary people, not its cyberpunk palette or mechanics as requirements. [Film Stories retrospective](https://filmstories.co.uk/features/syndicate-bullfrogs-dystopian-classic-at-30/).
- Darkwood: developers emphasize restricted field of view, lighting and sound; effects on objects can be apparent without revealing the source. [Developer blog](https://blog.playstation.com/?p=210680), [Game Developer interview](https://www.gamedeveloper.com/design/how-i-darkwood-i-s-visibility-mechanics-create-a-new-kind-of-horror).
- Aliens: Dark Descent: director describes using subtle environmental and creature sounds, anticipation, and squad stress to sustain tension. It is real-time, so transfer principles, not timing rules. [Director's article](https://blog.playstation.com/2023/05/25/aliens-dark-descent-combines-horror-and-strategy-to-create-a-bone-chilling-tactical-thriller/), [GameSpot review](https://www.gamespot.com/reviews/aliens-dark-descent-review-theyre-in-the-walls/1900-6418085/).
- Alien: Isolation: audio team describes dynamic sound responsive to both player and creature. [Audio team interview](https://www.thesoundarchitect.co.uk/alienisolation/), [GDC Building Fear](https://gdcvault.com/play/1021852/Building-Fear-in-Alien). Avoid music that consistently gives away the enemy's exact state.
- Original X-COM: darkness restricts human visibility; artificial lights and reusable electro-flares influence tactical information. [Night missions](https://www.ufopaedia.org/Night_Missions), [Flares](https://ufopaedia.org/Flare).
- Additional reference: Vultures — Scavengers of Death, turn-based survival horror with exploration and uncertain encounter escalation. [Developer interview](https://dev.rpgsite.net/interview/19769-we-began-asking-ourselves-how-tabletop-version-of-resident-evil-might-feel-vultures-developers-on-creating-turn-based-survival-horror-game). Further playtest research pending.

## Visual direction (exploratory elaboration of D004)

SWQ-inspired muted environmental colors, believable human scale and silhouettes, detailed voxel construction, weathered materials, practical illumination. Avoid toy-like proportions and excessive effects. Ordinary houses, shops, roads and industrial environments are useful contrasts for supernatural events. Palette example only: night #24282B, nature #414A3E, concrete #696C68, wood #706052, warm light #D5B47B, red accent #753D40. No fixed color or voxel density approved.

Camera candidates: orthographic isometric/oblique view, rotation and zoom as already agreed for M001. Roof/wall cutaway for readability should not reveal unseen actors. Consider full walls, selective wall fade, and visible-room cutaways. Preserve cover and floor boundaries in all views. Do not select exact camera angle, grid size or renderer until prototype/audit.

## Perception: distinguish three layers

1. Illumination: physical light or an approximate gameplay light level at a position.
2. Visibility: what a hunter can currently see, based on line of sight, obstruction and light.
3. Awareness: what a hunter suspects from sound, evidence or instruments, including last-known information and uncertain locations.

Terrain already explored may remain visible in muted form while hidden actors remain hidden. A sound is not necessarily exact enemy location. Camera rotation and zoom must not grant tactical knowledge. Clear visual or optional textual equivalents should communicate important audible information. Consider a readable distinction between current and remembered information. Player-facing hints should not reveal hidden facts beyond hunter knowledge unless intentionally authored as non-tactical atmosphere.

## Light and sound as gameplay candidates

Light: flashlights, practical lights and switches, electrical failure, exterior lighting, flares, candlelight and moonlight. Darkness is not equivalent to invisibility; different creatures may perceive differently. Light can reveal a hunter and surroundings. Exact costs, enemy vision and electricity system are unapproved.

Audio layers:
- Environment beds: wind, rain, wildlife, room hum, distant traffic.
- Local sources: footsteps, doors, creaks, glass, plumbing, equipment.
- Squad: quiet contextual voice lines, breathing and radio exchanges (not constant chatter).
- Threat clues: uncertain movement, displaced objects, distant creature calls. Mechanical clues should have a credible source.
- Score: sparse dynamic tension texture, silence and occasional musical transition; avoid a reliable threat detector disguised as music.

For the elevated camera, compare a squad/selected-hunter listener against the camera listener; avoid giving the player omniscient directional hearing by panning. Separate simulated audibility from audio rendering. Use occlusion/attenuation approximately rather than building expensive acoustic simulation. Mechanical sounds should have an optional visual cue with appropriate uncertainty; subtitles and reduced flashing are sensible accessibility considerations. No actual sound assets or mix produced.

## Turn-based horror pacing

Candidate for later discussion: exploration outside direct combat may use group commands and a bounded world-action step; once contact is made, use tactical turns. Alternative is turns throughout with efficient group movement/end turn. Do not assume real-time movement or change M001's approved turn-based movement. During a player's planning, continuous environmental ambience and cosmetic animation may play, but enemies and tactical danger do not advance simply because the player takes time to think. Meaningful world changes resolve on committed actions or turn transitions, with understandable rules. Avoid repetitive empty turns, compulsory waiting, and a hidden real-time timer.

Illustrative scene: the hunters approach a farmhouse; radio crackle, wind and distant barking establish normality. The house light is on but nobody responds. A door moves; one hunter reports a sound upstairs. A light goes out. The squad must choose whether to investigate or remain together. Any actual creature action must occur within the game rules. This scene is a mood target, not a scripted sequence or requirement to add a second floor.

## Performance and technical investigation

Godot documentation flags realtime lights/shadows and GI as expensive; [3D performance](https://docs.godotengine.org/en/latest/tutorials/performance/optimizing_3d_performance.html), [Lights and shadows](https://docs.godotengine.org/en/latest/tutorials/3d/lights_and_shadows.html), [Positional audio](https://docs.godotengine.org/en/4.5/classes/class_audiostreamplayer3d.html). Verify against chosen engine version. Given existing voxel project performance issues, prefer a small number of active shadow-casting lights and bounded meshes; evaluate static/baked lighting only where consistent with destructibility and switches, simple ambient fill, shadow distance limits, and approximate gameplay light/visibility sampled on relevant cells. Profile on target hardware instead of assuming feasibility. No repository audit or benchmark performed here; R006 will investigate actual reusable technology.

## M001 playtest lens

Approved scope remains small rural furnished house, four hunters, rotatable/zoomable isometric camera, lighting and flashlights, eerie ambience, basic turn-based movement and combat, one unknown creature. Optional evaluation prompts, not new requirements:
- Is the environment convincing and unsettling before combat?
- Can the player understand paths, cover and visibility without sacrificing the mood?
- Does sound imply presence or movement without exposing every secret?
- Does taking time to think preserve tension without unfair enemy actions?
- Does the first encounter feel dangerous rather than just another unit on a board?
- Is camera movement and lighting responsive on the owner's hardware?

Avoid adding full electricity networks, detailed acoustic simulation, stress systems, multiple enemy species, procedural horror events, or strategic layer to M001 by default. Exact assets, camera, AP and perception rules, performance targets and brief await discussion.

## Decisions for discussion

- Should exploration use turn-based group orders throughout, or a later hybrid outside combat?
- How much remembered terrain is displayed?
- What is the preferred realism versus stylization of hunter models?
- Are important sound cues represented visually, and with how much precision?
- How much music is appropriate relative to environmental sounds?

Limitations: selective source research, not a hands-on playtest, visual asset generation, code audit, or performance measurement. Next: R005 — Hunting the Unknown (supernatural investigation and evidence).
