# THE HUNT — Blackthorn Village

An original, non-VR multiplayer social-deduction game set in a living medieval village. The project takes inspiration from the social dynamics of classic hidden-role party games while using original characters, locations, presentation, and mechanics.

## Current development direction

- 20-player match target.
- Explorable medieval village with structured discussion and voting.
- Secret roles, evidence gathering, deception, and werewolf night actions.
- Eliminated players become ghosts: they may spectate and explore but cannot communicate information to living players.
- Living AI villagers have schedules, destinations, reactions, and routines.
- Mobile-first performance targets with scalable PC presentation.

## World: Blackthorn Village

The first playable map is a compact, connected settlement with five districts:

1. Village Square — fountain, notice board, bell and meeting point.
2. Market & Residential — tavern, houses, market and blacksmith.
3. Church & Graveyard — records, crypt and investigation spaces.
4. Forest & Mines — trails, cabin, mine and secluded routes.
5. River & Watermill — bridge crossings, mill and riverside paths.

The map should favour meaningful routes, sightlines, chokepoints and enterable buildings over sheer size.

## Asset workflow

See [the asset inventory](docs/ASSET_INVENTORY.md) and [world blueprint](docs/WORLD_BLUEPRINT.md).

Meshy exports are imported into Unity as separate models with their accompanying texture maps. Do not commit large generated model ZIPs directly through the GitHub web/API workflow; keep source archives backed up separately and use Git LFS or release storage if binary assets are later added to the repository.

## First milestone

Create a Unity project foundation, import and validate the four supplied Meshy assets, establish a greybox Blackthorn Village, then implement player locomotion, NPC navigation schedules, interaction points and a basic multiplayer-ready world architecture.

## Project status

Design and supplied asset inventory established. Unity scene, rig validation, gameplay systems and multiplayer implementation remain to be built and tested.
