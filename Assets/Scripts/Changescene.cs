using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class Changescene : MonoBehaviour
{
    public Transform boat;
    public GameObject player;
    public Transform playerCamera;

    public string sceneName;
    public float maxDistance = 5f;

    private void Update()
    {
        float distance = Vector3.Distance(
            boat.position,
            player.transform.position
        );

        if (distance > maxDistance)
            return;

        if (Keyboard.current != null &&
            Keyboard.current.tKey.wasPressedThisFrame)
        {
            PlayerData.SaveScenePosition(
                SceneManager.GetActiveScene().name,
                player.transform,
                playerCamera
            );

            LoadingScreen.LoadScene(sceneName);
        }
    }
}