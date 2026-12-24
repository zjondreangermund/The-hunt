using System.Collections;
using UnityEngine;

namespace TheHunt.Gameplay
{
    /// <summary>Place one station at each wagon component location and assign its required part.</summary>
    public sealed class WagonRepairStation : MonoBehaviour
    {
        [SerializeField] private HuntMatchRules match;
        [SerializeField] private WagonPart requiredPart;
        [SerializeField, Min(1f)] private float repairSeconds = 7f;
        [SerializeField] private bool saboteurCanDamage = true;
        private bool busy;

        public void Interact(int participantIndex)
        {
            if (busy || match == null || match.Phase != HuntMatchPhase.Active) return;
            StartCoroutine(RepairRoutine(participantIndex));
        }

        public bool Sabotage(int participantIndex)
        {
            return saboteurCanDamage && match != null &&
                match.SabotagePart(participantIndex, requiredPart);
        }

        private IEnumerator RepairRoutine(int participantIndex)
        {
            busy = true;
            float duration = repairSeconds;
            if (participantIndex >= 0 && participantIndex < match.Participants.Count &&
                match.Participants[participantIndex].role == HuntRole.Blacksmith)
                duration *= 0.65f;
            yield return new WaitForSeconds(duration);
            if (match != null) match.RepairPart(participantIndex, requiredPart);
            busy = false;
        }
    }
}