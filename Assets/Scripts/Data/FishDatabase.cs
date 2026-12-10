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

    [SerializeField]
    private List<RarityWeight> RarityWeights = new List<RarityWeight>
    {
        new RarityWeight { Rarity = FishRarity.Common,    Weight = 50f,  LuckMultiplier = 0f },
        new RarityWeight { Rarity = FishRarity.Uncommon,  Weight = 29f,  LuckMultiplier = 0.1f },
        new RarityWeight { Rarity = FishRarity.Rare,      Weight = 15f,  LuckMultiplier = 0.2f },
        new RarityWeight { Rarity = FishRarity.Epic,      Weight = 5f,   LuckMultiplier = 0.3f },
        new RarityWeight { Rarity = FishRarity.Legendary, Weight = 1f,   LuckMultiplier = 0.4f },
        new RarityWeight { Rarity = FishRarity.Mythic,    Weight = 0.1f, LuckMultiplier = 0.5f }
    };

    public FishDefinition GetRandomFishFromRarity(float luckBoost = 1f)
    {
        float totalWeight = 0f;

        foreach (RarityWeight rarity in RarityWeights)
        {
            totalWeight += GetAdjustedWeight(rarity, luckBoost);
        }

        float roll = Random.Range(0f, totalWeight);

        foreach (RarityWeight rarity in RarityWeights)
        {
            float weight = GetAdjustedWeight(rarity, luckBoost);

            roll -= weight;

            if (roll <= 0f)
            {
                return GetRandomFishOfRarity(rarity.Rarity);
            }
        }

        return null;
    }


    private float GetAdjustedWeight(
    RarityWeight rarity,
    float luckBoost)
    {
        if (luckBoost <= 1f)
            return rarity.Weight;

        float multiplier = rarity.LuckMultiplier * (luckBoost - 1f);

        return rarity.Weight * (1f + multiplier);
    }

    private FishDefinition GetRandomFishOfRarity(FishRarity rarity)
    {
        List<FishDefinition> availableFish =
            Fish.FindAll(fish => fish.Rarity == rarity);

        if (availableFish.Count == 0)
            return null;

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
            FishRarity.Mythic => new Color32(245, 64, 64, 255),
            _ => Color.white
        };
    }
}

[System.Serializable]
public class RarityWeight
{
    public FishRarity Rarity;
    public float Weight;
    public float LuckMultiplier = 1f;
}

public enum FishRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,
    Mythic
}
