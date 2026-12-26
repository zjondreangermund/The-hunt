# Meshy Asset Inventory

Eight user-supplied Meshy ZIP exports were inspected on 2026-12-24.

## Supplied assets

| Asset | Intended use | FBX ZIP size | Texture sizes |
|---|---|---:|---|
| Nightfang Wretch | Werewolf / hostile character | 115.6 MB | Base 4K, normal 4K, metallic 2K, roughness 2K |
| The Weary Wanderer | General villager character | 143.3 MB | Base 4K, normal 4K, metallic 2K, roughness 2K |
| The Welcoming Farmer | Farmer / ambient NPC | 117.1 MB | Base 4K, normal 4K, metallic 2K, roughness 2K |
| Eldor Village House | Residential building | 308.5 MB | Base 4K, normal 4K, metallic 2K, roughness 2K |
| The Wandering Herbalist | Herbalist / ambient NPC | 74.2 MB | Base 2K, normal 2K, metallic 2K, roughness 2K |
| Medieval Stone Well | Village square landmark | 201.7 MB | Base 4K, normal 4K, metallic 2K, roughness 2K |
| Medieval Houses Collection | Residential building collection | 306.6 MB | Base 8K, normal 4K, metallic 4K, roughness 4K |
| Unified Cityscape Diorama | Visual reference / possible modular environment source | 329.9 MB | Base 4K, normal 4K, metallic 2K, roughness 2K |

Each archive contains one FBX and four PNG texture maps: base colour, metallic, normal and roughness.

## Intended placement

- **Nightfang Wretch:** primary werewolf visual. Validate custom rig and deformation before animation work.
- **Weary Wanderer:** ordinary male villager identity.
- **Welcoming Farmer:** farmer NPC identity.
- **Wandering Herbalist:** herbalist NPC identity and herb-task giver.
- **Eldor Village House:** first residential building for the greybox art pass.
- **Medieval Houses Collection:** inspect as a source of multiple house shapes; determine whether it is one combined mesh or separate objects before relying on it for modular placement.
- **Medieval Stone Well:** central village square landmark.
- **Unified Cityscape Diorama:** use as a visual/scale reference first. Do not make it the playable map unless inspection proves it is modular, navigable and appropriately scaled. A single diorama may be unsuitable for enterable buildings and multiplayer navigation.

## Validation status

The ZIP structures, FBX presence and texture dimensions were inspected. The actual mesh geometry, skeletons, material assignments, polygon counts, UVs, pivots, collision and interior accessibility have not yet been validated in Unity or a 3D DCC application. Do not assume the character FBXs are rigged or animation-ready based only on their filenames.

Before production use, validate:
- Mesh and submesh count.
- Triangle / polygon count.
- Scale, orientation and pivot.
- Material slots and texture paths.
- UVs and texture resolution.
- Humanoid skeleton presence and bone naming.
- Bind pose and skin weights.
- Whether each model is in a clean T-pose / A-pose.
- Whether the werewolf has a compatible custom rig.
- Whether buildings have usable interiors, collision-friendly geometry and separate doors.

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
          WanderingHerbalist/
      Environment/
        Buildings/
          EldorVillageHouse/
          MedievalHousesCollection/
        Landmarks/
          MedievalStoneWell/
        Reference/
          UnifiedCityscapeDiorama/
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

## Texture setup and mobile optimisation

Use base colour in Albedo/Base Map, normal map in Normal Map (mark as a normal texture in Unity), metallic map in Metallic where applicable, and roughness as inverted smoothness if the shader expects smoothness.

The 8K house collection texture is particularly expensive for mobile memory. Create a 2K or 1K mobile variant after inspecting its UV usage; keep the original source archive as backup. Consider 2K for hero characters and 1K–2K for ordinary props/buildings depending on screen size. Use texture compression appropriate to the target platform.

## Reuse plan

- Start with the three villager identities and create variety through clothing/material variants and accessories.
- Reuse compatible humanoid rigs only after rig validation.
- Keep the werewolf visually distinct, with its own rig and animation set if it is not humanoid-compatible.
- Use the well as a square landmark.
- Use house collection only after checking whether the models are separable and whether each building supports the required gameplay.
- Treat the unified cityscape as a reference until its modularity and walkability are proven.
- Avoid generating more generic houses until the first playable blockout shows what is missing.

## Source archives

The original user-provided ZIP files should remain backed up outside normal Git history. Combined archive size is large (approximately 1.6 GB across the eight assets). Do not commit these ZIPs directly to Git; use Git LFS or a dedicated asset store if binary assets are added later.
