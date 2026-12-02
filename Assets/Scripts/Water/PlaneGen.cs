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
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock waveProperties;
    private Vector2 cachedPlaneSize;
    private int cachedResolution;
    private Bounds flatBounds;
    private Vector2 primaryDir;
    private Vector2 secondaryDir;
    private Vector2 detailDir;
    private Vector2 waveCenter;

    private static readonly int WaveEnabledID = Shader.PropertyToID("_GPUWaveEnabled");
    private static readonly int WaveParamsID = Shader.PropertyToID("_GPUWaveParams");
    private static readonly int WaveCenterID = Shader.PropertyToID("_GPUWaveCenter");
    private static readonly int WavePrimaryID = Shader.PropertyToID("_GPUWavePrimary");
    private static readonly int WaveSecondaryID = Shader.PropertyToID("_GPUWaveSecondary");
    private static readonly int WaveDetailID = Shader.PropertyToID("_GPUWaveDetail");
    private static readonly int WaveGridID = Shader.PropertyToID("_GPUWaveGrid");

    private void Awake()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();
        waveProperties = new MaterialPropertyBlock();

        myMesh = new Mesh();
        myMesh.name = "Generated Ocean";
        meshFilter.mesh = myMesh;

        GeneratePlane();
        UpdateWaveDirections();
        UpdateWaveCenter();
        UpdateShader();

        if (meshRenderer.sharedMaterial == null || !meshRenderer.sharedMaterial.HasProperty(WaveEnabledID))
            Debug.LogWarning("PlaneGen: The water material must use the updated GPU water shader.", this);
    }

    private void LateUpdate()
    {
        // meshet ændres kun hvis størrelsen eller opløsningen ændres
        if (cachedPlaneSize != planeSize || cachedResolution != Mathf.Clamp(planeResolution, 1, 200))
            GeneratePlane();

        UpdateWaveDirections();
        UpdateWaveCenter();
        UpdateShader();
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
        Vector3[] vertices = new Vector3[vertexCount];
        Vector3[] normals = new Vector3[vertexCount];
        int[] triangles = new int[resolution * resolution * 6];
        float xStep = planeSize.x / resolution;
        float zStep = planeSize.y / resolution;

        // opretter det flade mesh som gpu'en senere bøjer
        for (int z = 0; z <= resolution; z++)
        {
            for (int x = 0; x <= resolution; x++)
            {
                int index = z * (resolution + 1) + x;
                float xPos = x * xStep - planeSize.x / 2f;
                float zPos = z * zStep - planeSize.y / 2f;
                vertices[index] = new Vector3(xPos, 0f, zPos);
                normals[index] = Vector3.up;
            }
        }

        int triangleIndex = 0;

        // forbinder punkterne med de samme trekanter som før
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
        myMesh.vertices = vertices;
        myMesh.triangles = triangles;
        myMesh.normals = normals;
        myMesh.RecalculateBounds();
        flatBounds = myMesh.bounds;
        cachedPlaneSize = planeSize;
        cachedResolution = resolution;
    }

    private float WaveTime => Time.timeSinceLevelLoad * waveSpeed;

    private float Frequency(float wavelength) => Mathf.PI * 2f / Mathf.Max(0.1f, wavelength);

    private void UpdateShader()
    {
        // sender kun bølgernes indstillinger og tid til gpu'en
        // materialets øvrige indstillinger ændres ikke
        meshRenderer.GetPropertyBlock(waveProperties);
        waveProperties.SetFloat(WaveEnabledID, 1f);
        waveProperties.SetVector(WaveParamsID, new Vector4(waveAmplitude, inwardMovement, radialIrregularity, WaveTime));
        waveProperties.SetVector(WaveCenterID, new Vector4(waveCenter.x, waveCenter.y, 0f, 0f));
        waveProperties.SetVector(WavePrimaryID, new Vector4(primaryDir.x, primaryDir.y, Frequency(primaryWavelength), primaryStrength));
        waveProperties.SetVector(WaveSecondaryID, new Vector4(secondaryDir.x, secondaryDir.y, Frequency(secondaryWavelength), secondaryStrength));
        waveProperties.SetVector(WaveDetailID, new Vector4(detailDir.x, detailDir.y, Frequency(detailWavelength), detailStrength));
        waveProperties.SetVector(WaveGridID, new Vector4(planeSize.x / cachedResolution, planeSize.y / cachedResolution, planeSize.x * 0.5f, planeSize.y * 0.5f));
        meshRenderer.SetPropertyBlock(waveProperties);

        // unity kender ikke gpu'ens bølger, så vi udvider grænserne omkring meshet
        // så vandet ikke forsvinder når en bølge ligger uden for det flade mesh
        Vector3 localOffset = transform.worldToLocalMatrix.MultiplyVector(Vector3.up * Mathf.Abs(waveAmplitude));
        Vector3 padding = new Vector3(Mathf.Abs(localOffset.x), Mathf.Abs(localOffset.y), Mathf.Abs(localOffset.z));
        Bounds bounds = flatBounds;
        bounds.extents += padding;
        if (myMesh.bounds != bounds)
            myMesh.bounds = bounds;
    }

    private float GetWaveHeight(float x, float z, float time)
    {
        Vector2 position = new Vector2(x, z);
        Vector2 relative = position - waveCenter;

        // samme bølgefunktion som i shaderen, men kun til højdemålinger på cpu'en
        float distortion = Mathf.Sin(relative.x * 0.17f + relative.y * 0.11f) * radialIrregularity;
        distortion += Mathf.Sin(relative.x * 0.09f - relative.y * 0.23f) * radialIrregularity * 0.5f;
        float radialDistance = relative.magnitude + distortion;

        float primaryPosition = Mathf.Lerp(Vector2.Dot(position, primaryDir), -radialDistance, inwardMovement);
        float secondaryPosition = Mathf.Lerp(Vector2.Dot(position, secondaryDir), -radialDistance, inwardMovement);
        float detailPosition = Mathf.Lerp(Vector2.Dot(position, detailDir), -radialDistance, inwardMovement);

        float primary = Mathf.Sin(primaryPosition * Frequency(primaryWavelength) - time);
        float secondary = Mathf.Sin(secondaryPosition * Frequency(secondaryWavelength) - time * 1.3f + 1.7f);
        float detail = Mathf.Sin(detailPosition * Frequency(detailWavelength) - time * 1.8f + 2.3f);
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

        // beregner kun højden dér hvor et objekt har brug for den
        height = surfacePosition.y + GetWaveHeight(surfacePosition.x, surfacePosition.z, WaveTime);
        return true;
    }

    private void OnDestroy()
    {
        if (meshRenderer != null && waveProperties != null)
        {
            meshRenderer.GetPropertyBlock(waveProperties);
            waveProperties.SetFloat(WaveEnabledID, 0f);
            meshRenderer.SetPropertyBlock(waveProperties);
        }

        if (myMesh != null)
            Destroy(myMesh);
    }
}
