using System.Net;
using UnityEditor.ShaderGraph.Drawing.Colors;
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
    
    void Start()
    {
        if (player == null)
            player = GameObject.FindGameObjectWithTag("Player").transform;

        if (oceanAmbience == null)
            oceanAmbience = GameObject.Find("Ocean Ambience").GetComponent<AudioSource>();
        
        islandCollider = island.GetComponent<MeshCollider>();
    }
    
    void Update()
    {
        // finder øens midtpunkt
        Vector3 islandCenter = islandCollider.bounds.center;

        // finder en nogenlunde radius på øen
        Vector2 islandExtents = new Vector2(islandCollider.bounds.extents.x, islandCollider.bounds.extents.z);
        float radius = islandExtents.magnitude;
        radius -= islandShoreOffset;
        
        CalculateRadiusDistance(radius, islandCenter);
    }

    void CalculateRadiusDistance(float radius, Vector3 center)
    {
        Vector3 playerDis = center - player.position;
        playerDis.y = 0f;

        float proximity = playerDis.magnitude / radius;
        Mathf.Clamp(proximity, 0f, 1f);

        float targetVolume = Mathf.Lerp(minVolume, maxVolume, proximity);
        oceanAmbience.volume = targetVolume;
    }
}
