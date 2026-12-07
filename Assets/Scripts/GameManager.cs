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

        if (TutorialManager == null) return;
        TutorialManager.ShowCurrentStep();
    }

    void Update()
    {
        if(TutorialManager == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.Click);
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.SpaceBar);
        }
    }
}