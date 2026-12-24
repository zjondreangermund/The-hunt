# Blackthorn NPC rigging pipeline

The current Meshy character FBXs are static meshes. Unity cannot generate a usable humanoid skeleton or skin weights from those files by changing import settings. Preserve the original character meshes and pass them through an automatic character-rigging service (for example, Mixamo Auto-Rigger) before Unity animation setup.

## Characters to rig

- Medieval Peasant Man -> NPC Farmer host
- Bram Tavern Keeper -> NPC Merchant host
- The Wandering Herbalist -> NPC Herbalist host

## Rigging/export requirements

For each original FBX:

1. Upload the original character FBX to an automatic humanoid auto-rigger.
2. Place the rig markers carefully at the chin, wrists, elbows, knees and groin/hip area. Check the preview for a correct skeleton.
3. Export a base character FBX with the skin/mesh and generated humanoid skeleton (T-pose or relaxed A-pose).
4. Export separate Idle and Walk animation FBXs using the same generated skeleton. Animation-only exports should omit the mesh if the service offers that option.
5. Keep the same skeleton proportions and naming for all animation exports for that character. Do not mix animation files generated from a different character's skeleton.
6. Put each character's FBXs into its own folder under:
   Assets/_Project/Art/Imported/Rigged/

Suggested folders and filenames:
- Rigged/Peasant/Peasant_Rig.fbx
- Rigged/Peasant/Peasant_Idle.fbx
- Rigged/Peasant/Peasant_Walk.fbx
- Rigged/Bram/Bram_Rig.fbx
- Rigged/Bram/Bram_Idle.fbx
- Rigged/Bram/Bram_Walk.fbx
- Rigged/Herbalist/Herbalist_Rig.fbx
- Rigged/Herbalist/Herbalist_Idle.fbx
- Rigged/Herbalist/Herbalist_Walk.fbx

The base filename should contain Rig so the setup tool can identify it. Animation filenames should contain Idle and Walk.

## Unity integration

After the FBXs have been imported, run the menu item:
THE HUNT > 8 - Configure Rigged NPC Animations

The editor tool:
- Configures the base FBX as a Humanoid Avatar.
- Configures animation FBXs to copy that character's Avatar.
- Builds an Animator Controller with Idle and Walk states.
- Adds transitions driven by IsMoving.
- Assigns the controller to the matching NPC host and connects the existing NavMesh animation driver.

## Validation

This is not complete until:
- Each base FBX produces a valid Humanoid Avatar.
- The imported character is a SkinnedMeshRenderer bound to that Avatar's skeleton.
- Idle plays with feet planted and arms relaxed.
- Walk has a natural gait without foot sliding or mesh deformation.
- The NavMeshAgent starts/stops the walk state and the character faces its travel direction.
- All three characters have been checked in Play Mode.

If the auto-rigger reports an unsupported or unsuitable mesh, do not overwrite the original FBX. Keep it as the source and test a duplicate/export.
