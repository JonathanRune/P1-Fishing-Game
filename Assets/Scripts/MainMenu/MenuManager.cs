using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using DG.Tweening;

public enum MenuStates
{
    Closed,
    LeftPages,
    Filled,
    RightPages,
}

[Serializable]
public class MenuStateData
{
    public MenuStates State;
    public Sprite Image;
}

public class MenuManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image BookImage;

    [Header("Configuration")]
    [SerializeField] private MenuStates InitialState;
    [SerializeField] private MenuStateData[] States;

    private MenuStates currentState;

    void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SetState(InitialState);
    }

    public void SetState(MenuStates state)
    {
        currentState = state;

        foreach (var data in States)
        {
            if (data.State == state)
            {
                BookImage.sprite = data.Image;
                return;
            }
        }

        Debug.LogWarning($"No image assigned for {state}");
    }

    public void Cycle()
    {
        int nextState = ((int)currentState + 1) % Enum.GetValues(typeof(MenuStates)).Length;

        SetState((MenuStates)nextState);
    }

    private float Timer = 0;

    void Update()
    {
        Timer += Time.deltaTime;

        if (Timer >= 1f)
        {
            Timer = 0;
            Cycle();
            Debug.Log($"Switching state to {currentState}");
        }
    }

    public void PlayGame()
    {
        LoadingScreen.LoadScene(1);
    }

    public void QuitGame()
    {
        Application.Quit();
    }
}
