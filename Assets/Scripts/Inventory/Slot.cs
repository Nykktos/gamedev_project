using UnityEngine;

using TMPro;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class Slot : MonoBehaviour
{
    private ItemSO heldItem;
    private Image iconImage;
    private TextMeshProUGUI itemNameText;

    private void Awake()
    {
        iconImage = transform.GetChild(0).GetComponent<Image>();
        itemNameText = transform.GetChild(1).GetComponent<TextMeshProUGUI>();
    }

    public ItemSO GetItem()
    {
        return heldItem;
    }

    public void SetItem(ItemSO item)
    {
        heldItem = item;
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
        UpdateSlot();
    }

    public bool HasItem()
    {
        return heldItem != null;
    }
}
