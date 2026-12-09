using System;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using TMPro;

public class ShopController : MonoBehaviour
{
    [Header("Shop Settings")]
    [SerializeField] private float luckBoost = 0.25f;
    [SerializeField] private float speedBoost = 1f;
    [SerializeField] private float catchBoost = 0.05f;

    [Header("References")]
    [SerializeField] private RectTransform panel;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text[] multiplierLabels;
    [SerializeField] private TMP_Text[] buyLabels;
    [SerializeField] private TutorialManager TutorialManager;

    [Header("Audio References")]
    [SerializeField] private AudioClip uiOpenSound;
    [SerializeField] private AudioClip uiCloseSound;
    [SerializeField] private AudioSource audioSource;

    [Header("Script References")]
    [SerializeField] private FishIndexController fishIndexController;

    [Header("Animation")]
    [SerializeField] private float appearDuration = 0.45f;
    [SerializeField] private float slideDistance = 70f;
    [SerializeField] private float closedScale = 0.85f;

    [Header("Shop Pages")]
    [SerializeField] private GameObject buyPage;
    [SerializeField] private GameObject sellPage;

    private enum ShopPage
    {
        Buy,
        Sell
    }

    private ShopPage currentPage = ShopPage.Buy;

    private Sequence uiAnimation;

    private Vector2 originalPosition;
    private Vector3 originalScale;

    private bool canOpenShop = false;
    private bool IsOpen = false;

    public bool IsBlockingInput => IsOpen;

    private void SetPage(ShopPage page)
    {
        currentPage = page;

        bool showBuy = page == ShopPage.Buy;
        bool showSell = page == ShopPage.Sell;

        if (buyPage.activeSelf != showBuy)
            buyPage.SetActive(showBuy);

        if (sellPage.activeSelf != showSell)
            sellPage.SetActive(showSell);
    }

    public void ShowBuyPage()
    {
        SetPage(ShopPage.Buy);
    }

    public void ShowSellPage()
    {
        SetPage(ShopPage.Sell);
    }

    private void Awake()
    {
        // gemmer panelets originale position og størrelse
        originalPosition = panel.anchoredPosition;
        originalScale = panel.localScale;

        // skjuler shop ui når spillet starter
        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        panel.anchoredPosition = originalPosition + Vector2.down * slideDistance;
        panel.localScale = originalScale * closedScale;

        // opretter animationen til åbning og lukning
        uiAnimation = DOTween.Sequence();

        uiAnimation.Append(canvasGroup.DOFade(1f, appearDuration));
        uiAnimation.Join(panel.DOAnchorPos(originalPosition, appearDuration).SetEase(Ease.OutCubic));
        uiAnimation.Join(panel.DOScale(originalScale, appearDuration).SetEase(Ease.OutBack));

        // gør det muligt at genbruge animationen i begge retninger
        uiAnimation.SetAutoKill(false);
        uiAnimation.SetUpdate(true);
        uiAnimation.Pause();
    }

    private void Start()
    {
        UpdateMultiplierLabels();
        ShowBuyPage();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            canOpenShop = true;
            TutorialManager.AdvanceTutorial(TutorialConditions.Booth);
            Toggle();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            canOpenShop = false;
            TutorialManager.AdvanceTutorial(TutorialConditions.BoothClose);
            Toggle();
        }
    }

    void Update()
    {
        // lukker indekset hvis spilleren ikke længere må have det åbent
        if (!canOpenShop)
        {
            Close();
        }

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    public void Toggle()
    {
        if (IsOpen)
            Close();
        else
            Open();
    }

    public void Open()
    {
        // tjekker om spilleren må åbne indekset
        if (IsOpen || !canOpenShop)
            return;

        // lukker fiskeindexet hvis det allerede er åbent
        if (fishIndexController != null && fishIndexController.IsOpen)
            fishIndexController.Close();

        IsOpen = true;

        audioSource.PlayOneShot(uiOpenSound);

        // frigør og viser musen så spilleren kan interagere med indekset
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        uiAnimation.PlayForward();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;

        audioSource.PlayOneShot(uiCloseSound);

        // låser og skjuler musen igen når indekset lukkes
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // stopper ui interaktion med det samme selvom animationen stadig kører
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        uiAnimation.PlayBackwards();
    }

    private void OnDestroy()
    {
        // fjerner animationen når objektet bliver ødelagt
        uiAnimation?.Kill();
    }

    public void BoostLuck()
    {
        if (PlayerData.RemoveCoins(PlayerData.GetLuckUpgradePrice()))
        {
            float currentLuck = PlayerData.GetLuckMultiplier();
            PlayerData.SetLuckMultiplier(currentLuck + luckBoost);
            UpdateMultiplierLabels();
        }
    }

    public void BoostFishingSpeed()
    {
        if (PlayerData.RemoveCoins(PlayerData.GetSpeedUpgradePrice()))
        {
            float currentSpeed = PlayerData.GetFishSpeedMultiplier();
            PlayerData.SetFishSpeedMultiplier(currentSpeed + speedBoost);
            UpdateMultiplierLabels();
        }
    }

    public void BoostCatchSpeed()
    {
        if (PlayerData.RemoveCoins(PlayerData.GetCatchUpgradePrice()))
        {
            float currentSpeed = PlayerData.GetCatchSpeedMultiplier();
            PlayerData.SetCatchSpeedMultiplier(currentSpeed + catchBoost);
            UpdateMultiplierLabels();
        }
    }

    void UpdateMultiplierLabels()
    {
        foreach (TMP_Text label in multiplierLabels)
        {
            string labelName = label.name;
            if (labelName.Contains("Luck"))
            {
                label.SetText($"Multiplier: {PlayerData.GetLuckMultiplier()}x");
            }
            else if (labelName.Contains("Speed"))
            {
                label.SetText($"Seconds Saved: {PlayerData.GetFishSpeedMultiplier()}");
            }
            else if (labelName.Contains("Catch"))
            {
                label.SetText($"Multiplier: {1f + (PlayerData.GetCatchSpeedMultiplier() - 0.05):0.00}x");
            }
        }

        foreach (TMP_Text label in buyLabels)
        {
            string labelName = label.name;
            if (labelName.Contains("Luck"))
            {
                label.SetText($"Buy - {PlayerData.GetLuckUpgradePrice()}");
            }
            else if (labelName.Contains("Speed"))
            {
                label.SetText($"Buy - {PlayerData.GetSpeedUpgradePrice()}");
            }
            else if (labelName.Contains("Catch"))
            {
                label.SetText($"Buy - {PlayerData.GetCatchUpgradePrice()}");
            }
        }
    }
}
