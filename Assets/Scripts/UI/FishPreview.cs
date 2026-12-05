using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using Unity.Mathematics;

public class FishPreview : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_Text fishName;
    [SerializeField] private TMP_Text rarityText;
    [SerializeField] private Image rarityBackdrop;
    [SerializeField] private Image fishImage;
    [SerializeField] public TutorialManager TutorialManager;

    [Header("Discovery")]
    [SerializeField] private Image discoveredBackdrop;
    [SerializeField] private TMP_Text discoveredText;

    [Header("Properties")]
    [SerializeField] private TMP_Text familyText;
    [SerializeField] private TMP_Text weightText;
    [SerializeField] private TMP_Text entryText;
    [SerializeField] private TMP_Text valueText;

    [Header("Colors")]
    [SerializeField] private Color discoveredColor = new Color32(121, 153, 85, 255);
    [SerializeField] private Color undiscoveredColor = new Color32(166, 95, 85, 255);
    [SerializeField] private Color unknownColor = new Color32(145, 125, 89, 255);

    [Header("Animation References")]
    [SerializeField] private RectTransform previewPanel;
    [SerializeField] private CanvasGroup previewCanvasGroup;
    [SerializeField] private Image dimBackground;

    [Header("Animation Settings")]
    [SerializeField] private float appearDuration = 0.3f;
    [SerializeField] private float disappearDuration = 0.2f;
    [SerializeField] private float slideDistance = 25f;
    [SerializeField] private float closedScale = 0.9f;
    [SerializeField] private Animator fishAnimator;

    private Vector2 originalPosition;
    private Vector3 originalScale;
    private float originalDimAlpha;
    private bool initialized;
    private bool isClosing;
    private Sequence uiAnimation;

    private void Initialize()
    {
        if (initialized)
            return;

        originalPosition = previewPanel.anchoredPosition;
        originalScale = previewPanel.localScale;
        originalDimAlpha = dimBackground.color.a;

        initialized = true;
    }

    // caughtFish is optional: the inventory passes it so the preview shows THAT fish's weight
    public void Show(FishDefinition fish, FishData caughtFish = null)
    {
        if (fish == null)
            return;

        bool discovered = caughtFish != null || PlayerData.HasDiscoveredFish(fish.ID);

        if (discovered)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.ClickFish);
        }

        // Fish name
        fishName.text = discovered ? fish.FishName : "???";
        fishName.color = Color.black;

        // Fish image
        fishImage.sprite = fish.Icon;

        if (fish.isAnimated)
        {
            fishAnimator.runtimeAnimatorController = fish.AnimationController;
            fishAnimator.Play("FishPreview");
        }

        fishImage.preserveAspect = true;
        fishImage.color = discovered ? Color.white : Color.black;

        // Rarity
        rarityText.text = fish.Rarity.ToString();
        rarityText.color = Color.white;
        rarityBackdrop.color = FishDatabase.GetRarityColor(fish.Rarity);

        // Discovery status
        discoveredText.text = discovered ? "Discovered" : "Undiscovered";
        discoveredText.color = Color.white;
        discoveredBackdrop.color = discovered ? discoveredColor : undiscoveredColor;

        // Properties
        familyText.text = fish.Family.ToString();
        weightText.text = discovered ? $"{fish.MinWeight:0.##} - {fish.MaxWeight:0.##} kg" : "???";
        if (caughtFish != null)
            weightText.text = $"{caughtFish.WEIGHT:0.##} kg";
        entryText.text = discovered ? $"{fish.FishEntry}" : "???";

        float averageWeight = (fish.MinWeight + fish.MaxWeight) / 2f;

        valueText.text = discovered
            ? $"Average price:\n{fish.CalculatePrice(averageWeight)} coins"
            : "???";
        if (caughtFish != null)
            valueText.text = $"Price:\n{fish.CalculatePrice(caughtFish.WEIGHT)} coins";

        Color propertyColor = discovered ? Color.black : unknownColor;

        familyText.color = Color.black;
        weightText.color = propertyColor;
        entryText.color = propertyColor;
        valueText.color = propertyColor;

        OpenAnimation();
    }

    private void OpenAnimation()
    {
        Initialize();
        uiAnimation?.Kill();

        isClosing = false;

        previewPanel.anchoredPosition = originalPosition + Vector2.down * slideDistance;
        previewPanel.localScale = originalScale * closedScale;

        previewCanvasGroup.alpha = 0f;
        previewCanvasGroup.interactable = false;

        Color dimColor = dimBackground.color;
        dimColor.a = 0f;
        dimBackground.color = dimColor;

        gameObject.SetActive(true);

        uiAnimation = DOTween.Sequence();
        uiAnimation.SetUpdate(true);

        uiAnimation.Append(dimBackground.DOFade(originalDimAlpha, appearDuration));
        uiAnimation.Join(previewCanvasGroup.DOFade(1f, appearDuration));
        uiAnimation.Join(previewPanel.DOAnchorPos(originalPosition, appearDuration).SetEase(Ease.OutCubic));
        uiAnimation.Join(previewPanel.DOScale(originalScale, appearDuration).SetEase(Ease.OutBack));

        uiAnimation.OnComplete(() =>
        {
            previewCanvasGroup.interactable = true;
            uiAnimation = null;
        });
    }

    public void Close()
    {
        if (!gameObject.activeSelf || isClosing)
            return;

        Initialize();
        uiAnimation?.Kill();

        isClosing = true;
        previewCanvasGroup.interactable = false;

        uiAnimation = DOTween.Sequence();
        uiAnimation.SetUpdate(true);

        uiAnimation.Append(dimBackground.DOFade(0f, disappearDuration));
        uiAnimation.Join(previewCanvasGroup.DOFade(0f, disappearDuration));
        uiAnimation.Join(previewPanel.DOAnchorPos(originalPosition + Vector2.down * slideDistance, disappearDuration).SetEase(Ease.InCubic));
        uiAnimation.Join(previewPanel.DOScale(originalScale * closedScale, disappearDuration).SetEase(Ease.InCubic));

        uiAnimation.OnComplete(() =>
        {
            uiAnimation = null;
            isClosing = false;
            gameObject.SetActive(false);
        });
    }

    public void CloseImmediate()
    {
        uiAnimation?.Kill();
        uiAnimation = null;
        isClosing = false;

        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        uiAnimation?.Kill();
    }
}