# Implementation Roadmap

## Milestone 0 — Project and asset validation
- [x] Create repository and initial project documentation.
- [x] Inspect four supplied Meshy export archives and record their contents.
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
- [ ] Shared NPC brain and schedule system.
- [ ] Home, work, market and social destinations.
- [ ] Navigation, pauses, greetings and contextual idles.
- [ ] Reactions to sound, alarms, danger and discovered bodies.
- [ ] Crowd distribution and low-frequency updates for distant NPCs.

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

Only documentation and supplied asset inventory are committed so far. No Unity project, scenes, controllers, NPC systems or multiplayer features have yet been implemented or tested.
