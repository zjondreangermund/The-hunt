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


## 8. One-click Blackthorn Meshy finishing pass

After the eight ZIPs have been extracted and Unity has imported their FBX files, use:

`THE HUNT > 6 - Finish Meshy Models (Auto)`

The finishing pass:
- Scans the imported model folders for Nightfang, Wandering Herbalist, Medieval Peasant Man, Bram Tavern Keeper, Eldor Village House, Medieval Houses Collection and Medieval Stone Well.
- Finds colour and normal textures by filename, assigns them to imported materials, and changes normal texture import type to Normal Map.
- Removes only the earlier generated Meshy placement instances under the generated Meshy Models parent, then stages the source models again.
- Places the well in the square, the two house assets at the residential plots, human visuals under the existing NPC agent objects, and Nightfang at the forest approach.
- Fits characters and environment pieces using renderer bounds, rather than arbitrary scale guesses.
- Hides the blockout residential plots and temporary well only where matching Meshy replacements were found.
- Saves the local BlackthornVillage scene.

The original ZIP archives and imported source files are not deleted. The finishing pass only replaces generated scene instances and does not delete source assets.

## 9. Animation status

The Meshy Nightfang FBX inspected during the first local test reported no animation data. The model can be positioned and used as a visual, but it will not have a real walk/idle cycle until a compatible creature rig and animations are supplied or authored. Apply the same check to each villager FBX. The schedule agent can move the NPC root on the NavMesh, but an unrigged/static model will slide rather than perform a skeletal walk cycle. Do not set Humanoid on Nightfang unless a compatible skeleton is present.


## 10. Build the continuous Blackthorn world

The original greybox is only a layout guide. To replace the flat floor and the single clustered house placement with a connected world, run:

`THE HUNT > 7 - Build Continuous Blackthorn World`

This pass creates:
- A continuous 220 m × 220 m sculpted Terrain with a flatter settlement centre and gently rolling outer ground.
- A paved central square and connected winding roads extending into the residential, forest and mill areas.
- A river corridor along the eastern edge.
- Ten distributed first-pass house placements using the individual Eldor Village House asset, arranged around the connected road network rather than stacked together.
- Updated NPC destination points and a new NavMesh bake over the landscape and roads.
- Removal of the generated Medieval Houses Collection scene instance, because that export behaves as a combined cluster and is not suitable as one individual building. The imported source FBX remains in the Project.

The original greybox floor and district blockout renderers/colliders are disabled, not deleted. The generated world is placed under `BLACKTHORN_VILLAGE/07 - Continuous World`; roads and square are under `10 - Connected Road Network`.

This is the first world-layout pass, not final art polish. The repeated Eldor house is a temporary kit until each house in the collection can be confirmed as a separate mesh/object. Terrain textures, vegetation, fences, detailed road shoulders, building interiors, doors, lighting and final collision optimisation remain later environment-art tasks.


### Terrain module warning fix

The Unity 6.3 project manifest now includes `com.unity.modules.terrain` (1.0.0), which the NavMesh builder needs to read Terrain colliders. The world builder also persists its generated TerrainData asset at `Assets/_Project/Generated/BlackthornTerrainData.asset` and samples terrain height for the road and square surfaces so they follow the landscape instead of being buried or floating.

After pulling the update, let Unity finish resolving packages, then run `THE HUNT > 7 - Build Continuous Blackthorn World` again. Confirm the Terrain module warning is gone and inspect the rebuilt world. The generated scene still needs local Unity validation.
