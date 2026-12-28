# Implementation Roadmap

## Milestone 0 — Project and asset validation
- [x] Create repository and initial project documentation.
- [x] Inspect eight supplied Meshy export archives and record their contents and texture dimensions.
- [ ] Create Unity project with agreed Unity version and render pipeline.
- [ ] Import each FBX and inspect scale, mesh, rig, UVs and material setup.
- [ ] Record polygon counts and create LOD / collision variants as needed.
- [ ] Confirm licensing / permitted use of any community marketplace assets before shipping.

## Milestone 1 — Blackthorn greybox
- [ ] Terrain footprint, district layout, roads and river.
- [ ] Blockout square, tavern, church, blacksmith, houses, graveyard, forest, mines and watermill.
- [ ] Player controller with walk, run, jump, interaction and camera.
- [ ] Enterable building interiors and door interactions.
- [ ] Navigation mesh and test routes.

## Milestone 2 — Living village
- [x] Add a reusable schedule-driven NPC navigation starter component.
- [ ] Configure NPC destination markers and daily schedules in a Unity scene.
- [ ] Add contextual idle / work / social animations after rigs are validated.
- [ ] Add reactions to sound, alarms, danger and discovered bodies.
- [ ] Add crowd distribution and low-frequency updates for distant NPCs.

## Milestone 3 — Social deduction match loop
- [ ] Lobby and 20-player session model.
- [ ] Role assignment and private role information.
- [ ] Werewolf coordination and secret night action.
- [ ] Body discovery, evidence, discussion and voting.
- [ ] Ghost spectator state with no information leakage.
- [ ] Match results and reconnection handling.

## Milestone 4 — Performance and art
- [ ] Mobile quality profile and scalable PC profile.
- [ ] LODs, occlusion culling, texture compression and lighting pass.
- [ ] Ambient audio, footsteps, building sounds and positional audio.
- [ ] Day, dusk and night lighting presets.
- [ ] Multiplayer load and network-condition tests.

## Current status

Repository documentation and a reusable NPC navigation starter script are committed. Eight Meshy archives have been inspected at archive/texture level. No Unity project, scenes, imported meshes, validated rigs, playable controller or multiplayer features have yet been implemented or tested.
