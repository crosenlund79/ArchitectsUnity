# The Architects — Claude Code instructions

Unity **6000.7.0f1** · URP 17.7 · Windows x64 (D3D12, D3D11 fallback) · Input System 6.7.
Workstation setup: `SETUP.md`. Design: `GAME_DESIGN.md`. Assets and licenses: `Docs/ASSETS.md`.

## Driving the Editor
Load the `unity-pipeline` skill first. Always target the project explicitly:

```
unity command --project-path . <group> <command> [args]
```

- Session start: `unity status --until-ready --project-path .`, then `editor set_auto_tick --enabled true`.
- Health: `editor status`, `console status` (`groundTruth.consoleErrors` must be 0). Entries from before the Pipeline session: `script eval --file AgentScripts/ReadConsole.cs --internals`.
- Compile: `script recompile`, poll `editor status` until `compiling: false` and `domainReloadInProgress: false`, then read `script recompile_status`.
- Wrappers: `Tools/ucmd.sh compile|eval|shot|errors|test|only <test name>`, `Tools/rebuild.sh [scene <Farmhouse|Chapel|Mill|Hospital|Transmitter|Quarry|Motel|Estate>|art]` (compile, rebuild, enter Play Mode), `Tools/play.sh` (drive the running game, verbs in `AgentScripts/Play.cs`), `Tools/soak.sh <timescale> <seeds>` (a bot plays whole nights through the real presentation; a seed may be `11:Vampire:2:Recon:Hospital`, or end in `:bound` or `:meeting`), `AgentScripts/Click.cs` (real input), `AgentScripts/SiteTour.cs` (photographs the site named in Temp/site.txt), `AgentScripts/Balance.cs` (the bot against every entity at every place, no scene). Station: `AgentScripts/StationTour.cs` photographs every room and dossier with a campaign in progress; `AgentScripts/People.cs` prints how bonds unfold over 150 days; `AgentScripts/ListeningTour.cs` photographs the Listening Room, board and intelligence page after a few weeks of use; `AgentScripts/ContactTour.cs` photographs the correspondence, dossiers and pages about the Architects; `AgentScripts/Lexicon.cs` checks every reference in the compendium; `AgentScripts/Inquiry.cs` opens a connected investigation at a given part; `AgentScripts/CampaignPlay.cs` plays whole campaign nights through the real application; `AgentScripts/Scenarios.cs` says what state each developer scenario (`Strategy/CampaignScenarios.cs`) is in and `AgentScripts/ScenarioTour.cs` photographs them. Neither touches real saves.
- Build: `Tools/build.sh [dev]` (the first build compiles shaders for a long time, later ones are short). Measure with `TheArchitects.exe -bench 10`; `-mission -site Chapel -seed N -fps` goes straight in, `-aim Recon -team 1` picks the assignment, `-bound` and `-meeting` the Architects' creatures and the reading room, `-station` starts an unsaved campaign, `-scenario early|team|listening|contact|bound|meeting` an unsaved one already played up to a point.
- Release: write `Docs/M###_RELEASE.md`, commit, push, then `powershell -ExecutionPolicy Bypass -File Tools/publish-release.ps1 -Tag M###`.
- Tokens: `AgentScripts/TokenCapture.cs` renders the poses, `Tools/token_art.py [names]` paints them (Python packages listed in the file), `Architects > 3 Build Presentation` cuts the cards. Station pictures: `script eval "return Architects.Editor.StationSet.Render();"` and `.Photographs()` render the sets to `Temp/station`, `Tools/station_art.py [map|cork|photos|glimpses|contacts|rooms|cases]` paints them, then build the presentation. `Tools/token_things.py` sculpts the figures no captured body can stand in for, `Tools/trace_art.py` and `Tools/sign_art.py` draw evidence and signs. Sounds: `Tools/audio_things.py [prefix]` synthesises for free. `Tools/audio.py [section]` estimates and `Tools/audio.py go [section]` generates from `Tools/audio_manifest.txt`; it spends paid credits, so only with approval. `Tools/audio_library.py` makes the ones that cost nothing. Then build the presentation. `AgentScripts/SoundCheck.cs` records what the running game plays.
- Icons: `Tools/icon_art.py` draws every interface icon (needs skia-python), then build the presentation. Vehicles: `Editor/Vehicles.cs`, photographed by `AgentScripts/Vehicles.cs`.
- Project settings are reproducible: `script eval --file AgentScripts/ProjectSetup.cs`.

Pitfalls seen on our Unity projects:
- A domain reload drops in-flight requests. Change packages or recompile one at a time and wait for idle.
- `capture game_view` defaults to 1280x720; pass `--width/--height`. New materials render flat cyan until shaders finish compiling, so recapture before judging.
- `Object.FindFirstObjectByType` is obsolete in 6.7; use `FindAnyObjectByType`.
- `blocked_by_dialog` means a human must dismiss a dialog. Do not retry.

