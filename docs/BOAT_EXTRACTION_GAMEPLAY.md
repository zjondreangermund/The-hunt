# Blackthorn Extraction — Boat Gameplay

## Direction
The escape objective is a riverboat at the Blackthorn landing. Eight to ten participants, exactly two secret wolves, 18-minute round. This is the new gameplay direction; legacy wagon scripts remain until scene migration is complete.

## Boat systems and materials
- Hull: 3 material units.
- Propulsion: 2 material units.
- Steering: 2 material units.
- Supplies: 2 material units.
- Launch rig: 2 material units.
Each system must be installed and then secured. Wolves may remove one installed unit or damage integrity. A damaged system must be restored and secured again.

## Rules implementation
BoatExtractionMatch stores match phases, roles, inventory, boat repair state, sabotage, evidence discovery, meetings, voting, escape and win conditions. State-changing methods are designed to be called by the host/server only when multiplayer networking is integrated. Werewolves can collect materials as cover, sabotage installed parts and hide carried materials.

BoatWorldInteractable is the reusable scene component for material pickups, installing and securing systems, wolf sabotage, evidence inspection and the escape zone. Assign its match reference and interaction type in the Inspector. World pickup meshes, carry animations, contextual interaction prompts, networking replication, cooldowns and visible boat damage still need scene integration.

## Immersive journal and watch
Attach FieldJournalUI and UIDocument to a HUD object. Assign the BoatExtractionMatch reference and local participant index. Assign a PanelSettings asset to UIDocument. J opens the worn field journal, TAB opens the pocket-map page, ESC closes it. The book includes objectives, a landmark map, public clues and role/survival notes.

The map is a static field sketch and deliberately does not reveal live player positions. A physical wristwatch mesh, wrist animation and close-up transition are a later presentation pass; this delivers the functional watch/journal UI foundation.

## Unity setup
1. Add BoatExtractionMatch to the match manager.
2. Register 8–10 participants, then call StartMatch.
3. Add UIDocument and FieldJournalUI to the HUD; assign match and local participant index.
4. Connect world pickup, repair, sabotage, evidence and escape interactables to the corresponding match methods.
5. Only the host/server should invoke state-changing methods once networking is enabled.

## Validation
Committed source only. Unity compile, scene wiring, multiplayer replication, animation and in-game visual testing have not been performed in this environment.
