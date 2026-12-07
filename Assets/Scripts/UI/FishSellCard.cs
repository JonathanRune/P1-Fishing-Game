using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SellFishCard : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image fishIcon;
    [SerializeField] private TMP_Text fishName;
    [SerializeField] private TMP_Text fishRarity;
    [SerializeField] private Image fishRarityBackdrop;
    [SerializeField] private TMP_Text fishWeight;
    [SerializeField] private TMP_Text fishValue;
    [SerializeField] private Button sellButton;

    public void Setup(
        FishDefinition definition,
        FishData fish,
        Action onSell)
    {
        fishIcon.sprite = definition.Icon;

        fishName.text = definition.FishName;

        fishRarity.text = definition.Rarity.ToString();
        fishRarityBackdrop.color = FishDatabase.GetRarityColor(
            definition.Rarity
        );

        fishWeight.text = $"{fish.WEIGHT:0.00} kg";

        int price = Mathf.RoundToInt(
            definition.CalculatePrice(fish.WEIGHT)
        );

        fishValue.text = $"{price}";

        sellButton.onClick.RemoveAllListeners();

        sellButton.onClick.AddListener(() =>
        {
            onSell?.Invoke();
        });
    }
}