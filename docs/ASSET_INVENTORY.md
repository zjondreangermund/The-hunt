# Meshy Asset Inventory

Four user-supplied Meshy ZIP exports were inspected on 2026-12-24.

## Supplied assets

| Asset | Intended use | Export files |
|---|---|---|
| Nightfang Wretch | Werewolf / hostile character | FBX, base-colour PNG, metallic PNG, normal PNG, roughness PNG |
| The Weary Wanderer | General villager character | FBX, base-colour PNG, metallic PNG, normal PNG, roughness PNG |
| The Welcoming Farmer | Farmer / ambient NPC | FBX, base-colour PNG, metallic PNG, normal PNG, roughness PNG |
| Eldor Village House | House / residential building | FBX, base-colour PNG, metallic PNG, normal PNG, roughness PNG |

All four FBX files are binary FBX exports. The ZIP archives are large (roughly 121 MB, 150 MB, 123 MB and 323 MB respectively). Keep the original archives backed up outside normal Git history until a suitable large-file storage strategy is selected.

## Important validation status

The archives and file layouts were inspected, but the actual meshes, skeletons, materials and polygon counts have not yet been validated in a 3D importer. Do not assume the characters are rigged or animation-ready based only on the presence of an FBX.

Before production use, validate:
- Mesh and submesh count.
- Triangle / polygon count.
- Scale, orientation and pivot.
- Material slots and texture paths.
- UVs and texture resolution.
- Humanoid skeleton presence and bone naming.
- Bind pose and skin weights.
- Whether the model is in a clean T-pose / A-pose.
- Whether the werewolf has a compatible custom rig.
- Whether the house has a usable interior, collision-friendly geometry and separate doors.

## Proposed Unity folder layout

```text
Assets/
  _Project/
    Art/
      Characters/
        Werewolf_NightfangWretch/
        Villagers/
          WearyWanderer/
          WelcomingFarmer/
      Environment/
        Buildings/
          EldorVillageHouse/
        Modular/
        Vegetation/
        Props/
    Materials/
    Prefabs/
    Scenes/
      BlackthornVillage/
    Scripts/
      AI/
      Characters/
      Environment/
      Networking/
      Systems/
    Audio/
    Settings/
```

## Texture setup

Use the base-colour map in the Albedo/Base Map slot, normal map in the Normal Map slot (mark as a normal texture in Unity), metallic map in Metallic where applicable, and roughness map as inverted smoothness if the shader expects smoothness rather than roughness.

Check each imported material visually; generated texture maps may need channel remapping and material adjustments.

## Reuse plan

- Use the Weary Wanderer and Welcoming Farmer as distinct NPC identities first.
- Reuse compatible humanoid rigs only after rig validation.
- Make additional villagers from shared body/clothing parts, materials, accessories and animation sets rather than generating many unique high-cost models.
- Use the Eldor house as one residential landmark; create house variations from modular pieces later.
- Keep the werewolf visually distinct, with its own rig and animation set if it is not humanoid-compatible.
