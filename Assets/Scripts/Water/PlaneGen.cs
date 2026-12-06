using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshRenderer))]
[RequireComponent(typeof(MeshFilter))]
public class PlaneGen : MonoBehaviour
{
    [Header("Plane Settings")]
    [SerializeField] private Vector2 planeSize = new Vector2(50f, 50f);
    [SerializeField] private int planeResolution = 200;

    [Header("Adaptive Mesh Settings")]
    [SerializeField] private bool useAdaptiveMesh = true;
    [SerializeField, Min(0f)] private float highDetailSize = 20f;
    [SerializeField, Min(0f)] private float mediumDetailSize = 34f;
    [SerializeField, Min(0.05f)] private float nearVertexSpacing = 0.25f;
    [SerializeField, Min(0.05f)] private float middleVertexSpacing = 0.5f;
    [SerializeField, Min(0.05f)] private float farVertexSpacing = 1f;
    [SerializeField] private Vector2 detailCenterOffset = Vector2.zero;

    [Header("GPU Optimization")]
    [SerializeField] private bool optimizedWaveNormals = true;

    [Header("Wave Settings")]
    [Range(0f, 5f)] public float waveAmplitude = 0.2f;
    [Range(0f, 5f)] public float waveSpeed = 0.25f;

    [Header("Inward Wave Movement")]
    [Range(0f, 1f)] public float inwardMovement = 1f;
    [Range(0f, 5f)] public float radialIrregularity = 5f;
    public Vector2 waveCenterOffset = Vector2.zero;

    [Header("Primary Waves")]
    public Vector2 primaryDirection = new Vector2(1f, 0.3f);
    [Min(0.1f)] public float primaryWavelength = 10f;
    [Range(0f, 1f)] public float primaryStrength = 0.55f;

    [Header("Secondary Waves")]
    public Vector2 secondaryDirection = new Vector2(-0.4f, 1f);
    [Min(0.1f)] public float secondaryWavelength = 8f;
    [Range(0f, 1f)] public float secondaryStrength = 0.3f;

    [Header("Small Surface Waves")]
    public Vector2 detailDirection = new Vector2(0.8f, -0.3f);
    [Min(0.1f)] public float detailWavelength = 6f;
    [Range(0f, 1f)] public float detailStrength = 0.15f;

    private Mesh myMesh;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private MaterialPropertyBlock waveProperties;
    private Vector2 cachedPlaneSize;
    private int cachedResolution;
    private Bounds flatBounds;
    private bool cachedAdaptive;
    private Vector4 cachedDetailSettings;
    private float cachedFarSpacing;
    private Vector2 cachedDetailCenter;

    // viser det faktiske antal trekanter i det genererede mesh
    public int GeneratedTriangleCount { get; private set; }
    private const int TileUnits = 16;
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
    private static readonly int WaveFastNormalsID = Shader.PropertyToID("_GPUWaveFastNormals");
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
        if (cachedPlaneSize != planeSize || cachedResolution != Mathf.Clamp(planeResolution, 1, 200) ||
            cachedAdaptive != useAdaptiveMesh || (useAdaptiveMesh && (cachedDetailSettings != DetailSettings ||
            cachedFarSpacing != farVertexSpacing || cachedDetailCenter != detailCenterOffset)))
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

    private Vector4 DetailSettings => new Vector4(highDetailSize, mediumDetailSize, nearVertexSpacing, middleVertexSpacing);

    private void GeneratePlane()
    {
        if (useAdaptiveMesh)
            GenerateAdaptivePlane();
        else
            GenerateUniformPlane();

        flatBounds = myMesh.bounds;
        cachedPlaneSize = planeSize;
        cachedResolution = Mathf.Clamp(planeResolution, 1, 200);
        cachedAdaptive = useAdaptiveMesh;
        cachedDetailSettings = DetailSettings;
        cachedFarSpacing = farVertexSpacing;
        cachedDetailCenter = detailCenterOffset;
        GeneratedTriangleCount = (int)(myMesh.GetIndexCount(0) / 3);
    }

