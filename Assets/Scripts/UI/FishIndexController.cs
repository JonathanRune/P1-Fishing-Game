using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class FishIndexController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FishIndex fishIndex;
    [SerializeField] private RectTransform panel;
    [SerializeField] private FishingCastManager castManager;
    [SerializeField] private TutorialManager TutorialManager;
    [SerializeField] private InventoryController inventoryController;
    [SerializeField] private ShopController shopController;
    [SerializeField] private RadioManager radioManager;

    [Header("Sound References")]
    [SerializeField] private AudioClip uiOpenSound;
    [SerializeField] private AudioClip uiCloseSound;
    [SerializeField] private AudioSource audioSource;

    [Header("Animation")]
    [SerializeField] private float appearDuration = 0.45f;
    [SerializeField] private float slideDistance = 70f;
    [SerializeField] private float closedScale = 0.85f;

    private CanvasGroup canvasGroup;
    private Sequence uiAnimation;

    private Vector2 originalPosition;
    private Vector3 originalScale;

    public bool IsOpen { get; private set; }

    public bool IsBlockingInput => IsOpen || (uiAnimation != null && uiAnimation.IsPlaying());

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        // gemmer panelets originale position og størrelse
        originalPosition = panel.anchoredPosition;
        originalScale = panel.localScale;

        // skjuler indekset når spillet starter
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

    private void Update()
    {
        // lukker indekset hvis spilleren ikke længere må have det åbent
        if ((castManager != null && !castManager.CanOpenFishIndex) ||
            (shopController != null && shopController.IsBlockingInput) ||
            (radioManager != null && radioManager.IsBlockingInput))
        {
            if (IsOpen)
                Close();

            return;
        }

        

        // åbner og lukker indekset med tab
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.TAB);
            Toggle();
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.TAB);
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
        if (IsOpen ||
            (castManager != null && !castManager.CanOpenFishIndex) ||
            (shopController != null && shopController.IsBlockingInput) ||
            (radioManager != null && radioManager.IsBlockingInput))
            return;

        IsOpen = true;

        audioSource.PlayOneShot(uiOpenSound);

        // frigør og viser musen så spilleren kan interagere med indekset
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        fishIndex.RefreshIndex();

        if (inventoryController != null)
            inventoryController.RefreshInventory();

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
}