using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using System.Collections;
using DG.Tweening;

public class FishingCastManager : MonoBehaviour
{
    [Header("References")]
    public GameObject fishingDestination;
    public FishingMinigame fishingMinigame;
    public FishIndexController fishIndexController;

    [Header("Cast Force")]
    public float castForceX = 10f;
    public float castForceY = 8f;

    [Header("Fishing")]
    public float reelDuration = 0.8f;

    [Header("Fish Database")]
    public FishDatabase AllFih;

    [Header("Input")]
    public InputActionReference interactAction;

    [Header("Canvas Output")]
    public Canvas caughtFishCanvas;
    public TMP_Text fishName;
    public TMP_Text fishCategory;
    public TMP_Text fishRarity;
    public Image fishImage;

    [Header("UI Animation")]
    public RectTransform caughtFishPanel;
    public float appearDuration = 0.45f;
    public float disappearDuration = 0.25f;
    public float slideDistance = 70f;

    private CanvasGroup fishCanvasGroup;
    private Vector2 panelOriginalPosition;
    private Sequence uiAnimation;
    private bool isClosingUI = false;

    private Rigidbody rb;
    private Vector3 restingPosition;
    private Quaternion restingRotation;

    private bool isCast = false;
    private bool minigameActive = false;
    private bool isReeling = false;
    private bool onFishCaughtScreen = false;

    public bool WaitingForFish => isCast && !minigameActive && !isReeling;
    public bool FishMinigameActive => minigameActive;

    // indekset må ikke åbnes under minispillet eller caught fish skærmen
    public bool CanOpenFishIndex => !minigameActive && !onFishCaughtScreen && !isClosingUI;

    private void Start()
    {
        fishCanvasGroup = caughtFishCanvas.GetComponent<CanvasGroup>();
        fishCanvasGroup.alpha = 0f;
        fishCanvasGroup.interactable = false;
        fishCanvasGroup.blocksRaycasts = false;

        panelOriginalPosition = caughtFishPanel.anchoredPosition;

        if (fishingDestination == null)
        {
            Debug.LogError("FishingCastManager: Missing destination!");
            enabled = false;
            return;
        }

        rb = fishingDestination.GetComponent<Rigidbody>();

        if (rb == null)
        {
            Debug.LogError("FishingCastManager: Missing Rigidbody!");
            enabled = false;
            return;
        }

        restingPosition = fishingDestination.transform.position;
        restingRotation = fishingDestination.transform.rotation;

        SetRestingState();
    }

    private void Update()
    {
        if (interactAction == null || interactAction.action == null)
            return;

        // museklik under minispillet må ikke trække linen ind
        if (minigameActive || isReeling || isClosingUI)
            return;

        // forhindrer at man fisker ved at klikke rundt i indekset
        if (CanOpenFishIndex && fishIndexController != null && fishIndexController.IsBlockingInput)
            return;

        if (interactAction.action.WasPressedThisFrame())
        {
            if (onFishCaughtScreen)
            {
                HideCaughtFishUI();
            }
            else if (isCast)
            {
                StartReeling(false);
            }
            else
            {
                CastLine();
            }
        }
    }

    private void CastLine()
    {
        if (isCast || isReeling)
            return;

        isCast = true;

        // aktiverer fysik og tyngdekraft
        rb.isKinematic = false;
        rb.useGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        Vector3 direction = fishingDestination.transform.forward * castForceX + Vector3.up * castForceY;

        rb.AddForce(direction, ForceMode.Impulse);

        Debug.Log("Line was cast");
    }

    // kaldes når en partikel har nået krogen
    public bool StartMinigameFromBite()
    {
        if (!WaitingForFish)
            return false;

        if (fishingMinigame == null)
        {
            Debug.LogWarning("FishingCastManager: Missing FishingMinigame!");
            StartReeling(false);
            return false;
        }

        minigameActive = fishingMinigame.BeginMinigame();

        // lukker indekset automatisk når minispillet starter
        if (minigameActive)
        {
            fishIndexController?.Close();
        }
        else
        {
            StartReeling(false);
        }

        return minigameActive;
    }

    public void OnFishCaught()
    {
        if (!isCast || !minigameActive)
            return;

        StartReeling(true);
    }

    private void StartReeling(bool caughtFish)
    {
        if (!isCast || isReeling)
            return;

        if (fishingMinigame != null)
            fishingMinigame.EndMinigame();

        minigameActive = false;

        StartCoroutine(ReelInRoutine(caughtFish));
    }

