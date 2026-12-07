using UnityEngine;
using System.Linq;
using TMPro;

public class InventoryController : MonoBehaviour
{
    public GameObject inventoryPanel;
    public GameObject itemPrefab;

    [SerializeField] private FishDatabase AllFish;
    [SerializeField] private FishPreview fishPreview;

    [Header("Sorting")]
    [SerializeField] private TMP_Dropdown sortDropdown;

    public enum SortType
    {
        Newest,
        Oldest,
        HighestRarity,
        LowestRarity,
        HighestWeight,
        LowestWeight,
        HighestValue,
        LowestValue,
        Name
    }

    private SortType currentSort = SortType.Newest;

    void OnEnable()
    {
        PlayerData.OnInventoryChanged += RefreshInventory;

        if (sortDropdown != null)
            sortDropdown.onValueChanged.AddListener(SetSort);

        RefreshInventory();
    }

    void OnDisable()
    {
        PlayerData.OnInventoryChanged -= RefreshInventory;

        if (sortDropdown != null)
            sortDropdown.onValueChanged.RemoveListener(SetSort);

        if (fishPreview != null)
            fishPreview.CloseImmediate();
    }

    public void SetSort(int index)
    {
        currentSort = (SortType)index;
        RefreshInventory();
    }

    public void RefreshInventory()
    {
        // Remove old items
        foreach (Transform child in inventoryPanel.transform)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // Get inventory data and corresponding definitions
        var items = PlayerData.Data.Inventory.Fish
            .Select(fish => new
            {
                Data = fish,
                Definition = AllFish.GetFish(fish.ID)
            })
            .Where(item => item.Definition != null);

        // Sort inventory
        switch (currentSort)
        {
            case SortType.Newest:
                items = items.Reverse();
                break;

            case SortType.Oldest:
                break;

            case SortType.HighestRarity:
                items = items.OrderByDescending(
                    item => item.Definition.Rarity);
                break;

            case SortType.LowestRarity:
                items = items.OrderBy(
                    item => item.Definition.Rarity);
                break;

            case SortType.HighestWeight:
                items = items.OrderByDescending(
                    item => item.Data.WEIGHT);
                break;

            case SortType.LowestWeight:
                items = items.OrderBy(
                    item => item.Data.WEIGHT);
                break;

            case SortType.HighestValue:
                items = items.OrderByDescending(
                    item => item.Definition.CalculatePrice(
                        item.Data.WEIGHT));
                break;

            case SortType.LowestValue:
                items = items.OrderBy(
                    item => item.Definition.CalculatePrice(
                        item.Data.WEIGHT));
                break;

            case SortType.Name:
                items = items.OrderBy(
                    item => item.Definition.FishName);
                break;
        }

        // Generate sorted inventory cards
        foreach (var fish in items)
        {
            GameObject item = Instantiate(
                itemPrefab,
                inventoryPanel.transform
            );

            item.GetComponent<FishIndexEntry>().Setup(
                fish.Definition,
                true,
                fishPreview,
                fish.Data
            );
        }
    }
}