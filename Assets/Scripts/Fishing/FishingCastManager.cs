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
    public TutorialManager TutorialManager;
    public PlayerMovement PlayerMovement;
    public OceanProximity oceanProximity;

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
    [Min(0.1f)] public float caughtFishAutoCloseDelay = 5f;

    [SerializeField] private float castDelay = 0.25f;

    private bool isCasting;

    private float caughtFishTimer;

    private CanvasGroup fishCanvasGroup;
    private Vector2 panelOriginalPosition;
    private Sequence uiAnimation;
    private bool isClosingUI = false;

    // gemmer krogens rigidbody og den position den skal vende tilbage til
    private Rigidbody rb;
    private Vector3 restingPosition;
    private Quaternion restingRotation;

    [SerializeField] private GameObject hookParent;

    // holder styr på hvilken del af fiskeriet spilleren er i
    private bool isCast = false;
    private bool minigameActive = false;
    private bool isReeling = false;
    private bool onFishCaughtScreen = false;

    // fortæller andre scripts om spilleren venter på at en fisk bider
    public bool WaitingForFish => isCast && !minigameActive && !isReeling;
    public bool FishMinigameActive => minigameActive;

    // fortæller hook'en hvilken orientering den skal have
    public bool IsLineCast => isCast && !isReeling;

    // indekset må ikke åbnes under minispillet eller caught fish skærmen
    public bool CanOpenFishIndex => !minigameActive && !onFishCaughtScreen && !isClosingUI;

    private void Start()
    {
        //AllFih.GiveAllFish();
        // undersøger om krogen og dens rigidbody er tilknyttet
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

        // gemmer krogens startposition så den ikke falder ned når spillet starter
        restingPosition = fishingDestination.transform.localPosition;
        restingRotation = fishingDestination.transform.localRotation;

        SetRestingState();

        // gør fangstmenuen usynlig og forhindrer den i at blokere input
        if (caughtFishCanvas != null && caughtFishPanel != null)
        {
            fishCanvasGroup = caughtFishCanvas.GetComponent<CanvasGroup>();

            if (fishCanvasGroup != null)
            {
                fishCanvasGroup.alpha = 0f;
                fishCanvasGroup.interactable = false;
                fishCanvasGroup.blocksRaycasts = false;
            }
            else
            {
                Debug.LogError("Missing CanvasGroup on caughtFishCanvas!");
            }

            panelOriginalPosition = caughtFishPanel.anchoredPosition;
        }
        else
        {
            Debug.LogError("Missing caught fish UI references!");
        }

        // aktiverer input til fiskeriet
        interactAction?.action?.Enable();
    }

    private void Update()
    {
        // museklik under minispillet må ikke trække linen ind
        if (minigameActive || isReeling || isClosingUI)
            return;

        // lukker fangstmenuen automatisk eller hvis spilleren trykker på e
        if (onFishCaughtScreen)
        {
            caughtFishTimer -= Time.deltaTime;

            if (caughtFishTimer <= 0f || interactAction?.action?.WasPressedThisFrame() == true)
                HideCaughtFishUI();

            return;
        }

        if (interactAction == null || interactAction.action == null)
            return;

        // forhindrer at man fisker ved at klikke rundt i indekset
        if (CanOpenFishIndex && fishIndexController != null && fishIndexController.IsBlockingInput)
            return;

        
        if (oceanProximity.CanCast(PlayerMovement.transform.forward) && TutorialManager.AdvanceCondition == TutorialConditions.Shore)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.Shore);
        }

        // samme input bruges til at kaste og trække linen ind
        if (interactAction.action.WasPressedThisFrame())
        {
            if (isCasting) return;

            if (isCast)
            {
                StartReeling(false);
                PlayerMovement.EndCast();
            }
            else
            {
                StartCoroutine(CastRoutine());
            }
        }
    }

    private IEnumerator CastRoutine()
    {
        // tjekker om spilleren står tæt nok på kysten og vender væk fra øens midtpunkt
        if (oceanProximity == null || !oceanProximity.CanCast(PlayerMovement.transform.forward))
            yield break;

        isCasting = true;

        PlayerMovement.StartCast();
        PlayerMovement.LockMovement(true);

        yield return new WaitForSeconds(castDelay);

        CastLine();
        TutorialManager.AdvanceTutorial(TutorialConditions.E);

        isCasting = false;
    }

    private void CastLine()
    {
        if (isCast || isReeling)
            return;

        // gemmer krogens position og rotation lige inden kastet
        restingPosition = fishingDestination.transform.localPosition;
        restingRotation = fishingDestination.transform.localRotation;

        isCast = true;

        rb.transform.SetParent(null);

        // aktiverer fysik og tyngdekraft
        rb.isKinematic = false;
        rb.useGravity = true;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // beregner kastets retning og kraft ud fra krogens retning og en opadgående kraft
        Vector3 direction = PlayerMovement.transform.forward * castForceX + Vector3.up * castForceY;

        // giver krogen et skub med det samme i stedet for en konstant kraft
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
            TutorialManager.AdvanceTutorial(TutorialConditions.Waited);
            fishIndexController?.Close();
        }
        else
        {
            StartReeling(false);
        }

        return minigameActive;
    }

    // kaldes når spilleren har gennemført minispillet
    public void OnFishCaught()
    {
        TutorialManager.AdvanceTutorial(TutorialConditions.Waited);
        if (!isCast || !minigameActive)
            return;

        StartReeling(true);
    }

    private void StartReeling(bool caughtFish)
    {
        if (!isCast || isReeling)
            return;

        // afslutter kun minispillet hvis det faktisk er startet
        if (minigameActive && fishingMinigame != null)
            fishingMinigame.EndMinigame();

        minigameActive = false;

        // starter indtrækningen som en coroutine så den kan foregå over tid
        StartCoroutine(ReelInRoutine(caughtFish));
    }

    public IEnumerator ReelInRoutine(bool caughtFish)
    {
        isReeling = true;
        rb.transform.SetParent(hookParent.transform);

        // vælger og registrerer en fisk hvis spilleren gennemførte minispillet
        if (caughtFish && AllFih != null)
        {
            // vælger en tilfældig fisk ud fra dens sjældenhed
            FishDefinition fih = AllFih.GetRandomFishFromRarity(PlayerData.GetLuckMultiplier());

            if (fih != null)
            {
                Debug.Log($"Caught {fih}!");
                //FishIndex.RegisterCatch(fih);
                CatchFishUI(fih);
                // sender den fangede fisk videre til logsystemet
                FihType?.Invoke($"Caught {fih}");

                // tilføjer fisken til spillerens inventory med en tilfældig vægt
                PlayerData.AddFish(fih, Random.Range(fih.MinWeight, fih.MaxWeight));
                PlayerData.NotifyInventoryChanged();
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

        // gemmer hvor krogen befinder sig når indtrækningen begynder
        Vector3 startPosition = rb.transform.localPosition;
        Quaternion startRotation = rb.transform.localRotation;

        float elapsed = 0f;
        float duration = Mathf.Max(0.01f, reelDuration);

        while (elapsed < duration)
        {
            // venter på næste frame så indtrækningen ikke afhænger af fysikopdateringer
            yield return null;

            // bruger tid der ikke påvirkes af spillets timescale
            elapsed += Time.unscaledDeltaTime;

            // omregner tiden til en værdi mellem 0 og 1 som bruges til interpolation
            float t = Mathf.Clamp01(elapsed / duration);
            // gør bevægelsen blødere i starten og slutningen
            t = Mathf.SmoothStep(0f, 1f, t);

            // lerp og slerp fører krogen tilbage til positionen og rotationen fra før kastet
            Vector3 position = Vector3.Lerp(startPosition, restingPosition, t);
            Quaternion rotation = Quaternion.Slerp(startRotation, restingRotation, t);

            // flytter krogen direkte så den også bevæger sig uden en fysikopdatering
            rb.transform.localPosition = restingPosition;
            rb.transform.localRotation = restingRotation;
        }

        SetRestingState();

        // låser bevægelse op hvis der ikke er en fangstmenu der skal lukkes
        if (!onFishCaughtScreen)
            PlayerMovement.LockMovement(false);
    }

    // nulstiller fiskeriets tilstand og stopper krogens fysik
    private void SetRestingState()
    {
        isCast = false;
        minigameActive = false;
        isReeling = false;

        rb.transform.SetParent(hookParent.transform);

        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        rb.useGravity = false;
        rb.isKinematic = true;

        // sikrer at krogen ender præcis hvor den var lige inden kastet
        rb.transform.localPosition = restingPosition;
        rb.transform.localRotation = restingRotation;
    }

    private void CatchFishUI(FishDefinition fih)
    {
        PlayerMovement.EndCast();
        // indsætter oplysninger om den fangede fisk i ui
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
            // forholdet mellem billedets bredde og højde bruges til at undgå at det bliver strukket
            float aspectRatio = fih.Icon.rect.width / fih.Icon.rect.height;

            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, height * aspectRatio);
        }

        ShowCaughtFishUI(fih);
    }

    private void ShowCaughtFishUI(FishDefinition fih)
    {
        uiAnimation?.Kill();

        // nulstiller nedtællingen hver gang en ny fisk fanges
        caughtFishTimer = caughtFishAutoCloseDelay;

        // sørger for at indekset er lukket
        onFishCaughtScreen = true;
        fishIndexController?.Close();

        // aktiverer interaktion med ui
        fishCanvasGroup.interactable = true;
        fishCanvasGroup.blocksRaycasts = true;

        // placerer panelet lidt under dets normale position inden animationen
        fishCanvasGroup.alpha = 0f;
        caughtFishPanel.anchoredPosition = panelOriginalPosition + Vector2.down * slideDistance;
        caughtFishPanel.localScale = Vector3.one * 0.85f;
        fishImage.rectTransform.localScale = Vector3.one;

        uiAnimation = DOTween.Sequence();

        // join får animationerne til at køre samtidig i stedet for efter hinanden
        uiAnimation.Append(fishCanvasGroup.DOFade(1f, appearDuration));
        uiAnimation.Join(caughtFishPanel.DOAnchorPos(panelOriginalPosition, appearDuration).SetEase(Ease.OutCubic));
        uiAnimation.Join(caughtFishPanel.DOScale(1f, appearDuration).SetEase(Ease.OutBack));
        uiAnimation.Insert(appearDuration, fishImage.rectTransform.DOPunchScale(new Vector3(0.12f, 0.12f, 0f), 0.2f, 3, 0.5f));

        // afspiller effekten for fiskens sjældenhed og sender den til logsystemet
        Debug.Log(fih.Rarity);
        RarityManager.Instance.Play(fih.Rarity);
        FihRarity?.Invoke($"{fih.Rarity}");

        onFishCaughtScreen = true;
    }

    public void HideCaughtFishUI()
    {
        uiAnimation?.Kill();
        isClosingUI = true;

        // forhindrer usynligt ui i at blokere museklik
        if (fishCanvasGroup != null)
        {
            fishCanvasGroup.interactable = false;
            fishCanvasGroup.blocksRaycasts = false;
        }

        uiAnimation = DOTween.Sequence();

        // gør panelet usynligt mens det bevæger sig opad og bliver mindre
        uiAnimation.Append(fishCanvasGroup.DOFade(0f, disappearDuration));
        uiAnimation.Join(caughtFishPanel.DOAnchorPos(panelOriginalPosition + Vector2.up * slideDistance, disappearDuration).SetEase(Ease.InCubic));
        uiAnimation.Join(caughtFishPanel.DOScale(0.9f, disappearDuration).SetEase(Ease.InCubic));

        // nulstiller panelet når animationen er færdig
        uiAnimation.OnComplete(() =>
        {
            onFishCaughtScreen = false;
            isClosingUI = false;
            caughtFishPanel.anchoredPosition = panelOriginalPosition;
            caughtFishPanel.localScale = Vector3.one;
        });

        // giver spilleren mulighed for at bevæge sig igen
        PlayerMovement.LockMovement(false);
    }

    // event der sender fiskens type til logsystemet
    public event FihTypeHandler FihType;
    public delegate void FihTypeHandler(string type);
    // event der sender fiskens sjældenhed til logsystemet
    public event FihRarityHandler FihRarity;
    public delegate void FihRarityHandler(string rareity);
}
