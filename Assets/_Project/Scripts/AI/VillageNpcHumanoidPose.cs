using System;
using UnityEngine;
using UnityEngine.AI;

namespace TheHunt.AI
{
    /// <summary>
    /// Gives static Humanoid NPC models a relaxed natural standing pose and subtle
    /// arm movement while their NavMeshAgent moves. Requires a valid Humanoid Avatar.
    /// It does not fake animation on unrigged meshes.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VillageNpcHumanoidPose : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Range(0f, 1f)] [SerializeField] private float armRelax = 0.72f;
        [Range(0f, 0.15f)] [SerializeField] private float idleSway = 0.025f;
        [Range(0f, 0.35f)] [SerializeField] private float walkSwing = 0.12f;

        private HumanPoseHandler poseHandler;
        private HumanPose pose;
        private NavMeshAgent agent;
        private int leftArmDown, rightArmDown, leftArmFront, rightArmFront;
        private int leftShoulderDown, rightShoulderDown;
        private bool ready;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            {
                Debug.LogWarning("[THE HUNT] " + name + " has no valid Humanoid Avatar. The source model needs a humanoid rig before it can be posed.", this);
                enabled = false;
                return;
            }

            agent = GetComponentInParent<NavMeshAgent>();
            leftArmDown = FindMuscle("Left Arm Down-Up");
            rightArmDown = FindMuscle("Right Arm Down-Up");
            leftArmFront = FindMuscle("Left Arm Front-Back");
            rightArmFront = FindMuscle("Right Arm Front-Back");
            leftShoulderDown = FindMuscle("Left Shoulder Down-Up");
            rightShoulderDown = FindMuscle("Right Shoulder Down-Up");
            poseHandler = new HumanPoseHandler(animator.avatar, animator.transform);
            poseHandler.GetHumanPose(ref pose);
            ready = true;
        }

        private void LateUpdate()
        {
            if (!ready) return;
            float speed = agent != null && agent.enabled && agent.isOnNavMesh ? agent.velocity.magnitude : 0f;
            float movement = speed > 0.12f ? Mathf.Sin(Time.time * 5.5f) * walkSwing : Mathf.Sin(Time.time * 1.2f) * idleSway;
            SetMuscle(leftArmDown, -armRelax);
            SetMuscle(rightArmDown, -armRelax);
            SetMuscle(leftShoulderDown, -0.18f);
            SetMuscle(rightShoulderDown, -0.18f);
            SetMuscle(leftArmFront, movement);
            SetMuscle(rightArmFront, -movement);
            poseHandler.SetHumanPose(ref pose);
        }

        private void OnDestroy()
        {
            if (poseHandler != null) poseHandler.Dispose();
        }

        private static int FindMuscle(string muscleName)
        {
            string[] names = HumanTrait.MuscleName;
            for (int i = 0; i < names.Length; i++)
                if (string.Equals(names[i], muscleName, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private void SetMuscle(int index, float value)
        {
            if (index >= 0 && index < pose.muscles.Length)
                pose.muscles[index] = Mathf.Clamp(value, -1f, 1f);
        }
    }
}