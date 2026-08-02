using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class FPS_Controller : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float rotationSpeed = 15f;

    [Tooltip("Use 180 if the imported model faces backward.")]
    [SerializeField] private float modelFacingOffset = 180f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 0.12f;
    [SerializeField] private float minimumCameraPitch = -25f;
    [SerializeField] private float maximumCameraPitch = 65f;

    [Header("Camera Follow")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Height of the point the camera follows.")]
    [SerializeField] private float cameraTargetHeight = 1.5f;

    [Tooltip("Distance of the camera behind the character.")]
    [SerializeField] private float cameraDistance = 5f;

    [Tooltip("How quickly the camera follows the character.")]
    [SerializeField] private float cameraFollowSpeed = 15f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private CharacterController characterController;

    private float cameraYaw;
    private float cameraPitch = 15f;

    private static readonly int IsWalkingHash =
        Animator.StringToHash("IsWalking");

    private void Awake()
    {
        characterController =
            GetComponent<CharacterController>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        InitializeCamera();
    }

    private void Start()
    {
        LockCursor();
    }

    private void Update()
    {
        HandleCursor();

        if (Cursor.lockState == CursorLockMode.Locked)
        {
            ReadMouseLook();
        }

        Vector2 movementInput =
            ReadMovementInput();

        Vector3 movementDirection =
            CalculateMovementDirection(movementInput);

        movementDirection =
            Vector3.ClampMagnitude(
                movementDirection,
                1f
            );

        characterController.SimpleMove(
            movementDirection * moveSpeed
        );

        bool isWalking =
            movementDirection.sqrMagnitude > 0.01f;

        /*
         * The character now faces its movement direction.
         *
         * W     = forward
         * A     = left
         * D     = right
         * W + A = forward-left
         * W + D = forward-right
         */
        if (isWalking)
        {
            RotateCharacterTowardMovement(
                movementDirection
            );
        }

        UpdateAnimation(isWalking);
    }

    private void LateUpdate()
    {
        FollowCharacterWithCamera();
    }

    private void InitializeCamera()
    {
        if (cameraTransform != null)
        {
            cameraYaw =
                cameraTransform.eulerAngles.y;

            cameraPitch =
                NormalizeAngle(
                    cameraTransform.eulerAngles.x
                );

            cameraPitch = Mathf.Clamp(
                cameraPitch,
                minimumCameraPitch,
                maximumCameraPitch
            );
        }
        else
        {
            cameraYaw =
                transform.eulerAngles.y -
                modelFacingOffset;
        }
    }

    private void ReadMouseLook()
    {
        if (Mouse.current == null)
        {
            return;
        }

        Vector2 mouseDelta =
            Mouse.current.delta.ReadValue();

        cameraYaw +=
            mouseDelta.x * mouseSensitivity;

        cameraPitch -=
            mouseDelta.y * mouseSensitivity;

        cameraPitch = Mathf.Clamp(
            cameraPitch,
            minimumCameraPitch,
            maximumCameraPitch
        );
    }

    private Vector3 CalculateMovementDirection(
        Vector2 input
    )
    {
        /*
         * Create flat movement directions based on
         * the direction in which the camera is facing.
         */
        Quaternion horizontalCameraRotation =
            Quaternion.Euler(
                0f,
                cameraYaw,
                0f
            );

        Vector3 cameraForward =
            horizontalCameraRotation *
            Vector3.forward;

        Vector3 cameraRight =
            horizontalCameraRotation *
            Vector3.right;

        Vector3 movementDirection =
            cameraForward * input.y +
            cameraRight * input.x;

        movementDirection.y = 0f;

        return movementDirection;
    }

    private void RotateCharacterTowardMovement(
        Vector3 movementDirection
    )
    {
        if (movementDirection.sqrMagnitude < 0.01f)
        {
            return;
        }

        movementDirection.y = 0f;
        movementDirection.Normalize();

        // Find the rotation facing the movement direction.
        Quaternion movementRotation =
            Quaternion.LookRotation(
                movementDirection,
                Vector3.up
            );

        // Correct the imported model's backward direction.
        Quaternion modelCorrection =
            Quaternion.Euler(
                0f,
                modelFacingOffset,
                0f
            );

        Quaternion targetRotation =
            movementRotation *
            modelCorrection;

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
    }

    private void FollowCharacterWithCamera()
    {
        if (cameraTransform == null)
        {
            return;
        }

        Vector3 targetPosition =
            transform.position +
            Vector3.up * cameraTargetHeight;

        Quaternion cameraRotation =
            Quaternion.Euler(
                cameraPitch,
                cameraYaw,
                0f
            );

        Vector3 desiredCameraPosition =
            targetPosition -
            cameraRotation *
            Vector3.forward *
            cameraDistance;

        float smoothing =
            1f - Mathf.Exp(
                -cameraFollowSpeed *
                Time.deltaTime
            );

        cameraTransform.position =
            Vector3.Lerp(
                cameraTransform.position,
                desiredCameraPosition,
                smoothing
            );

        cameraTransform.rotation =
            Quaternion.Slerp(
                cameraTransform.rotation,
                cameraRotation,
                smoothing
            );
    }

    private void UpdateAnimation(bool isWalking)
    {
        if (animator == null)
        {
            return;
        }

        animator.SetBool(
            IsWalkingHash,
            isWalking
        );
    }

    private Vector2 ReadMovementInput()
    {
        Vector2 input = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed)
            {
                input.x -= 1f;
            }

            if (Keyboard.current.dKey.isPressed)
            {
                input.x += 1f;
            }

            if (Keyboard.current.sKey.isPressed)
            {
                input.y -= 1f;
            }

            if (Keyboard.current.wKey.isPressed)
            {
                input.y += 1f;
            }
        }

        if (Gamepad.current != null)
        {
            Vector2 stickInput =
                Gamepad.current.leftStick.ReadValue();

            if (stickInput.sqrMagnitude >
                input.sqrMagnitude)
            {
                input = stickInput;
            }
        }

        return Vector2.ClampMagnitude(
            input,
            1f
        );
    }

    private void HandleCursor()
    {
        if (Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            UnlockCursor();
        }

        if (Mouse.current != null &&
            Mouse.current.leftButton.wasPressedThisFrame)
        {
            LockCursor();
        }
    }

    private void LockCursor()
    {
        Cursor.lockState =
            CursorLockMode.Locked;

        Cursor.visible = false;
    }

    private void UnlockCursor()
    {
        Cursor.lockState =
            CursorLockMode.None;

        Cursor.visible = true;
    }

    private float NormalizeAngle(float angle)
    {
        if (angle > 180f)
        {
            angle -= 360f;
        }

        return angle;
    }
}