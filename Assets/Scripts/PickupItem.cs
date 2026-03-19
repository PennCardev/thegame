using UnityEngine;

public class PickupItem : MonoBehaviour
{
    public string itemID; // Unique ID for the item

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            Inventory.Instance.AddItem(itemID);
            Destroy(gameObject);
        }
    }
}
