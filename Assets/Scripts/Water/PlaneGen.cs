using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshFilter))]
public class PlaneGen : MonoBehaviour
{
    // refs
    private Mesh myMesh;
    private MeshFilter meshFilter;
    
    // plane settings
    [SerializeField] private Vector2 planeSize = new Vector2(1, 1);
    [SerializeField] private int planeResolution = 1;
    [Range(0f, 5f)] public float waveAmplitude = 1f;
    [Range(0f, 5f)] public float waveSpeed = 1f;
    
    // mesh values
    private List<Vector3> verticies;
    private List<int> triangles;
    
    void Start()
    {
        myMesh = new Mesh();
        meshFilter = GetComponent<MeshFilter>();
        meshFilter.mesh = myMesh;
    }

    void Update()
    {
        // capper resolution for performance og errors
        planeResolution = Mathf.Clamp(planeResolution, 1, 100);
        
        GeneratePlane(planeSize, planeResolution);
        RippleSine(Time.timeSinceLevelLoad * waveSpeed);
        AssignMesh();
    }

    private void GeneratePlane(Vector2 size, int resolution)
    {
        // create verticies
        verticies = new List<Vector3>();
        float xPerStep = size.x / resolution;
        float yPerStep = size.y / resolution;

        for (int y = 0; y < resolution + 1; y++)
        {
            for (int x = 0; x < resolution + 1; x++)
            {
                verticies.Add(new Vector3(x * xPerStep - size.x / 2f, 0, y * yPerStep - size.y / 2f));
            }
        }
        
        // create triangles
        triangles = new List<int>();

        for (int row = 0; row < resolution; row++)
        {
            for (int column = 0; column < resolution; column++)
            {
                int i = (row * resolution) + row + column;
                
                // første trekant
                triangles.Add(i);
                triangles.Add(i + (resolution) + 1);
                triangles.Add(i + (resolution) + 2);
                
                // anden trekant
                triangles.Add(i);
                triangles.Add(i + resolution + 2);
                triangles.Add(i + 1);
            }
        }
    }

    private void AssignMesh()
    {
        myMesh.Clear();
        myMesh.vertices = verticies.ToArray();
        myMesh.triangles = triangles.ToArray();
        
        myMesh.RecalculateNormals();
        myMesh.RecalculateBounds();
    }

    private void LeftToRightSine(float time)
    {
        for (int i = 0; i < verticies.Count; i++)
        {
            Vector3 vertex = verticies[i];
            vertex.y = Mathf.Sin(time + vertex.x) * waveAmplitude;
            verticies[i] = vertex;
        }
    }

    private void RippleSine(float time)
    {
        Vector3 origin = Vector3.zero;

        for (int i = 0; i < verticies.Count; i++)
        {
            Vector3 vertex = verticies[i];
            float distanceFromCenter = (vertex - origin).magnitude;
            vertex.y = Mathf.Sin(time + distanceFromCenter) * waveAmplitude;
            verticies[i] = vertex;
        }
    }
    
    public bool TryGetWaterHeight(Vector3 worldPosition, out float height)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition);

        // tjekker om punktet er inden for vandet
        if (Mathf.Abs(local.x) > planeSize.x / 2f ||
            Mathf.Abs(local.z) > planeSize.y / 2f)
        {
            height = 0f;
            return false;
        }

        float distance = Mathf.Sqrt(local.x * local.x + local.z * local.z);

        // samme bølgeformel som vandets mesh
        float wave = Mathf.Sin(Time.timeSinceLevelLoad * waveSpeed + distance) * waveAmplitude;

        Vector3 surface = new Vector3(local.x, wave, local.z);

        height = transform.TransformPoint(surface).y;

        return true;
    }
}