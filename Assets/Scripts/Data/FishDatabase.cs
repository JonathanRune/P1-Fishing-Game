
using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(menuName = "Fishing/Fish Database")]
public class FishDatabase : ScriptableObject
{
    public List<FishDefinition> Fish;

    public FishDefinition GetFish(string id)
    {
        return Fish.Find(fish => fish.ID == id);
    }
}
