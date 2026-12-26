using UnityEngine;
using UnityEngine.AI;

namespace TheHunt.AI
{
    /// <summary>
    /// Bridges NavMeshAgent motion into a character Animator. Animator Controllers
    /// can consume Speed, MoveSpeed and IsMoving parameters for idle/walk blend trees.
    /// This does not manufacture a skeleton or animation clips for static meshes.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class VillageNpcAnimationDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Min(0.01f)] private float speedDampTime = 0.16f;
        [SerializeField, Min(0f)] private float movingThreshold = 0.12f;
        [SerializeField] private bool rotateTowardsVelocity = true;
        [SerializeField, Min(0f)] private float turnSpeed = 540f;

        private NavMeshAgent agent;
        private int speedId;
        private int moveSpeedId;
        private int movingId;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            speedId = Animator.StringToHash("Speed");
            moveSpeedId = Animator.StringToHash("MoveSpeed");
            movingId = Animator.StringToHash("IsMoving");
            if (agent != null) agent.updateRotation = !rotateTowardsVelocity;
        }

        private void Update()
        {
            if (agent == null || !agent.enabled) return;

            Vector3 velocity = agent.isOnNavMesh ? agent.velocity : Vector3.zero;
            velocity.y = 0f;
            float speed = velocity.magnitude;

            if (rotateTowardsVelocity && speed > movingThreshold)
            {
                Quaternion target = Quaternion.LookRotation(velocity.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }

            if (animator == null || !animator.isActiveAndEnabled) return;
            float normalizedSpeed = agent.speed > 0.01f ? Mathf.Clamp01(speed / agent.speed) : 0f;
            animator.SetFloat(speedId, normalizedSpeed, speedDampTime, Time.deltaTime);
            animator.SetFloat(moveSpeedId, speed, speedDampTime, Time.deltaTime);
            animator.SetBool(movingId, speed > movingThreshold);
        }

        public void SetAnimator(Animator value)
        {
            animator = value;
        }
    }
}