using UnityEngine;

public class OceanProximity : MonoBehaviour
{
    public Transform player;
    public GameObject island;
    private MeshCollider islandCollider;
    public AudioSource oceanAmbience;
    public float minVolume = 0.2f;
    public float maxVolume = 0.6f;
    public float islandShoreOffset = 3f;

    [Header("Fishing")]
    public float castingShoreOffset = 3f;
    [Range(0f, 89f)] public float maxCastAngle = 75f;

    void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player")?.transform;

        if (oceanAmbience == null)
            oceanAmbience = GameObject.Find("Ocean Ambience")?.GetComponent<AudioSource>();

        if (island != null)
            islandCollider = island.GetComponent<MeshCollider>();
    }

    // bruger samme beregning af øens radius, men med forskellige offsets
    private bool TryGetIslandDistance(float shoreOffset, out Vector3 outward, out float radius)
    {
        outward = Vector3.zero;
        radius = 0f;

        if (islandCollider == null || player == null)
            return false;

        Bounds bounds = islandCollider.bounds;
        Vector2 islandExtents = new Vector2(bounds.extents.x, bounds.extents.z);
        radius = Mathf.Max(0.01f, islandExtents.magnitude - shoreOffset);

        // retningen fra øens midtpunkt til spilleren uden højdeforskellen
        outward = player.position - bounds.center;
        outward.y = 0f;
        return true;
    }

    void Update()
    {
        if (oceanAmbience == null || !TryGetIslandDistance(islandShoreOffset, out Vector3 outward, out float radius))
            return;

        float proximity = Mathf.Clamp01(outward.magnitude / radius);
        oceanAmbience.volume = Mathf.Lerp(minVolume, maxVolume, proximity);
    }

    public bool CanCast(Vector3 castDirection)
    {
        if (!TryGetIslandDistance(castingShoreOffset, out Vector3 outward, out float radius))
            return false;

        // spilleren skal mindst være ved fiskeriets egen radius
        if (outward.magnitude < radius)
            return false;

        // ignorerer højden, så spilleren kun vurderes i forhold til øens retning
        castDirection.y = 0f;
        if (castDirection.sqrMagnitude < 0.000001f)
            return false;

        // dot product er 1 når retningerne er ens og -1 når de er modsatte
        float alignment = Vector3.Dot(outward.normalized, castDirection.normalized);
        float minimumAlignment = Mathf.Cos(maxCastAngle * Mathf.Deg2Rad);

        return alignment >= minimumAlignment;
    }
}
