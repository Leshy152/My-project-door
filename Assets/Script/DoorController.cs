using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Script
{
    [DisallowMultipleComponent]
    public sealed class DoorController : MonoBehaviour
    {
        [Header("Animation")]
        [SerializeField] private Animator doorAnimator;
        [SerializeField] private string openStateName = "Base Layer.DoorOpen";
        [SerializeField] private string closeStateName = "Base Layer.DoorClose";
        [SerializeField] private bool startsOpen;

        [Header("Interaction")]
        [SerializeField] private Transform player;
        [SerializeField, Min(0.1f)] private float interactionDistance = 1.5f;
        [SerializeField] private Key interactionKey = Key.E;
        [SerializeField] private LayerMask lineOfSightMask = ~0;

        [Header("Hint")]
        [SerializeField] private GameObject interactionPromptRoot;
        [SerializeField] private TMP_Text interactionPrompt;
        [SerializeField] private string promptFormat = "{0}";
        [SerializeField] private TMP_Text actionPrompt;
        [SerializeField] private string openDoorText = "Открыть дверь";
        [SerializeField] private string closeDoorText = "Закрыть дверь";

        [Header("Debug")]
        [SerializeField] private bool showInteractionGizmo = true;

        private int _openStateHash;
        private int _closeStateHash;
        private bool _isOpen;
        private bool _isAnimating;
        private CharacterController _playerController;
        private Camera _playerCamera;
        private Renderer _doorRenderer;

        private void Awake()
        {
            if (doorAnimator == null || doorAnimator.runtimeAnimatorController == null)
            {
                doorAnimator = FindConfiguredAnimator();
            }

            FindPlayer();
            _openStateHash = Animator.StringToHash(openStateName);
            _closeStateHash = Animator.StringToHash(closeStateName);
            _isOpen = startsOpen;
            HideInteractionPrompt();
            _playerController = player != null ? player.GetComponent<CharacterController>() : null;
            _playerCamera = Camera.main;

            if (doorAnimator == null)
            {
                Debug.LogError(
                    "No door Animator with an assigned Animator Controller was found.",
                    this);
                enabled = false;
                return;
            }

            _doorRenderer = doorAnimator.GetComponentInChildren<Renderer>();
            RefreshPromptText();

            if (!doorAnimator.HasState(0, _openStateHash))
            {
                Debug.LogError(
                    $"Animator state '{openStateName}' was not found on layer 0.",
                    this);
            }

            if (!doorAnimator.HasState(0, _closeStateHash))
            {
                Debug.LogError(
                    $"Animator state '{closeStateName}' was not found on layer 0.",
                    this);
            }
        }

        private Animator FindConfiguredAnimator()
        {
            var childAnimators = GetComponentsInChildren<Animator>(true);
            foreach (var animator in childAnimators)
            {
                if (animator.runtimeAnimatorController != null)
                {
                    return animator;
                }
            }

            var parentAnimators = GetComponentsInParent<Animator>(true);
            foreach (var animator in parentAnimators)
            {
                if (animator.runtimeAnimatorController != null)
                {
                    return animator;
                }
            }

            return null;
        }

        private void Start()
        {
            var initialStateHash = _isOpen ? _openStateHash : _closeStateHash;
            doorAnimator.Play(initialStateHash, 0, 1f);
            doorAnimator.Update(0f);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || player == null)
            {
                HideInteractionPrompt();
                return;
            }

            var canInteract = IsPlayerInRange() && HasLineOfSight();
            UpdateInteractionPrompt(canInteract && !_isAnimating);

            if (!keyboard[interactionKey].wasPressedThisFrame)
            {
                return;
            }

            if (_isAnimating)
            {
                return;
            }

            if (!canInteract)
            {
                return;
            }

            _isOpen = !_isOpen;
            RefreshPromptText();
            var targetStateHash = _isOpen ? _openStateHash : _closeStateHash;
            StartCoroutine(PlayAnimation(targetStateHash));
        }

        private IEnumerator PlayAnimation(int stateHash)
        {
            _isAnimating = true;
            HideInteractionPrompt();
            doorAnimator.Play(stateHash, 0, 0f);

            yield return null;

            var stateInfo = doorAnimator.GetCurrentAnimatorStateInfo(0);
            while (stateInfo.fullPathHash != stateHash)
            {
                yield return null;
                stateInfo = doorAnimator.GetCurrentAnimatorStateInfo(0);
            }

            while (stateInfo.normalizedTime < 1f || doorAnimator.IsInTransition(0))
            {
                yield return null;
                stateInfo = doorAnimator.GetCurrentAnimatorStateInfo(0);
            }

            _isAnimating = false;
        }

        private bool IsPlayerInRange()
        {
            var interactionCenter = GetInteractionCenter();
            var nearestPlayerPoint = _playerController != null
                ? _playerController.ClosestPoint(interactionCenter)
                : player.position;
            var sqrDistance = (nearestPlayerPoint - interactionCenter).sqrMagnitude;
            return sqrDistance <= interactionDistance * interactionDistance;
        }

        private Vector3 GetInteractionCenter()
        {
            var doorRenderer = GetDoorRenderer();

            return doorRenderer != null
                ? doorRenderer.bounds.center
                : transform.position;
        }

        private Renderer GetDoorRenderer()
        {
            if (_doorRenderer != null)
            {
                return _doorRenderer;
            }

            var doorRoot = doorAnimator != null ? doorAnimator.transform : transform;
            _doorRenderer = doorRoot.GetComponentInChildren<Renderer>();
            return _doorRenderer;
        }

        private bool HasLineOfSight()
        {
            var rayOrigin = _playerController != null
                ? _playerController.bounds.center + player.up * (_playerController.bounds.extents.y * 0.5f)
                : player.position + player.up * 0.75f;

            var rayDirection = _playerCamera != null
                ? _playerCamera.transform.forward
                : player.forward;
            var rayDistance = Vector3.Distance(rayOrigin, GetInteractionCenter()) + 1f;

            if (!Physics.Raycast(
                    rayOrigin,
                    rayDirection,
                    out var hit,
                    rayDistance,
                    lineOfSightMask,
                    QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            var doorTransform = doorAnimator.transform;
            return hit.transform == doorTransform || hit.transform.IsChildOf(doorTransform);
        }

        private void UpdateInteractionPrompt(bool shouldBeVisible)
        {
            if (interactionPrompt == null)
            {
                return;
            }

            GetInteractionPromptRoot().SetActive(shouldBeVisible);
        }

        private void RefreshPromptText()
        {
            if (interactionPrompt != null)
            {
                interactionPrompt.text = string.Format(promptFormat, interactionKey);
            }

            if (actionPrompt != null)
            {
                actionPrompt.text = _isOpen ? closeDoorText : openDoorText;
            }
        }

        private void HideInteractionPrompt()
        {
            var promptRoot = GetInteractionPromptRoot();
            if (promptRoot != null)
            {
                promptRoot.SetActive(false);
            }
        }

        private GameObject GetInteractionPromptRoot()
        {
            if (interactionPromptRoot != null)
            {
                return interactionPromptRoot;
            }

            return interactionPrompt != null ? interactionPrompt.gameObject : null;
        }

        private void OnDisable()
        {
            HideInteractionPrompt();
        }

        private void FindPlayer()
        {
            if (player != null)
            {
                return;
            }

            var playerMovement = FindAnyObjectByType<PlayerMovement>();
            if (playerMovement != null)
            {
                player = playerMovement.transform;
            }
        }

        private void OnValidate()
        {
            interactionDistance = Mathf.Max(0.1f, interactionDistance);
            RefreshPromptText();
        }

        private void OnDrawGizmosSelected()
        {
            if (!showInteractionGizmo)
            {
                return;
            }

            Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.9f);
            Gizmos.DrawWireSphere(GetInteractionCenter(), interactionDistance);
        }
    }
}
