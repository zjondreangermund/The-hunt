# Unity 6 Setup — THE HUNT

## Target

- Unity 6 LTS (use a currently installed Unity 6 editor; the checked-in ProjectVersion is a bootstrap hint and may need updating).
- Start with Universal Render Pipeline (URP).
- PC editor workflow first; mobile performance profile later.
- GitHub is the source-control home. Large Meshy ZIP archives remain backed up outside Git until Git LFS / release storage is configured.

## Open the project

1. Clone this repository and check out `development/world-foundation`.
2. Open the repository root in Unity Hub.
3. If Unity reports a missing editor version, select the installed Unity 6 LTS version and allow project migration.
4. Allow Package Manager to resolve packages.
5. Create a new scene at `Assets/_Project/Scenes/BlackthornVillage_Greybox.unity`.
6. Save the scene.

## Generate the first blockout

1. In Unity, choose `THE HUNT > World > Build Blackthorn Greybox`.
2. Inspect the generated root object `BLACKTHORN_GREYBOX_GENERATED`.
3. Adjust district blocks and road positions as needed.
4. Install/enable AI Navigation package if Package Manager has not resolved it.
5. Add a `NavMeshSurface` to a dedicated navigation object and bake the walkable area.
6. Add a NavMeshAgent to a test NPC and assign schedule destination transforms.
7. Test that the NPC can walk between destinations without leaving the walkable area.

## Player test

1. Create a capsule named Player.
2. Add CharacterController and `TheHunt.Player.ThirdPersonPlayerController`.
3. Add a Camera and `TheHunt.Player.ThirdPersonCameraFollow`.
4. Set the camera follow Target to Player.
5. Set the player's controller Camera Transform to the camera.
6. Press Play. WASD / arrow keys move, Left Shift runs, Space jumps, and right mouse drag rotates the camera.

The controller currently uses Unity's legacy Input Manager axes for a minimal first test. If the project is configured for the new Input System only, set Active Input Handling to Both in Player Settings or replace this starter with an Input Actions implementation.

## Asset import

Extract each Meshy ZIP outside the project first, then copy the FBX and texture maps into the matching folders under `Assets/_Project/Art`. Do not import all ZIPs directly into Assets.

For each FBX:
- Inspect model scale, orientation, pivots, meshes and materials.
- For characters, confirm whether a skeleton exists and whether skin weights are valid.
- Set character rig to Humanoid only if the skeleton passes validation; otherwise use Generic.
- Configure normal maps as Normal Map texture type.
- Verify metallic / roughness channel conventions in the material.
- Generate LODs and simplified colliders before populating the map.
- Do not assume any generated character is animation-ready until a test animation plays correctly.

## Important limitations

The greybox builder creates primitive blockouts and route markers only. It does not create a finished village, bake a NavMesh automatically, import the supplied assets, implement networking, or produce a playable multiplayer match. Those steps must be completed and tested in the Unity editor.
