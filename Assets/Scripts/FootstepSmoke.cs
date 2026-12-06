using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class FootstepSmoke : MonoBehaviour
{
    public ParticleSystem smokeParticles;
    private InputAction _sprintAction;
    [SerializeField] private float _sprintValue;
    public LayerMask groundLayer;

    private bool smokeActive = false;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        _sprintAction = InputSystem.actions.FindAction("Sprint");
        smokeParticles.Stop();
    }

    private void FixedUpdate()
    {
        _sprintValue = _sprintAction.ReadValue<float>();

        Vector3 horizontalVelocity = rb.linearVelocity;
        horizontalVelocity.y = 0f;

        bool isMoving = horizontalVelocity.magnitude > 5f;
        // Debug.Log(horizontalVelocity.magnitude);
        bool isSprinting = _sprintValue > 0.5f;

        bool isGrounded = Physics.Raycast(transform.position, Vector3.down, 5f, groundLayer);

        bool shouldPlaySmoke = isMoving && isSprinting && isGrounded;

        if (shouldPlaySmoke && !smokeActive)
        {
            smokeParticles.Play();
            Debug.Log("Playing");
            smokeActive = true;
        }
        else if (!shouldPlaySmoke && smokeActive)
        {
            smokeParticles.Stop();
            Debug.Log("Stopping");
            smokeActive = false;
        }
    }
}