using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    public InputActionReference interactAction;
    [SerializeField] public TutorialManager TutorialManager;
    
    void Start()
    {
        PlayerData.LoadGameData();
        TutorialManager.ShowCurrentStep();
    }

    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.ClickInventory);
            TutorialManager.AdvanceTutorial(TutorialConditions.EquipRod);
            TutorialManager.AdvanceTutorial(TutorialConditions.Booth);
            TutorialManager.AdvanceTutorial(TutorialConditions.Click);
        }
    }
}