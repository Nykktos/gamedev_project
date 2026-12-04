using UnityEngine;

public class LockedDoorDecoy : MonoBehaviour, IInteractable
{
    [Header("Text Settings")]
    public string promptText = "[E] Open";
    [TextArea]
    public string message = "There's nothing I need in there. I shouldn't get distracted.";

    [Header("Audio (optional)")]
    public AudioSource audioSource;
    public AudioClip lockedSound; // e.g. a rattling handle

    // Text displayed by the universal interaction script
    public string GetInteractionText()
    {
        return promptText;
    }

    // Called by the universal interaction script when the player presses E
    public void Interact()
    {
        MessageUI.Instance.Show(message);

        if (audioSource != null && lockedSound != null)
            audioSource.PlayOneShot(lockedSound);
    }
}