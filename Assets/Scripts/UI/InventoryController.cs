using UnityEngine;

public class InventoryController : MonoBehaviour
{
    public GameObject inventoryPanel;
    public GameObject itemPrefab;
    public int slotCount;
    public GameObject[] itemPrefabs;

    [SerializeField] private FishDatabase AllFish;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        LoadInventory();
    }

    void LoadInventory()
    {
        // Create inventory slots
        for (int i = 0; i < slotCount; i++)
        {
            Slot slot = Instantiate(
                itemPrefab,
                inventoryPanel.transform
            ).GetComponent<Slot>();

            // Check if we have a fish for this slot
            if (i < PlayerData.Data.Inventory.Fish.Count)
            {
                FishData fishData = PlayerData.Data.Inventory.Fish[i];

                // Retrieve fish definition
                FishDefinition fishDefinition = AllFish.GetFish(fishData.ID);

                Debug.Log(fishDefinition);
                if (fishDefinition == null)
                    continue;

                // Create inventory item
                GameObject item = Instantiate(itemPrefab, slot.transform);

                item.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

                // Set fish icon
                item.GetComponent<UnityEngine.UI.Image>().sprite = fishDefinition.Icon;

                slot.currentItem = item;
            }
        }
    }

    // Update is called once per frame
    void Update()
    {

    }
}
