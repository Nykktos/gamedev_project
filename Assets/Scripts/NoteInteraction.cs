using UnityEngine;
using UnityEngine.InputSystem;

public class NoteInteractable : MonoBehaviour, IInteractable
{
    [SerializeField] private string interactionText = "[E] Read note";
    [SerializeField] private GameObject notePanel;
    [SerializeField] private UnityEngine.UI.Image panelImage;
    [SerializeField] private Sprite noteSprite;

    [Header("Disable while reading")]
    [SerializeField] private MonoBehaviour[] scriptsToDisable;

    public string GetInteractionText() =>
        notePanel.activeSelf ? "Close note" : interactionText;

    // Called by your Interact script when E is pressed
    public void Interact()
    {
        if (notePanel.activeSelf)
            CloseNote();
        else
            OpenNote();
    }

    private void Update()
    {
        // Esc still closes it from here
        if (notePanel.activeSelf &&
            Keyboard.current != null &&
            Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CloseNote();
        }
    }

    private void OpenNote()
    {
        panelImage.sprite = noteSprite;
        notePanel.SetActive(true);
        SetControlsEnabled(false);
    }

    private void CloseNote()
    {
        notePanel.SetActive(false);
        SetControlsEnabled(true);
    }

    private void SetControlsEnabled(bool enabled)
    {
        foreach (var script in scriptsToDisable)
            if (script != null) script.enabled = enabled;
    }

    public bool IsOpen => notePanel.activeSelf;

    // For scripted moments like the intro
    public void Open() { if (!IsOpen) OpenNote(); }
    public void Close() { if (IsOpen) CloseNote(); }
}