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
        Renderer newRenderer = null;

        Ray ray = Camera.main.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        RaycastHit hit;

        if (Physics.Raycast(ray, out hit, raycastDistance))
        {
            newInteractable =
                hit.collider.GetComponentInParent<IInteractable>();

            if (newInteractable != null)
            {
                newRenderer = hit.collider.GetComponent<Renderer>();

                if (newRenderer == null)
                {
                    newRenderer = hit.collider.GetComponentInParent<Renderer>();
                }
            }
        }

        currentInteractable = newInteractable;

        // Show or hide interaction prompt
        if (currentInteractable != null)
        {
            interactionPrompt.SetActive(true);

            interactText.text =
                currentInteractable.GetInteractionText();
        }
        else
        {
            interactionPrompt.SetActive(false);
        }
    }
}