using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class FishIndexEntry : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private Image rarityBackdrop;
    [SerializeField] private Image fishImage;
    [SerializeField] private Button fishButton;

    private FishDefinition currentFish;
    private FishPreview preview;

    public void Setup(FishDefinition fish, bool discovered, FishPreview fishPreview)
    {
        currentFish = fish;
        preview = fishPreview;

        // navn
        nameText.text = discovered ? fish.name : "???";
        nameText.color = Color.black;

        // rarity
        rarityText.text = fish.Rarity.ToString();
        rarityText.color = Color.white;
        rarityBackdrop.color = FishDatabase.GetRarityColor(fish.Rarity);

        // fish image
        fishImage.sprite = fish.Icon;
        fishImage.preserveAspect = true;
        fishImage.color = discovered ? Color.white : Color.black;

        // knap
        fishButton.onClick.RemoveListener(OpenPreview);
        fishButton.onClick.AddListener(OpenPreview);
    }

    private void OpenPreview()
    {
        
        if (preview != null)
            preview.Show(currentFish);
    }
}