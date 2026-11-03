using UnityEngine;
using UnityEngine.InputSystem;

public class FishingCastManager : MonoBehaviour
{
    [Header("References")]
    public GameObject fishingDestination;

    [Header("Cast Force")]
    public float castForceX = 10f;
    public float castForceY = 8f;

    [Header("Input")]
    public InputActionReference interactAction;

    private Rigidbody rb;
    private Vector3 restingPosition;
    private Quaternion restingRotation;

    private bool isCast = false;

    private void Start()
    {
        rb = fishingDestination.GetComponent<Rigidbody>();

        // gemmer startposition og rotation
        restingPosition = fishingDestination.transform.position;
        restingRotation = fishingDestination.transform.rotation;

        SetRestingState();
    }

    private void Update()
    {
        if (interactAction.action.WasPressedThisFrame())
        {
            if (isCast)
                SetRestingState();
            else
                CastLine();
        }
    }

    private void CastLine()
    {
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

    private void SetRestingState()
    {
        isCast = false;

        // stopper al bevægelse
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        rb.useGravity = false;
        rb.isKinematic = true;

        // flytter tilbage til startpositionen
        rb.position = restingPosition;
        rb.rotation = restingRotation;

        Debug.Log("Line returned to resting state");
    }
}