
using UnityEngine;

public enum UnlockResult { AlreadyUnlocked, NoKey, WrongKey, Unlocked }

public class KeyLocked : MonoBehaviour, ILock
{
    public string requiredItemID;
    public bool IsUnlocked { get; private set; }

    public UnlockResult TryUnlock(Inventory inventory)
    {
        if (IsUnlocked) return UnlockResult.AlreadyUnlocked;

        ItemSO equippedItem = inventory.EquippedItem;
        if (equippedItem == null) return UnlockResult.NoKey;

        if (equippedItem.itemID == requiredItemID)
        {
            IsUnlocked = true;
            inventory.ConsumeEquippedItem();
            return UnlockResult.Unlocked;
        }

        return UnlockResult.WrongKey;
    }
}
