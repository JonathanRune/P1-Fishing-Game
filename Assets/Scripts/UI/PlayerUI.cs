using System.Reflection.Emit;
using TMPro;
using UnityEngine;

public class PlayerUI : MonoBehaviour
{
    [SerializeField] private TMP_Text[] labels;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        foreach (TMP_Text label in labels)
        {
            label.text = $"{PlayerData.Data.Doubloons}";
        }
    }
}