## Code layout
```
Assets/Architects/
  Runtime/Tactics/       the rules: plain C#, seeded, emits events, no scene
  Runtime/Strategy/      the campaign: plain C#, seeded, saved as JSON, no scene; numbers in StrategyCatalog, listening in SurveillanceCatalog
  Runtime/Knowledge/     the compendium: articles written from the catalogs, and the glossary that links words to them
  Runtime/World/         sites and property layout (the single source for map and scene), doors, lamps, cutaway
  Runtime/Game/          presentation: plays the events back, input, interface, sound; Station*.cs is the headquarters
  Editor/                builders that generate art library, scene and presentation assets
  Tests/EditMode/        rule, site and campaign tests, and the bot
  Scenes/                generated, one per site: change the Site or the builders and rebuild, do not edit by hand
AgentScripts/            agent-run C#, outside Assets, never in the game
```
- Namespaces follow folders (`Architects.*`). One public type per file. Split assemblies only at real boundaries.
- Keep tactical and strategic rules in plain C#, separate from presentation, so they can be tested without a scene.
- GameObjects by default. Use Jobs/Burst or ECS only where a measurement or obvious scale justifies it; add the Entities packages at that point, not before.
- No allocations in per-frame paths.

## Rules
- **Clean-sheet.** Never port GDScript. Never modify or push to the Godot repository.
- `GAME_DESIGN.md` separates Approved, Exploring and Prototype. Implement only what the owner asked for; ask before turning Exploring into code.
- A missing optional asset (art, sound, music) must never block gameplay: warn and fall back.
- Do not spend paid audio or asset generation credits without the owner's explicit approval.
- No network dependency at runtime; the game must run offline.
- This repository is public: no purchased asset source files, no credentials. Record the license of every third-party asset in `Docs/ASSETS.md`.
- Edit scenes, prefabs and assets through the Editor, not by hand in YAML. Commit `.meta` files with their assets.
- Add packages only for a concrete need.

## Workflow
- Checkpoint commit before substantial changes. Work on `main` unless asked; no unnecessary branches, no merges without approval, never force-push.
- Basic verification only: compiles, zero console errors, tests green where logic is non-trivial, Play Mode stopped. The owner does gameplay and visual acceptance.
- Keep documentation to the files above.

## Status reporting (GameDevTracker)
Sessions report automatically (see the FrogBox GDT block below). The Unity CLI and `Tools/*.sh` don't return reliable exit codes, so don't wrap them in `gdt run`. Instead, once a compile, EditMode test run or build has finished (polled to completion), record the outcome you observed:
`bash .claude/gdt/gdt.sh result --kind check|test|build --result succeeded|failed|not_run`
- `check` = compile (`Tools/ucmd.sh compile`, `script recompile`): succeeded only with zero compile errors.
- `test` = EditMode tests (`Tools/ucmd.sh test`): succeeded only when the tests ran and none failed.
- `build` = player build (`Tools/build.sh`): succeeded only when `build status` reports success.
- `not_run` when the Editor or CLI was unavailable or the run did not complete. Never record a result you did not observe.
- When a milestone is fully delivered (released per the Release step above), run `bash .claude/gdt/gdt.sh commission completed --ref M###`.

<!-- >>> FrogBox GDT (managed by the GameDevTracker installer; edits inside are replaced) -->
## FrogBox status reporting (GameDevTracker)

Hooks report session activity automatically. Reporting is best-effort: if it fails or is silent, carry on and don't debug it unless asked.
- Run real builds, compile checks and tests through the reporter so their results are recorded honestly (exit 3 = not run; pass `--dry-run` for a dry run):
  `bash .claude/gdt/gdt.sh run --kind build|check|test -- <command>` (PowerShell tool: `powershell -NoProfile -ExecutionPolicy Bypass -File .claude/gdt/gdt.ps1 run --kind ... -- <command>`)
- When the whole commission is finished and verified, not merely at the end of a reply: `bash .claude/gdt/gdt.sh commission completed` (same `gdt.ps1` form in PowerShell).
- Claude Code on the web (`CLAUDE_CODE_REMOTE=true`): publishing needs the tracker repository (`tracker_repo` in `.claude/gdt/config.json`) attached to the session. At the start of your first turn, if it isn't attached yet, attach it once with `add_repo` (push access; no clone or other work in it is needed), then run `bash .claude/gdt/gdt.sh flush` to publish what the hooks queued. Later hooks publish on their own. If attaching is unavailable, refused or fails, don't try again in this session and carry on: reporting never blocks the work.
- Never claim a build, check or test result you didn't run. Don't edit `.claude/gdt/`.
<!-- <<< FrogBox GDT -->
