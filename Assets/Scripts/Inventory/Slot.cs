using UnityEngine;

using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Slot : MonoBehaviour
{
    private ItemSO heldItem;
    private Image iconImage;
    private TextMeshProUGUI itemNameText;
    private ItemPickup sourcePickup;
    

    private void Awake()
    {
        iconImage = transform.GetChild(0).GetComponent<Image>();
        itemNameText = transform.GetChild(1).GetComponent<TextMeshProUGUI>();
    }

    public ItemSO GetItem()
    {
        return heldItem;
    }

    public ItemPickup GetSourcePickup() { return sourcePickup; }

    public void SetItem(ItemSO item, ItemPickup source = null)
    {
        heldItem = item;
        sourcePickup = source;
    }

    public void UpdateSlot()
    {
        if(heldItem != null)
        {
            iconImage.enabled = true;
            iconImage.sprite = heldItem.icon;
            itemNameText.text = heldItem.itemName;
        }
        else
        {
            iconImage.enabled = false;
            itemNameText.text = "";
        }
    }

    public void ClearSlot()
    {
        heldItem = null;
        sourcePickup = null;
        UpdateSlot();
    }

    public bool HasItem()
    {
        return heldItem != null;
    }

}
