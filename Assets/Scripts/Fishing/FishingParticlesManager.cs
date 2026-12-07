
using UnityEngine;
using System.Collections.Generic;

public class FishingParticles : MonoBehaviour
{
    [Header("References")]
    public FishingCastManager castManager;
    public Transform fishingDestination;
    public GameObject fishParticlesPrefab;
    public Collider waterArea;
    public PlaneGen waterSurface;

    [Header("Object Settings")]
    public Vector3 modelRotationOffset = new Vector3(180f, 0f, 0f);
    public float modelScaleMultiplier = 0.1f;
    public bool faceMovementDirection = true;
    public bool disablePhysicsOnClones = true;

    [Header("Water Settings")]
    public float particleYOffset = -1f;
    public float surfaceTolerance = 0.2f;
    public float maxHookDepth = 1.5f;

    [Header("Fish Settings")]
    [Min(1)] public int particleCount = 6;
    public float minDistance = 1f;
    public float maxDistance = 4f;
    public float swimSpeed = 1.5f;
    public float rotationSpeed = 540f;

    [Header("Spawn And Retreat")]
    public float spawnY = -10f;
    public float minSpawnHorizontalDistance = 2f;
    public float maxSpawnHorizontalDistance = 6f;
    public float arrivalDuration = 1.5f;
    public float retreatDuration = 1.5f;

    [Header("Bite Settings")]
    public float minBiteTime = 4f;
    public float maxBiteTime = 10f;
    public float approachDuration = 1.5f;

    private enum FishState { Inactive, Entering, Roaming, Approaching, Hooked, Exiting }
    private FishState state = FishState.Inactive;

    private class Fish
    {
        public Transform obj;
        public Vector3 spawnPos;
        public Vector3 arrivalPos;
        public Vector3 targetPos;
        public Vector3 retreatPos;
        public float speed;
        public float retreatTimer;
        public bool returning;
    }

    private List<Fish> fishList = new List<Fish>();
    private Fish hookedFish;

    private float arrivalTimer;
    private float elapsedTime;
    private float biteTime;
    private float approachStartTime;

    private int bitingFishIndex;
    private Vector3 approachOrigin;

    private void Awake()
    {
        if (castManager == null)
            castManager = GetComponent<FishingCastManager>();

        if (fishingDestination == null && castManager != null)
            fishingDestination = castManager.fishingDestination.transform;

        // jeg prøver at finde vandet automatisk
        if (waterSurface == null && waterArea != null)
            waterSurface = waterArea.GetComponentInChildren<PlaneGen>();

        if (waterSurface == null)
            waterSurface = FindFirstObjectByType<PlaneGen>();
    }

    private void LateUpdate()
    {
        if (castManager == null || fishingDestination == null || fishParticlesPrefab == null || waterSurface == null)
        {
            ClearFish();
            return;
        }

        if (state == FishState.Inactive)
        {
            if (castManager.WaitingForFish && HookIsInWater())
                SpawnFish();
        }
        else if (state == FishState.Entering)
            UpdateEntering();
        else if (state == FishState.Roaming || state == FishState.Approaching)
            UpdateSwimming();
        else if (state == FishState.Hooked)
            UpdateHooked();
        else if (state == FishState.Exiting)
            UpdateRetreating();
    }

    private bool HookIsInWater()
    {
        Vector3 pos = fishingDestination.position;

        if (!waterSurface.TryGetWaterHeight(pos, out float height))
            return false;

        if (pos.y > height + surfaceTolerance || pos.y < height - maxHookDepth)
            return false;

        if (waterArea != null)
        {
            Bounds bounds = waterArea.bounds;

            if (pos.x < bounds.min.x || pos.x > bounds.max.x || pos.z < bounds.min.z || pos.z > bounds.max.z)
                return false;
        }

        return true;
    }

