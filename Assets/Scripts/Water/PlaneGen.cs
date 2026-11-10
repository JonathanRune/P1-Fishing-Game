using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshFilter))]
public class PlaneGen : MonoBehaviour
{
    [Header("Plane Settings")]
    [SerializeField] private Vector2 planeSize = new Vector2(100f, 100f);
    [SerializeField] private int planeResolution = 200;

    [Header("Wave Settings")]
    [Range(0f, 5f)] public float waveAmplitude = 0.25f;
    [Range(0f, 5f)] public float waveSpeed = 1f;

    [Header("Inward Wave Movement")]
    [Range(0f, 1f)] public float inwardMovement = 0.85f;
    [Range(0f, 5f)] public float radialIrregularity = 0.8f;
    public Vector2 waveCenterOffset = Vector2.zero;

    [Header("Primary Waves")]
    public Vector2 primaryDirection = new Vector2(1f, 0.3f);
    [Min(0.1f)] public float primaryWavelength = 9f;
    [Range(0f, 1f)] public float primaryStrength = 0.55f;

    [Header("Secondary Waves")]
    public Vector2 secondaryDirection = new Vector2(-0.4f, 1f);
    [Min(0.1f)] public float secondaryWavelength = 5f;
    [Range(0f, 1f)] public float secondaryStrength = 0.3f;

    [Header("Small Surface Waves")]
    public Vector2 detailDirection = new Vector2(0.8f, -0.3f);
    [Min(0.1f)] public float detailWavelength = 2.5f;
    [Range(0f, 1f)] public float detailStrength = 0.15f;

    private Mesh myMesh;
    private MeshFilter meshFilter;

    private Vector3[] baseVertices;
    private Vector3[] animatedVertices;
    private int[] triangles;

    private Vector2 cachedPlaneSize;
    private int cachedResolution;

    private Vector2 primaryDir;
    private Vector2 secondaryDir;
    private Vector2 detailDir;
    private Vector2 waveCenter;

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();

        myMesh = new Mesh();
        myMesh.name = "Generated Ocean";
        myMesh.MarkDynamic();

        meshFilter.mesh = myMesh;

