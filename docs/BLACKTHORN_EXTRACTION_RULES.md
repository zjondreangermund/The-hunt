# Blackthorn Extraction — first gameplay rules

## Match setup
- 8–10 participants; exactly two secret werewolves.
- The two wolf identities are assigned at match start: Stalker and Saboteur.
- Remaining roles are distributed from the available villager roles: Blacksmith, Scout, Herbalist, Watchman and Investigator. Any remaining participants are ordinary villagers.
- Match clock: 18 minutes. The match rules component is the single-scene prototype authority; multiplayer must call it on the host/server only.

## Villager objective
Repair the escape wagon at the eastern gate by completing five distinct parts:
1. Wheel — blacksmith yard.
2. Axle — workshop; timber and metal.
3. Harness — stable.
4. Lantern oil — village stores.
5. Route key — church/watchtower.

When all five parts are repaired, extraction becomes available. Living villagers escape by reaching the wagon and using the extraction interaction. The villager side wins when all surviving villagers have escaped. Alternatively, villagers win if both wolves are identified and eliminated through votes.

## Wolf play
- Stalker: hunts isolated villagers. A kill is an explicit wolf action against a living non-wolf; no weapon/shooter system is implied.
- Saboteur: can remove a completed wagon repair, forcing villagers to redo that part.
- Wolves win when living wolves equal or outnumber living villagers, or when the 18-minute clock expires.

## Meetings and ghosts
- A living participant can report an eliminated participant's body to call an emergency meeting.
- Living participants vote once; -1 is abstain. A unique highest vote eliminates that participant; a tie eliminates nobody.
- Eliminated participants remain in the match roster but cannot vote or use living-player actions. Ghost presentation, movement and voice/chat restrictions are a later presentation/network layer and are not implemented by this rules component.

## Unity prototype wiring
- Add HuntMatchRules to a scene manager GameObject.
- Register 8–10 participants before calling StartMatch(). Keep returned participant indices as stable IDs for interactions.
- Add WagonRepairStation to each of five station objects, assign the same match controller and a unique WagonPart, then connect the player's interaction system to Interact(participantIndex).
- Connect the Saboteur interaction to Sabotage(participantIndex).
- Connect body discovery to CallMeeting(callerIndex, eliminatedParticipantIndex), meeting UI to CastVote(voterIndex, targetIndex), and wagon exit to Escape(participantIndex).
- Subscribe UI/audio to the UnityEvents on the match controller.
- Blacksmith repairs take 65% of the normal station duration. Other roles use the normal duration.

## Scope and honest limitations
This is a first playable rules layer, not a complete online game. It does not yet implement player networking, proximity voice, player interaction prompts, wolf-only UI, NPC AI brains, evidence/investigation abilities, Scout tracking, Herbalist treatment, Watchman protection, animations, or ghost controls. A multiplayer host/server must own and validate every state-changing call; never trust client-submitted role or participant indices. The five station locations and wagon visuals still need to be placed and wired in the Unity scene.