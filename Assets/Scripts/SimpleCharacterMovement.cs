using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class SimpleCharacterMovement : MonoBehaviour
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

    [Header("Camera")]
    [SerializeField] private Transform cameraTransform;

    [Tooltip("Optional object positioned near the character's head or chest.")]
    [SerializeField] private Transform cameraTarget;

    [SerializeField] private float cameraHeight = 1.6f;
    [SerializeField] private float cameraDistance = 5f;
    [SerializeField] private float cameraSmoothSpeed = 15f;

    [Header("Animation")]
    [SerializeField] private Animator animator;

    private CharacterController characterController;

    private float cameraYaw;
    private float cameraPitch = 15f;

    private static readonly int IsWalkingHash =
        Animator.StringToHash("IsWalking");

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (cameraTransform == null && Camera.main != null)
        {
            cameraTransform = Camera.main.transform;
        }

        InitializeCameraRotation();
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

        RotateCharacterWithMouse();

        Vector2 input = ReadMovementInput();

        Vector3 moveDirection =
            CalculateMoveDirection(input);

        moveDirection = Vector3.ClampMagnitude(
            moveDirection,
            1f
        );

        characterController.SimpleMove(
            moveDirection * moveSpeed
        );

        bool isWalking =
            moveDirection.sqrMagnitude > 0.01f;

        UpdateAnimation(isWalking);
    }

    private void LateUpdate()
    {
        UpdateCameraPosition();
    }

    private void InitializeCameraRotation()
    {
        if (cameraTransform != null)
        {
            cameraYaw = cameraTransform.eulerAngles.y;

            cameraPitch = NormalizeAngle(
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

    private void RotateCharacterWithMouse()
    {
        Quaternion mouseFacingRotation =
            Quaternion.Euler(
                0f,
                cameraYaw,
                0f
            );

        Quaternion modelCorrection =
            Quaternion.Euler(
                0f,
                modelFacingOffset,
                0f
            );

        Quaternion targetRotation =
            mouseFacingRotation * modelCorrection;

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            rotationSpeed * Time.deltaTime
        );
    }

    private Vector3 CalculateMoveDirection(Vector2 input)
    {
        /*
         * Movement uses the mouse-controlled camera yaw.
         *
         * W/S move forward and backward.
         * A/D strafe left and right.
         *
         * Movement no longer rotates the character.
         */
        Quaternion horizontalCameraRotation =
            Quaternion.Euler(
                0f,
                cameraYaw,
                0f
            );

        Vector3 forward =
            horizontalCameraRotation *
            Vector3.forward;

        Vector3 right =
            horizontalCameraRotation *
            Vector3.right;

        return
            forward * input.y +
            right * input.x;
    }

    private void UpdateCameraPosition()
    {
        if (cameraTransform == null)
        {
            return;
        }

        Vector3 targetPosition;

        if (cameraTarget != null)
        {
            targetPosition = cameraTarget.position;
        }
        else
        {
            targetPosition =
                transform.position +
                Vector3.up * cameraHeight;
        }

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

        float smoothAmount =
            1f - Mathf.Exp(
                -cameraSmoothSpeed *
                Time.deltaTime
            );

        cameraTransform.position = Vector3.Lerp(
            cameraTransform.position,
            desiredCameraPosition,
            smoothAmount
        );

        cameraTransform.rotation =
            Quaternion.Slerp(
                cameraTransform.rotation,
                cameraRotation,
                smoothAmount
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
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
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