        UpdateWaveDirections();
        UpdateWaveCenter();
        GeneratePlane();
    }

    private void Update()
    {
        planeResolution = Mathf.Clamp(planeResolution, 1, 200);

        UpdateWaveDirections();
        UpdateWaveCenter();

        if (cachedPlaneSize != planeSize || cachedResolution != planeResolution)
            GeneratePlane();

        AnimateWaves();
    }

    private void UpdateWaveDirections()
    {
        primaryDir = primaryDirection.sqrMagnitude > 0.0001f ? primaryDirection.normalized : Vector2.right;
        secondaryDir = secondaryDirection.sqrMagnitude > 0.0001f ? secondaryDirection.normalized : Vector2.up;
        detailDir = detailDirection.sqrMagnitude > 0.0001f ? detailDirection.normalized : Vector2.right;
    }

    private void UpdateWaveCenter()
    {
        Vector3 center = transform.TransformPoint(new Vector3(waveCenterOffset.x, 0f, waveCenterOffset.y));
        waveCenter = new Vector2(center.x, center.z);
    }

    private void GeneratePlane()
    {
        int resolution = Mathf.Clamp(planeResolution, 1, 200);
        int vertexCount = (resolution + 1) * (resolution + 1);

        baseVertices = new Vector3[vertexCount];
        animatedVertices = new Vector3[vertexCount];
        triangles = new int[resolution * resolution * 6];

        float xStep = planeSize.x / resolution;
        float zStep = planeSize.y / resolution;

        // opretter vandets mesh
        for (int z = 0; z <= resolution; z++)
        {
            for (int x = 0; x <= resolution; x++)
            {
                int index = z * (resolution + 1) + x;

                float xPos = x * xStep - planeSize.x / 2f;
                float zPos = z * zStep - planeSize.y / 2f;

                Vector3 vertex = new Vector3(xPos, 0f, zPos);

                baseVertices[index] = vertex;
                animatedVertices[index] = vertex;
            }
        }

        int triangleIndex = 0;

        for (int z = 0; z < resolution; z++)
        {
            for (int x = 0; x < resolution; x++)
            {
                int i = z * (resolution + 1) + x;

                triangles[triangleIndex++] = i;
                triangles[triangleIndex++] = i + resolution + 1;
                triangles[triangleIndex++] = i + resolution + 2;

                triangles[triangleIndex++] = i;
                triangles[triangleIndex++] = i + resolution + 2;
                triangles[triangleIndex++] = i + 1;
            }
        }

        myMesh.Clear();
        myMesh.vertices = animatedVertices;
        myMesh.triangles = triangles;
        myMesh.RecalculateNormals();
        myMesh.RecalculateBounds();

        cachedPlaneSize = planeSize;
        cachedResolution = resolution;
    }

    private void AnimateWaves()
    {
        if (myMesh == null || baseVertices == null)
            return;

        float time = Time.timeSinceLevelLoad * waveSpeed;

        Matrix4x4 localToWorld = transform.localToWorldMatrix;
        Matrix4x4 worldToLocal = transform.worldToLocalMatrix;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 worldPosition = localToWorld.MultiplyPoint3x4(baseVertices[i]);

            float wave = GetWaveHeight(worldPosition.x, worldPosition.z, time);

            worldPosition.y += wave;

            animatedVertices[i] = worldToLocal.MultiplyPoint3x4(worldPosition);
        }

        myMesh.vertices = animatedVertices;
        myMesh.RecalculateNormals();
        myMesh.RecalculateBounds();
    }

    private float GetWaveHeight(float x, float z, float time)
    {
        Vector2 position = new Vector2(x, z);
        Vector2 relative = position - waveCenter;

        // bøjer de cirkulære bølger, så de ikke er helt ens
        float distortion = Mathf.Sin(relative.x * 0.17f + relative.y * 0.11f) * radialIrregularity;
        distortion += Mathf.Sin(relative.x * 0.09f - relative.y * 0.23f) * radialIrregularity * 0.5f;

        float radialDistance = relative.magnitude + distortion;

        float primaryFrequency = Mathf.PI * 2f / Mathf.Max(0.1f, primaryWavelength);
        float secondaryFrequency = Mathf.PI * 2f / Mathf.Max(0.1f, secondaryWavelength);
        float detailFrequency = Mathf.PI * 2f / Mathf.Max(0.1f, detailWavelength);

        // blander retningsbestemte bølger med bølger der bevæger sig indad
        float primaryPosition = Mathf.Lerp(Vector2.Dot(position, primaryDir), -radialDistance, inwardMovement);
        float secondaryPosition = Mathf.Lerp(Vector2.Dot(position, secondaryDir), -radialDistance, inwardMovement);
        float detailPosition = Mathf.Lerp(Vector2.Dot(position, detailDir), -radialDistance, inwardMovement);

        float primary = Mathf.Sin(primaryPosition * primaryFrequency - time);

        float secondary = Mathf.Sin(secondaryPosition * secondaryFrequency - time * 1.3f + 1.7f);

        float detail = Mathf.Sin(detailPosition * detailFrequency - time * 1.8f + 2.3f);

        float totalStrength = primaryStrength + secondaryStrength + detailStrength;

        if (totalStrength <= 0f)
            return 0f;

        float combined = primary * primaryStrength + secondary * secondaryStrength + detail * detailStrength;

        return combined / totalStrength * waveAmplitude;
    }

    public bool TryGetWaterHeight(Vector3 worldPosition, out float height)
    {
        Vector3 local = transform.InverseTransformPoint(worldPosition);

        if (Mathf.Abs(local.x) > planeSize.x / 2f || Mathf.Abs(local.z) > planeSize.y / 2f)
        {
            height = 0f;
            return false;
        }

        UpdateWaveDirections();
        UpdateWaveCenter();

        Vector3 surfacePosition = transform.TransformPoint(new Vector3(local.x, 0f, local.z));

        float time = Time.timeSinceLevelLoad * waveSpeed;

        // bruger samme bølger som meshet, så floating stadig virker
        float wave = GetWaveHeight(surfacePosition.x, surfacePosition.z, time);

        height = surfacePosition.y + wave;

        return true;
    }

    private void OnDestroy()
    {
        if (myMesh != null)
            Destroy(myMesh);
    }
}
