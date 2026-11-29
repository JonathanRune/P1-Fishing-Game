using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class FishIndexController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private FishIndex fishIndex;
    [SerializeField] private RectTransform panel;

    [Header("Animation")]
    [SerializeField] private float appearDuration = 0.45f;
    [SerializeField] private float slideDistance = 70f;
    [SerializeField] private float closedScale = 0.85f;

    private CanvasGroup canvasGroup;
    private Sequence uiAnimation;

    private Vector2 originalPosition;
    private Vector3 originalScale;

    public bool IsOpen { get; private set; }

    public bool IsBlockingInput =>
        IsOpen || (uiAnimation != null && uiAnimation.IsPlaying());

    private void Awake()
    {
        canvasGroup = GetComponent<CanvasGroup>();

        originalPosition = panel.anchoredPosition;
        originalScale = panel.localScale;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        panel.anchoredPosition = originalPosition + Vector2.down * slideDistance;

        panel.localScale = originalScale * closedScale;

        uiAnimation = DOTween.Sequence();
        uiAnimation.Append(canvasGroup.DOFade(1f, appearDuration));
        uiAnimation.Join(panel.DOAnchorPos(originalPosition, appearDuration).SetEase(Ease.OutCubic));
        uiAnimation.Join(panel.DOScale(originalScale, appearDuration).SetEase(Ease.OutBack));

        uiAnimation.SetAutoKill(false);
        uiAnimation.SetUpdate(true);
        uiAnimation.Pause();
    }

    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            Toggle();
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
        if (IsOpen)
            return;

        IsOpen = true;

        fishIndex.RefreshIndex();

        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        uiAnimation.PlayForward();
    }

    public void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        uiAnimation.PlayBackwards();
    }

    private void OnDestroy()
    {
        uiAnimation?.Kill();
    }
}