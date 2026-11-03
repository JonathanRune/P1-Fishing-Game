using UnityEngine;

public class MatchPos : MonoBehaviour
{
    public Transform objectToMatch;
    public Transform objectMatchPoint;

    public Vector3 posOffset = new Vector3(0, 0, 0);
    
    void Update()
    {
        objectToMatch.position = objectMatchPoint.position + posOffset;
    }
}
