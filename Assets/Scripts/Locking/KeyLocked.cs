using UnityEngine;

public enum UnlockResult { AlreadyUnlocked, NoKey, WrongKey, Unlocked }

public class KeyLocked : MonoBehaviour, ILock
{
    public string requiredItemID;
    public bool IsUnlocked { get; private set; }

    [Header("Saving")]
    [SerializeField] private string lockID;
    [SerializeField] private bool autosaveOnUnlock;
    public string LockID => lockID;

    private void OnValidate()
    {
        if (string.IsNullOrEmpty(lockID))
            lockID = System.Guid.NewGuid().ToString();
    }

    public void RestoreUnlocked() { IsUnlocked = true; }

    public UnlockResult TryUnlock(Inventory inventory)
    {
        if (IsUnlocked) return UnlockResult.AlreadyUnlocked;

        ItemSO equippedItem = inventory.EquippedItem;
        if (equippedItem == null) return UnlockResult.NoKey;

        if (equippedItem.itemID == requiredItemID)
        {
            IsUnlocked = true;
            inventory.ConsumeEquippedItem();
            if (autosaveOnUnlock) SaveSystem.Autosave();   // after the key is consumed
            return UnlockResult.Unlocked;
        }

        return UnlockResult.WrongKey;
    }
}