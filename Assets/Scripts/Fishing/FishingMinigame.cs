using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class FishingMinigame : MonoBehaviour
{
    [Header("References")]
    public GameObject minigameCanvas;
    public RectTransform fish;
    public RectTransform fishZone;
    public RectTransform totalProgress;
    public FishingCastManager castManager;

    [Header("Movement Limits")]
    public float minY = 50f;
    public float maxY = 550f;

    [Header("Fish Zone Movement")]
    public float upwardAcceleration = 1300f;
    public float gravity = 1000f;
    public float maxZoneSpeed = 400f;

    [Header("Fish Movement")]
    public float minFishSpeed = 100f;
    public float maxFishSpeed = 260f;
    public float fishAcceleration = 900f;
    public float minTargetInterval = 0.35f;
    public float maxTargetInterval = 1.1f;

    [Header("Fish Zone Colors")]
    public Color fishOutsideColor = Color.red;
    public Color fishInsideColor = Color.green;
    public float colorFadeSpeed = 5f;

    [Header("Catch Progress")]
    public float maxProgressHeight = 600f;
    public float progressGainPerSecond = 0.30f;
    public float progressLossPerSecond = 0.20f;

    private bool isPlaying;
    private float zoneVelocity;
    private float fishVelocity;
    private float fishTargetY;
    private float fishCurrentSpeed;
    private float targetTimer;
    private float progress;

    private Image fishZoneImage;

    private readonly Vector3[] fishCorners = new Vector3[4];
    private readonly Vector3[] zoneCorners = new Vector3[4];

    private void Awake()
    {
        if (fishZone != null)
            fishZoneImage = fishZone.GetComponent<Image>();
    }

    private void Start()
    {
        if (minigameCanvas != null)
            minigameCanvas.SetActive(false);

        SetProgress(0f);
    }

    private void Update()
    {
        if (!isPlaying)
            return;

        float dt = Time.deltaTime;

        UpdateFishZone(dt);
        UpdateFish(dt);

        float overlap = GetFishOverlapAmount();

        UpdateFishZoneColor(dt, overlap);
        UpdateProgress(dt, overlap > 0f);
    }

    public bool BeginMinigame()
    {
        if (minigameCanvas == null || fish == null || fishZone == null || totalProgress == null || castManager == null)
        {
            Debug.LogError("FishingMinigame: Missing references!");
            return false;
        }

        minigameCanvas.SetActive(true);

        zoneVelocity = 0f;
        fishVelocity = 0f;

        SetY(fishZone, minY);
        SetY(fish, Random.Range(minY, maxY));

        ChooseNewFishTarget();
        SetProgress(0f);

        if (fishZoneImage != null)
            fishZoneImage.color = fishOutsideColor;

        isPlaying = true;
        return true;
    }

    public void EndMinigame()
    {
        isPlaying = false;
        zoneVelocity = 0f;
        fishVelocity = 0f;

        if (fishZoneImage != null)
            fishZoneImage.color = fishOutsideColor;

        if (minigameCanvas != null)
            minigameCanvas.SetActive(false);
    }

    private void UpdateFishZone(float dt)
    {
        // venstre museknap løfter zonen, ellers falder den
        bool holdingMouse = Mouse.current != null && Mouse.current.leftButton.isPressed;

        float acceleration = holdingMouse ? upwardAcceleration : -gravity;

        zoneVelocity += acceleration * dt;
        zoneVelocity = Mathf.Clamp(zoneVelocity, -maxZoneSpeed, maxZoneSpeed);

        float newY = fishZone.anchoredPosition.y + zoneVelocity * dt;
        newY = Mathf.Clamp(newY, minY, maxY);

        if ((newY <= minY && zoneVelocity < 0f) || (newY >= maxY && zoneVelocity > 0f))
            zoneVelocity = 0f;

        SetY(fishZone, newY);
    }

    private void UpdateFish(float dt)
    {
        targetTimer -= dt;

        if (targetTimer <= 0f)
            ChooseNewFishTarget();

        float currentY = fish.anchoredPosition.y;

        // fisken accelererer mod sit tilfældige mål
        float desiredSpeed = Mathf.Clamp((fishTargetY - currentY) * 4f, -fishCurrentSpeed, fishCurrentSpeed);

        fishVelocity = Mathf.MoveTowards(fishVelocity, desiredSpeed, fishAcceleration * dt);

        float newY = currentY + fishVelocity * dt;
        newY = Mathf.Clamp(newY, minY, maxY);

        if ((newY <= minY && fishVelocity < 0f) || (newY >= maxY && fishVelocity > 0f))
            fishVelocity = 0f;

        SetY(fish, newY);
    }

    private void ChooseNewFishTarget()
    {
        // vælger et nyt tilfældigt mål og hastighed
        fishTargetY = Random.Range(minY, maxY);
        fishCurrentSpeed = Random.Range(minFishSpeed, maxFishSpeed);
        targetTimer = Random.Range(minTargetInterval, maxTargetInterval);
    }

    private float GetFishOverlapAmount()
    {
        fish.GetWorldCorners(fishCorners);
        fishZone.GetWorldCorners(zoneCorners);

        float fishBottom = fishCorners[0].y;
        float fishTop = fishCorners[1].y;

        float zoneBottom = zoneCorners[0].y;
        float zoneTop = zoneCorners[1].y;

        // beregner hvor stor en del af fisken der overlapper zonen
        float overlapBottom = Mathf.Max(fishBottom, zoneBottom);
        float overlapTop = Mathf.Min(fishTop, zoneTop);

        float overlapHeight = Mathf.Max(0f, overlapTop - overlapBottom);
        float fishHeight = Mathf.Max(0.001f, fishTop - fishBottom);

        return Mathf.Clamp01(overlapHeight / fishHeight);
    }

    private void UpdateFishZoneColor(float dt, float overlap)
    {
        if (fishZoneImage == null)
            return;

        // 0 er helt rød, 1 er helt grøn
        Color targetColor = Color.Lerp(fishOutsideColor, fishInsideColor, overlap);
        float fade = 1f - Mathf.Exp(-colorFadeSpeed * dt);

        fishZoneImage.color = Color.Lerp(fishZoneImage.color, targetColor, fade);
    }

    private void UpdateProgress(float dt, bool fishInsideZone)
    {
        if (fishInsideZone)
            progress += progressGainPerSecond * dt;
        else
            progress -= progressLossPerSecond * dt;

        SetProgress(progress);

        if (progress >= 1f)
        {
            EndMinigame();
            castManager.OnFishCaught();
        }
    }

    private void SetProgress(float value)
    {
        progress = Mathf.Clamp01(value);

        if (totalProgress == null)
            return;

        float height = progress * maxProgressHeight;
        totalProgress.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

    private void SetY(RectTransform target, float y)
    {
        Vector2 position = target.anchoredPosition;
        position.y = y;
        target.anchoredPosition = position;
    }
}
