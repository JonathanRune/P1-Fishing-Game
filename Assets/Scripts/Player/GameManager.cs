using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public InputActionReference interactAction;
    [SerializeField] public TutorialManager TutorialManager;
    [SerializeField] private float doubleClickTime = 0.3f;
    private float lastShiftPress = float.NegativeInfinity;

    void Start()
    {
        PlayerData.LoadGameData();

        if (TutorialManager == null) return;
        TutorialManager.ShowCurrentStep();

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void Update()
    {
        if (TutorialManager == null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.Click);
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            TutorialManager.AdvanceTutorial(TutorialConditions.SpaceBar);
        }

        //should be removed or commented for published build
        if (Keyboard.current.rightShiftKey.wasPressedThisFrame)
        {
            if (Time.unscaledTime - lastShiftPress <= doubleClickTime)
            {
                PlayerData.WipeData();
                lastShiftPress = float.NegativeInfinity;

                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            else
            {
                lastShiftPress = Time.unscaledTime;
            }
        }
    }
}