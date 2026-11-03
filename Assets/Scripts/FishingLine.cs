
using UnityEngine;

[ExecuteAlways]
public class FishingLine : MonoBehaviour
{
    [Header("References")]
    public LineRenderer lineRenderer;
    public Transform fishingStart;
    public Transform fishingDestination;

    [Header("Rope Settings")]
    [Min(2)] public int segments = 15;
    [Min(0.1f)] public float ropeLength = 2f;
    [Min(0f)] public float gravity = 9.81f;
    [Range(0f, 0.2f)] public float damping = 0.02f;
    [Min(0.1f)] public float endWeight = 4f;
    [Range(1, 30)] public int iterations = 12;

    // gemmer positionen for hvert punkt på linen
    private Vector3[] points;
    private Vector3[] previousPoints;

    private void OnEnable()
    {
        points = null;
        previousPoints = null;
    }

    private bool HasReferences()
    {
        // finder automatisk line renderer hvis den mangler
        if (lineRenderer == null)
            lineRenderer = GetComponentInChildren<LineRenderer>();

        return lineRenderer != null &&
               fishingStart != null &&
               fishingDestination != null;
    }

    private void InitializeRope()
    {
        int count = Mathf.Max(2, segments) + 1;

        points = new Vector3[count];
        previousPoints = new Vector3[count];

        // fordeler punkterne mellem start og destination
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);

            points[i] = Vector3.Lerp(
                fishingStart.position,
                fishingDestination.position,
                t
            );

            previousPoints[i] = points[i];
        }
    }

    private void FixedUpdate()
    {
        if (!Application.isPlaying || !HasReferences())
            return;

        if (points == null || points.Length != Mathf.Max(2, segments) + 1)
            InitializeRope();

        SimulateRope(Time.fixedDeltaTime);
    }

    private void SimulateRope(float dt)
    {
        int lastIndex = points.Length - 1;

        // simulerer kun punkterne mellem de to ender
        for (int i = 1; i < lastIndex; i++)
        {
            Vector3 current = points[i];

            // verlet integration
            Vector3 velocity = (points[i] - previousPoints[i]) * (1f - damping);

            points[i] += velocity + Vector3.down * gravity * dt * dt;

            previousPoints[i] = current;
        }

        float segmentLength = ropeLength / lastIndex;

        // gentager constraints for at holde linen samlet
        for (int step = 0; step < iterations; step++)
        {
            // begge ender følger deres transforms
            points[0] = fishingStart.position;
            points[lastIndex] = fishingDestination.position;

            for (int i = 0; i < lastIndex; i++)
            {
                Vector3 delta = points[i + 1] - points[i];
                float distance = delta.magnitude;

                if (distance < 0.0001f)
                    continue;

                Vector3 correction = delta * ((distance - segmentLength) / distance);

                // første og sidste punkt må ikke flyttes
                float weightA = i == 0 ? 0f : 1f;
                float weightB = i + 1 == lastIndex ? 0f : 1f;

                float total = weightA + weightB;

                if (total <= 0f)
                    continue;

                points[i] += correction * (weightA / total);
                points[i + 1] -= correction * (weightB / total);
            }
        }

        // sikrer at enderne altid sidder præcist
        points[0] = fishingStart.position;
        points[lastIndex] = fishingDestination.position;

        previousPoints[0] = points[0];
        previousPoints[lastIndex] = points[lastIndex];
    }

    private void LateUpdate()
    {
        if (!HasReferences())
            return;

        int count = Mathf.Max(2, segments) + 1;

        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = count;

        if (Application.isPlaying)
        {
            if (points == null || points.Length != count)
                InitializeRope();

            // opdaterer begge ender, også mellem physics updates
            points[0] = fishingStart.position;
            points[count - 1] = fishingDestination.position;

            for (int i = 0; i < count; i++)
                lineRenderer.SetPosition(i, points[i]);
        }
        else
        {
            // viser linen i editoren uden fysik
            float distance = Vector3.Distance(
                fishingStart.position,
                fishingDestination.position
            );

            float sag = Mathf.Max(0f, ropeLength - distance) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / (count - 1);

                Vector3 position = Vector3.Lerp(
                    fishingStart.position,
                    fishingDestination.position,
                    t
                );

                position += Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;

                lineRenderer.SetPosition(i, position);
            }
        }
    }
}
