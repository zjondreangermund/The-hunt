# Blackthorn Village — World Blueprint

## Design goals

- Compact, dense, legible environment rather than a huge empty map.
- Five connected districts, multiple routes between important locations.
- Most buildings should have usable interiors or clear interaction points.
- Players should naturally disperse through objectives, clues and role actions.
- Ambient AI villagers should make the settlement feel inhabited without being confused with the 20 human players.
- All routes and buildings must support multiplayer replication and mobile performance.

## Districts

### 1. Village Square
- Central fountain and notice board.
- Bell / meeting point.
- Benches, carts, signposts and street lamps.
- Open sightlines and several exits into neighbouring districts.

### 2. Market & Residential
- Tavern, market stalls, blacksmith and house variations.
- Merchant, farmer, blacksmith and resident NPC schedules.
- Alleys and courtyards provide alternate routes without creating unfair hiding spots.

### 3. Church & Graveyard
- Church interior, archive, graveyard and crypt entrance.
- Investigation clues and role interactions.
- Crypt passage should be discoverable and have clear entrances/exits.

### 4. Forest & Mines
- Several branching trails, a cabin and mine entrance.
- Herb gathering, tracks and environmental clues.
- Avoid long dead ends; provide loops and readable landmarks.

### 5. River & Watermill
- Stone bridge, watermill and riverside paths.
- Bridge crossings create social encounters and observable movement.
- Water and mill machinery provide ambient audio.

## Conceptual adjacency

```text
                 [WATCHTOWER]
                   /      \
               [MINES] — [FOREST] — [CABIN]
                  |          |          |
             [GRAVEYARD] — [BACK PATH] |
                  |          |          |
               [CHURCH] — [TAVERN] — [HOUSES]
                  |          |          |
             [BLACKSMITH] — [MARKET]
                    \       /
                 [VILLAGE SQUARE]
                        |
                  [STONE BRIDGE]
                        |
                   [WATERMILL]
```

This is a gameplay adjacency sketch, not a final coordinate map. The final layout should be adjusted after a playable greybox is tested.

## Hidden routes

1. Church crypt to a passage near the graveyard.
2. Abandoned forest cabin with a concealed basement entrance.
3. Old mine tunnel linking mine and forest.

Rules:
- Routes must be discoverable through play.
- Entrances and exits should be observable enough to support deduction.
- No secret route may create a guaranteed escape or an unfair werewolf advantage.
- Route use should produce appropriate audio / environmental tells.

## NPC activity system

Use a shared schedule-driven AI framework rather than hand-scripted movement for each resident.

Suggested state model:
- Idle
- TravelToDestination
- Work
- Socialise
- Inspect
- ReactToSound
- FleeToShelter
- ReturnToSchedule

Each NPC has:
- Home / workplace / social destinations.
- A time-of-day schedule with weighted alternatives.
- NavMesh destination and arrival radius.
- Pauses and simple contextual interactions.
- Reaction rules for sound, discovered body, alarm and danger state.

Do not make NPCs reveal hidden roles or act as deterministic truth detectors. They can provide ambiguous observations and environmental clues, not automatic accusations.

## Player flow

Players should have reasons to split up:
- Rotating public tasks.
- Private role objectives.
- Optional evidence locations.
- Different resident interactions.
- Dynamic village events.

Tasks should create opportunities for observation and discussion, not certify innocence. The match director should avoid sending every player to the same point at once.

## Performance constraints

- Use Unity terrain and modular environment pieces; do not generate the whole terrain as one Meshy asset.
- Share materials and texture atlases where practical.
- Use LODs, occlusion culling, baked lighting where appropriate, and distance-based NPC update rates.
- Keep AI navigation server-authoritative in multiplayer.
- Use pooled ambient NPCs and avoid unnecessary per-frame work.
- Target stable performance on mid-range Android devices first; expose scalable PC quality settings.

## Greybox sequence

1. Terrain perimeter, river, paths and district footprints.
2. Landmark blockouts and building entrances.
3. Walkable interiors and navigation links.
4. Player routes, sightlines and line-of-sight tests.
5. NPC schedules and crowd distribution.
6. Dynamic events and clue placement.
7. Art pass, lighting and audio.
