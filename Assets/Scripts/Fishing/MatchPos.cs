using UnityEngine;

public class MatchPos : MonoBehaviour
{
    public Transform objectToMatch;
    public Transform objectMatchPoint;
    public FishingCastManager fishingCastManager;

    public Vector3 posOffset = Vector3.zero;
    public Vector3 rotOffset = Vector3.zero;

    private Quaternion originalRotation;
    private bool wasMatchingRotation;

    void Start()
    {
        originalRotation = objectToMatch.localRotation;
    }

    void LateUpdate()
    {
        objectToMatch.position = objectMatchPoint.TransformPoint(posOffset);

        bool shouldMatchRotation = fishingCastManager != null && fishingCastManager.IsLineCast;

        if (shouldMatchRotation)
        {
            // gemmer rotationen inden vi begynder at matche
            if (!wasMatchingRotation) 
                originalRotation = objectToMatch.localRotation;

            objectToMatch.rotation = objectMatchPoint.rotation * Quaternion.Euler(rotOffset);
        }
        else if (wasMatchingRotation)
        {
            // gendanner den oprindelige rotation
            objectToMatch.localRotation = originalRotation;
        }

        wasMatchingRotation = shouldMatchRotation;
    }
}