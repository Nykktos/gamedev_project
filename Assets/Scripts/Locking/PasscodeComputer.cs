using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class PasscodeComputer : MonoBehaviour, IInteractable
{
    [Header("Setup")]
    [SerializeField] private string passcode = "4821";
    [SerializeField] private ExitDoor mainDoor;

    [Header("UI")]
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private TMP_Text feedbackText;

    [Header("Disabled while using the computer")]
    [Tooltip("Player movement, camera look, and your interaction script")]
    [SerializeField] private MonoBehaviour[] disableWhileUsing;

    private bool solved;
    private bool isUsing;

    void Start()
    {
        panel.SetActive(false);
        inputField.onSubmit.AddListener(_ => Submit());
    }

    public string GetInteractionText()
    {
        return solved ? "[E] Computer (door unlocked)" : "[E] Use Computer";
    }

    public void Interact()
    {
        if (solved)
        {
            MessageUI.Instance.Show("The main door is already unlocked.");
            return;
        }
        OpenPanel();
    }

    void Update()
    {
        if (isUsing && Keyboard.current.escapeKey.wasPressedThisFrame)
            ClosePanel();
    }

    private void OpenPanel()
    {
        isUsing = true;
        panel.SetActive(true);
        inputField.text = "";
        feedbackText.text = "Enter Main Door Passcode";

        foreach (var script in disableWhileUsing) script.enabled = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        inputField.ActivateInputField();
    }

    public void ClosePanel()   // also hook this to a Close button
    {
        isUsing = false;
        panel.SetActive(false);

        foreach (var script in disableWhileUsing) script.enabled = true;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void Submit()       // also hook this to a Submit button
    {
        if (inputField.text == passcode)
        {
            solved = true;
            mainDoor.Unlock();
            ClosePanel();
            MessageUI.Instance.Show("Access granted. The main door is unlocked.");
        }
        else
        {
            feedbackText.text = "Access denied.";
            inputField.text = "";
            inputField.ActivateInputField();
        }
    }
}