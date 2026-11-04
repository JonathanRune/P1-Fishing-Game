using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class FishingLine : MonoBehaviour
{
    [Header("References")]
    public LineRenderer lineRenderer;
    public Transform fishingStart;
    public Transform fishingDestination;

    [Header("Rope Settings")]
    [Min(2)] public int segments = 20;
    [Min(0f)] public float gravity = 9.81f;
    [Range(0f, 0.2f)] public float damping = 0.02f;
    [Range(1, 30)] public int iterations = 15;

    [Header("Dynamic Length")]
    [Min(0f)] public float extraSlack = 0.15f;
    [Min(0.1f)] public float lengthAdjustSpeed = 10f;

    [Header("Water Floating")]
    public bool floatOnWater = true;
    [Min(0f)] public float waterOffset = 0.03f;
    [Min(0.1f)] public float waterRefreshInterval = 1f;

    private Vector3[] points;
    private Vector3[] previousPoints;
    private float currentRopeLength;

    private class WaterObject
    {
        public GameObject gameObject;
        public Collider[] colliders;
        public Renderer[] renderers;
    }

    private readonly List<WaterObject> waterObjects = new List<WaterObject>();
    private float nextWaterRefresh;

    private void OnEnable()
    {
        points = null;
        previousPoints = null;
        currentRopeLength = 0f;

        nextWaterRefresh = 0f;
        RefreshWaterObjects();
    }

    private bool HasReferences()
    {
        if (lineRenderer == null)
            lineRenderer = GetComponentInChildren<LineRenderer>();

        return lineRenderer != null &&
               fishingStart != null &&
               fishingDestination != null;
    }

    private void RefreshWaterObjects()
    {
        waterObjects.Clear();

        GameObject[] objects = GameObject.FindGameObjectsWithTag("Water");

        foreach (GameObject obj in objects)
        {
            WaterObject water = new WaterObject();

            water.gameObject = obj;
            water.colliders = obj.GetComponentsInChildren<Collider>();
            water.renderers = obj.GetComponentsInChildren<Renderer>();

            waterObjects.Add(water);
        }
    }

    private void UpdateWaterObjects()
    {
        if (Time.realtimeSinceStartup < nextWaterRefresh)
            return;

        nextWaterRefresh = Time.realtimeSinceStartup + waterRefreshInterval;

        RefreshWaterObjects();
    }

    private bool InsideWaterBounds(Bounds bounds, Vector3 position)
    {
        return position.x >= bounds.min.x &&
               position.x <= bounds.max.x &&
               position.z >= bounds.min.z &&
               position.z <= bounds.max.z;
    }

    private bool TryGetWaterHeight(Vector3 position, out float waterHeight)
    {
        waterHeight = float.NegativeInfinity;
        bool foundWater = false;

        foreach (WaterObject water in waterObjects)
        {
            if (water.gameObject == null || !water.gameObject.activeInHierarchy)
                continue;

            bool hasActiveCollider = false;

            // undersøger vandets overflade med raycast
            foreach (Collider col in water.colliders)
            {
                if (col == null || !col.enabled)
                    continue;

                hasActiveCollider = true;

                Bounds bounds = col.bounds;

                if (!InsideWaterBounds(bounds, position))
                    continue;

                Vector3 origin = new Vector3(
                    position.x,
                    bounds.max.y + 1f,
                    position.z
                );

                Ray ray = new Ray(origin, Vector3.down);
                float rayDistance = bounds.size.y + 2f;

                if (col.Raycast(ray, out RaycastHit hit, rayDistance))
                {
                    if (!foundWater || hit.point.y > waterHeight)
                    {
                        waterHeight = hit.point.y;
                        foundWater = true;
                    }
                }
            }

            // bruger objektets højde hvis vandet ikke har en collider
            if (!hasActiveCollider)
            {
                foreach (Renderer renderer in water.renderers)
                {
                    if (renderer == null || !renderer.enabled)
                        continue;

                    if (!InsideWaterBounds(renderer.bounds, position))
                        continue;

                    float height = water.gameObject.transform.position.y;

                    if (!foundWater || height > waterHeight)
                    {
                        waterHeight = height;
                        foundWater = true;
                    }
                }
            }
        }

        return foundWater;
    }

    private void ApplyWaterFloating()
    {
        if (!floatOnWater || points == null)
            return;

        int lastIndex = points.Length - 1;

        // holder alle frie punkter oven på vandet
        for (int i = 1; i < lastIndex; i++)
        {
            if (!TryGetWaterHeight(points[i], out float height))
                continue;

            float surfaceHeight = height + waterOffset;

            if (points[i].y < surfaceHeight)
            {
                points[i].y = surfaceHeight;

                // fjerner lodret fart når punktet rammer vandet
                previousPoints[i].y = surfaceHeight;
            }
        }
    }

    private float GetTargetLength()
    {
        float distance = Vector3.Distance(
            fishingStart.position,
            fishingDestination.position
        );

        return Mathf.Max(0.01f, distance + extraSlack);
    }

    private void InitializeRope()
    {
        int count = Mathf.Max(2, segments) + 1;

        points = new Vector3[count];
        previousPoints = new Vector3[count];

        currentRopeLength = GetTargetLength();

        float distance = Vector3.Distance(
            fishingStart.position,
            fishingDestination.position
        );

        float sag = CalculateSag(currentRopeLength, distance);

        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);

            Vector3 position = Vector3.Lerp(
                fishingStart.position,
                fishingDestination.position,
                t
            );

            position += Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;

            points[i] = position;
            previousPoints[i] = position;
        }
    }

    private float CalculateSag(float length, float distance)
    {
        float difference = Mathf.Max(
            0f,
            length * length - distance * distance
        );

        return Mathf.Sqrt(difference) * 0.35f;
    }

    private void FixedUpdate()
    {
        if (!Application.isPlaying || !HasReferences())
            return;

        int count = Mathf.Max(2, segments) + 1;

        if (points == null || points.Length != count)
            InitializeRope();

        SimulateRope(Time.fixedDeltaTime);
    }

    private void SimulateRope(float dt)
    {
        int lastIndex = points.Length - 1;

        float distance = Vector3.Distance(
            fishingStart.position,
            fishingDestination.position
        );

        float targetLength = GetTargetLength();

        float smooth = 1f - Mathf.Exp(-lengthAdjustSpeed * dt);

        currentRopeLength = Mathf.Lerp(
            currentRopeLength,
            targetLength,
            smooth
        );

        currentRopeLength = Mathf.Max(
            currentRopeLength,
            distance
        );

        float segmentLength = currentRopeLength / lastIndex;

        // verlet fysik
        for (int i = 1; i < lastIndex; i++)
        {
            Vector3 current = points[i];

            Vector3 velocity =
                (points[i] - previousPoints[i]) * (1f - damping);

            points[i] += velocity + Vector3.down * gravity * dt * dt;

            previousPoints[i] = current;
        }

        // holder afstanden mellem punkterne
        for (int step = 0; step < iterations; step++)
        {
            points[0] = fishingStart.position;
            points[lastIndex] = fishingDestination.position;

            for (int i = 0; i < lastIndex; i++)
            {
                Vector3 delta = points[i + 1] - points[i];
                float segmentDistance = delta.magnitude;

                if (segmentDistance < 0.0001f)
                    continue;

                Vector3 correction = delta *
                    ((segmentDistance - segmentLength) / segmentDistance);

                float weightA = i == 0 ? 0f : 1f;
                float weightB = i + 1 == lastIndex ? 0f : 1f;

                float total = weightA + weightB;

                if (total <= 0f)
                    continue;

                points[i] += correction * (weightA / total);
                points[i + 1] -= correction * (weightB / total);
            }
        }

        points[0] = fishingStart.position;
        points[lastIndex] = fishingDestination.position;

        // forhindrer linen i at synke gennem vandet
        ApplyWaterFloating();

        previousPoints[0] = points[0];
        previousPoints[lastIndex] = points[lastIndex];
    }

    private void LateUpdate()
    {
        if (!HasReferences())
            return;

        UpdateWaterObjects();

        int count = Mathf.Max(2, segments) + 1;

        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = count;

        if (Application.isPlaying)
        {
            if (points == null || points.Length != count)
                InitializeRope();

            points[0] = fishingStart.position;
            points[count - 1] = fishingDestination.position;

            for (int i = 0; i < count; i++)
            {
                lineRenderer.SetPosition(i, points[i]);
            }
        }
        else
        {
            // viser linen og vandets overflade i editoren
            float distance = Vector3.Distance(
                fishingStart.position,
                fishingDestination.position
            );

            float length = GetTargetLength();
            float sag = CalculateSag(length, distance);

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);

                Vector3 position = Vector3.Lerp(fishingStart.position, fishingDestination.position, t);

                position += Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;

                if (floatOnWater && i > 0 && i < count - 1)
                {
                    if (TryGetWaterHeight(position, out float height))
                    {
                        position.y = Mathf.Max(position.y, height + waterOffset);
                    }
                }

                lineRenderer.SetPosition(i, position);
            }
        }
    }
}
