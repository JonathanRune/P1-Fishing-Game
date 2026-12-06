using UnityEngine;

public class OutOfBounds : MonoBehaviour
{
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Vector3 Origo;
    [SerializeField] private float RadiusBounds;
    [SerializeField] private float Margin;
    [SerializeField] private float ReturnSpeed = 5f;
    //[SerializeField] private float RotationSpeed = 8f;

    private bool movingPlayer = false;

    private void Update()
    {
        Vector3 playerPosition = playerMovement.transform.position;

        Vector3 direction = playerPosition - Origo;
        direction.y = 0f;

        float distance = direction.magnitude;

        if (distance > RadiusBounds)
        {
            movingPlayer = true;
            playerMovement.ChangeControl(false);
        }

        if (!movingPlayer)
            return;

        Vector3 targetPosition = Origo +
            direction.normalized * (RadiusBounds - Margin);

        targetPosition.y = playerPosition.y;

        Vector3 previousPosition = playerPosition;

        playerMovement.transform.position = Vector3.MoveTowards(
            playerPosition,
            targetPosition,
            ReturnSpeed * Time.deltaTime
        );

        // Calculate actual movement direction
        Vector3 movementDirection = targetPosition - playerPosition;

        movementDirection.y = 0f;

        playerMovement.ForceMovement(movementDirection.normalized);

        // Animation
        playerMovement._animator.SetBool("Walking", true);

        // Check if player reached the margin
        Vector3 currentDirection =
            playerMovement.transform.position - Origo;

        currentDirection.y = 0f;

        if (currentDirection.magnitude <= RadiusBounds - Margin)
        {
            movingPlayer = false;
            playerMovement.ChangeControl(true);
            playerMovement._animator.SetBool("Walking", false);
        }
    }
}