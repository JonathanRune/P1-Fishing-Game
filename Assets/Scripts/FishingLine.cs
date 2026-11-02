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
        // nulstiller punkterne når scriptet bliver aktiveret
        points = null;
        previousPoints = null;
    }

    private bool HasReferences()
    {
        // prøver selv at finde line renderer hvis den mangler
        if (lineRenderer == null)
            lineRenderer = GetComponentInChildren<LineRenderer>();

        // tjekker at alle nødvendige objekter findes
        return lineRenderer != null && fishingStart != null && fishingDestination != null;
    }

    private void InitializeRope()
    {
        // opretter et punkt mere end antal segmenter
        int count = Mathf.Max(2, segments) + 1;

        points = new Vector3[count];
        previousPoints = new Vector3[count];

        // fordeler punkterne jævnt mellem start og slut
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);

            points[i] = Vector3.Lerp(fishingStart.position, fishingDestination.position, t);

            // gemmer startpositionen til fysikberegningen
            previousPoints[i] = points[i];
        }
    }

    private void FixedUpdate()
    {
        // fysikken skal kun køre når spillet er startet
        if (!Application.isPlaying || !HasReferences())
            return;

        // opretter linen hvis punkterne mangler eller antal er ændret
        if (points == null || points.Length != Mathf.Max(2, segments) + 1)
            InitializeRope();

        SimulateRope(Time.fixedDeltaTime);
    }

    private void SimulateRope(float dt)
    {
        // beregner bevægelsen for alle punkter undtagen det første
        // det første punkt skal altid sidde fast på fiskestangen
        for (int i = 1; i < points.Length; i++)
        {
            Vector3 current = points[i];

            // bruger forskellen mellem nuværende og tidligere position
            // til at finde punktets bevægelse
            Vector3 velocity = (points[i] - previousPoints[i]) * (1f - damping);

            // tilføjer bevægelse og tyngdekraft til punktet
            points[i] += velocity + Vector3.down * gravity * dt * dt;

            // gemmer den gamle position til næste beregning
            previousPoints[i] = current;
        }

        // finder hvor langt der skal være mellem hvert punkt
        float segmentLength = ropeLength / (points.Length - 1);

        // gentager beregningen flere gange så linen holder sin længde
        for (int step = 0; step < iterations; step++)
        {
            // sørger for at linen altid starter ved fiskestangen
            points[0] = fishingStart.position;

            for (int i = 0; i < points.Length - 1; i++)
            {
                // finder retningen og afstanden mellem to punkter
                Vector3 delta = points[i + 1] - points[i];
                float distance = delta.magnitude;

                // undgår at dividere med nul
                if (distance < 0.0001f)
                    continue;

                // beregner hvor meget punkterne skal flyttes
                // for at holde den rigtige afstand
                Vector3 correction = delta * ((distance - segmentLength) / distance);

                // det første punkt må ikke flytte sig
                float weightA = i == 0 ? 0f : 1f;

                // det sidste punkt påvirkes af endWeight
                // en højere værdi gør det sværere at flytte
                float weightB = i + 1 == points.Length - 1
                    ? 1f / endWeight
                    : 1f;

                float total = weightA + weightB;

                // flytter punkterne så afstanden bliver korrekt
                // vægtene bestemmer hvor meget hvert punkt flytter sig
                points[i] += correction * (weightA / total);
                points[i + 1] -= correction * (weightB / total);
            }
        }

        // låser startpunktet fast igen efter beregningen
        points[0] = fishingStart.position;

        // flytter destinationen til det sidste punkt på linen
        fishingDestination.position = points[points.Length - 1];
    }

    private void LateUpdate()
    {
        // stopper hvis vi mangler nogle af objekterne
        if (!HasReferences())
            return;

        int count = Mathf.Max(2, segments) + 1;

        // bruger globale positioner så objekterne kan bevæge sig frit
        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = count;

        if (Application.isPlaying)
        {
            // opretter nye punkter hvis de ikke findes
            if (points == null || points.Length != count)
                InitializeRope();

            // opdaterer startpunktet til fiskestangens position
            points[0] = fishingStart.position;

            // sender alle de beregnede positioner til line renderer
            for (int i = 0; i < count; i++)
                lineRenderer.SetPosition(i, points[i]);
        }
        else
        {
            // viser linen i editoren uden at starte fysikken
            float distance = Vector3.Distance(fishingStart.position, fishingDestination.position);

            // beregner hvor meget linen skal hænge ned
            // hvis linen er længere end afstanden mellem objekterne
            float sag = Mathf.Max(0f, ropeLength - distance) * 0.5f;

            for (int i = 0; i < count; i++)
            {
                // t går fra 0 til 1 langs hele linen
                float t = (float)i / (count - 1);

                // finder punktets position mellem start og slut
                Vector3 position = Vector3.Lerp(fishingStart.position, fishingDestination.position, t);

                // bruger sinus til at lave en blød bue nedad
                // buen er størst på midten og nul ved enderne
                position += Vector3.down * Mathf.Sin(t * Mathf.PI) * sag;

                // opdaterer punktet på line renderer
                lineRenderer.SetPosition(i, position);
            }
        }
    }
}