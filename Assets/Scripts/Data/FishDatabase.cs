
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Fishing/Fish Database")]
public class FishDatabase : ScriptableObject
{
    public List<FishDefinition> Fish;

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
}

public enum FishRarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary
}
