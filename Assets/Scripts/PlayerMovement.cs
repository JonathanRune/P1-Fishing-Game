using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    public float Speed = 10;
    public float RunSpeed = 12;
    public float RotationSpeed = 15f;
    public Transform CameraTransform;

    private InputAction _moveAction;
    private InputAction _sprintAction;
    private Rigidbody _rigidBody;

    private Vector3 _moveValue;
    private float _sprintValue;
    private Vector3 _movementVector;
    private float _currentSpeed;

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _moveAction = InputSystem.actions.FindAction("Move");
        _rigidBody = GetComponent<Rigidbody>();
        _sprintAction = InputSystem.actions.FindAction("Sprint");
    }


    void Update()
    {
        Vector3 input = _moveAction.ReadValue<Vector3>();
        _moveValue = new Vector2(input.x, input.z);
        _sprintValue = _sprintAction.ReadValue<float>();

        // Camera directions
        Vector3 cameraForward = CameraTransform.forward;
        Vector3 cameraRight = CameraTransform.right;

        // Flatten camera directions
        cameraForward.y = 0;
        cameraRight.y = 0;

        cameraForward.Normalize();
        cameraRight.Normalize();

        _currentSpeed = _sprintValue > 0 ? RunSpeed : Speed;

        // Camera-relative movement
        _movementVector =
            (cameraForward * _moveValue.y +
             cameraRight * _moveValue.x).normalized;

        // Rotate player toward movement
        if (_movementVector.magnitude > 0.01f)
        {
            Quaternion targetRotation =
                Quaternion.LookRotation(_movementVector);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                RotationSpeed * Time.deltaTime
            );
        }
    }

    void FixedUpdate()
    {
        _rigidBody.linearVelocity = new Vector3(
            _movementVector.x * _currentSpeed,
            _rigidBody.linearVelocity.y,
            _movementVector.z * _currentSpeed
        );
    }
}
