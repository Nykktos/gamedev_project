using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class KeypadUI : CodeInputUI
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text display;
    [SerializeField] private int maxLength = 4;

    // Drag your player movement / camera look scripts here
    [SerializeField] private MonoBehaviour[] disableWhileOpen;

    private CodeLock _currentLock;
    private Action _onUnlocked;
    private string _entry = "";
    private bool _locked; // blocks input during wrong-code feedback

    public override bool IsOpen => panel.activeSelf;

    void Start() => panel.SetActive(false);

    void Update()
    {
        if (IsOpen && Keyboard.current.escapeKey.wasPressedThisFrame)
            Close();
    }

    public override void Open(CodeLock codeLock, Action onUnlocked)
    {
        _currentLock = codeLock;
        _onUnlocked = onUnlocked;
        _entry = "";
        _locked = false;
        UpdateDisplay();

        panel.SetActive(true);
        SetPlayerControl(false);
    }

    public void Close()
    {
        panel.SetActive(false);
        SetPlayerControl(true);
        _currentLock = null;
        _onUnlocked = null;
    }

    // Hook to the 0-9 buttons
    public void AddDigit(string digit)
    {
        if (_locked || _entry.Length >= maxLength) return;
        _entry += digit;
        UpdateDisplay();
    }

    // Hook to the Clear button
    public void Clear()
    {
        if (_locked) return;
        _entry = "";
        UpdateDisplay();
    }

    // Hook to the Enter button
    public void Submit()
    {
        if (_locked || _currentLock == null) return;

        CodeResult result = _currentLock.TryCode(_entry);

        if (result == CodeResult.Unlocked || result == CodeResult.AlreadyUnlocked)
        {
            Action callback = _onUnlocked;
            Close();
            callback?.Invoke();
        }
        else
        {
            StartCoroutine(WrongCodeFeedback());
        }
    }

    private IEnumerator WrongCodeFeedback()
    {
        _locked = true;
        display.color = Color.red;
        display.text = "WRONG";
        yield return new WaitForSeconds(0.8f);

        display.color = Color.white;
        _entry = "";
        UpdateDisplay();
        _locked = false;
    }

    private void UpdateDisplay()
    {
        // Show dots for hidden input, or just use _entry to show the digits
        display.text = _entry.PadRight(maxLength, '_');
    }

    private void SetPlayerControl(bool enabled)
    {
        foreach (var script in disableWhileOpen)
            script.enabled = enabled;

        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
    }
}