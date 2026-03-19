using UnityEngine;

public class Chest : MonoBehaviour
{
    public string requiredItemID; // The item needed to unlock
    public GameObject chestContents; // The reward inside the chest
    private bool isUnlocked = false;

    public void Interact()
    {
        if (isUnlocked)
        {
            Debug.Log("Chest already unlocked.");
            return;
        }

        if (Inventory.Instance.HasItem(requiredItemID))
        {
            UnlockChest();
        }
        else
        {
            Debug.Log("Chest is locked. You need the key item.");
        }
    }

    private void UnlockChest()
    {
        isUnlocked = true;
        Debug.Log("Chest unlocked!");
        // Play unlock animation or sound here

        if (chestContents != null)
            chestContents.SetActive(true);
    }
}
