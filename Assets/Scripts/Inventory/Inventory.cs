using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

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
    private void Awake()
    {
        hotbarSlots.AddRange(hotbarObj.GetComponentsInChildren<Slot>());
    }
    void Update()
    {
        DetectLookedAtItem();
        Pickup();
        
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

}
