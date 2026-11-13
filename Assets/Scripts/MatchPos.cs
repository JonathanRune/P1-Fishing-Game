using UnityEngine;

public class MatchPos : MonoBehaviour
{
    public Transform objectToMatch;
    public Transform objectMatchPoint;

    public Vector3 posOffset = new Vector3(0, 0, 0);
    
    void LateUpdate()
    {
        objectToMatch.position = objectMatchPoint.position + posOffset;
    }
}
