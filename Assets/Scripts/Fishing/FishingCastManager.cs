
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class FishingCastManager : MonoBehaviour
{
    [Header("References")]
    public GameObject fishingDestination;
    public FishingMinigame fishingMinigame;

    [Header("Cast Force")]
    public float castForceX = 10f;
    public float castForceY = 8f;

    [Header("Fishing")]
    public float biteDelay = 1.5f;
    public float reelDuration = 0.8f;

    [Header("Input")]
    public InputActionReference interactAction;

    private Rigidbody rb;
    private Vector3 restingPosition;
    private Quaternion restingRotation;

    private bool isCast = false;
    private bool minigameActive = false;
    private bool isReeling = false;

    private Coroutine biteRoutine;

    private void Start()
    {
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

        // gemmer startposition og rotation
        restingPosition = fishingDestination.transform.position;
        restingRotation = fishingDestination.transform.rotation;

        SetRestingState();
    }

    private void Update()
    {
        if (interactAction == null || interactAction.action == null)
            return;

        // museklik under minispillet må ikke trække linen ind
        if (minigameActive || isReeling)
            return;

        if (interactAction.action.WasPressedThisFrame())
        {
            if (isCast)
                StartReeling(false);
            else
                CastLine();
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

        if (fishingMinigame != null)
            biteRoutine = StartCoroutine(WaitForBite());
    }

    private IEnumerator WaitForBite()
    {
        if (biteDelay > 0f)
            yield return new WaitForSeconds(biteDelay);
        else
            yield return null;

        biteRoutine = null;

        if (!isCast || isReeling || fishingMinigame == null)
            yield break;

        minigameActive = fishingMinigame.BeginMinigame();

        if (!minigameActive)
            StartReeling(false);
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

        if (biteRoutine != null)
        {
            StopCoroutine(biteRoutine);
            biteRoutine = null;
        }

        if (fishingMinigame != null)
            fishingMinigame.EndMinigame();

        minigameActive = false;

        StartCoroutine(ReelInRoutine(caughtFish));
    }

    private IEnumerator ReelInRoutine(bool caughtFish)
    {
        isReeling = true;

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

            rb.MovePosition(Vector3.Lerp(
                startPosition, restingPosition, t));

            rb.MoveRotation(Quaternion.Slerp(
                startRotation, restingRotation, t));
        }

        SetRestingState();

        if (caughtFish)
            Debug.Log("Caught a fish!");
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
}
