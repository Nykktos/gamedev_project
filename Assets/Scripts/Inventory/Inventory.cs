using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    public GameObject hotbarObj;
    private List<Slot> hotbarSlots = new List<Slot>();
   
    private int equippedItemHotbarIndex = -1; //0-6
    public float normalOpacity = 0.58f;
    public Transform hand;
    private GameObject currentHandItem;
    public ItemSO EquippedItem
    {
        get
        {
            if (equippedItemHotbarIndex == -1)
                return null;

            Slot slot = hotbarSlots[equippedItemHotbarIndex];

            if (!slot.HasItem())
                return null;

            return slot.GetItem();
        }
    }

    private void Awake()
    {
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
    }
    void Update()
    {
        HandleHotbarSelection();
    }

    public bool AddItem(ItemSO itemToAdd, ItemPickup source = null)
    {
        foreach (Slot slot in hotbarSlots)
        {
            if (!slot.HasItem())
            {
                slot.SetItem(itemToAdd, source);
                slot.UpdateSlot();
                return true;
            }
        }

        Debug.Log("Inventory is full!");
        return false;
    }

    private void UpdateHotbarOpacity()
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
        {
            Image icon = hotbarSlots[i].GetComponent<Image>();
            if (icon != null)
            {
                icon.color = (i == equippedItemHotbarIndex) ? new Color(0.5f, 0.5f, 0.5f, normalOpacity) : new Color(0, 0, 0, normalOpacity);
            }
        }
    }

    private void HandleHotbarSelection()
    {
        if (Keyboard.current == null) return;

        for (int i = 0; i < 7; i++)
        {
            if (Keyboard.current[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame)
            {
                if (equippedItemHotbarIndex == i)
                {
                    equippedItemHotbarIndex = -1;
                }
                else
                {
                    equippedItemHotbarIndex = i;
                }

                UpdateHotbarOpacity();
                EquipHandItem();
            }
        }
    }

    private void EquipHandItem()
    {
        if (currentHandItem != null)
        {
            Destroy(currentHandItem);
            currentHandItem = null;
        }

        // No slot selected.
        if (equippedItemHotbarIndex == -1)
            return;

        Slot equippedSlot = hotbarSlots[equippedItemHotbarIndex];

        // Empty slot.
        if (!equippedSlot.HasItem())
            return;

        ItemSO item = equippedSlot.GetItem();

        if (item.handItemPrefab == null)
            return;

        currentHandItem = Instantiate(item.handItemPrefab, hand);
        currentHandItem.transform.localPosition = Vector3.zero;
    }

    public void ConsumeEquippedItem()
    {
        if (equippedItemHotbarIndex == -1) return;

        Slot slot = hotbarSlots[equippedItemHotbarIndex];
        if (!slot.HasItem()) return;

        slot.ClearSlot();                 // empties heldItem and hides icon/name
        equippedItemHotbarIndex = -1;     // unequip (see note below)

        UpdateHotbarOpacity();            // remove the highlight
        EquipHandItem();                  // destroys the key in the player's hand
    }

    // Puts every held item back where it was picked up
    public void ReturnAllItems()
    {
        foreach (Slot slot in hotbarSlots)
        {
            if (!slot.HasItem()) continue;

            ItemPickup source = slot.GetSourcePickup();
            if (source != null) source.ReturnToWorld();

            slot.ClearSlot();
        }

        equippedItemHotbarIndex = -1;
        UpdateHotbarOpacity();
        EquipHandItem();   // destroys the item in the player's hand
    }

    // One entry per hotbar slot: the pickup it came from, or "" if empty
    public List<string> GetHotbarPickupIDs()
    {
        var ids = new List<string>();
        foreach (Slot slot in hotbarSlots)
        {
            ItemPickup p = slot.GetSourcePickup();
            ids.Add(p != null ? p.SaveID : "");
        }
        return ids;
    }

    public void LoadHotbar(List<string> ids, Dictionary<string, ItemPickup> pickups)
    {
        for (int i = 0; i < hotbarSlots.Count; i++)
        {
            hotbarSlots[i].ClearSlot();

            if (i >= ids.Count || string.IsNullOrEmpty(ids[i])) continue;
            if (!pickups.TryGetValue(ids[i], out ItemPickup p)) continue;

            p.RestoreAsCollected();
            hotbarSlots[i].SetItem(p.itemData, p);
            hotbarSlots[i].UpdateSlot();
        }

        equippedItemHotbarIndex = -1;
        UpdateHotbarOpacity();
        EquipHandItem();
    }
}