    public IEnumerator ReelInRoutine(bool caughtFish)
    {
        isReeling = true;

        if (caughtFish && AllFih != null)
        {
            // AllFih.GetFishFromName("Mosasaurus"); 
            FishDefinition fih = AllFih.GetRandomFishFromRarity();

            if (fih != null)
            {
                Debug.Log($"Caught {fih}!");
                FishIndex.RegisterCatch(fih);
                CatchFishUI(fih);
                // Logs the fish that was cought 
                FihType?.Invoke($"Caught {fih}");

                PlayerData.Data.Inventory.Fish.Add(
                new FishData
                {
                    ID = fih.ID,
                    WEIGHT = Random.Range(fih.MinWeight, fih.MaxWeight)
                }
                );

                PlayerData.SaveGameData();
            }
        }

        // stopper fysikken før linen trækkes ind
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.useGravity = false;
        rb.isKinematic = true;

        Vector3 startPosition = rb.position;
        Quaternion startRotation = rb.rotation;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, reelDuration);

        while (elapsed < duration)
        {
            yield return new WaitForFixedUpdate();

            elapsed += Time.fixedDeltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = Mathf.SmoothStep(0f, 1f, t);

            rb.MovePosition(Vector3.Lerp(startPosition, restingPosition, t));
            rb.MoveRotation(Quaternion.Slerp(startRotation, restingRotation, t));
        }

        SetRestingState();
    }

    private void SetRestingState()
    {
        isCast = false;
        minigameActive = false;
        isReeling = false;

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.useGravity = false;
        rb.isKinematic = true;

        rb.position = restingPosition;
        rb.rotation = restingRotation;
    }

    private void CatchFishUI(FishDefinition fih)
    {
        fishName.SetText(fih.name);
        fishCategory.SetText(fih.Family.ToString());
        fishRarity.SetText(fih.Rarity.ToString());
        fishRarity.color = FishDatabase.GetRarityColor(fih.Rarity);

        fishImage.sprite = fih.Icon;
        fishImage.preserveAspect = true;

        // holder fiskens originale proportioner
        if (fih.Icon != null)
        {
            RectTransform rect = fishImage.rectTransform;

            float height = 330f;
            float aspectRatio = fih.Icon.rect.width / fih.Icon.rect.height;

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, height * aspectRatio);
        }

        ShowCaughtFishUI(fih);
    }

    private void ShowCaughtFishUI(FishDefinition fih)
    {
        uiAnimation?.Kill();

        // sørger for at indekset er lukket
        onFishCaughtScreen = true;
        fishIndexController?.Close();

        // aktiverer interaktion med ui
        fishCanvasGroup.interactable = true;
        fishCanvasGroup.blocksRaycasts = true;

        fishCanvasGroup.alpha = 0f;
        caughtFishPanel.anchoredPosition = panelOriginalPosition + Vector2.down * slideDistance;
        caughtFishPanel.localScale = Vector3.one * 0.85f;
        fishImage.rectTransform.localScale = Vector3.one;

        uiAnimation = DOTween.Sequence();

        uiAnimation.Append(fishCanvasGroup.DOFade(1f, appearDuration));
        uiAnimation.Join(caughtFishPanel.DOAnchorPos(panelOriginalPosition, appearDuration).SetEase(Ease.OutCubic));
        uiAnimation.Join(caughtFishPanel.DOScale(1f, appearDuration).SetEase(Ease.OutBack));
        uiAnimation.Insert(appearDuration, fishImage.rectTransform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.2f, 3, 0.5f));

        Debug.Log(fih.Rarity);
        RarityManager.Instance.Play(fih.Rarity);
        FihRarity?.Invoke($"{fih.Rarity}");

        onFishCaughtScreen = true;
    }

    private void HideCaughtFishUI()
    {
        uiAnimation?.Kill();
        isClosingUI = true;

        // forhindrer usynligt ui i at blokere museklik
        fishCanvasGroup.interactable = false;
        fishCanvasGroup.blocksRaycasts = false;

        uiAnimation = DOTween.Sequence();

        uiAnimation.Append(fishCanvasGroup.DOFade(0f, disappearDuration));
        uiAnimation.Join(caughtFishPanel.DOAnchorPos(panelOriginalPosition + Vector2.up * slideDistance, disappearDuration).SetEase(Ease.InCubic));
        uiAnimation.Join(caughtFishPanel.DOScale(0.9f, disappearDuration).SetEase(Ease.InCubic));

        uiAnimation.OnComplete(() =>
        {
            onFishCaughtScreen = false;
            isClosingUI = false;
            caughtFishPanel.anchoredPosition = panelOriginalPosition;
            caughtFishPanel.localScale = Vector3.one;
        });
    }

    //event for logging the type of fih
    public event FihTypeHandler FihType;
    public delegate void FihTypeHandler(string type);
    // -//- rarity
    public event FihRarityHandler FihRarity;
    public delegate void FihRarityHandler(string rareity);
}