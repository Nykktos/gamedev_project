using System.Collections;
using UnityEngine;

public class DrawerInteraction : MonoBehaviour, IInteractable
{
    [Header("Drawer Settings")]
    public Vector3 slideDirection = Vector3.forward; // change per object in the inspector (local space of the parent)
    public float openDistance = 0.4f;
    public float openSpeed = 3.5f;
    public bool isOpen = false;

    [Header("Lock Settings")]
    public Inventory inventory;                 // only needed for key drawers
    public KeyLocked keyLock;                   // optional: assign for key-locked drawers
    [SerializeField] private CodeInputUI keypad; // optional: KeypadUI or CombinationLockUI

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;   // 3D, Play On Awake off
    [SerializeField] private AudioClip openClip;
    [SerializeField] private AudioClip closeClip;
    [SerializeField] private AudioClip unlockClip;      // optional
    [SerializeField] private AudioClip lockedClip;      // optional

    [Header("Noise")]
    [SerializeField] private float openNoiseRadius = 6f;
    [SerializeField] private float closeNoiseRadius = 4f;
    [SerializeField] private float lockedNoiseRadius = 3f;

    private ILock _lock;                        // optional: CodeLock on the same object
    private Vector3 _closedPosition;
    private Vector3 _openPosition;
    private Coroutine _currentCoroutine;

    void Start()
    {
        _lock = GetComponent<ILock>();
        _closedPosition = transform.localPosition;
        _openPosition = _closedPosition + slideDirection.normalized * openDistance;

        // If the drawer is set to start open, begin at the open position
        if (isOpen)
            transform.localPosition = _openPosition;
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
                keypad.Open(codeLock, PlayerStartToggle);
            return;
        }

        // 2) Key lock (same logic as the door)
        if (keyLock != null)
        {
            switch (keyLock.TryUnlock(inventory))
            {
                case UnlockResult.NoKey:
                    MessageUI.Instance.Show("It's locked. I need to find the key.");
                    return;
                case UnlockResult.WrongKey:
                    MessageUI.Instance.Show("This isn't the right key.");
                    return;
                case UnlockResult.Unlocked:
                    MessageUI.Instance.Show("It opened!");
                    break; // fall through and open it
            }
        }

        PlayerStartToggle();
    }

    private void StartToggle()
    {
        if (_currentCoroutine != null) StopCoroutine(_currentCoroutine);
        _currentCoroutine = StartCoroutine(ToggleDrawer());
    }

    // Used only for player actions, so the enemy's own OpenDoor()/CloseDoor() stay silent
    private void PlayerStartToggle()
    {
        MakeNoise(isOpen ? closeNoiseRadius : openNoiseRadius);   // checked before the toggle flips isOpen
        StartToggle();
    }

    private IEnumerator ToggleDrawer()
    {
        Vector3 targetPosition = isOpen ? _closedPosition : _openPosition;
        PlaySound(isOpen ? closeClip : openClip);
        isOpen = !isOpen;

        while (Vector3.Distance(transform.localPosition, targetPosition) > 0.0005f)
        {
            transform.localPosition = Vector3.Lerp(
                transform.localPosition, targetPosition, Time.deltaTime * openSpeed);
            yield return null;
        }

        transform.localPosition = targetPosition;
        _currentCoroutine = null;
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

    // Snaps the drawer shut. Does not touch locks.
    public void ResetToClosed()
    {
        if (_currentCoroutine != null)
        {
            StopCoroutine(_currentCoroutine);
            _currentCoroutine = null;
        }

        transform.localPosition = _closedPosition;
        isOpen = false;
    }
}