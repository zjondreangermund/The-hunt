using UnityEngine;

namespace TheHunt.Gameplay
{
    public enum BoatInteractionType { MaterialPickup, InstallMaterial, SecureSystem, SabotageRemove, SabotageDamage, Evidence, Escape }

    /// <summary>Reusable scene component for boat materials, repair points, evidence and escape zone.</summary>
    public sealed class BoatWorldInteractable : MonoBehaviour
    {
        [SerializeField] private BoatExtractionMatch match;
        [SerializeField] private BoatInteractionType interaction;
        [SerializeField] private BoatSystem boatSystem;
        [SerializeField, Min(1)] private int materialAmount = 1;
        [SerializeField] private int evidenceIndex = -1;
        [SerializeField] private bool oneUse = true;
        private bool consumed;

        public void Configure(BoatExtractionMatch state, BoatInteractionType type, BoatSystem targetSystem = BoatSystem.Hull, int amount = 1, int clueIndex = -1)
        { match = state; interaction = type; boatSystem = targetSystem; materialAmount = Mathf.Max(1, amount); evidenceIndex = clueIndex; }

        public bool Interact(int participantIndex)
        {
            if (match == null || consumed || !match.IsAlive(participantIndex)) return false;
            bool success;
            switch (interaction)
            {
                case BoatInteractionType.MaterialPickup:
                    success = match.CollectMaterial(participantIndex, materialAmount);
                    break;
                case BoatInteractionType.InstallMaterial:
                    success = match.InstallMaterial(participantIndex, boatSystem);
                    break;
                case BoatInteractionType.SecureSystem:
                    success = match.SecureSystem(participantIndex, boatSystem);
                    break;
                case BoatInteractionType.SabotageRemove:
                    success = match.Sabotage(participantIndex, boatSystem, true);
                    break;
                case BoatInteractionType.SabotageDamage:
                    success = match.Sabotage(participantIndex, boatSystem, false);
                    break;
                case BoatInteractionType.Evidence:
                    success = match.DiscoverEvidence(participantIndex, evidenceIndex);
                    break;
                case BoatInteractionType.Escape:
                    success = match.Escape(participantIndex);
                    break;
                default:
                    success = false;
                    break;
            }
            if (success && oneUse && interaction == BoatInteractionType.MaterialPickup) consumed = true;
            return success;
        }
    }
}