
using UnityEngine;
using System.Collections.Generic;

public class FishingParticles : MonoBehaviour
{
    [Header("References")]
    public FishingCastManager castManager;
    public Transform fishingDestination;

    [Tooltip("Any GameObject: prefab, FBX model, mesh, or scene object.")]
    public GameObject fishParticlesPrefab;

    public Collider waterArea;
    public PlaneGen waterSurface;

    [Header("Object Settings")]
    public Vector3 modelRotationOffset = new Vector3(-90f, 0f, 0f);
    [Min(0.01f)] public float modelScaleMultiplier = 1f;
    public bool faceMovementDirection = false;
    public bool disablePhysicsOnClones = true;

    [Header("Water Settings")]
    public float particleYOffset = -0.2f;
    public float surfaceTolerance = 0.2f;
    public float maxHookDepth = 1.5f;

    [Header("Fish Settings")]
    [Min(1)] public int particleCount = 6;
    public float minDistance = 1f;
    public float maxDistance = 4f;
    public float swimSpeed = 1.5f;

    [Header("Bite Settings")]
    public float minBiteTime = 4f;
    public float maxBiteTime = 10f;
    public float approachDuration = 1.5f;

    private class FishParticle
    {
        public Transform transform;
        public Vector3 targetPosition;
        public float speed;
        public Quaternion baseRotation;
    }

    private readonly List<FishParticle> particles = new List<FishParticle>();

    private float elapsedTime;
    private float biteTime;
    private float approachStartTime;

    private int bitingFishIndex;
    private Vector3 approachOrigin;

    private bool approaching;
    private bool hasBitten;

    private void Awake()
    {
        if (castManager == null)
            castManager = GetComponent<FishingCastManager>();

        if (fishingDestination == null && castManager != null && castManager.fishingDestination != null)
            fishingDestination = castManager.fishingDestination.transform;

        if (waterSurface == null && waterArea != null)
        {
            waterSurface = waterArea.GetComponentInChildren<PlaneGen>();

            if (waterSurface == null)
                waterSurface = waterArea.GetComponentInParent<PlaneGen>();
        }

        if (waterSurface == null)
            waterSurface = FindFirstObjectByType<PlaneGen>();
    }

    private void Update()
    {
        if (castManager == null || fishingDestination == null || fishParticlesPrefab == null || waterSurface == null)
        {
            ClearParticles();
            return;
        }

        if (!castManager.WaitingForFish)
        {
            ClearParticles();
            return;
        }

        if (!HookIsInWater())
        {
            ClearParticles();
            return;
        }

        if (hasBitten)
            return;

        if (particles.Count == 0)
            SpawnParticles();

        if (particles.Count == 0)
            return;

        elapsedTime += Time.deltaTime;

        if (!approaching && elapsedTime >= approachStartTime)
        {
            approaching = true;
            approachOrigin = particles[bitingFishIndex].transform.position;
        }

        MoveParticles();

        if (elapsedTime >= biteTime)
            BiteHook();
    }

    private bool HookIsInWater()
    {
        Vector3 position = fishingDestination.position;

        if (!waterSurface.TryGetWaterHeight(position, out float surfaceHeight))
            return false;

        if (position.y > surfaceHeight + surfaceTolerance)
            return false;

        if (position.y < surfaceHeight - maxHookDepth)
            return false;

        if (waterArea != null)
        {
            Bounds bounds = waterArea.bounds;

            if (position.x < bounds.min.x || position.x > bounds.max.x)
                return false;

            if (position.z < bounds.min.z || position.z > bounds.max.z)
                return false;
        }

        return true;
    }

    private void SpawnParticles()
    {
        ClearParticles();

        for (int i = 0; i < Mathf.Max(1, particleCount); i++)
        {
            if (!TryGetRandomPosition(out Vector3 spawnPosition))
                continue;

            Quaternion spawnRotation = fishParticlesPrefab.transform.rotation * Quaternion.Euler(modelRotationOffset);

            GameObject instance = Instantiate(fishParticlesPrefab, spawnPosition, spawnRotation, transform);

            instance.SetActive(true);
            instance.transform.localScale *= modelScaleMultiplier;

            if (disablePhysicsOnClones)
            {
                Rigidbody[] bodies = instance.GetComponentsInChildren<Rigidbody>(true);

                foreach (Rigidbody body in bodies)
                {
                    body.isKinematic = true;
                    body.useGravity = false;
                }
            }

            FishParticle fish = new FishParticle
            {
                transform = instance.transform,
                targetPosition = spawnPosition,
                speed = swimSpeed * Random.Range(0.7f, 1.3f),
                baseRotation = spawnRotation
            };

            if (TryGetRandomPosition(out Vector3 target))
                fish.targetPosition = target;

            particles.Add(fish);
        }

        if (particles.Count == 0)
            return;

        bitingFishIndex = Random.Range(0, particles.Count);

        float minTime = Mathf.Max(0.1f, Mathf.Min(minBiteTime, maxBiteTime));
        float maxTime = Mathf.Max(minTime, Mathf.Max(minBiteTime, maxBiteTime));

        biteTime = Random.Range(minTime, maxTime);
        approachStartTime = Mathf.Max(0f, biteTime - Mathf.Max(0.1f, approachDuration));

        elapsedTime = 0f;
        approaching = false;
        hasBitten = false;
    }

