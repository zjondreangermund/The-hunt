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
        [Header("Jump and mantle")]
        [SerializeField] private float mantleMinHeight = 0.55f;
        [SerializeField] private float mantleMaxHeight = 1.65f;
        [SerializeField] private float mantleForwardCheck = 0.72f;
        [SerializeField] private float mantleDuration = 0.82f;
        [SerializeField] private float mantleHandDrop = 0.12f;
        [SerializeField] private LayerMask mantleMask = ~0;

        private bool isMantling;
        private float mantleTimer;
        private Vector3 mantleStart;
        private Vector3 mantleEnd;
        private Vector3 mantleHandTarget;
        private int mantleId;
        private readonly Collider[] mantleClearanceHits = new Collider[24];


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
            canUseFootIk = useFootIk && characterAnimator != null && characterAnimator.isHuman &&
                           characterAnimator.avatar != null && characterAnimator.avatar.isValid &&
                           characterAnimator.avatar.isHuman;
        }

        private void Update()
        {
            if (isMantling)
            {
                UpdateMantle();
                return;
            }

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

            if (Input.GetKeyDown(KeyCode.Space) || Input.GetButtonDown("Jump"))
            {
                if (grounded && TryStartMantle(move))
                    return;

                if (grounded)
                {
                    verticalVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                    grounded = false;
                }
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
            if (characterAnimator == null || !characterAnimator.isHuman) return;

            if (isMantling)
            {
                ApplyMantleHand(AvatarIKGoal.LeftHand, -0.22f);
                ApplyMantleHand(AvatarIKGoal.RightHand, 0.22f);
                characterAnimator.SetIKPositionWeight(AvatarIKGoal.LeftFoot, 0.0f);
                characterAnimator.SetIKPositionWeight(AvatarIKGoal.RightFoot, 0.0f);
                return;
            }

            if (!canUseFootIk || !grounded) return;
            ApplyFootIk(AvatarIKGoal.LeftFoot);
            ApplyFootIk(AvatarIKGoal.RightFoot);
        }

        private void ApplyMantleHand(AvatarIKGoal hand, float sideOffset)
        {
            Vector3 target = mantleHandTarget + transform.right * sideOffset;
            characterAnimator.SetIKPositionWeight(hand, 1f);
            characterAnimator.SetIKRotationWeight(hand, 0.8f);
            characterAnimator.SetIKPosition(hand, target);
            characterAnimator.SetIKRotation(hand, Quaternion.LookRotation(-transform.forward, Vector3.up));
        }

        private bool TryStartMantle(Vector3 move)
        {
            Vector3 forward = move.sqrMagnitude > 0.01f ? move.normalized : transform.forward;
            forward.y = 0f;
            forward.Normalize();

            // Probe the wall at torso height, then probe down beyond its front face.
            Vector3 chest = transform.position + Vector3.up * Mathf.Min(1.0f, controller.height * 0.62f);
            if (!Physics.Raycast(chest, forward, out RaycastHit wallHit,
                mantleForwardCheck, mantleMask, QueryTriggerInteraction.Ignore))
                return false;

            Vector3 topProbe = wallHit.point + forward * (controller.radius + 0.28f) +
                               Vector3.up * (mantleMaxHeight + 0.35f);
            if (!Physics.Raycast(topProbe, Vector3.down, out RaycastHit topHit,
                mantleMaxHeight + 0.65f, mantleMask, QueryTriggerInteraction.Ignore))
                return false;

            float ledgeHeight = topHit.point.y - transform.position.y;
            if (ledgeHeight < mantleMinHeight || ledgeHeight > mantleMaxHeight ||
                Vector3.Dot(topHit.normal, Vector3.up) < 0.7f)
                return false;

            Vector3 landing = topHit.point + forward * (controller.radius + 0.2f);
            Vector3 capsuleBottom = landing + Vector3.up * (controller.radius + 0.04f);
            Vector3 capsuleTop = landing + Vector3.up * (controller.height - controller.radius);
            int hitCount = Physics.OverlapCapsuleNonAlloc(capsuleBottom, capsuleTop,
                controller.radius * 0.82f, mantleClearanceHits, mantleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = mantleClearanceHits[i];
                if (hit == null || hit == controller || hit.transform.IsChildOf(transform))
                    continue;
                // The ledge top can touch the very bottom of the destination capsule;
                // only reject actual obstructions above the landing surface.
                if (hit.bounds.max.y > landing.y + 0.22f)
                    return false;
            }

            isMantling = true;
            mantleTimer = 0f;
            mantleStart = transform.position;
            mantleEnd = landing;
            mantleHandTarget = new Vector3(wallHit.point.x, topHit.point.y - mantleHandDrop, wallHit.point.z);
            verticalVelocity = Vector3.zero;
            grounded = false;
            controller.stepOffset = 0f;
            controller.enabled = false;
            Debug.Log("THE HUNT: Mantle started. Ledge height: " + ledgeHeight.ToString("F2") + "m.");
            return true;
        }

        private void UpdateMantle()
        {
            mantleTimer += Time.deltaTime;
            float t = Mathf.Clamp01(mantleTimer / mantleDuration);
            // A short lift, reach, then pull over the ledge with a controlled landing.
            float arc = Mathf.Sin(t * Mathf.PI) * 0.18f;
            float eased = t * t * (3f - 2f * t);
            Vector3 position = Vector3.Lerp(mantleStart, mantleEnd, eased);
            position.y += arc;
            transform.position = position;

            if (characterAnimator != null)
            {
                characterAnimator.SetFloat(speedId, 0f);
                characterAnimator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 1f);
                characterAnimator.SetIKPositionWeight(AvatarIKGoal.RightHand, 1f);
            }

            if (t >= 1f)
            {
                isMantling = false;
                controller.enabled = true;
                controller.stepOffset = stepOffset;
                verticalVelocity.y = -2f;
                grounded = true;
            }
        }

        private void ApplyFootIk(AvatarIKGoal foot)
        {
            HumanBodyBones footBone = foot == AvatarIKGoal.LeftFoot
                ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot;
            Transform bone = characterAnimator.GetBoneTransform(footBone);
            if (bone == null)
            {
                characterAnimator.SetIKPositionWeight(foot, 0f);
                characterAnimator.SetIKRotationWeight(foot, 0f);
                return;
            }

            // Use the actual animated foot bone, not the uninitialised IK goal.
            // Only correct feet that are close to the ground; this preserves the
            // swing phase and avoids dragging a lifted foot down or twisting the knee.
            Vector3 animatedFoot = bone.position;
            Vector3 origin = animatedFoot + Vector3.up * footProbeHeight;
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                footProbeHeight + footProbeDistance, groundMask, QueryTriggerInteraction.Ignore) ||
                animatedFoot.y - hit.point.y > 0.22f)
            {
                characterAnimator.SetIKPositionWeight(foot, 0f);
                characterAnimator.SetIKRotationWeight(foot, 0f);
                return;
            }

            float verticalCorrection = Mathf.Clamp(hit.point.y + 0.035f - animatedFoot.y, -0.12f, 0.12f);
            Vector3 footPosition = animatedFoot + Vector3.up * verticalCorrection;
            Vector3 forwardOnGround = Vector3.ProjectOnPlane(bone.forward, hit.normal).normalized;
            if (forwardOnGround.sqrMagnitude < 0.001f)
                forwardOnGround = Vector3.ProjectOnPlane(transform.forward, hit.normal).normalized;
            Quaternion footRotation = Quaternion.LookRotation(forwardOnGround, hit.normal);

            characterAnimator.SetIKPositionWeight(foot, footIkWeight);
            characterAnimator.SetIKRotationWeight(foot, footIkWeight * 0.65f);
            characterAnimator.SetIKPosition(foot, footPosition);
            characterAnimator.SetIKRotation(foot, footRotation);
        }

        public void SetCamera(Transform target) => cameraTransform = target;
    }
}
