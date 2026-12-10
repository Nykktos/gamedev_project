using System.Collections;
using UnityEngine;

public class DoorInteraction : MonoBehaviour, IInteractable
{
    [Header("Door Settings")]
    public Vector3 rotationAxis = Vector3.up; // change per object in the inspector
    public float openAngle = -90f;
    public float openSpeed = 3.5f;
    public bool isOpen = false;

    [Header("Lock Settings")]
    public Inventory inventory;                 // only needed for key doors
    public KeyLocked keyLock;                   // optional: assign for key-locked doors
    [SerializeField] private CodeInputUI keypad; // optional: KeypadUI or CombinationLockUI

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;   // 3D, Play On Awake off
    [SerializeField] private AudioClip openClip;
    [SerializeField] private AudioClip closeClip;       // optional
    [SerializeField] private AudioClip unlockClip;
    [SerializeField] private AudioClip lockedClip;      // rattle / "it's locked"

    [Header("Noise")]
    [SerializeField] private float openNoiseRadius = 15f;
    [SerializeField] private float closeNoiseRadius = 10f;
    [SerializeField] private float lockedNoiseRadius = 7f;

    private ILock _lock;                        // optional: CodeLock on the same object
    private Quaternion _closedRotation;
    private Quaternion _openRotation;
    private Coroutine _currentCoroutine;

    void Start()
    {
        _lock = GetComponent<ILock>();
        _closedRotation = transform.localRotation;
        _openRotation = _closedRotation * Quaternion.AngleAxis(openAngle, rotationAxis.normalized);
    }

    // Text displayed by the universal interaction script
    public string GetInteractionText()
    {
        return isOpen ? "[E] Close" : "[E] Open";
    }

    // Called by the universal interaction script when the player presses E
    public void Interact()
    {
        // ignore interaction while the keypad / combination UI is open
        if (keypad != null && keypad.IsOpen) return;

        // 1) Code lock (keypad / combination)
        if (_lock is CodeLock codeLock && !codeLock.IsUnlocked)
        {
            if (keypad != null)
                keypad.Open(codeLock, () => { PlaySound(unlockClip); PlayerStartToggle(); });
            return;
        }

        // 2) Key lock (same logic as the double door)
        if (keyLock != null)
        {
            switch (keyLock.TryUnlock(inventory))
            {
                case UnlockResult.NoKey:
                    PlaySound(lockedClip);
                    MakeNoise(lockedNoiseRadius);
                    MessageUI.Instance.Show("It's locked. I need to find the key.");
                    return;
                case UnlockResult.WrongKey:
                    PlaySound(lockedClip);
                    MakeNoise(lockedNoiseRadius);
                    MessageUI.Instance.Show("This isn't the right key.");
                    return;
                case UnlockResult.Unlocked:
                    PlaySound(unlockClip);
                    MessageUI.Instance.Show("It opened!");
                    break;
            }
        }

        PlayerStartToggle();
    }

    private void StartToggle()
    {
        if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
        _currentCoroutine = StartCoroutine(ToggleDoor());
    }

    private IEnumerator ToggleDoor()
    {
        Quaternion targetRotation = isOpen ? _closedRotation : _openRotation;
        PlaySound(isOpen ? closeClip : openClip);
        isOpen = !isOpen;

        while (Quaternion.Angle(transform.localRotation, targetRotation) > 0.01f)
        {
            transform.localRotation = Quaternion.Slerp(
                transform.localRotation, targetRotation, Time.deltaTime * openSpeed);
            yield return null;
        }

        transform.localRotation = targetRotation;
        _currentCoroutine = null;
    }

    // Called by the enemy. Only opens, never closes. Ignores locks.
    public void OpenDoor()
    {
        if (isOpen) return;
        StartToggle();
    }

    // Called by the enemy. Only closes, never opens.
    public void CloseDoor()
    {
        if (!isOpen) return;
        StartToggle();
    }

    // Snaps the door shut. Does not touch locks.
    public void ResetToClosed()
    {
        if (_currentCoroutine != null)
        {
            StopCoroutine(_currentCoroutine);
            _currentCoroutine = null;
        }

        transform.localRotation = _closedRotation;
        isOpen = false;
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    private void MakeNoise(float radius)
    {
        PlayerNoise.EmitNoise(transform.position, radius);
    }

    // Used only for player actions, so the enemy's own OpenDoor()/CloseDoor() stay silent
    private void PlayerStartToggle()
    {
        MakeNoise(isOpen ? closeNoiseRadius : openNoiseRadius);   // checked before the toggle flips isOpen
        StartToggle();
    }
}