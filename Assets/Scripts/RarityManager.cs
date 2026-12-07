using System;
using System.Collections.Generic;
using UnityEngine;

public class RarityManager : MonoBehaviour
{

    public static RarityManager Instance { get; private set; }

    [Serializable]
    public struct RarityEffect
    {
        public FishRarity rarity;
        public GameObject prefab;
    }

    private Dictionary<FishRarity, GameObject> lookup;

    [SerializeField] private RarityEffect[] effects;

    [SerializeField] private float destroyBuffer = 0.1f;

    public GameObject Play(FishRarity rarity)
    {
        if (!lookup.TryGetValue(rarity, out GameObject prefab))
        {
            Debug.LogWarning($"No effect registered for {rarity}");
            return null;
        }

        GameObject instance = Instantiate(prefab, this.gameObject.transform.position, Quaternion.identity);
        Debug.Log(instance.name);
        instance.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        Destroy(instance, GetLifetime(instance) + destroyBuffer);
        return instance;
    }

    private float GetLifetime(GameObject instance)
    {
        float longest = 0f;
        var systems = instance.GetComponentsInChildren<ParticleSystem>();

        foreach (var ps in systems)
        {
            var main = ps.main;
            float total = main.duration + main.startDelay.constantMax + main.startLifetime.constantMax;
            longest = Mathf.Max(longest, total);
        }

        return longest > 0f ? longest : 2f;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        lookup = new Dictionary<FishRarity, GameObject>();
        foreach (var e in effects)
        {
            if (e.prefab == null)
            {
                Debug.LogWarning($"No prefab assigned for {e.rarity}");
                continue;
            }
            lookup[e.rarity] = e.prefab;
        }
    }
    
}