    private void GenerateUniformPlane()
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
        myMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt16;
        myMesh.vertices = vertices;
        myMesh.triangles = triangles;
        myMesh.normals = normals;
        myMesh.RecalculateBounds();
    }

    // finder en opløsning som kan deles med nabofelterne uden huller
    private static int TileSubdivisions(float tileSize, float spacing, int limit)
    {
        float requested = tileSize / Mathf.Max(0.05f, spacing);
        int result = 1;
        while (result < limit && result < requested - 0.0001f)
            result *= 2;
        return result;
    }

    private void GenerateAdaptivePlane()
    {
        // deler vandet op i store felter som hver får deres egen opløsning
        float width = Mathf.Max(0.01f, planeSize.x);
        float depth = Mathf.Max(0.01f, planeSize.y);
        float farSpacing = Mathf.Max(0.05f, farVertexSpacing);
        int tilesX = Mathf.Clamp(Mathf.CeilToInt(width / farSpacing), 1, 200);
        int tilesZ = Mathf.Clamp(Mathf.CeilToInt(depth / farSpacing), 1, 200);
        float tileWidth = width / tilesX;
        float tileDepth = depth / tilesZ;
        float tileSize = Mathf.Max(tileWidth, tileDepth);

        // begrænser den højeste opløsning så ekstreme indstillinger ikke skaber et enormt mesh
        int limit = 8;
        while (limit > 1 && Mathf.Max(tilesX, tilesZ) * limit > 400)
            limit /= 2;

        int nearDiv = TileSubdivisions(tileSize, nearVertexSpacing, limit);
        int midDiv = Mathf.Min(nearDiv, TileSubdivisions(tileSize, middleVertexSpacing, limit));
        int[,] divisions = new int[tilesX, tilesZ];
        float nearHalf = Mathf.Max(0f, highDetailSize) * 0.5f;
        float midHalf = Mathf.Max(highDetailSize, mediumDetailSize, 0f) * 0.5f;

        for (int z = 0; z < tilesZ; z++)
        {
            for (int x = 0; x < tilesX; x++)
            {
                float cx = (x + 0.5f) * tileWidth - width * 0.5f - detailCenterOffset.x;
                float cz = (z + 0.5f) * tileDepth - depth * 0.5f - detailCenterOffset.y;
                float distance = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cz));
                divisions[x, z] = distance < nearHalf ? nearDiv : distance < midHalf ? midDiv : 1;
            }
        }

        List<Vector3> vertices = new List<Vector3>();
        List<int> indices = new List<int>();
        Dictionary<Vector2Int, int> lookup = new Dictionary<Vector2Int, int>();
        List<int> border = new List<int>(32);
        float unitX = tileWidth / TileUnits;
        float unitZ = tileDepth / TileUnits;

        // genbruger punkter på tværs af felterne så de har præcis samme position
        int GetVertex(int x, int z)
        {
            Vector2Int key = new Vector2Int(x, z);
            if (lookup.TryGetValue(key, out int index))
                return index;
            index = vertices.Count;
            vertices.Add(new Vector3(x * unitX - width * 0.5f, 0f, z * unitZ - depth * 0.5f));
            lookup.Add(key, index);
            return index;
        }

        // indsætter ekstra punkter langs en kant hvis nabofeltet har flere trekanter
        void AddEdge(int ax, int az, int bx, int bz, int pieces)
        {
            for (int k = 0; k < pieces; k++)
                border.Add(GetVertex(ax + (bx - ax) * k / pieces, az + (bz - az) * k / pieces));
        }

        for (int tz = 0; tz < tilesZ; tz++)
        {
            for (int tx = 0; tx < tilesX; tx++)
            {
                int div = divisions[tx, tz];
                int step = TileUnits / div;
                int west = tx > 0 ? Mathf.Max(1, divisions[tx - 1, tz] / div) : 1;
                int east = tx + 1 < tilesX ? Mathf.Max(1, divisions[tx + 1, tz] / div) : 1;
                int south = tz > 0 ? Mathf.Max(1, divisions[tx, tz - 1] / div) : 1;
                int north = tz + 1 < tilesZ ? Mathf.Max(1, divisions[tx, tz + 1] / div) : 1;

                for (int z = 0; z < div; z++)
                {
                    for (int x = 0; x < div; x++)
                    {
                        int x0 = tx * TileUnits + x * step;
                        int z0 = tz * TileUnits + z * step;
                        int x1 = x0 + step;
                        int z1 = z0 + step;
                        int w = x == 0 ? west : 1;
                        int e = x == div - 1 ? east : 1;
                        int s = z == 0 ? south : 1;
                        int n = z == div - 1 ? north : 1;

                        if (w == 1 && e == 1 && s == 1 && n == 1)
                        {
                            // bruger det gamle trekantmønster hvor opløsningen er ens
                            int bl = GetVertex(x0, z0);
                            int tl = GetVertex(x0, z1);
                            int tr = GetVertex(x1, z1);
                            int br = GetVertex(x1, z0);
                            indices.Add(bl); indices.Add(tl); indices.Add(tr);
                            indices.Add(bl); indices.Add(tr); indices.Add(br);
                        }
                        else
                        {
                            // forbinder alle kantpunkterne til midten, så bølgerne ikke åbner sprækker
                            border.Clear();
                            AddEdge(x0, z0, x0, z1, w);
                            AddEdge(x0, z1, x1, z1, n);
                            AddEdge(x1, z1, x1, z0, e);
                            AddEdge(x1, z0, x0, z0, s);
                            int center = GetVertex(x0 + step / 2, z0 + step / 2);

                            for (int i = 0; i < border.Count; i++)
                            {
                                indices.Add(center);
                                indices.Add(border[i]);
                                indices.Add(border[(i + 1) % border.Count]);
                            }
                        }
                    }
                }
            }
        }

        Vector3[] normals = new Vector3[vertices.Count];
        for (int i = 0; i < normals.Length; i++)
            normals[i] = Vector3.up;

        // bruger stadig kun ét mesh og ét materiale til hele havet
        myMesh.Clear();
        myMesh.indexFormat = vertices.Count >= 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        myMesh.SetVertices(vertices);
        myMesh.SetTriangles(indices, 0);
        myMesh.normals = normals;
        myMesh.RecalculateBounds();
    }

    private float WaveTime => Time.timeSinceLevelLoad * waveSpeed;

    private float Frequency(float wavelength) => Mathf.PI * 2f / Mathf.Max(0.1f, wavelength);

    private void UpdateShader()
    {
        // sender kun bølgernes indstillinger og tid til gpu'en
        // materialets øvrige indstillinger ændres ikke
        meshRenderer.GetPropertyBlock(waveProperties);
        waveProperties.SetFloat(WaveEnabledID, 1f);
        waveProperties.SetFloat(WaveFastNormalsID, optimizedWaveNormals ? 1f : 0f);
        waveProperties.SetVector(WaveParamsID, new Vector4(waveAmplitude, inwardMovement, radialIrregularity, WaveTime));
        waveProperties.SetVector(WaveCenterID, new Vector4(waveCenter.x, waveCenter.y, 0f, 0f));
        waveProperties.SetVector(WavePrimaryID, new Vector4(primaryDir.x, primaryDir.y, Frequency(primaryWavelength), primaryStrength));
        waveProperties.SetVector(WaveSecondaryID, new Vector4(secondaryDir.x, secondaryDir.y, Frequency(secondaryWavelength), secondaryStrength));
        waveProperties.SetVector(WaveDetailID, new Vector4(detailDir.x, detailDir.y, Frequency(detailWavelength), detailStrength));
        // bruger den oprindelige gitterafstand som reference til de gamle normalberegninger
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
