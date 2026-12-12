using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerSpawnManager : MonoBehaviour
{
    [SerializeField] private Transform playerCamera;

    private void Start()
    {
        ScenePositionData data = PlayerData.GetScenePosition(
            SceneManager.GetActiveScene().name
        );

        if (data == null)
            return;

        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
            rb.position = data.Position;
            rb.rotation = data.Rotation;
        }
        else
        {
            transform.SetPositionAndRotation(
                data.Position,
                data.Rotation
            );
        }

        if (playerCamera != null && data.HasCameraData)
        {
            playerCamera.SetPositionAndRotation(
                data.CameraPosition,
                data.CameraRotation
            );
        }
    }
}