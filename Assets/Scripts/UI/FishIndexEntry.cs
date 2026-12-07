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
    [SerializeField] private TMP_Text weightText; // optional: only used in the inventory

    private FishDefinition currentFish;
    private FishData currentCaught;
    private FishPreview preview;

    // caught is optional: the inventory passes it, the fish index doesn't
    public void Setup(FishDefinition fish, bool discovered, FishPreview fishPreview, FishData caught = null)
    {
        currentFish = fish;
        currentCaught = caught;
        preview = fishPreview;

        // vægt (kun i inventory)
        if (weightText != null)
        {
            weightText.gameObject.SetActive(caught != null);

            if (caught != null)
                weightText.text = $"{caught.WEIGHT:0.##} kg";
        }

        // navn
        nameText.text = discovered ? fish.FishName : "???";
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
            preview.Show(currentFish, currentCaught);
    }
}