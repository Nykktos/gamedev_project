using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Interact : MonoBehaviour
{
    [Header("Interaction Settings")]
    public float raycastDistance = 3f;

    [Header("UI")]
    public GameObject interactionPrompt;
    public TMP_Text interactText;

    private IInteractable currentInteractable;
    private Highlightable currentHighlight;

    void Update()
    {
        DetectInteractable();

        if (currentInteractable != null &&
            Keyboard.current != null &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            currentInteractable.Interact();
        }
    }

    void DetectInteractable()
    {
        IInteractable newInteractable = null;
        Highlightable newHighlight = null;

        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.Raycast(ray, out RaycastHit hit, raycastDistance))
        {
            newInteractable = hit.collider.GetComponentInParent<IInteractable>();

            if (newInteractable != null)
                newHighlight = hit.collider.GetComponentInParent<Highlightable>();
        }

        currentInteractable = newInteractable;

        // Only touch materials when the target actually changes
        if (newHighlight != currentHighlight)
        {
            if (currentHighlight != null) currentHighlight.SetHighlight(false);
            if (newHighlight != null) newHighlight.SetHighlight(true);
            currentHighlight = newHighlight;
        }

        if (currentInteractable != null)
        {
            interactionPrompt.SetActive(true);
            interactText.text = currentInteractable.GetInteractionText();
        }
        else
        {
            interactionPrompt.SetActive(false);
        }
    }

    void OnDisable()
    {
        if (currentHighlight != null)
        {
            currentHighlight.SetHighlight(false);
            currentHighlight = null;
        }
    }
}