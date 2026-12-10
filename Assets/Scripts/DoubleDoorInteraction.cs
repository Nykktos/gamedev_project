
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoubleDoorInteraction : MonoBehaviour, IInteractable
{
    public Transform leftDoor;
    public Transform rightDoor;

    public float openAngle = 90f;
    public float openSpeed = 2f;

    public bool isOpen = false;

    [Header("Lock Settings")]
    public Inventory inventory;
    public KeyLocked lockedDoor;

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

    private Quaternion leftClosedRotation;
    private Quaternion rightClosedRotation;

    private Quaternion leftOpenRotation;
    private Quaternion rightOpenRotation;

    private Coroutine currentCoroutine;

    void Start()
    {
        leftClosedRotation = leftDoor.localRotation;
        rightClosedRotation = rightDoor.localRotation;

        leftOpenRotation = leftClosedRotation *
            Quaternion.Euler(0, openAngle, 0);

        rightOpenRotation = rightClosedRotation *
            Quaternion.Euler(0, openAngle, 0);
    }

    // Text displayed by the universal interaction script
    public string GetInteractionText()
    {
        return isOpen ? "[E] Close" : "[E] Open";
    }

    // Called when the player presses E
    public void Interact()
    {
        // Only check the lock if this door has one
        if (lockedDoor != null)
        {
            switch (lockedDoor.TryUnlock(inventory))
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

        MakeNoise(isOpen ? closeNoiseRadius : openNoiseRadius);

        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
        }

        currentCoroutine = StartCoroutine(ToggleDoor());
    }

    private IEnumerator ToggleDoor()
    {
        Quaternion leftTarget = isOpen
            ? leftClosedRotation
            : leftOpenRotation;

        Quaternion rightTarget = isOpen
            ? rightClosedRotation
            : rightOpenRotation;

        PlaySound(isOpen ? closeClip : openClip);

        isOpen = !isOpen;

        while (
            Quaternion.Angle(leftDoor.localRotation, leftTarget) > 0.01f ||
            Quaternion.Angle(rightDoor.localRotation, rightTarget) > 0.01f
        )
        {
            leftDoor.localRotation = Quaternion.Lerp(
                leftDoor.localRotation,
                leftTarget,
                Time.deltaTime * openSpeed
            );

            rightDoor.localRotation = Quaternion.Lerp(
                rightDoor.localRotation,
                rightTarget,
                Time.deltaTime * openSpeed
            );

            yield return null;
        }

        leftDoor.localRotation = leftTarget;
        rightDoor.localRotation = rightTarget;

        currentCoroutine = null;
    }

    // called by the enemy. Only opens, never closes. Ignores locks.
    public void OpenDoor()
    {
        if (isOpen) return;

        if (currentCoroutine != null)
            StopCoroutine(currentCoroutine);

        currentCoroutine = StartCoroutine(ToggleDoor());
    }

    // Called by the enemy. Only closes, never opens.
    public void CloseDoor()
    {
        if (!isOpen) return;

        if (currentCoroutine != null)
            StopCoroutine(currentCoroutine);

        currentCoroutine = StartCoroutine(ToggleDoor());
    }

    public void ResetToClosed()
    {
        if (currentCoroutine != null)
        {
            StopCoroutine(currentCoroutine);
            currentCoroutine = null;
        }

        leftDoor.localRotation = leftClosedRotation;
        rightDoor.localRotation = rightClosedRotation;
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
}
