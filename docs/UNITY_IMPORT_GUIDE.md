# Unity Import Guide — Meshy Assets

## 1. Project setup

Create a Unity 6 LTS 3D project. For the first greybox, use the Built-in Render Pipeline or URP consistently; URP is recommended for mobile-first lighting and scalable quality. Do not mix materials from different pipelines without conversion.

Create the folder structure in `docs/ASSET_INVENTORY.md`.

## 2. Extract and import

For each supplied ZIP:
1. Keep the original ZIP in a separate backup location.
2. Extract the FBX and four PNG maps into that asset's named folder under `Assets/_Project/Art/`.
3. Drag the FBX into the Unity Project window.
4. Select the FBX and inspect the Model, Rig and Materials tabs.
5. Do not apply a Humanoid rig to the werewolf unless its skeleton is actually humanoid-compatible.

## 3. Character rig validation

For the Wanderer, Farmer and Herbalist:
- Check whether a skeleton is present.
- If it is a humanoid skeleton, set Animation Type to Humanoid and use Configure to inspect bone mapping.
- Confirm the avatar is valid before applying shared humanoid animations.
- Check root orientation and scale.
- Test idle, walk and run animations in a temporary scene.
- Check shoulders, elbows, knees, hips and feet for skinning problems.

For Nightfang Wretch:
- Inspect the skeleton first.
- If the model has a quadruped / custom creature rig, keep it Generic and author or retarget a compatible creature animation set.
- Do not force it into the Humanoid avatar type just to reuse villager animations.

## 4. Materials and texture maps

Create a material for each model:
- Base colour PNG -> Base Map / Albedo.
- Normal PNG -> Normal Map. Set the texture import type to Normal Map when Unity asks.
- Metallic PNG -> Metallic map, checking channel packing and smoothness conventions.
- Roughness PNG -> Unity smoothness is commonly the inverse of roughness. If the shader expects smoothness, invert the roughness map or use a shader/material workflow that explicitly supports roughness.

Generated maps may use packed channels. Inspect the map before deciding which channel to connect. Do not assume every channel has the same packing convention.

## 5. Mobile texture settings

- Keep the 8K Medieval Houses Collection source as backup, but create a 2K or 1K runtime copy after checking UV texel density.
- Use 2K only for close-up hero characters if visual testing justifies it.
- Use 1K–2K for ordinary buildings and 512–1K for small props where suitable.
- Enable platform texture compression and mipmaps for 3D surfaces.
- Avoid importing every source map at maximum resolution into the mobile build.
- Use LOD groups for complex buildings and characters after inspecting geometry.

## 6. Scene validation checklist

Before placing a model in the production scene:
- Confirm scale against a 1.7–1.9 metre reference character.
- Check pivot and forward direction.
- Add simple colliders; avoid using dense render meshes as complex colliders.
- Confirm doorways and interior spaces are walkable.
- Check NavMesh baking around the model.
- Check draw calls and material count.
- Test at the intended mobile resolution and quality profile.

## 7. NPC schedule starter

The repository includes `Assets/_Project/Scripts/AI/VillageNpcScheduleAgent.cs`.

To use it:
1. Add a NavMeshAgent to an NPC prefab.
2. Add VillageNpcScheduleAgent to the same GameObject.
3. Bake a NavMesh over walkable village ground.
4. Create empty GameObjects as destinations, for example `Home_Farmer`, `Market_Stall_A`, `Tavern_Entrance`, `Church_Entrance`, and `Field_Workspot`.
5. Add schedule entries and assign destinations with hour ranges and dwell times.
6. Ensure each NPC starts on the baked NavMesh.
7. Use a central village clock to call `SetVillageHour` on agents, rather than enabling a different local clock on every NPC.
8. Use `GoToTemporaryDestination` for an alarm, event or scripted reaction, then `ResumeSchedule` to return to routine.

This component is a starter for local prototype movement. It is not yet a complete NPC brain: animation, interaction, perception, crowd avoidance tuning, pooling and multiplayer authority still need implementation.
