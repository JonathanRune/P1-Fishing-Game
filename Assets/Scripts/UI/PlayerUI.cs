using System.Reflection.Emit;
using TMPro;
using UnityEngine;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text[] labels;
    
    void Update()
    {
        foreach (TMP_Text label in labels)
        {
            label.text = $"{PlayerData.Data.Doubloons}";
        }
    }
}
