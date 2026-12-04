using UnityEngine;

[CreateAssetMenu(fileName = "Item", menuName = "NewItem")]

public class ItemSO : ScriptableObject
{
    public string itemID;
    public string itemName;
    public Sprite icon;
    public GameObject itemPrefab;
    public GameObject handItemPrefab;
}
