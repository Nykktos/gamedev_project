using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using UnityEngine.UI;

public class Inventory : MonoBehaviour
{
    [SerializeField] private Camera playerCamera;
    public GameObject hotbarObj;
    private List<Slot> hotbarSlots = new List<Slot>();

    public float pickupRange = 3f;
    public Material highlightedMaterial;

    private Material[] originalMaterials;
    private Renderer lookedAtRenderer;
    private Item lookedAtItem;
    private int equippedItemHotbarIndex = -1; //0-6
    public float normalOpacity = 0.58f;
    public Transform hand;
    private GameObject currentHandItem;
    private void Awake()
    {
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
    }
    void Update()
    {
        DetectLookedAtItem();
        Pickup();
        HandleHotbarSelection();
    }

    public void AddItem(ItemSO itemToAdd)
    {
        foreach (Slot slot in hotbarSlots)
        {
            if (!slot.HasItem())
            {
                slot.SetItem(itemToAdd);
                slot.UpdateSlot();
                return;
            }
        }

        Debug.Log("Inventory is full!");
    }

    public void Pickup()
    {
        if (lookedAtItem != null && Keyboard.current.eKey.wasPressedThisFrame)
        {
            Item item = lookedAtItem;

            if (lookedAtRenderer != null)
            {
                lookedAtRenderer.sharedMaterials = originalMaterials;
            }

            lookedAtItem = null;
            lookedAtRenderer = null;
            originalMaterials = null;

            AddItem(item.item);
            Destroy(item.gameObject);
        }
    }

    private void DetectLookedAtItem()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);

        Item newItem = null;

        if (Physics.Raycast(ray, out RaycastHit hit, pickupRange))
        {
            newItem = hit.collider.GetComponent<Item>();
        }

        if (newItem == lookedAtItem)
            return;

        // Restore previous item.
        if (lookedAtRenderer != null)
        {
            lookedAtRenderer.sharedMaterials = originalMaterials;
        }

        lookedAtItem = newItem;
        lookedAtRenderer = null;
        originalMaterials = null;

        // Highlight new item.
        if (lookedAtItem != null)
        {
            lookedAtRenderer = lookedAtItem.GetComponent<Renderer>();

            if (lookedAtRenderer != null)
            {
                originalMaterials = lookedAtRenderer.sharedMaterials;

                Material[] highlightedMaterials = new Material[originalMaterials.Length];

                for (int i = 0; i < highlightedMaterials.Length; i++)
                {
                    highlightedMaterials[i] = highlightedMaterial;
                }

                lookedAtRenderer.sharedMaterials = highlightedMaterials;
            }
        }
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

}
