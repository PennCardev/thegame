using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    public static Inventory Instance;

    private HashSet<string> items = new HashSet<string>();

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void AddItem(string itemID)
    {
        items.Add(itemID);
        Debug.Log($"Item added: {itemID}");
    }

    public bool HasItem(string itemID)
    {
        return items.Contains(itemID);
    }
}