    private void MoveParticles()
    {
        for (int i = 0; i < particles.Count; i++)
        {
            FishParticle fish = particles[i];

            if (fish.transform == null)
                continue;

            if (i == bitingFishIndex && approaching)
            {
                MoveBitingFish(fish);
                continue;
            }

            Vector3 current = fish.transform.position;

            Vector3 target = fish.targetPosition;
            target.y = current.y;

            Vector3 nextPosition = Vector3.MoveTowards(current, target, fish.speed * Time.deltaTime);

            UpdateWaterHeight(ref nextPosition);

            fish.transform.position = nextPosition;

            UpdateFishRotation(fish, nextPosition - current);

            Vector2 currentXZ = new Vector2(nextPosition.x, nextPosition.z);
            Vector2 targetXZ = new Vector2(target.x, target.z);

            if (Vector2.Distance(currentXZ, targetXZ) < 0.15f)
            {
                if (TryGetRandomPosition(out Vector3 newTarget))
                    fish.targetPosition = newTarget;
            }
        }
    }

    private void MoveBitingFish(FishParticle fish)
    {
        float duration = Mathf.Max(0.01f, biteTime - approachStartTime);
        float t = Mathf.Clamp01((elapsedTime - approachStartTime) / duration);

        t = Mathf.SmoothStep(0f, 1f, t);

        Vector3 hookPosition = fishingDestination.position;
        Vector3 nextPosition = Vector3.Lerp(approachOrigin, hookPosition, t);

        UpdateWaterHeight(ref nextPosition);

        Vector3 movement = nextPosition - fish.transform.position;

        fish.transform.position = nextPosition;

        UpdateFishRotation(fish, movement);
    }

    private void UpdateFishRotation(FishParticle fish, Vector3 movement)
    {
        if (!faceMovementDirection || fish.transform == null)
            return;

        movement.y = 0f;

        if (movement.sqrMagnitude < 0.000001f)
            return;

        Quaternion directionRotation = Quaternion.LookRotation(movement.normalized, Vector3.up);
        Quaternion targetRotation = directionRotation * fish.baseRotation;

        fish.transform.rotation = Quaternion.Slerp(fish.transform.rotation, targetRotation, Time.deltaTime * 5f);
    }

    private bool TryGetRandomPosition(out Vector3 position)
    {
        Vector3 center = fishingDestination.position;

        float minRadius = Mathf.Max(0f, minDistance);
        float maxRadius = Mathf.Max(minRadius, maxDistance);

        for (int i = 0; i < 30; i++)
        {
            Vector2 direction = Random.insideUnitCircle;

            if (direction.sqrMagnitude < 0.001f)
                direction = Vector2.right;

            direction.Normalize();

            float radius = Random.Range(minRadius, maxRadius);

            Vector3 candidate = new Vector3(center.x + direction.x * radius, center.y, center.z + direction.y * radius);

            if (!PositionIsInsideWater(candidate))
                continue;

            UpdateWaterHeight(ref candidate);

            position = candidate;
            return true;
        }

        for (int i = 0; i < 20; i++)
        {
            Vector2 offset = Random.insideUnitCircle * maxRadius;

            Vector3 candidate = new Vector3(center.x + offset.x, center.y, center.z + offset.y);

            if (!PositionIsInsideWater(candidate))
                continue;

            UpdateWaterHeight(ref candidate);

            position = candidate;
            return true;
        }

        position = center;

        if (PositionIsInsideWater(position))
        {
            UpdateWaterHeight(ref position);
            return true;
        }

        return false;
    }

    private bool PositionIsInsideWater(Vector3 position)
    {
        if (waterSurface == null || !waterSurface.isActiveAndEnabled)
            return false;

        if (!waterSurface.TryGetWaterHeight(position, out float height))
            return false;

        if (waterArea != null)
        {
            Bounds bounds = waterArea.bounds;

            if (position.x < bounds.min.x || position.x > bounds.max.x)
                return false;

            if (position.z < bounds.min.z || position.z > bounds.max.z)
                return false;
        }

        return true;
    }

    private void UpdateWaterHeight(ref Vector3 position)
    {
        if (waterSurface == null)
            return;

        if (waterSurface.TryGetWaterHeight(position, out float height))
            position.y = height + particleYOffset;
    }

    private void BiteHook()
    {
        if (hasBitten)
            return;

        if (!castManager.StartMinigameFromBite())
        {
            ClearParticles();
            return;
        }

        ClearParticles();

        hasBitten = true;

        Debug.Log("A fish has bitten the hook!");
    }

    private void ClearParticles()
    {
        foreach (FishParticle fish in particles)
        {
            if (fish.transform != null)
                Destroy(fish.transform.gameObject);
        }

        particles.Clear();

        elapsedTime = 0f;
        approachStartTime = 0f;
        biteTime = 0f;
        bitingFishIndex = 0;
        approaching = false;
        hasBitten = false;
    }

    private void OnDisable()
    {
        ClearParticles();
    }
}
