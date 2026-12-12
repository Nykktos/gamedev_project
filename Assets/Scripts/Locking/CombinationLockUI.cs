using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class CombinationLockUI : CodeInputUI
{
    [SerializeField] private GameObject panel;
    [SerializeField] private TMP_Text[] digitTexts;   // one per dial, left to right
    [SerializeField] private bool autoCheck = false;  // check as soon as a dial changes
    [SerializeField] private MonoBehaviour[] disableWhileOpen;
    private float _openedAt;

    private int[] _digits;
    private CodeLock _currentLock;
    private Action _onUnlocked;
    private bool _busy;

    public override bool IsOpen => panel.activeSelf;

    void Awake()
    {
        _digits = new int[digitTexts.Length];
        panel.SetActive(false);
    }

    void Update()
    {
        if (!IsOpen || Keyboard.current == null) return;
        if (Time.time - _openedAt < 0.2f) return;   // ignore the press that opened it

        if (Keyboard.current.escapeKey.wasPressedThisFrame ||
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    public override void Open(CodeLock codeLock, Action onUnlocked)
    {
        _currentLock = codeLock;
        _onUnlocked = onUnlocked;
        _busy = false;

        // Note: dials keep their last position. Reset to 0 here if you prefer:
        Array.Clear(_digits, 0, _digits.Length);
        RefreshDisplay();

        panel.SetActive(true);
        SetPlayerControl(false);
        _openedAt = Time.time;
    }

    public void Close()
    {
        panel.SetActive(false);
        SetPlayerControl(true);
        _currentLock = null;
        _onUnlocked = null;
    }

    // Hook to each Up arrow, passing the dial index (0, 1, 2)
    public void Up(int dial) => Step(dial, +1);

    // Hook to each Down arrow
    public void Down(int dial) => Step(dial, -1);

    private void Step(int dial, int direction)
    {
        if (_busy) return;

        // wraps 9 -> 0 and 0 -> 9
        _digits[dial] = (_digits[dial] + direction + 10) % 10;
        RefreshDisplay();

        if (autoCheck) Submit();
    }

    // Hook to an "Open" button (not needed if autoCheck is on)
    public void Submit()
    {
        if (_busy || _currentLock == null) return;

        string attempt = string.Concat(_digits);
        CodeResult result = _currentLock.TryCode(attempt);

        if (result == CodeResult.Unlocked || result == CodeResult.AlreadyUnlocked)
        {
            Action callback = _onUnlocked;
            Close();
            callback?.Invoke();
        }
        else if (!autoCheck)
        {
            StartCoroutine(WrongFeedback());
        }
    }

    private IEnumerator WrongFeedback()
    {
        _busy = true;
        foreach (var t in digitTexts) t.color = Color.red;
        yield return new WaitForSeconds(0.5f);
        foreach (var t in digitTexts) t.color = Color.white;
        _busy = false;
    }

    private void RefreshDisplay()
    {
        for (int i = 0; i < digitTexts.Length; i++)
            digitTexts[i].text = _digits[i].ToString();
    }

    private void SetPlayerControl(bool enabled)
    {
        foreach (var script in disableWhileOpen)
            script.enabled = enabled;

        Cursor.lockState = enabled ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !enabled;
    }
}