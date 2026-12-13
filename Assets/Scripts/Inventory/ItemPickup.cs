using UnityEngine;
using UnityEngine.Events;

public class ItemPickup : MonoBehaviour, IInteractable
{
    public ItemSO itemData;

    [Header("Events")]
    public UnityEvent onPickedUp;

    [Header("Saving")]
    [SerializeField] private string saveID;
    [SerializeField] private bool replayEventOnLoad = true;  // turn off if this pickup's event triggers a jumpscare
    public string SaveID => saveID;
    public bool IsPickedUp => isPickedUp;

    private bool isPickedUp = false;
    private Vector3 _startLocalPosition;
    private Quaternion _startLocalRotation;

    private void Awake()
    {
        _startLocalPosition = transform.localPosition;
        _startLocalRotation = transform.localRotation;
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
        transform.localPosition = _startLocalPosition;
        transform.localRotation = _startLocalRotation;
        isPickedUp = false;
        gameObject.SetActive(true);
    }

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(saveID))
            saveID = System.Guid.NewGuid().ToString();
    }

    // Used when loading a save: the item is already collected or used up
    public void RestoreAsCollected()
    {
        isPickedUp = true;
        if (replayEventOnLoad) onPickedUp?.Invoke();   // re-hides the morgue body, re-arms the doorway
        gameObject.SetActive(false);
    }
}