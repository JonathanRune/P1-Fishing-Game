using UnityEngine;
using UnityEngine.InputSystem;

public class FootstepSmoke : MonoBehaviour
{
    [SerializeField] private ParticleSystem smoke;
    private InputAction _sprintAction;
    [SerializeField] private float _sprintValue;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        _sprintAction = InputSystem.actions.FindAction("Sprint");
    }

    private void Update()
    {
        _sprintValue = _sprintAction.ReadValue<float>();

        Vector3 horizontalVelocity = rb.linearVelocity;
        horizontalVelocity.y = 0f;

        bool isMoving = horizontalVelocity.magnitude > 0.1f;
        bool isSprinting = _sprintValue > 0.5f;

        bool isGrounded = Physics.Raycast(
            transform.position,
            Vector3.down,
            1.1f
        );

        bool shouldPlaySmoke = isMoving && isSprinting && isGrounded;

        if (shouldPlaySmoke && !smoke.isPlaying)
            smoke.Play();
        else if (!shouldPlaySmoke && smoke.isPlaying)
            smoke.Stop();
    }
}