    private void SpawnFish()
    {
        ClearFish();

        // jeg laver fiskene på tilfældige positioner under vandet
        for (int i = 0; i < particleCount; i++)
        {
            if (!TryGetRandomPosition(out Vector3 arrivalPos))
                continue;

            Vector3 spawnPos = GetSpawnPosition(arrivalPos);
            Quaternion rotation = GetLookRotation(arrivalPos - spawnPos);

            GameObject obj = Instantiate(fishParticlesPrefab, spawnPos, rotation, transform);
            obj.transform.localScale = fishParticlesPrefab.transform.localScale * modelScaleMultiplier;

            if (disablePhysicsOnClones)
                DisablePhysics(obj);

            Fish fish = new Fish();
            fish.obj = obj.transform;
            fish.spawnPos = spawnPos;
            fish.arrivalPos = arrivalPos;
            fish.targetPos = arrivalPos;
            fish.speed = swimSpeed * Random.Range(0.7f, 1.3f);

            fishList.Add(fish);
        }

        if (fishList.Count == 0)
            return;

        // jeg vælger en tilfældig fisk som senere skal bide
        bitingFishIndex = Random.Range(0, fishList.Count);
        biteTime = Random.Range(Mathf.Min(minBiteTime, (maxBiteTime - PlayerData.GetFishSpeedMultiplier())), Mathf.Max(minBiteTime, (maxBiteTime - PlayerData.GetFishSpeedMultiplier())));
        biteTime = Mathf.Max(0.1f, biteTime);
        approachStartTime = biteTime - Mathf.Clamp(approachDuration, 0.05f, biteTime);

        elapsedTime = 0f;
        arrivalTimer = 0f;
        hookedFish = null;
        state = FishState.Entering;
    }

    private Vector3 GetSpawnPosition(Vector3 arrivalPos)
    {
        // jeg finder en diagonal startposition til fisken
        for (int i = 0; i < 30; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            float distance = Random.Range(minSpawnHorizontalDistance, Mathf.Max(minSpawnHorizontalDistance, maxSpawnHorizontalDistance));

            Vector3 pos = new Vector3(arrivalPos.x + direction.x * distance, spawnY, arrivalPos.z + direction.y * distance);

            if (PositionIsInsideWater(pos))
                return pos;
        }

        return new Vector3(arrivalPos.x, spawnY, arrivalPos.z);
    }

    private void DisablePhysics(GameObject obj)
    {
        // jeg slår fysik og kollisioner fra på fiskene
        foreach (Rigidbody rb in obj.GetComponentsInChildren<Rigidbody>(true))
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            rb.useGravity = false;
            rb.isKinematic = true;
        }

        foreach (Collider col in obj.GetComponentsInChildren<Collider>(true))
            col.enabled = false;

