using UnityEngine;

public class OceanProximity : MonoBehaviour
{
    [Header("References")]
    public Transform player;
    public AudioSource oceanAmbience;

    [Header("Detection")]
    public LayerMask landLayer;
    public LayerMask waterLayer;
    public float raycastHeight = 20f;
    public float raycastDistance = 50f;
    public float sampleSpacing = 0.5f;

    [Header("Ocean Ambience")]
    public float minVolume = 0.2f;
    public float maxVolume = 0.6f;
    public float ambienceDistance = 15f;
    public float volumeTransitionSpeed = 5f;

    [Header("Fishing")]
    public float castingShoreOffset = 3f;

    [Range(0f, 89f)]
    public float maxCastAngle = 75f;

    [Header("Performance")]
    public int detectionDirections = 16;
    public float updateInterval = 0.2f;

    private float updateTimer;
    private float targetVolume;
    private float shoreDistance;
    private Vector3 shoreDirection;

    private bool isInWater;
    public bool IsInWater => isInWater;

    void Start()
    {
        if (player == null)
            player = GameObject
                .FindGameObjectWithTag("Player")?.transform;

        if (oceanAmbience == null)
            oceanAmbience = GameObject
                .Find("Ocean Ambience")
                ?.GetComponent<AudioSource>();

        targetVolume = minVolume;
        shoreDistance = float.PositiveInfinity;
    }

    void Update()
    {
        if (player == null)
            return;

        updateTimer += Time.deltaTime;

        if (updateTimer >= updateInterval)
        {
            updateTimer = 0f;

            UpdateShoreDistance();

            float proximity = 1f - Mathf.Clamp01(
                shoreDistance / ambienceDistance
            );

            targetVolume = Mathf.Lerp(
                minVolume,
                maxVolume,
                proximity
            );
        }

        if (oceanAmbience != null)
        {
            oceanAmbience.volume = Mathf.Lerp(
                oceanAmbience.volume,
                targetVolume,
                Time.deltaTime * volumeTransitionSpeed
            );
        }
    }

    private bool IsWater(Vector3 position)
    {
        Vector3 origin = position + Vector3.up * raycastHeight;

        if (Physics.Raycast(
            origin,
            Vector3.down,
            out RaycastHit hit,
            raycastDistance,
            landLayer | waterLayer,
            QueryTriggerInteraction.Collide))
        {
            bool isWater = (waterLayer.value &
                (1 << hit.collider.gameObject.layer)) != 0;

            Debug.DrawRay(
                origin,
                Vector3.down * hit.distance,
                isWater ? Color.green : Color.red,
                updateInterval
            );

            return isWater;
        }

        Debug.DrawRay(
            origin,
            Vector3.down * raycastDistance,
            Color.yellow,
            updateInterval
        );

        return false;
    }

    private void UpdateShoreDistance()
    {
        shoreDistance = float.PositiveInfinity;
        shoreDirection = Vector3.zero;

        // Check directly beneath the player.
        isInWater = IsWater(player.position);

        if (isInWater)
        {
            shoreDistance = 0f;
            return;
        }

        for (int i = 0; i < detectionDirections; i++)
        {
            float angle =
                i * 360f / detectionDirections;

            Vector3 direction =
                Quaternion.Euler(0f, angle, 0f)
                * Vector3.forward;

            for (float distance = sampleSpacing;
                distance <= ambienceDistance;
                distance += sampleSpacing)
            {
                if (distance >= shoreDistance)
                    break;

                Vector3 samplePosition =
                    player.position + direction * distance;

                if (IsWater(samplePosition))
                {
                    shoreDistance = distance;
                    shoreDirection = direction;
                    break;
                }
            }
        }
    }

    public bool CanCast(Vector3 castDirection)
    {
        if (player == null)
            return false;

        UpdateShoreDistance();

        castDirection.y = 0f;

        if (castDirection.sqrMagnitude < 0.000001f)
            return false;

        castDirection.Normalize();

        // Allow casting when already in water.
        if (isInWater)
            return true;

        if (shoreDistance > castingShoreOffset)
            return false;

        float alignment = Vector3.Dot(
            shoreDirection,
            castDirection
        );

        float minimumAlignment = Mathf.Cos(
            maxCastAngle * Mathf.Deg2Rad
        );

        if (alignment < minimumAlignment)
            return false;

        for (float distance = sampleSpacing;
            distance <= castingShoreOffset;
            distance += sampleSpacing)
        {
            Vector3 samplePosition =
                player.position + castDirection * distance;

            if (IsWater(samplePosition))
                return true;
        }

        return false;
    }
}