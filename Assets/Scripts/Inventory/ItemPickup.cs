using UnityEngine;
using UnityEngine.Events;

public class ItemPickup : MonoBehaviour, IInteractable
{
    public ItemSO itemData;

    [Header("Events")]
    public UnityEvent onPickedUp;

    private bool isPickedUp = false;
    private Vector3 _startPosition;
    private Quaternion _startRotation;

    private void Awake()
    {
        _startPosition = transform.position;
        _startRotation = transform.rotation;
    }

    public string GetInteractionText()
    {
        return "[E] Pick Up";
    }

    public void Interact()
    {
        if (isPickedUp) return;

        isPickedUp = true;

        Inventory inventory = FindAnyObjectByType<Inventory>();

        if (inventory == null)
        {
            Debug.LogWarning("Inventory not found!");
            isPickedUp = false;
            return;
        }

        // AddItem now returns false if the hotbar is full
        if (!inventory.AddItem(itemData, this))
        {
            isPickedUp = false;
            return;
        }

        onPickedUp?.Invoke();
        gameObject.SetActive(false);   // was Destroy(gameObject)
    }

    // Called by Inventory when the player is caught
    public void ReturnToWorld()
    {
        transform.SetPositionAndRotation(_startPosition, _startRotation);
        isPickedUp = false;
        gameObject.SetActive(true);
    }
}