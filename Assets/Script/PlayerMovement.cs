using UnityEngine;
using UnityEngine.InputSystem;

namespace Script
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Min(0f)] private float movementSpeed = 5f;
        [SerializeField, Min(0f)] private float sprintSpeed = 8f;

        [Header("Jump and gravity")]
        [SerializeField, Min(0f)] private float jumpHeight = 2f;
        [SerializeField, Min(0.01f)] private float gravity = 9.81f;
        [SerializeField, Min(0f)] private float groundedForce = 2f;

        [Header("Crouching")]
        [SerializeField, Min(0.1f)] private float standingHeight = 2f;
        [SerializeField, Min(0.1f)] private float crouchingHeight = 1f;
        [SerializeField, Min(0f)] private float crouchingSpeed = 2.5f;
        [SerializeField, Min(0f)] private float crouchingTransitionSpeed = 8f;
        [SerializeField] private LayerMask obstructionMask = ~0;

        private readonly Collider[] _overlapResults = new Collider[8];

        private CharacterController _controller;
        private Vector3 _standingCenter;
        private float _verticalVelocity;
        private bool _isCrouching;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _standingCenter = _controller.center;
            standingHeight = Mathf.Max(standingHeight, crouchingHeight);
            ApplyInitialControllerSize();
        }

        private void Update()
        {
            UpdateCrouching();
            Move();
        }

        private void Move()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null)
            {
                return;
            }

            var input = Vector2.zero;

            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            {
                input.x -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            {
                input.x += 1f;
            }

            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
            {
                input.y -= 1f;
            }

            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
            {
                input.y += 1f;
            }

            input = Vector2.ClampMagnitude(input, 1f);

            var velocity = transform.right * input.x + transform.forward * input.y;
            var sprintButtonHeld = keyboard.leftShiftKey.isPressed;
            var currentSpeed = GetCurrentSpeed(sprintButtonHeld);
            velocity *= currentSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -groundedForce;
            }

            if (_controller.isGrounded && !_isCrouching && keyboard.spaceKey.wasPressedThisFrame)
            {
                _verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
            }

            _verticalVelocity -= gravity * Time.deltaTime;
            velocity.y = _verticalVelocity;

            var collisionFlags = _controller.Move(velocity * Time.deltaTime);

            if ((collisionFlags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
            {
                _verticalVelocity = -groundedForce;
            }
        }

        private float GetCurrentSpeed(bool sprintButtonHeld)
        {
            if (_isCrouching)
            {
                return crouchingSpeed;
            }

            return sprintButtonHeld ? sprintSpeed : movementSpeed;
        }

        private void UpdateCrouching()
        {
            var keyboard = Keyboard.current;
            var crouchButtonHeld = keyboard != null &&
                                   (keyboard.leftCtrlKey.isPressed || keyboard.cKey.isPressed);
            _isCrouching = crouchButtonHeld || !CanStandUp();

            var targetHeight = _isCrouching ? crouchingHeight : standingHeight;
            var newHeight = Mathf.MoveTowards(
                _controller.height,
                targetHeight,
                crouchingTransitionSpeed * Time.deltaTime);

            _controller.height = newHeight;
            _controller.center = _standingCenter +
                                 Vector3.down * ((standingHeight - newHeight) * 0.5f);
        }

        private bool CanStandUp()
        {
            var scale = transform.lossyScale;
            var heightScale = Mathf.Abs(scale.y);
            var radiusScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));
            var radius = Mathf.Max(
                0.01f,
                (_controller.radius - _controller.skinWidth) * radiusScale);
            var worldHeight = Mathf.Max(standingHeight * heightScale, radius * 2f);
            var worldCenter = transform.TransformPoint(_standingCenter);
            var halfLineLength = worldHeight * 0.5f - radius;
            var bottom = worldCenter - transform.up * halfLineLength;
            var top = worldCenter + transform.up * halfLineLength;

            var overlapCount = Physics.OverlapCapsuleNonAlloc(
                bottom,
                top,
                radius,
                _overlapResults,
                obstructionMask,
                QueryTriggerInteraction.Ignore);

            for (var index = 0; index < overlapCount; index++)
            {
                var hit = _overlapResults[index];
                if (hit != null && hit != _controller && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        private void ApplyInitialControllerSize()
        {
            _controller.height = standingHeight;
            _controller.center = _standingCenter;
        }

        private void OnValidate()
        {
            standingHeight = Mathf.Max(standingHeight, crouchingHeight);
        }
    }
}
