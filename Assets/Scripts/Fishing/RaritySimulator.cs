using System;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

public class RaritySimulator : MonoBehaviour
{
    [SerializeField] private FishDatabase databse;

    [SerializeField] private TMP_Text RarityLabel;
    [SerializeField] private TMP_Text FishNameLabel;
    [SerializeField] private TMP_Text FishRarityLabel;
    [SerializeField] private Image FishImage;

    [Header("Controller")]
    [SerializeField] private bool Paused = false;
    [SerializeField] private int StopAt = 1000;
    [SerializeField] private bool Reset = false;

    Dictionary<FishRarity, int> RolledRarities;

    private int rolls = 0;
    private string RarityLogged = "";

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        RolledRarities = new Dictionary<FishRarity, int>
        {
            { FishRarity.Common, 0 },
            { FishRarity.Uncommon, 0 },
            { FishRarity.Rare, 0 },
            { FishRarity.Epic, 0 },
            { FishRarity.Legendary, 0 },
            { FishRarity.Mythic, 0 },
        };
    }

    void AddToRarity(FishDefinition fish)
    {
        RolledRarities[fish.Rarity]++;
    }

    void UpdateRarityLabel()
    {
        RarityLogged = "Simulated rolls:\n";
        foreach (var rarity in RolledRarities)
        {
            float percentage = (float)rarity.Value / rolls * 100f;
            RarityLogged += $"{rarity.Key}: {rarity.Value} ({percentage:F2}%)\n";
        }
        RarityLogged += $"{rolls}";

        RarityLabel.text = RarityLogged;
    }

    void UpdateFishNameLabel(FishDefinition fish)
    {
        FishNameLabel.text = fish.FishName;
    }

    void UpdateFishRarityLabelColor(FishDefinition fish)
    {
        FishRarityLabel.color = FishDatabase.GetRarityColor(fish.Rarity);
    }

    void UpdateFishRarityLabel(FishDefinition fish)
    {
        FishRarityLabel.text = fish.Rarity.ToString();
    }

    void UpdateFishIcon(FishDefinition fish)
    {
        FishImage.sprite = fish.Icon;
        FishImage.preserveAspect = true;
    }

    void UpdateFishDisplay(FishDefinition fish)
    {
        UpdateFishRarityLabelColor(fish);
        UpdateFishNameLabel(fish);
        UpdateFishIcon(fish);
        UpdateFishRarityLabel(fish);
    }

    void ResetSimulation()
    {
        Reset = false;
        rolls = 0;
        RolledRarities = new Dictionary<FishRarity, int>
        {
            { FishRarity.Common, 0 },
            { FishRarity.Uncommon, 0 },
            { FishRarity.Rare, 0 },
            { FishRarity.Epic, 0 },
            { FishRarity.Legendary, 0 },
            { FishRarity.Mythic, 0 },
        };
    }

    // Update is called once per frame
    void Update()
    {
        if (Reset) ResetSimulation();
        if (Paused) return;
        if (rolls >= StopAt) return;

        rolls++;
        FishDefinition thisFish = databse.GetRandomFishFromRarity(PlayerData.GetLuckMultiplier());

        UpdateFishDisplay(thisFish);

        AddToRarity(thisFish);
        UpdateRarityLabel();
    }
}
