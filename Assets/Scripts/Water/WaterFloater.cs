using UnityEngine;
using System.Collections.Generic;

public class WaterFloater : MonoBehaviour
{
    [Header("Floating")]
    public float floatHeight = 0.05f;
    public float floatStrength = 35f;
    public float floatDamping = 10f;
    public float waterDrag = 2f;

    [Header("Detection")]
    public float exitDistance = 1f;
    public float waterRefreshInterval = 2f;

    [Header("Without Rigidbody")]
    public float followSpeed = 8f;

    private Rigidbody rb;
    private bool isFloating = false;

    private List<PlaneGen> waters = new List<PlaneGen>();
    private float nextWaterRefresh;

    private void Start()
    {
        rb = GetComponent<Rigidbody>();
        RefreshWater();
    }

    private void RefreshWater()
    {
        waters.Clear();

        GameObject[] objects = GameObject.FindGameObjectsWithTag("Water");

        foreach (GameObject obj in objects)
        {
            PlaneGen[] planes = obj.GetComponentsInChildren<PlaneGen>();

            foreach (PlaneGen plane in planes)
            {
                if (!waters.Contains(plane))
                    waters.Add(plane);
            }
        }
    }

    private bool GetWaterHeight(Vector3 position, out float height)
    {
        height = float.NegativeInfinity;
        bool found = false;

        foreach (PlaneGen water in waters)
        {
            if (water == null || !water.isActiveAndEnabled)
                continue;

            if (water.TryGetWaterHeight(position, out float surface))
            {
                height = Mathf.Max(height, surface);
                found = true;
            }
        }

        return found;
    }

    private void FixedUpdate()
    {
        if (Time.time >= nextWaterRefresh)
        {
            RefreshWater();
            nextWaterRefresh = Time.time + waterRefreshInterval;
        }

        // lader andre scripts styre kinematic rigidbodies
        if (rb != null && rb.isKinematic)
        {
            isFloating = false;
            return;
        }

        Vector3 position = rb != null ? rb.position : transform.position;

        if (!GetWaterHeight(position, out float waterHeight))
        {
            isFloating = false;
            return;
        }

        float targetHeight = waterHeight + floatHeight;

        // begynder først at flyde når objektet rører vandet
        if (!isFloating)
        {
            if (position.y <= targetHeight)
                isFloating = true;
            else
                return;
        }

        // stopper med at flyde hvis objektet forlader vandet
        if (position.y > targetHeight + exitDistance)
        {
            isFloating = false;
            return;
        }

        if (rb != null)
        {
            FloatRigidbody(targetHeight);
        }
        else
        {
            FloatTransform(targetHeight);
        }
    }

    private void FloatRigidbody(float targetHeight)
    {
        float difference = targetHeight - rb.position.y;

        // fjederkraft og dæmpning holder objektet på overfladen
        float springForce = difference * floatStrength - rb.linearVelocity.y * floatDamping;

        float gravityCompensation = rb.useGravity ? -Physics.gravity.y : 0f;

        rb.AddForce(Vector3.up * (springForce + gravityCompensation), ForceMode.Acceleration);

        // vandmodstand sænker den vandrette fart
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        rb.AddForce(-horizontalVelocity * waterDrag, ForceMode.Acceleration);
    }

    private void FloatTransform(float targetHeight)
    {
        Vector3 position = transform.position;

        // følger bølgerne uden rigidbody
        float smooth = 1f - Mathf.Exp(-followSpeed * Time.fixedDeltaTime);

        position.y = Mathf.Lerp(position.y, targetHeight, smooth);

        transform.position = position;
    }
}
