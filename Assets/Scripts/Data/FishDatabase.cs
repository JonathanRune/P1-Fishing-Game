using UnityEngine;
using System.Collections.Generic;
using Unity.IO.LowLevel.Unsafe;

[CreateAssetMenu(menuName = "Fishing/Fish Database")]
public class FishDatabase : ScriptableObject
{
    public List<FishDefinition> Fish;

    [SerializeField]
    public Dictionary<string, List<float>> Rarities = new Dictionary<string, List<float>>();

    public FishDefinition GetFish(string id)
    {
        return Fish.Find(fish => fish.ID == id);
    }

    public FishDefinition GetRandomFishFromRarity()
    {
        float roll = Random.value;

        Debug.Log($"Roll: {roll}");
        FishRarity rarity = roll switch
        {
            <= 0.5f => FishRarity.Common,
            <= 0.79f => FishRarity.Uncommon,
            <= 0.94f => FishRarity.Rare,
            <= 0.99f => FishRarity.Epic,
            _ => FishRarity.Legendary,
        };

        List<FishDefinition> availableFish = Fish.FindAll(fish => fish.Rarity == rarity);

        if (availableFish.Count == 0)
        {
            return null;
        }

        return availableFish[Random.Range(0, availableFish.Count)];
    }

    public FishDefinition GetFishFromName(string fishName)
    {
        return Fish.Find(fish => fish.FishName == fishName);
    }

    public void GiveAllFish()
    {
        foreach (FishDefinition fih in Fish)
        {
            FishIndex.RegisterCatch(fih);
            PlayerData.Data.Inventory.Fish.Add(
                   new FishData
                   {
                       ID = fih.ID,
                       WEIGHT = Random.Range(fih.MinWeight, fih.MaxWeight)
                   }
            );
        }

        PlayerData.SaveGameData();
    }

    public static Color GetRarityColor(FishRarity rarity)
    {
        return rarity switch
        {
            FishRarity.Common => new Color32(153, 153, 153, 255),
            FishRarity.Uncommon => new Color32(121, 153, 85, 255),
            FishRarity.Rare => new Color32(93, 140, 194, 255),
            FishRarity.Epic => new Color32(146, 92, 177, 255),
            FishRarity.Legendary => new Color32(193, 123, 44, 255),
            _ => Color.white
        };
    }
}

public enum FishRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}
