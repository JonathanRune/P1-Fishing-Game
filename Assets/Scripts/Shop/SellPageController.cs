using UnityEngine;
using TMPro;

public class SellPageController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FishDatabase fishDatabase;
    [SerializeField] private SellFishCard cardPrefab;
    [SerializeField] private Transform content;
    [SerializeField] private TMP_Text doubloonsLabel;

    private void OnEnable()
    {
        PlayerData.OnInventoryChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        PlayerData.OnInventoryChanged -= Refresh;
    }

    public void Refresh()
    {
        // Remove existing cards
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // Generate a card for every fish
        foreach (FishData fish in PlayerData.Data.Inventory.Fish)
        {
            FishDefinition definition = fishDatabase.GetFish(fish.ID);

            if (definition == null)
                continue;

            SellFishCard card = Instantiate(cardPrefab, content);

            card.Setup(definition, fish, () =>
            {
                PlayerData.SellFish(fish, fishDatabase);
            });
        }

        UpdateDoubloons();
    }

    private void UpdateDoubloons()
    {
        if (doubloonsLabel != null)
        {
            doubloonsLabel.text =
                PlayerData.Data.Doubloons.ToString();
        }
    }

    public void SellAll()
    {
        PlayerData.SellAllFish(fishDatabase);
    }
}