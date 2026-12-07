using UnityEngine;

public class InventoryController : MonoBehaviour
{
    public GameObject inventoryPanel;   // parent with the Grid Layout Group
    public GameObject itemPrefab;       // your existing fish card prefab (has FishIndexEntry)

    [SerializeField] private FishDatabase AllFish;
    [SerializeField] private FishPreview fishPreview; // click a fish to see details
    [SerializeField] private GameObject inventoryUI;
    public bool IsBlockingInput => inventoryUI.activeInHierarchy;

    void OnEnable()
    {
        PlayerData.OnInventoryChanged += RefreshInventory;
        RefreshInventory();
    }

    void OnDisable()
    {
        PlayerData.OnInventoryChanged -= RefreshInventory;

        if (fishPreview != null)
            fishPreview.CloseImmediate();
    }

    public void RefreshInventory()
    {
        // Remove old items
        foreach (Transform child in inventoryPanel.transform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // One card per caught fish
        foreach (FishData fishData in PlayerData.Data.Inventory.Fish)
        {
            FishDefinition fishDefinition = AllFish.GetFish(fishData.ID);

            if (fishDefinition == null)
            {
                Debug.LogWarning($"No FishDefinition found for ID '{fishData.ID}'");
                continue;
            }

            GameObject item = Instantiate(itemPrefab, inventoryPanel.transform);
            item.GetComponent<FishIndexEntry>().Setup(fishDefinition, true, fishPreview, fishData);
        }
    }
}