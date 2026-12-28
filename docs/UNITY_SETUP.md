# THE HUNT — Unity 6.3 LTS Setup

The project targets Unity 6.3 LTS (6000.3.7f1), matching the user's installed editor.

## Open

1. Clone `https://github.com/zjondreangermund/The-hunt.git`.
2. Check out branch `development/world-foundation`.
3. Open the repository root in Unity Hub.
4. Wait for Package Manager and script compilation to finish.

## Automated workflow — no manual scene assembly

1. Select `THE HUNT > 1 - Prepare Project`.
2. Select `THE HUNT > 2 - Build Blackthorn Village`.
3. The builder creates and saves `Assets/_Project/Scenes/BlackthornVillage.unity`, adds it to Build Settings, creates district blockouts, a player and camera, bakes the initial NavMesh, and spawns four schedule-driven test NPCs.
4. Press Play.

Controls: WASD / arrows move, Left Shift runs, Space jumps, hold right mouse button and move mouse to rotate the camera.

The build command replaces the generated scene. Confirm only if you are happy to replace the previous generated scene.

## Dependencies

The manifest includes AI Navigation 2.0.17, released for Unity 6000.3, and Input System 1.14.2. The first desktop controller currently uses legacy Input Manager axes. If input does not respond, set Active Input Handling to Both under Project Settings > Player and restart Unity.

## What is generated

- Connected Blackthorn greybox with central square, roads, river, watermill, church, tavern, market, blacksmith, houses, graveyard and mine entrance.
- Materials, colliders, and NavMeshSurface.
- Temporary third-person player and camera.
- Four capsule NPCs with independent time-of-day schedules.

## Still outstanding

- Import and validate the supplied Meshy FBX models and texture maps.
- Replace placeholders with validated assets and animation rigs.
- Build proper interiors, doors, rooftops and detailed terrain.
- Implement production NPC behaviours, voice chat and multiplayer.

The generated scene and scripts must still be opened and tested in the Unity Editor. No successful Unity compilation or runtime test is claimed until that is done.
