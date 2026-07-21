using UnityEngine;
using UnityEngine.InputSystem;

namespace Script
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerCameraController : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private bool startInThirdPerson;

        [Header("Mouse look")]
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.15f;
        [SerializeField, Range(1f, 89f)] private float maximumLookAngle = 80f;

        [Header("First person")]
        [SerializeField, Min(0f)] private float headClearance = 0.15f;
        [SerializeField] private float firstPersonForwardOffset = 0.05f;

        [Header("Third person")]
        [SerializeField, Min(0.1f)] private float thirdPersonDistance = 3f;
        [SerializeField] private float thirdPersonTargetHeight = 0.35f;

        private CharacterController _characterController;
        private float _pitch;
        private bool _isThirdPerson;

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();

            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }

            if (playerCamera == null)
            {
                Debug.LogError("Player camera was not found. Assign it in the Inspector.", this);
                enabled = false;
                return;
            }

            playerCamera.transform.SetParent(transform, true);
            _isThirdPerson = startInThirdPerson;
            UpdateCameraPosition();
        }

        private void OnEnable()
        {
            LockCursor();
        }

        private void OnDisable()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            HandleCursor();

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                RotateView();
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.vKey.wasPressedThisFrame)
            {
                _isThirdPerson = !_isThirdPerson;
            }
        }

        private void LateUpdate()
        {
            UpdateCameraPosition();
        }

        private void RotateView()
        {
            var mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            var mouseDelta = mouse.delta.ReadValue() * mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - mouseDelta.y, -maximumLookAngle, maximumLookAngle);
            transform.Rotate(Vector3.up, mouseDelta.x, Space.World);
        }

        private void UpdateCameraPosition()
        {
            if (playerCamera == null)
            {
                return;
            }

            var pitchRotation = Quaternion.Euler(_pitch, 0f, 0f);
            Vector3 targetPosition;

            if (_isThirdPerson)
            {
                var target = _characterController.center + Vector3.up * thirdPersonTargetHeight;
                targetPosition = target + pitchRotation * (Vector3.back * thirdPersonDistance);
            }
            else
            {
                var eyeHeight = _characterController.center.y +
                                _characterController.height * 0.5f - headClearance;
                targetPosition = new Vector3(0f, eyeHeight, firstPersonForwardOffset);
            }

            var cameraTransform = playerCamera.transform;
            cameraTransform.localRotation = pitchRotation;
            cameraTransform.localPosition = targetPosition;
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void HandleCursor()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor();
            }
        }
    }
}