        foreach (ParticleSystem ps in obj.GetComponentsInChildren<ParticleSystem>(true))
        {
            var collision = ps.collision;
            collision.enabled = false;
        }
    }

    private void UpdateEntering()
    {
        if (!castManager.WaitingForFish || !HookIsInWater())
        {
            StartRetreat();
            return;
        }

        // jeg får fiskene til at svømme diagonalt op til overfladen
        arrivalTimer += Time.deltaTime;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(arrivalTimer / Mathf.Max(0.1f, arrivalDuration)));

        foreach (Fish fish in fishList)
        {
            if (fish.obj == null)
                continue;

            Vector3 target = fish.arrivalPos;
            UpdateWaterHeight(ref target);

            MoveFish(fish, Vector3.Lerp(fish.spawnPos, target, t), true);
        }

        if (arrivalTimer >= arrivalDuration)
        {
            state = FishState.Roaming;
            elapsedTime = 0f;

            foreach (Fish fish in fishList)
            {
                if (TryGetRandomPosition(out Vector3 pos))
                    fish.targetPos = pos;
            }
        }
    }

    private void UpdateSwimming()
    {
        if (!castManager.WaitingForFish || !HookIsInWater())
        {
            StartRetreat();
            return;
        }

        elapsedTime += Time.deltaTime;

        // jeg får den udvalgte fisk til at begynde at svømme mod krogen
        if (state == FishState.Roaming && elapsedTime >= approachStartTime)
        {
            if (fishList[bitingFishIndex].obj == null)
            {
                StartRetreat();
                return;
            }

            approachOrigin = fishList[bitingFishIndex].obj.position;
            state = FishState.Approaching;
        }

        for (int i = 0; i < fishList.Count; i++)
        {
            Fish fish = fishList[i];

            if (fish.obj == null)
                continue;

            if (state == FishState.Approaching && i == bitingFishIndex)
            {
                MoveBitingFish(fish);
                continue;
            }

            // jeg lader de andre fisk svømme tilfældigt omkring krogen
            Vector3 current = fish.obj.position;
            Vector2 currentXZ = new Vector2(current.x, current.z);
            Vector2 targetXZ = new Vector2(fish.targetPos.x, fish.targetPos.z);
            Vector2 next = Vector2.MoveTowards(currentXZ, targetXZ, fish.speed * Time.deltaTime);

            Vector3 pos = new Vector3(next.x, current.y, next.y);
            UpdateWaterHeight(ref pos);
            MoveFish(fish, pos, false);

            if (Vector2.Distance(next, targetXZ) < 0.15f)
            {
                if (TryGetRandomPosition(out Vector3 newTarget))
                    fish.targetPos = newTarget;
            }
        }

        if (elapsedTime >= biteTime)
            BiteHook();
    }

    private void MoveBitingFish(Fish fish)
    {
        // jeg flytter fisken mod krogen uden at ændre dens dybde
        float duration = Mathf.Max(0.01f, biteTime - approachStartTime);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((elapsedTime - approachStartTime) / duration));

        Vector3 pos = Vector3.Lerp(approachOrigin, fishingDestination.position, t);
        UpdateWaterHeight(ref pos);

        MoveFish(fish, pos, false);
    }

    private void MoveFish(Fish fish, Vector3 pos, bool useY)
    {
        if (fish.obj == null)
            return;

        // jeg roterer fisken efter den retning den svømmer
        if (faceMovementDirection)
        {
            Vector3 direction = pos - fish.obj.position;

            if (!useY)
                direction.y = 0f;

            if (direction.sqrMagnitude > 0.000001f)
            {
                Quaternion rotation = GetLookRotation(direction);
                fish.obj.rotation = Quaternion.RotateTowards(fish.obj.rotation, rotation, rotationSpeed * Time.deltaTime);
            }
        }
        else
            fish.obj.rotation = Quaternion.Euler(modelRotationOffset);

        fish.obj.position = pos;
    }

    private Quaternion GetLookRotation(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.000001f)
            return Quaternion.Euler(modelRotationOffset);

        Vector3 up = Mathf.Abs(Vector3.Dot(direction.normalized, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up;

        return Quaternion.LookRotation(direction.normalized, up) * Quaternion.Euler(modelRotationOffset);
    }

    private void BiteHook()
    {
        if (fishList.Count == 0)
            return;

        if (!castManager.StartMinigameFromBite())
        {
            StartRetreat();
            return;
        }

        // jeg beholder den fisk som har bidt på krogen
        hookedFish = fishList[bitingFishIndex];

        if (hookedFish.obj != null)
        {
            Vector3 pos = hookedFish.obj.position;
            UpdateWaterHeight(ref pos);
            hookedFish.obj.position = pos;
            RotateHookedFish(true);
        }

        // jeg sender alle de andre fisk tilbage ned i vandet
        foreach (Fish fish in fishList)
        {
            if (fish != hookedFish)
                StartFishRetreat(fish);
        }

        state = FishState.Hooked;
    }

    private void UpdateHooked()
    {
        if (castManager.FishMinigameActive)
        {
            if (hookedFish != null && hookedFish.obj != null)
            {
                // jeg lader fisken følge krogens x og z, men ikke dens y
                Vector3 hook = fishingDestination.position;
                Vector3 pos = new Vector3(hook.x, hookedFish.obj.position.y, hook.z);

                UpdateWaterHeight(ref pos);
                hookedFish.obj.position = pos;

                // jeg får fisken til at kigge op på den rigtige krog
                RotateHookedFish(false);
            }
        }
        else
        {
            if (hookedFish != null)
            {
                if (hookedFish.obj != null)
                    Destroy(hookedFish.obj.gameObject);

                fishList.Remove(hookedFish);
                hookedFish = null;
            }

            state = FishState.Exiting;
        }

        UpdateRetreating();
    }

    private void RotateHookedFish(bool instant)
    {
        if (hookedFish == null || hookedFish.obj == null)
            return;

        Vector3 direction = fishingDestination.position - hookedFish.obj.position;

        if (direction.sqrMagnitude < 0.000001f)
            return;

        Quaternion rotation = GetLookRotation(direction);

        if (instant)
            hookedFish.obj.rotation = rotation;
        else
            hookedFish.obj.rotation = Quaternion.RotateTowards(hookedFish.obj.rotation, rotation, rotationSpeed * Time.deltaTime);
    }

    private void StartRetreat()
    {
        // jeg sender alle fisk tilbage til deres startposition
        foreach (Fish fish in fishList)
            StartFishRetreat(fish);

        state = FishState.Exiting;
    }

    private void StartFishRetreat(Fish fish)
    {
        if (fish.obj == null || fish.returning)
            return;

        fish.returning = true;
        fish.retreatTimer = 0f;
        fish.retreatPos = fish.obj.position;
    }

    private void UpdateRetreating()
    {
        for (int i = fishList.Count - 1; i >= 0; i--)
        {
            Fish fish = fishList[i];

            if (fish.obj == null)
            {
                fishList.RemoveAt(i);
                continue;
            }

            if (!fish.returning)
                continue;

            // jeg lader fisken svømme diagonalt ned og fjerner den bagefter
            fish.retreatTimer += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fish.retreatTimer / Mathf.Max(0.1f, retreatDuration)));

            MoveFish(fish, Vector3.Lerp(fish.retreatPos, fish.spawnPos, t), true);

            if (fish.retreatTimer >= retreatDuration)
            {
                Destroy(fish.obj.gameObject);
                fishList.RemoveAt(i);
            }
        }

        if (state == FishState.Exiting && fishList.Count == 0)
            state = FishState.Inactive;
    }

    private bool TryGetRandomPosition(out Vector3 pos)
    {
        Vector3 center = fishingDestination.position;

        // jeg finder et tilfældigt sted tæt på krogen
        for (int i = 0; i < 30; i++)
        {
            Vector2 direction = Random.insideUnitCircle.normalized;
            float distance = Random.Range(Mathf.Max(0f, minDistance), Mathf.Max(minDistance, maxDistance));

            Vector3 candidate = new Vector3(center.x + direction.x * distance, center.y, center.z + direction.y * distance);

            if (PositionIsInsideWater(candidate))
            {
                UpdateWaterHeight(ref candidate);
                pos = candidate;
                return true;
            }
        }

        pos = center;

        if (PositionIsInsideWater(pos))
        {
            UpdateWaterHeight(ref pos);
            return true;
        }

        return false;
    }

    private bool PositionIsInsideWater(Vector3 pos)
    {
        if (waterSurface == null || !waterSurface.isActiveAndEnabled)
            return false;

        if (!waterSurface.TryGetWaterHeight(pos, out float height))
            return false;

        if (waterArea != null)
        {
            Bounds bounds = waterArea.bounds;

            if (pos.x < bounds.min.x || pos.x > bounds.max.x || pos.z < bounds.min.z || pos.z > bounds.max.z)
                return false;
        }

        return true;
    }

    private void UpdateWaterHeight(ref Vector3 pos)
    {
        // jeg bruger vandets bølger til at holde fisken på den rigtige dybde
        if (waterSurface != null && waterSurface.TryGetWaterHeight(pos, out float height))
            pos.y = height + particleYOffset;
    }

    private void ClearFish()
    {
        // jeg fjerner alle fisk og nulstiller systemet
        foreach (Fish fish in fishList)
        {
            if (fish.obj != null)
                Destroy(fish.obj.gameObject);
        }

        fishList.Clear();
        hookedFish = null;
        arrivalTimer = 0f;
        elapsedTime = 0f;
        state = FishState.Inactive;
    }

    private void OnDisable()
    {
        ClearFish();
    }
}
