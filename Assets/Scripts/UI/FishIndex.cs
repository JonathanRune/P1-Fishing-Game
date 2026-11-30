using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FishIndex : MonoBehaviour
{
    [Header("Database")]
    [SerializeField] private FishDatabase fishDatabase;

    [Header("UI References")]
    [SerializeField] private Transform content;
    [SerializeField] private FishIndexEntry fishCardPrefab;
    [SerializeField] private TMP_Text discoveredText;
    [SerializeField] private TMP_Dropdown filterDropdown;
    [SerializeField] private FishPreview fishPreview;

    private List<FishRarity> rarities = new();
    private List<string> families = new();

    private void OnEnable()
    {
        PopulateDropdown();

        filterDropdown.onValueChanged.AddListener(ChangeFilter);

        RefreshIndex();
    }

    private void OnDisable()
    {
        filterDropdown.onValueChanged.RemoveListener(ChangeFilter);
    }

    private void PopulateDropdown()
    {
        rarities = Enum.GetValues(typeof(FishRarity)).Cast<FishRarity>().ToList();

        families = fishDatabase.Fish
            .Where(fish => fish != null)
            .Select(fish => fish.Family.ToString())
            .Distinct()
            .OrderBy(family => family)
            .ToList();

        List<string> options = new() { "All Fish" };

        foreach (FishRarity rarity in rarities)
        {
            options.Add(rarity.ToString());
        }

        foreach (string family in families)
        {
            options.Add(FormatFamilyName(family));
        }

        filterDropdown.ClearOptions();
        filterDropdown.AddOptions(options);
        filterDropdown.SetValueWithoutNotify(0);
        filterDropdown.RefreshShownValue();
    }

    private string FormatFamilyName(string family)
    {
        return family switch
        {
            "Pixel" => "Pixel Art",
            "PixelArt" => "Pixel Art",
            "IRL" => "Realistic",
            _ => family.Replace("_", " ")
        };
    }

    private void ChangeFilter(int value)
    {
        RefreshIndex();

        ScrollRect scrollRect = content.GetComponentInParent<ScrollRect>();

        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.StopMovement();
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    public void RefreshIndex()
    {
        if (fishPreview != null)
            fishPreview.Close();

        // Remove existing fish cards
        foreach (Transform child in content)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        var allFish = fishDatabase.Fish.Where(fish => fish != null).ToList();

        IEnumerable<FishDefinition> filteredFish = allFish;

        int selected = filterDropdown.value;

        // Filter by rarity
        if (selected > 0 && selected <= rarities.Count)
        {
            FishRarity rarity = rarities[selected - 1];

            filteredFish = filteredFish.Where(fish => fish.Rarity == rarity);
        }

        // Filter by family
        else if (selected > rarities.Count)
        {
            int familyIndex = selected - rarities.Count - 1;

            if (familyIndex < families.Count)
            {
                string family = families[familyIndex];

                filteredFish = filteredFish.Where(fish => fish.Family.ToString() == family);
            }
        }

        // Sort fish by rarity and name
        var sortedFish = filteredFish
            .OrderBy(fish => fish.Rarity)
            .ThenBy(fish => fish.name)
            .ToList();

        // Generate fish cards
        foreach (FishDefinition fish in sortedFish)
        {
            bool discovered = IsDiscovered(fish);

            FishIndexEntry card = Instantiate(fishCardPrefab, content);
            card.Setup(fish, discovered, fishPreview);
        }

        // Update overall discovery progress
        int discoveredCount = allFish.Count(IsDiscovered);

        discoveredText.text = $"Discovered: {discoveredCount}/{allFish.Count}";
    }

    public static bool IsDiscovered(FishDefinition fish)
    {
        return PlayerPrefs.GetInt("FishDiscovered_" + fish.ID, 0) == 1;
    }

    public static void RegisterCatch(FishDefinition fish)
    {
        if (fish == null || IsDiscovered(fish))
            return;

        PlayerPrefs.SetInt("FishDiscovered_" + fish.ID, 1);
        PlayerPrefs.Save();
    }
}