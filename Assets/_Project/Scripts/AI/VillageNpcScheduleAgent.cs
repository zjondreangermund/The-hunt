using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheHunt.AI
{
    /// <summary>
    /// Reusable schedule-driven navigation for ambient Blackthorn villagers.
    /// Requires a baked NavMesh and a NavMeshAgent on the same GameObject.
    /// This prototype is intended for local NPCs; network authority/replication belongs
    /// in the future match/session layer.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class VillageNpcScheduleAgent : MonoBehaviour
    {
        [Serializable]
        public sealed class ScheduleEntry
        {
            [Range(0f, 24f)] public float startHour;
            [Range(0f, 24f)] public float endHour = 24f;
            public Transform destination;
            [Min(0f)] public float dwellSeconds = 3f;
            [Min(0f)] public float weight = 1f;
        }

        [Header("Village clock")]
        [Range(0f, 24f)] [SerializeField] private float currentHour = 8f;
        [SerializeField] private bool advanceClockLocally;
        [SerializeField] private float gameHoursPerRealSecond = 0.01f;
        [SerializeField] private float scheduleCheckSeconds = 3f;

        [Header("Movement")]
        [SerializeField] private List<ScheduleEntry> schedule = new List<ScheduleEntry>();
        [SerializeField] private float arrivalDistance = 0.9f;
        [SerializeField] private float destinationJitter = 1.0f;
        [SerializeField] private float repathInterval = 5f;

        private NavMeshAgent agent;
        private Transform activeDestination;
        private float scheduleTimer;
        private float repathTimer;
        private float dwellTimer;
        private bool dwelling;

        public float CurrentHour => currentHour;
        public Transform ActiveDestination => activeDestination;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.stoppingDistance = Mathf.Max(agent.stoppingDistance, arrivalDistance);
        }

        private void Start()
        {
            ChooseScheduledDestination();
        }

        private void Update()
        {
            if (advanceClockLocally)
                currentHour = Mathf.Repeat(currentHour + Time.deltaTime * gameHoursPerRealSecond, 24f);

            scheduleTimer -= Time.deltaTime;
            repathTimer -= Time.deltaTime;

            if (scheduleTimer <= 0f)
            {
                scheduleTimer = Mathf.Max(0.25f, scheduleCheckSeconds);
                ChooseScheduledDestination();
            }

            if (dwelling)
            {
                dwellTimer -= Time.deltaTime;
                if (dwellTimer <= 0f)
                {
                    dwelling = false;
                    ChooseScheduledDestination();
                }
                return;
            }

            if (activeDestination == null || !agent.isOnNavMesh || agent.pathPending)
                return;

            if (agent.hasPath && agent.remainingDistance <= Mathf.Max(arrivalDistance, agent.stoppingDistance))
            {
                dwelling = true;
                dwellTimer = GetDwellTime(activeDestination);
                agent.ResetPath();
                return;
            }

            if (repathTimer <= 0f && (!agent.hasPath || agent.pathStatus == NavMeshPathStatus.PathInvalid))
                MoveTo(activeDestination);
        }

        /// <summary>Temporarily sends this NPC to an event location.</summary>
        public void GoToTemporaryDestination(Transform destination, float dwellSeconds = 2f)
        {
            if (destination == null) return;
            activeDestination = destination;
            dwelling = false;
            dwellTimer = Mathf.Max(0f, dwellSeconds);
            MoveTo(destination);
        }

        /// <summary>Returns control to the normal time-of-day schedule.</summary>
        public void ResumeSchedule()
        {
            dwelling = false;
            ChooseScheduledDestination();
        }

        /// <summary>Allows a central village clock to set the shared game time.</summary>
        public void SetVillageHour(float hour)
        {
            currentHour = Mathf.Repeat(hour, 24f);
            ChooseScheduledDestination();
        }

        private void ChooseScheduledDestination()
        {
            if (schedule == null || schedule.Count == 0) return;

            float totalWeight = 0f;
            List<ScheduleEntry> candidates = new List<ScheduleEntry>();

            foreach (ScheduleEntry entry in schedule)
            {
                if (entry == null || entry.destination == null || entry.weight <= 0f)
                    continue;

                if (IsWithinHours(currentHour, entry.startHour, entry.endHour))
                {
                    candidates.Add(entry);
                    totalWeight += entry.weight;
                }
            }

            if (candidates.Count == 0) return;

            float roll = UnityEngine.Random.Range(0f, totalWeight);
            ScheduleEntry selected = candidates[candidates.Count - 1];

            foreach (ScheduleEntry entry in candidates)
            {
                roll -= entry.weight;
                if (roll <= 0f)
                {
                    selected = entry;
                    break;
                }
            }

            if (activeDestination == selected.destination &&
                (agent.pathPending || agent.hasPath || dwelling))
                return;

            activeDestination = selected.destination;
            dwelling = false;
            MoveTo(activeDestination);
        }

        private void MoveTo(Transform destination)
        {
            if (destination == null || !agent.isOnNavMesh) return;

            Vector3 target = destination.position;
            if (destinationJitter > 0f)
            {
                Vector2 offset = UnityEngine.Random.insideUnitCircle * destinationJitter;
                target += new Vector3(offset.x, 0f, offset.y);
            }

            if (NavMesh.SamplePosition(target, out NavMeshHit hit,
                Mathf.Max(1f, destinationJitter + 2f), agent.areaMask))
            {
                agent.SetDestination(hit.position);
                repathTimer = Mathf.Max(0.5f, repathInterval);
            }
        }

        private float GetDwellTime(Transform destination)
        {
            foreach (ScheduleEntry entry in schedule)
            {
                if (entry != null && entry.destination == destination)
                    return Mathf.Max(0f, entry.dwellSeconds);
            }
            return 2f;
        }

        private static bool IsWithinHours(float hour, float start, float end)
        {
            if (Mathf.Approximately(start, end)) return true;
            if (start < end) return hour >= start && hour < end;
            return hour >= start || hour < end; // schedule crosses midnight
        }

        private void OnDrawGizmosSelected()
        {
            if (schedule == null) return;
            Gizmos.color = new Color(0.2f, 0.85f, 0.55f, 0.8f);
            foreach (ScheduleEntry entry in schedule)
            {
                if (entry != null && entry.destination != null)
                    Gizmos.DrawWireSphere(entry.destination.position, 0.35f);
            }
        }
    }
}