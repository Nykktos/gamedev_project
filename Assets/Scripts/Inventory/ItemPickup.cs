using UnityEngine;
using UnityEngine.Events;

public class ItemPickup : MonoBehaviour, IInteractable
{
    public ItemSO itemData;

    [Header("Events")]
    public UnityEvent onPickedUp;

    private bool isPickedUp = false;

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

        inventory.AddItem(itemData);

        onPickedUp?.Invoke();   // fire before the item is destroyed

        Destroy(gameObject);
    }
}