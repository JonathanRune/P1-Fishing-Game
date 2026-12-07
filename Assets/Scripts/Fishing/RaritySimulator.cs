
using System;
using System.Collections.Generic;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.UI;

public class RaritySimulator : MonoBehaviour
{
    [SerializeField] private FishDatabase database;

    [SerializeField] private TMP_Text RarityLabel;
    [SerializeField] private TMP_Text FishNameLabel;
    [SerializeField] private TMP_Text FishRarityLabel;
    [SerializeField] private Image FishImage;

    [Header("Controller")]
    [SerializeField] private bool Paused = true;
    [SerializeField] private int StopAt = 1000;
    [SerializeField] private bool Reset = false;
    [SerializeField] private int ParallelRolls = 1;

    private Dictionary<FishRarity, int> RolledRarities;

    private int rolls = 0;
    private string RarityLogged = "";
    private float profit = 0;

    void Start()
    {
        InitializeSimulation();
    }

    private void InitializeSimulation()
    {
        RolledRarities = new Dictionary<FishRarity, int>
        {
            { FishRarity.Common, 0 },
            { FishRarity.Uncommon, 0 },
            { FishRarity.Rare, 0 },
            { FishRarity.Epic, 0 },
            { FishRarity.Legendary, 0 },
            { FishRarity.Mythic, 0 }
        };
    }

    private void AddToRarity(FishDefinition fish)
    {
        if (fish == null)
            return;

        RolledRarities[fish.Rarity]++;
    }

    private void UpdateRarityLabel()
    {
        RarityLogged = "Simulated rolls:\n";

        foreach (var rarity in RolledRarities)
        {
            float percentage = rolls > 0
                ? (float)rarity.Value / rolls * 100f
                : 0f;

            RarityLogged +=
                $"{rarity.Key}: {rarity.Value} ({percentage:F2}%)\n";
        }

        RarityLogged += $"Total: {rolls} \nProfit: {profit}";

        RarityLabel.text = RarityLogged;
    }

    private void UpdateFishNameLabel(FishDefinition fish)
    {
        FishNameLabel.text = fish.FishName;
    }

    private void UpdateFishRarityLabelColor(FishDefinition fish)
    {
        FishRarityLabel.color = FishDatabase.GetRarityColor(fish.Rarity);
    }

    private void UpdateFishRarityLabel(FishDefinition fish)
    {
        FishRarityLabel.text = fish.Rarity.ToString();
    }

    private void UpdateFishIcon(FishDefinition fish)
    {
        FishImage.sprite = fish.Icon;
        FishImage.preserveAspect = true;
    }

    private void UpdateFishDisplay(FishDefinition fish)
    {
        if (fish == null)
            return;

        UpdateFishRarityLabelColor(fish);
        UpdateFishNameLabel(fish);
        UpdateFishIcon(fish);
        UpdateFishRarityLabel(fish);
    }

    private void ResetSimulation()
    {
        Reset = false;
        rolls = 0;
        profit = 0;

        InitializeSimulation();
        UpdateRarityLabel();
    }

    void Update()
    {
        if (Reset)
            ResetSimulation();

        if (Paused || rolls >= StopAt)
            return;

        int rollsThisFrame = Mathf.Min(
            ParallelRolls,
            StopAt - rolls
        );

        for (int i = 0; i < rollsThisFrame; i++)
        {
            FishDefinition thisFish = database.GetRandomFishFromRarity(
                PlayerData.GetLuckMultiplier()
            );

            if (thisFish == null)
                continue;

            float WEIGHT = UnityEngine.Random.Range(
                    thisFish.MinWeight,
                    thisFish.MaxWeight
                );
            profit += thisFish.CalculatePrice(WEIGHT);

            AddToRarity(thisFish);
            UpdateFishDisplay(thisFish);

            rolls++;
        }

        UpdateRarityLabel();
    }
}