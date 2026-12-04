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
    [SerializeField] public TutorialManager TutorialManager;

    [Header("Movement Limits")]
    public float minY = 50f;
    public float maxY = 550f;

    [Header("Fish Zone Movement")]
    public float upwardAcceleration = 1300f;
    public float gravity = 1000f;
    public float maxZoneSpeed = 400f;

    [Header("Aim Assist")]
    [Range(0f, 1f)]
    public float aimAssistStrength = 0.4f;
    [Min(0f)]
    public float aimAssistRange = 150f;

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

    // bruges til at gemme de fire hjørner af fisken og zonen
    private readonly Vector3[] fishCorners = new Vector3[4];
    private readonly Vector3[] zoneCorners = new Vector3[4];

    private void Awake()
    {
        fishZoneImage = fishZone.GetComponent<Image>();
    }

    private void Start()
    {
        minigameCanvas.SetActive(false);
        SetProgress(0f);
    }

    private void Update()
    {
        if (!isPlaying)
            return;

        // delta time gør bevægelsen uafhængig af spillerens fps
        float dt = Time.deltaTime;

        UpdateFish(dt);
        UpdateFishZone(dt);

        float overlap = GetFishOverlapAmount();

        UpdateFishZoneColor(dt, overlap);
        UpdateProgress(dt, overlap > 0f);
    }

    public bool BeginMinigame()
    {
        minigameCanvas.SetActive(true);

        // nulstiller hastighederne fra sidste minigame
        zoneVelocity = 0f;
        fishVelocity = 0f;

        // zonen starter i bunden, mens fisken starter et tilfældigt sted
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
        bool holdingMouse = Mouse.current != null && Mouse.current.leftButton.isPressed;

        // spillerens ønskede hastighed afhænger af om musen holdes nede
        float desiredVelocity = holdingMouse ? maxZoneSpeed : -maxZoneSpeed;
        float acceleration = holdingMouse ? upwardAcceleration : gravity;

        if (aimAssistStrength > 0f && aimAssistRange > 0f)
        {
            float distance = fish.anchoredPosition.y - fishZone.anchoredPosition.y;
            float absoluteDistance = Mathf.Abs(distance);

            if (absoluteDistance < aimAssistRange)
            {
                // hjælpen bliver stærkere jo tættere zonen er på fisken
                float proximity = 1f - absoluteDistance / aimAssistRange;

                // smoothstep gør overgangen til aim assist mere naturlig
                float assist = Mathf.SmoothStep(0f, 1f, proximity) * aimAssistStrength;

                // prøver at matche fiskens hastighed, men retter også afstanden
                // hvis fisken er langt foran, prøver zonen at indhente den
                // hvis fisken er tæt på midten, prøver zonen bare at følge den
                float trackingVelocity = fishVelocity + distance * 4f;
                trackingVelocity = Mathf.Clamp(trackingVelocity, -maxZoneSpeed, maxZoneSpeed);

                // blander spillerens ønskede hastighed med aim assist
                // i stedet for at tilføje ekstra kraft oven i spillerens input
                desiredVelocity = Mathf.Lerp(desiredVelocity, trackingVelocity, assist);
            }
        }

        // ændrer hastigheden gradvist så zonen ikke pludselig bliver slynget afsted
        zoneVelocity = Mathf.MoveTowards(zoneVelocity, desiredVelocity, acceleration * dt);

        float newY = fishZone.anchoredPosition.y + zoneVelocity * dt;
        newY = Mathf.Clamp(newY, minY, maxY);

        if ((newY <= minY && zoneVelocity < 0f) || (newY >= maxY && zoneVelocity > 0f))
            zoneVelocity = 0f;

        SetY(fishZone, newY);
    }

    private void UpdateFish(float dt)
    {
        // tæller ned til fisken skal vælge et nyt mål
        targetTimer -= dt;

        if (targetTimer <= 0f)
            ChooseNewFishTarget();

        float currentY = fish.anchoredPosition.y;

        // beregner hvilken hastighed fisken gerne vil have
        // jo tættere den er på sit mål, desto langsommere bevæger den sig
        float desiredSpeed = Mathf.Clamp((fishTargetY - currentY) * 4f, -fishCurrentSpeed, fishCurrentSpeed);

        // move towards ændrer hastigheden gradvist
        // det gør at fisken ikke skifter retning helt pludseligt
        fishVelocity = Mathf.MoveTowards(fishVelocity, desiredSpeed, fishAcceleration * dt);

        float newY = currentY + fishVelocity * dt;
        newY = Mathf.Clamp(newY, minY, maxY);

        // stopper fisken hvis den rammer toppen eller bunden
        if ((newY <= minY && fishVelocity < 0f) || (newY >= maxY && fishVelocity > 0f))
            fishVelocity = 0f;

        SetY(fish, newY);
    }

    private void ChooseNewFishTarget()
    {
        // vælger et tilfældigt sted som fisken skal bevæge sig hen imod
        fishTargetY = Random.Range(minY, maxY);

        // varierer hastigheden så fiskens bevægelse er mindre forudsigelig
        fishCurrentSpeed = Random.Range(minFishSpeed, maxFishSpeed);

        // bestemmer hvor lang tid der går før fisken vælger et nyt mål
        targetTimer = Random.Range(minTargetInterval, maxTargetInterval);
    }

    private float GetFishOverlapAmount()
    {
        // henter de fire hjørners positioner i world space
        // så vi kan sammenligne fiskens og zonens faktiske placering
        fish.GetWorldCorners(fishCorners);
        fishZone.GetWorldCorners(zoneCorners);

        float fishBottom = fishCorners[0].y;
        float fishTop = fishCorners[1].y;

        float zoneBottom = zoneCorners[0].y;
        float zoneTop = zoneCorners[1].y;

        // finder den nederste og øverste kant af området
        // hvor fisken og zonen overlapper hinanden
        float overlapBottom = Mathf.Max(fishBottom, zoneBottom);
        float overlapTop = Mathf.Min(fishTop, zoneTop);

        // hvis de ikke overlapper, bliver højden sat til 0
        float overlapHeight = Mathf.Max(0f, overlapTop - overlapBottom);

        // bruger minimum 0.001 så vi ikke kommer til at dividere med 0
        float fishHeight = Mathf.Max(0.001f, fishTop - fishBottom);

        // dividerer overlappet med fiskens højde for at få en procentdel
        // 0 betyder intet overlap, og 1 betyder at hele fisken er i zonen
        return Mathf.Clamp01(overlapHeight / fishHeight);
    }

    private void UpdateFishZoneColor(float dt, float overlap)
    {
        if (fishZoneImage == null)
            return;

        // lerp blander de to farver alt efter hvor meget fisken overlapper
        // 0 er helt rød, og 1 er helt grøn
        Color targetColor = Color.Lerp(fishOutsideColor, fishInsideColor, overlap);

        // gør farveskiftet glidende og uafhængigt af fps
        float fade = 1f - Mathf.Exp(-colorFadeSpeed * dt);

        fishZoneImage.color = Color.Lerp(fishZoneImage.color, targetColor, fade);
    }

    private void UpdateProgress(float dt, bool fishInsideZone)
    {
        // spilleren får progress når fisken er inde i zonen
        // ellers mister spilleren progress
        if (fishInsideZone)
            progress += (progressGainPerSecond - PlayerData.GetCatchSpeedMultiplier()) * dt;
        else
            progress -= progressLossPerSecond * dt;

        SetProgress(progress);

        // når progress når 100%, er fisken fanget
        if (progress >= 1f)
        {
            EndMinigame();
            castManager.OnFishCaught();
        }
    }

    private void SetProgress(float value)
    {
        // sørger for at progress altid er mellem 0 og 1
        progress = Mathf.Clamp01(value);

        if (totalProgress == null)
            return;

        // omregner progress til højden på progressbaren
        float height = progress * maxProgressHeight;

        totalProgress.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

    private void SetY(RectTransform target, float y)
    {
        // ændrer kun y-positionen, så x-positionen forbliver den samme
        Vector2 position = target.anchoredPosition;
        position.y = y;
        target.anchoredPosition = position;
    }
}