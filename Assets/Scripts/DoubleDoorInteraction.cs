
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class DoubleDoorInteraction : MonoBehaviour
{
    public Transform leftDoor;
    public Transform rightDoor;

    public Transform player;
    public float interactionDistance = 2f;

    public float openAngle = 90f;
    public float openSpeed = 2f;

    public bool isOpen = false;

    private Quaternion leftClosedRotation;
    private Quaternion rightClosedRotation;

    private Quaternion leftOpenRotation;
    private Quaternion rightOpenRotation;

    private Coroutine currentCoroutine;

    void Start()
    {
        // Store closed rotations
        leftClosedRotation = leftDoor.localRotation;
        rightClosedRotation = rightDoor.localRotation;

        // Calculate open rotations
        leftOpenRotation = leftClosedRotation *
            Quaternion.Euler(0, openAngle, 0);

        rightOpenRotation = rightClosedRotation *
            Quaternion.Euler(0, openAngle, 0);
    }

    void Update()
    {
        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= interactionDistance &&
            Keyboard.current.eKey.wasPressedThisFrame)
        {
            if (currentCoroutine != null)
                StopCoroutine(currentCoroutine);

            currentCoroutine = StartCoroutine(ToggleDoor());
        }
    }

    private IEnumerator ToggleDoor()
    {
        Quaternion leftTarget = isOpen
            ? leftClosedRotation
            : leftOpenRotation;

        Quaternion rightTarget = isOpen
            ? rightClosedRotation
            : rightOpenRotation;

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
    }
}
