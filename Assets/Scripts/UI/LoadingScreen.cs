using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections;
using UnityEngine.SceneManagement;

public class LoadingScreen : MonoBehaviour
{
    public static LoadingScreen Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Canvas canvas;
    [SerializeField] private Image BackgroundImage;

    [Header("Animation")]
    [SerializeField] private float transitionDuration = 0.6f;
    [SerializeField] private Ease transitionEase = Ease.InOutCubic;
    [SerializeField] private float initialDelay = 0.5f;

    public static bool isLoaded { get; private set; }

    private RectTransform background;
    private Tween transition;
    private bool isTransitioning;

    private float ScreenWidth =>
        ((RectTransform)canvas.transform).rect.width;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);

        background = BackgroundImage.rectTransform;

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        CoverScreen();

        isTransitioning = true;
    }

    private IEnumerator Start()
    {
        Debug.Log("[LoadingScreen] Start");

        yield return new WaitForSecondsRealtime(initialDelay);

        Debug.Log("[LoadingScreen] Starting hide animation");

        Tween hideTween = Hide();

        yield return hideTween.WaitForCompletion();

        canvas.enabled = false;
        isLoaded = false;
        isTransitioning = false;

        Debug.Log("[LoadingScreen] Initial loading completed");
    }

    private void CoverScreen()
    {
        canvas.enabled = true;

        Canvas.ForceUpdateCanvases();

        background.anchoredPosition = Vector2.zero;

        isLoaded = true;
    }

    public static void LoadScene(int sceneIndex)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneIndex))
        {
            Debug.LogError($"Scene {sceneIndex} cannot be loaded.");
            return;
        }

        LoadSceneInternal(() => SceneManager.LoadSceneAsync(sceneIndex));
    }

    public static void LoadScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"Scene {sceneName} cannot be loaded.");
            return;
        }

        LoadSceneInternal(() => SceneManager.LoadSceneAsync(sceneName));
    }

    private static void LoadSceneInternal(
        System.Func<AsyncOperation> loadOperation)
    {
        if (Instance == null)
        {
            Debug.LogError("LoadingScreen instance not found.");
            return;
        }

        if (Instance.isTransitioning)
            return;

        Instance.StartCoroutine(
            Instance.LoadSceneRoutine(loadOperation)
        );
    }

    private IEnumerator LoadSceneRoutine(
    System.Func<AsyncOperation> loadOperation)
    {
        isTransitioning = true;

        Debug.Log("[LoadingScreen] Showing");
        yield return Show().WaitForCompletion();

        CoverScreen();

        yield return null;

        Debug.Log("[LoadingScreen] Loading scene");

        AsyncOperation operation = loadOperation();

        if (operation == null)
        {
            Debug.LogError("[LoadingScreen] Invalid load operation");

            canvas.enabled = false;
            isLoaded = false;
            isTransitioning = false;
            yield break;
        }

        yield return operation;

        Debug.Log("[LoadingScreen] Scene loaded");

        if (canvas == null || background == null)
        {
            Debug.LogError("[LoadingScreen] References destroyed");
            isTransitioning = false;
            yield break;
        }

        yield return null;

        Debug.Log("[LoadingScreen] Hiding");

        yield return Hide().WaitForCompletion();

        canvas.enabled = false;
        isLoaded = false;
        isTransitioning = false;

        Debug.Log("[LoadingScreen] Transition finished");
    }

    public static Tween BeginLoad()
    {
        return Instance?.Show();
    }

    public static Tween EndLoad()
    {
        return Instance?.Hide();
    }

    private Tween Show()
    {
        transition?.Kill();

        canvas.enabled = true;

        Canvas.ForceUpdateCanvases();

        isLoaded = false;

        background.anchoredPosition =
            new Vector2(-ScreenWidth, 0f);

        transition = background
            .DOAnchorPosX(0f, transitionDuration)
            .SetEase(transitionEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                isLoaded = true;
            });

        return transition;
    }

    private Tween Hide()
    {
        transition?.Kill();

        CoverScreen();

        Canvas.ForceUpdateCanvases();

        float width = ScreenWidth;

        Debug.Log($"[LoadingScreen] Screen width: {width}");
        Debug.Log($"[LoadingScreen] Canvas enabled: {canvas.enabled}");

        transition = background
            .DOAnchorPosX(width, transitionDuration)
            .SetEase(transitionEase)
            .SetUpdate(true)
            .OnComplete(() =>
            {
                canvas.enabled = false;
                isLoaded = false;

                Debug.Log("[LoadingScreen] Hide completed");
            })
            .OnKill(() =>
            {
                Debug.Log("[LoadingScreen] Tween killed");
            });

        return transition;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            transition?.Kill();
            Instance = null;
        }
    }
}