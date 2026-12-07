using UnityEngine;

public class MatchPos : MonoBehaviour
{
    public Transform objectToMatch;
    public Transform objectMatchPoint;

    public Vector3 posOffset = Vector3.zero;
    public Vector3 rotOffset = Vector3.zero;

    void LateUpdate()
    {
        objectToMatch.position = objectMatchPoint.TransformPoint(posOffset);

        objectToMatch.rotation = objectMatchPoint.rotation
            * Quaternion.Euler(rotOffset);
    }
}