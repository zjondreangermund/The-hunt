using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using TheHunt.AI;
using TheHunt.Player;

namespace TheHunt.Gameplay
{
    /// <summary>Local 8-player playtest loop. Prototype AI; no network replication.</summary>
    public sealed class BlackthornPlaytestDirector : MonoBehaviour
    {
        [SerializeField] private BoatExtractionMatch match;
        [SerializeField] private GameObject villagerPrefab;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Transform[] routinePoints;
        [SerializeField] private Transform boatLanding;
        [SerializeField] private int aiCount = 7;
        [SerializeField] private float interactionRange = 3.2f;
        [SerializeField] private KeyCode interactKey = KeyCode.E;
        [SerializeField] private KeyCode carryKey = KeyCode.G;
        [SerializeField] private KeyCode sabotageKey = KeyCode.X;
        [SerializeField] private KeyCode attackKey = KeyCode.K;
        [SerializeField] private KeyCode hideKey = KeyCode.H;
        private readonly List<Transform> actors = new List<Transform>();
        private readonly Dictionary<int, Transform> carriedProps = new Dictionary<int, Transform>();
        private int localIndex = -1;
        private float aiThink;
        private int aiCursor;
        public BoatExtractionMatch Match => match;
        public int LocalIndex => localIndex;
        public Transform GetLocalActor() => actors.Count > 0 ? actors[0] : null;
        public Transform GetLocalActor() => actors.Count > 0 ? actors[0] : null;

        private void Start()
        {
            if (match == null) match = FindFirstObjectByType<BoatExtractionMatch>();
            if (match == null) match = gameObject.AddComponent<BoatExtractionMatch>();
            SpawnPlaytestParticipants();
            if (!match.StartMatch()) Debug.LogError("THE HUNT playtest: could not start 8-player match.");
        }

        private void Update()
        {
            if (localIndex < 0 || match == null || match.Phase == HuntMatchPhase.Finished) return;
            if (Input.GetKeyDown(interactKey)) TryInteract();
            if (Input.GetKeyDown(carryKey)) ToggleCarry();
            if (Input.GetKeyDown(sabotageKey) && match.IsWolf(localIndex)) TrySabotage();
            if (Input.GetKeyDown(attackKey) && match.IsWolf(localIndex)) TryAttack();
            if (Input.GetKeyDown(hideKey) && match.IsWolf(localIndex)) match.HideMaterials(localIndex, 1);
            aiThink -= Time.deltaTime;
            if (aiThink <= 0f) { aiThink = 2.0f; TickNpcIntentions(); }
            UpdateCarriedProps();
        }

        private void SpawnPlaytestParticipants()
        {
            if (villagerPrefab == null) { Debug.LogError("THE HUNT playtest: assign a playable villager prefab."); return; }
            var human = Instantiate(villagerPrefab, SpawnPosition(0), Quaternion.identity);
            human.name = "PLAYTEST - You";
            actors.Add(human.transform);
            match.RegisterParticipant("You", true, human.transform);
            localIndex = 0;
            var controller = human.GetComponent<ThirdPersonPlayerController>();
            if (controller != null && Camera.main != null) controller.SetCamera(Camera.main.transform);

            for (int i = 0; i < Mathf.Clamp(aiCount, 7, 9); i++)
            {
                var npc = Instantiate(villagerPrefab, SpawnPosition(i + 1), Quaternion.identity);
                npc.name = "Blackthorn Villager " + (i + 1);
                var cc = npc.GetComponent<CharacterController>(); if (cc != null) cc.enabled = false;
                var playerController = npc.GetComponent<ThirdPersonPlayerController>(); if (playerController != null) Destroy(playerController);
                var agent = npc.GetComponent<NavMeshAgent>(); if (agent == null) agent = npc.AddComponent<NavMeshAgent>();
                agent.speed = UnityEngine.Random.Range(1.4f, 2.1f); agent.angularSpeed = 240f; agent.acceleration = 7f;
                agent.radius = 0.3f; agent.height = 1.75f; agent.stoppingDistance = 0.8f;
                var schedule = npc.GetComponent<VillageNpcScheduleAgent>();
                if (schedule == null) schedule = npc.AddComponent<VillageNpcScheduleAgent>();
                ConfigureSchedule(schedule);
                actors.Add(npc.transform);
                match.RegisterParticipant("Villager " + (i + 1), false, npc.transform);
                var brain = npc.AddComponent<BlackthornVillagerBrain>();
                brain.Configure(match, i + 1, routinePoints, boatLanding);
            }
        }

