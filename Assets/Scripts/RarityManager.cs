using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine;


public enum Rarity
{
    Common,
    Uncommon,
    Rare,
    Epic,
    Legendary,

}


public class RarityManager : MonoBehaviour
{

    public static RarityManager Instance { get; private set; }



    [Serializable]
    public struct RarityEffect
    {
        public Rarity rarity;
        public GameObject prefab;
    }

    private Dictionary<Rarity, GameObject> lookup;

    [SerializeField] private RarityEffect[] effects;

    [SerializeField] private float destroyBuffer = 0.1f;

    public GameObject Play(Rarity rarity, Transform anchor)
    {
        if (!lookup.TryGetValue(rarity, out GameObject prefab))
        {
            Debug.LogWarning($"No effect registered for {rarity}");
            return null;
        }

        GameObject instance = Instantiate(prefab, anchor.position, Quaternion.identity, anchor);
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

        lookup = new Dictionary<Rarity, GameObject>();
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
