using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using TheHunt.Gameplay;

namespace TheHunt.AI
{
    /// <summary>Lightweight local prototype brain. Roles remain hidden from other participants.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class BlackthornVillagerBrain : MonoBehaviour
    {
        private BoatExtractionMatch match;
        private int index;
        private Transform[] routines;
        private Transform boat;
        private NavMeshAgent agent;
        private Animator animator;
        private int speedId;
        private float nextAction;
        private bool carrying;
        private void Awake(){agent=GetComponent<NavMeshAgent>();animator=GetComponentInChildren<Animator>(true);speedId=Animator.StringToHash("Speed");}
        public void Configure(BoatExtractionMatch state,int participantIndex,Transform[] destinations,Transform boatLanding)
        {match=state;index=participantIndex;routines=destinations;boat=boatLanding;nextAction=UnityEngine.Random.Range(.5f,3f);}
        private void Update(){if(animator!=null&&agent!=null&&animator.isActiveAndEnabled)animator.SetFloat(speedId,agent.velocity.magnitude/2.1f,0.15f,Time.deltaTime);}
        public void Think()
        {
            if(match==null||!match.IsAlive(index)||routines==null||routines.Length==0)return;
            if(match.IsWolf(index))
            {
                // Wolves blend into village routines. They only sabotage when near the boat,
                // otherwise they travel between ordinary social destinations.
                var damaged=match.Systems.FirstOrDefault(s=>s.installedMaterials>0);
                if(damaged!=null && boat!=null && UnityEngine.Random.value<.38f)
                {
                    var sabotage=FindObjectsByType<BoatWorldInteractable>(FindObjectsSortMode.None).Where(x=>x.name.StartsWith("Sabotage")).OrderBy(x=>Vector3.Distance(transform.position,x.transform.position)).FirstOrDefault();
                    if(sabotage!=null)
                    {
                        Move(sabotage.transform.position);
                        if(Vector3.Distance(transform.position,sabotage.transform.position)<2.8f) sabotage.Interact(index);
                    }
                    else Move(boat.position);
                }
                else
                {
                    if(match.GetMaterialCount(index)>0 && UnityEngine.Random.value<.2f) match.HideMaterials(index,1);
                    Wander();
                }
                return;
            }
            if(match.GetMaterialCount(index)<2 && UnityEngine.Random.value<.62f)
            {
                var pickup=FindObjectsByType<BoatWorldInteractable>(FindObjectsSortMode.None)
                    .Where(x=>x.name.Contains("Supply")||x.name.Contains("Material"))
                    .OrderBy(x=>Vector3.Distance(transform.position,x.transform.position)).FirstOrDefault();
                if(pickup!=null){Move(pickup.transform.position);if(Vector3.Distance(transform.position,pickup.transform.position)<2.1f)pickup.Interact(index);}
            }
            else if(boat!=null && UnityEngine.Random.value<.65f)
            {
                Move(boat.position);
                if(Vector3.Distance(transform.position,boat.position)<3.5f)
                {
                    var install=FindObjectsByType<BoatWorldInteractable>(FindObjectsSortMode.None).Where(x=>x.name.StartsWith("Repair Install")).OrderBy(x=>Vector3.Distance(transform.position,x.transform.position)).FirstOrDefault();
                    if(install!=null && Vector3.Distance(transform.position,install.transform.position)<3f) install.Interact(index);
                    else
                    {
                        var secure=FindObjectsByType<BoatWorldInteractable>(FindObjectsSortMode.None).Where(x=>x.name.StartsWith("Repair Secure")).OrderBy(x=>Vector3.Distance(transform.position,x.transform.position)).FirstOrDefault();
                        if(secure!=null && Vector3.Distance(transform.position,secure.transform.position)<3f) secure.Interact(index);
                    }
                }
            }
            else Wander();
        }
        private void Wander()
        {
            var target=routines[UnityEngine.Random.Range(0,routines.Length)];
            if(target!=null)Move(target.position);
        }
        private void Move(Vector3 target)
        {
            if(agent!=null&&agent.enabled&&agent.isOnNavMesh)agent.SetDestination(target);
        }
    }
}