        private Vector3 SpawnPosition(int index)
        {
            if (spawnPoints != null && spawnPoints.Length > 0 && spawnPoints[index % spawnPoints.Length] != null)
                return spawnPoints[index % spawnPoints.Length].position;
            return transform.position + new Vector3((index % 4) * 2.5f - 4f, 0f, (index / 4) * 2.5f - 2f);
        }

        private void ConfigureSchedule(VillageNpcScheduleAgent agent)
        {
            // The schedule is populated by the editor playtest builder using real scene destinations.
        }

        private void TryInteract()
        {
            var nearby = Physics.OverlapSphere(transform.position, interactionRange)
                .Select(c => c.GetComponentInParent<BoatWorldInteractable>()).Where(x => x != null)
                .Distinct().OrderBy(x => Vector3.Distance(transform.position, x.transform.position)).FirstOrDefault();
            if (nearby != null && nearby.Interact(localIndex)) Debug.Log("THE HUNT: " + nearby.name + " used.");
        }
        private void ToggleCarry()
        {
            if (carriedProps.ContainsKey(localIndex))
            {
                Transform dropped = carriedProps[localIndex]; carriedProps.Remove(localIndex);
                dropped.SetParent(null, true);
                dropped.position = transform.position + transform.forward * 1.1f + Vector3.up * 0.25f;
                var collider = dropped.GetComponent<Collider>(); if (collider != null) collider.enabled = true;
                var pickup = dropped.gameObject.GetComponent<BoatWorldInteractable>();
                if (pickup == null) pickup = dropped.gameObject.AddComponent<BoatWorldInteractable>();
                pickup.Configure(match, BoatInteractionType.MaterialPickup, BoatSystem.Hull, 1);
                return;
            }
            Transform hand = FindHand(actors[localIndex]);
            if (hand == null) hand = actors[localIndex];
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Carried supply bundle"; crate.transform.SetParent(hand, false);
            crate.transform.localPosition = new Vector3(0.12f, -0.12f, 0.28f);
            crate.transform.localRotation = Quaternion.Euler(8f, 0f, 8f); crate.transform.localScale = new Vector3(.28f,.24f,.22f);
            crate.GetComponent<Collider>().enabled = false;
            crate.GetComponent<Renderer>().material.color = new Color(.38f,.24f,.12f);
            carriedProps[localIndex] = crate.transform;
            var anim = actors[localIndex].GetComponentInChildren<Animator>();
            if (anim != null && anim.isActiveAndEnabled && HasParameter(anim, "Carrying")) anim.SetBool("Carrying", true);
        }
        private void UpdateCarriedProps()
        {
            foreach (var pair in carriedProps.ToArray())
            {
                if (pair.Value == null) carriedProps.Remove(pair.Key);
            }
        }
        private void TrySabotage()
        {
            var station = FindObjectsByType<BoatWorldInteractable>(FindObjectsSortMode.None)
                .Where(x => Vector3.Distance(transform.position,x.transform.position)<=interactionRange)
                .FirstOrDefault(x=>x.name.Contains("Sabotage"));
            if (station != null) station.Interact(localIndex);
        }
        private void TryAttack()
        {
            int victim = -1; float best = interactionRange;
            for(int i=1;i<actors.Count;i++)
            {
                if(!match.IsAlive(i)||match.IsWolf(i))continue;
                float d=Vector3.Distance(transform.position,actors[i].position);
                if(d<best){best=d;victim=i;}
            }
            if(victim>=0)match.Eliminate(localIndex,victim);
        }
        private void TickNpcIntentions()
        {
            for(int i=1;i<actors.Count;i++)
            {
                if(!match.IsAlive(i)||actors[i]==null)continue;
                var brain=actors[i].GetComponent<BlackthornVillagerBrain>();
                if(brain!=null)brain.Think();
            }
        }
        private static Transform FindHand(Transform root)
        {
            foreach(var t in root.GetComponentsInChildren<Transform>(true))
                if(t.name.IndexOf("hand",StringComparison.OrdinalIgnoreCase)>=0 && t.name.IndexOf("right",StringComparison.OrdinalIgnoreCase)>=0) return t;
            return null;
        }
        private static bool HasParameter(Animator animator,string name)=>animator.parameters.Any(p=>p.name==name);
    }
}