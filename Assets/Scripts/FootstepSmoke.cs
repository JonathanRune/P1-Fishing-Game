using UnityEngine;
public class FootstepSmoke : MonoBehaviour
{
    [SerializeField] private ParticleSystem smoke;
    [SerializeField] private float minSpeed = 0.5f;

    private Rigidbody rb;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Update()
    {
        bool isMoving = rb.linearVelocity.magnitude > minSpeed;
        bool isGrounded = Physics.Raycast(
            transform.position,
            Vector3.down,
            1.1f
        );

        if (isMoving && isGrounded)
        {
            if (!smoke.isPlaying)
                smoke.Play();
        }
        else
        {
            if (smoke.isPlaying)
                smoke.Stop();
        }
    }
}