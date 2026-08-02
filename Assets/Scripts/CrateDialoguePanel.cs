using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CrateDialoguePanel : MonoBehaviour
{
    [Header("World Dialogue Panel")]
    [SerializeField] private Transform panelRoot;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Player Screen Prompt")]
    [Tooltip("The UI object displayed on the player's screen.")]
    [SerializeField] private GameObject interactionPromptRoot;

    [Tooltip("Optional TextMeshPro text used by the interaction prompt.")]
    [SerializeField] private TMP_Text interactionPromptText;

    [SerializeField]
    private string interactionPromptMessage =
        "(F) to Interact";

    [Header("Dialogue")]
    [TextArea(2, 6)]
    [SerializeField]
    private string dialogue =
        "The crate's display flickers to life.";

    [Header("Interaction")]
    [Tooltip("Automatically hide the panel when the player leaves the trigger.")]
    [SerializeField] private bool closeWhenPlayerLeaves = true;

    [Header("Pop-Up Animation")]
    [SerializeField]
    private Vector3 closedPositionOffset =
        new Vector3(0f, -1f, 0f);

    [SerializeField]
    private float closedScaleMultiplier = 0.05f;

    [SerializeField]
    private float animationDuration = 0.35f;

    private readonly HashSet<Collider>
        playerCollidersInside = new();

    private Vector3 openLocalPosition;
    private Vector3 openLocalScale;

    private Coroutine animationCoroutine;

    private bool playerInside;
    private bool isOpen;

    private void Awake()
    {
        // Keep the screen prompt hidden when the game starts.
        ShowInteractionPrompt(false);

        if (panelRoot == null)
        {
            Debug.LogError(
                "Panel Root has not been assigned on " +
                gameObject.name
            );

            enabled = false;
            return;
        }

        if (canvasGroup == null)
        {
            canvasGroup =
                panelRoot.GetComponent<CanvasGroup>();
        }

        if (interactionPromptText != null)
        {
            interactionPromptText.text =
                interactionPromptMessage;
        }

        openLocalPosition =
            panelRoot.localPosition;

        openLocalScale =
            panelRoot.localScale;

        HideImmediately();
    }

    private void Update()
    {
        if (!playerInside ||
            Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            Interact();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerCollidersInside.Add(other);

        playerInside =
            playerCollidersInside.Count > 0;

        // Show the prompt only when the panel is closed.
        if (!isOpen)
        {
            ShowInteractionPrompt(true);
        }

        Debug.Log(
            "Player entered the crate interaction area."
        );
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other))
        {
            return;
        }

        playerCollidersInside.Remove(other);

        playerInside =
            playerCollidersInside.Count > 0;

        if (!playerInside)
        {
            ShowInteractionPrompt(false);

            Debug.Log(
                "Player left the crate interaction area."
            );

            if (closeWhenPlayerLeaves && isOpen)
            {
                SetPanelOpen(false);
            }
        }
    }

    private bool IsPlayer(Collider other)
    {
        // Detect the player's movement controller.
        if (other.GetComponentInParent<FPS_Controller>()
            != null)
        {
            return true;
        }

        // Backup detection using the Player tag.
        return other.CompareTag("Player");
    }

    public void Interact()
    {
        SetPanelOpen(!isOpen);
    }

    private void SetPanelOpen(bool shouldOpen)
    {
        isOpen = shouldOpen;

        /*
         * Hide the prompt while the dialogue is open.
         * Show it again after closing, provided that
         * the player is still inside the trigger.
         */
        ShowInteractionPrompt(
            playerInside && !shouldOpen
        );

        if (animationCoroutine != null)
        {
            StopCoroutine(animationCoroutine);
        }

        animationCoroutine =
            StartCoroutine(
                AnimatePanel(shouldOpen)
            );
    }

    private void ShowInteractionPrompt(bool shouldShow)
    {
        if (interactionPromptRoot != null)
        {
            interactionPromptRoot.SetActive(
                shouldShow
            );
        }
    }

    private IEnumerator AnimatePanel(bool opening)
    {
        panelRoot.gameObject.SetActive(true);

        if (opening && dialogueText != null)
        {
            dialogueText.text = dialogue;
        }

        Vector3 closedPosition =
            openLocalPosition +
            closedPositionOffset;

        Vector3 closedScale =
            openLocalScale *
            closedScaleMultiplier;

        Vector3 startingPosition =
            panelRoot.localPosition;

        Vector3 startingScale =
            panelRoot.localScale;

        float startingAlpha =
            canvasGroup != null
                ? canvasGroup.alpha
                : 0f;

        Vector3 targetPosition =
            opening
                ? openLocalPosition
                : closedPosition;

        Vector3 targetScale =
            opening
                ? openLocalScale
                : closedScale;

        float targetAlpha =
            opening ? 1f : 0f;

        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.deltaTime;

            float progress =
                Mathf.Clamp01(
                    elapsedTime /
                    animationDuration
                );

            float movementProgress =
                opening
                    ? EaseOutBack(progress)
                    : Mathf.SmoothStep(
                        0f,
                        1f,
                        progress
                    );

            float fadeProgress =
                Mathf.SmoothStep(
                    0f,
                    1f,
                    progress
                );

            panelRoot.localPosition =
                Vector3.LerpUnclamped(
                    startingPosition,
                    targetPosition,
                    movementProgress
                );

            panelRoot.localScale =
                Vector3.LerpUnclamped(
                    startingScale,
                    targetScale,
                    movementProgress
                );

            if (canvasGroup != null)
            {
                canvasGroup.alpha =
                    Mathf.Lerp(
                        startingAlpha,
                        targetAlpha,
                        fadeProgress
                    );
            }

            yield return null;
        }

        panelRoot.localPosition =
            targetPosition;

        panelRoot.localScale =
            targetScale;

        if (canvasGroup != null)
        {
            canvasGroup.alpha =
                targetAlpha;
        }

        if (!opening)
        {
            panelRoot.gameObject.SetActive(false);
        }

        animationCoroutine = null;
    }

    private void HideImmediately()
    {
        panelRoot.localPosition =
            openLocalPosition +
            closedPositionOffset;

        panelRoot.localScale =
            openLocalScale *
            closedScaleMultiplier;

        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
        }

        panelRoot.gameObject.SetActive(false);

        isOpen = false;
    }

    private float EaseOutBack(float value)
    {
        const float overshoot = 1.70158f;

        float adjustedValue =
            value - 1f;

        return 1f +
               (overshoot + 1f) *
               adjustedValue *
               adjustedValue *
               adjustedValue +
               overshoot *
               adjustedValue *
               adjustedValue;
    }

    private void OnDisable()
    {
        ShowInteractionPrompt(false);
    }
}