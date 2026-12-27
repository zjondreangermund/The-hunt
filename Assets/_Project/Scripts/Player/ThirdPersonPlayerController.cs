using UnityEngine;

namespace TheHunt.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonPlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Animator characterAnimator;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 2.4f;
        [SerializeField] private float runSpeed = 5.2f;
        [SerializeField] private float rotationSpeed = 12f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float jumpHeight = 1.15f;

        [Header("Grounding and steps")]
        [SerializeField, Range(0.05f, 0.5f)] private float stepOffset = 0.3f;
        [SerializeField, Range(30f, 60f)] private float slopeLimit = 48f;
        [SerializeField, Range(0.01f, 0.12f)] private float skinWidth = 0.045f;
        [SerializeField] private LayerMask groundMask = ~0;
        [SerializeField, Range(0.05f, 0.3f)] private float footProbeHeight = 0.18f;
        [SerializeField, Range(0.05f, 0.3f)] private float footProbeDistance = 0.35f;
        [SerializeField, Range(0f, 1f)] private float footIkWeight = 0.85f;
        [SerializeField] private bool useFootIk = true;

        private CharacterController controller;
        private Vector3 verticalVelocity;
        private int speedId;
        private bool grounded;
        private bool canUseFootIk;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.stepOffset = stepOffset;
            controller.slopeLimit = slopeLimit;
            controller.skinWidth = skinWidth;
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
            if (characterAnimator == null) characterAnimator = GetComponentInChildren<Animator>(true);
            speedId = Animator.StringToHash("Speed");
            canUseFootIk = useFootIk && characterAnimator != null && characterAnimator.isHuman;
        }

        private void Update()
        {
            if (cameraTransform == null) return;

            Vector2 input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            input = Vector2.ClampMagnitude(input, 1f);

            Vector3 forward = Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized;
            Vector3 move = forward * input.y + right * input.x;

            bool running = Input.GetKey(KeyCode.LeftShift);
            float speed = running ? runSpeed : walkSpeed;

            // Keep the capsule upright; only yaw the character. Never tilt the whole rig on slopes.
            if (move.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(move, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                    rotationSpeed * Time.deltaTime);
            }

            grounded = controller.isGrounded || IsGroundNear();
            if (grounded && verticalVelocity.y < 0f)
                verticalVelocity.y = -2f;

            if (grounded && Input.GetButtonDown("Jump"))
            {
                verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                grounded = false;
            }

            verticalVelocity.y += gravity * Time.deltaTime;
            Vector3 velocity = move * speed + verticalVelocity;
            CollisionFlags flags = controller.Move(velocity * Time.deltaTime);
            if ((flags & CollisionFlags.Below) != 0)
            {
                grounded = true;
                if (verticalVelocity.y < 0f) verticalVelocity.y = -2f;
            }

            if (characterAnimator != null && characterAnimator.isActiveAndEnabled)
                characterAnimator.SetFloat(speedId, move.magnitude * (running ? 1f : 0.5f), 0.12f, Time.deltaTime);
        }

        private bool IsGroundNear()
        {
            Vector3 origin = transform.position + Vector3.up * (controller.radius + 0.12f);
            return Physics.SphereCast(origin, controller.radius * 0.8f, Vector3.down,
                out _, controller.height * 0.5f + 0.22f, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void OnAnimatorIK(int layerIndex)
        {
            if (!canUseFootIk || characterAnimator == null || !grounded) return;
            ApplyFootIk(AvatarIKGoal.LeftFoot);
            ApplyFootIk(AvatarIKGoal.RightFoot);
        }

        private void ApplyFootIk(AvatarIKGoal foot)
        {
            Vector3 animatedFoot = characterAnimator.GetIKPosition(foot);
            Vector3 origin = animatedFoot + Vector3.up * footProbeHeight;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                footProbeHeight + footProbeDistance, groundMask, QueryTriggerInteraction.Ignore))
            {
                characterAnimator.SetIKPositionWeight(foot, 0f);
                characterAnimator.SetIKRotationWeight(foot, 0f);
                return;
            }

            Vector3 footPosition = hit.point + Vector3.up * 0.035f;
            Quaternion footRotation = Quaternion.FromToRotation(Vector3.up, hit.normal) *
                                      characterAnimator.GetIKRotation(foot);
            characterAnimator.SetIKPositionWeight(foot, footIkWeight);
            characterAnimator.SetIKRotationWeight(foot, footIkWeight);
            characterAnimator.SetIKPosition(foot, footPosition);
            characterAnimator.SetIKRotation(foot, footRotation);
        }

        public void SetCamera(Transform target) => cameraTransform = target;
    }
}
