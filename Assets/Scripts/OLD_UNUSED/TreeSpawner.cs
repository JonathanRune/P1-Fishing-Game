
using UnityEngine;

public class TreeSpawner : MonoBehaviour
{
    public GameObject[] Trees;

    public float Spacing = 10f;
    public float ForestSize = 1000f;
    public float RaycastHeight = 500f;

    void Start()
    {
        for (float z = -ForestSize / 2; z < ForestSize / 2; z += Spacing)
        {
            for (float x = -ForestSize / 2; x < ForestSize / 2; x += Spacing)
            {
                Vector3 Origin = new Vector3(
                    x,
                    RaycastHeight,
                    z
                );

                Vector3 Offset = new Vector3(
                    Random.Range(-Spacing, Spacing),
                    0,
                    Random.Range(-Spacing, Spacing)
                );

                if (Physics.Raycast(Origin + Offset, Vector3.down, out RaycastHit Hit, RaycastHeight * 2))
                {
                    GameObject RandomTree = Trees[Random.Range(0, Trees.Length)];

                    Instantiate(
                        RandomTree,
                        Hit.point,
                        Quaternion.FromToRotation(Vector3.up, Hit.normal),
                        transform
                    );
                }
            }
        }
    }
}
