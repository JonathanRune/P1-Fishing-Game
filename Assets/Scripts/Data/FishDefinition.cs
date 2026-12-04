
using UnityEngine;

[CreateAssetMenu(menuName = "Fishing/Fish")]
public class FishDefinition : ScriptableObject
{
    [Header("Identity")]

    [Tooltip("Unique identifier used in code and save data. Example: FISH_001.")]
    public string ID;

    [Tooltip("The fish's display name.")]
    public string FishName;

    [Tooltip("The fish's fishdex entry.")]
    public string FishEntry;


    [Header("Art Style")]

    [Tooltip("The primary artistic medium or visual style used to illustrate this fish.")]
    public FishStyleFamily Family;

    [Tooltip("The specific variation of the selected art style. Example: Sticker, Doodle or CelShaded.")]
    public FishStyleVariant[] Variants;


    [Header("Appearance")]
    [Tooltip("The fish's icon, used in inventory, menus and collections.")]
    public Sprite Icon;


    [Header("Stats")]

    [Tooltip("Minimum possible weight in kilograms.")]
    public float MinWeight;

    [Tooltip("Maximum possible weight in kilograms.")]
    public float MaxWeight;

    [Tooltip("Base selling price before modifiers.")]
    public float BaseValue;

    [Tooltip("Encounter probability. Lower values represent rarer fish.")]
    public FishRarity Rarity;


    [Header("Fishing")]
    [Tooltip("How the fish behaves when catching.")]
    public FishStyleTraits Trait;

    [Tooltip("Difficulty of catching this fish. Higher values mean more challenging fish.")]
    [Range(0f, 1f)]
    public float CatchDifficulty;

    [Header("Animation")]
    public bool isAnimated;
    public AnimationClip Animation;
    public RuntimeAnimatorController AnimationController;

    public float CalculatePrice(float weight)
    {
        float multiplier = Mathf.Lerp(
            0.5f,
            1.5f,
            Mathf.InverseLerp(MinWeight, MaxWeight, weight)
        );

        return Mathf.Ceil(BaseValue * multiplier);
    }
}
