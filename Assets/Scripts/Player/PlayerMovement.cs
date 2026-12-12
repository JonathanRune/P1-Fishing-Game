using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerMovement : MonoBehaviour
{
    public float Speed = 10;
    public float RunSpeed = 12;
    public float RotationSpeed = 15f;
    public Transform CameraTransform;
    public GameObject FishingRod;

    //public GameObject FishingRodParent;
    //public GameObject FishingRodFishingParent;

    //public Vector3 FishingRodOffset1;
    //public Vector3 FishingRodOffset2;

    public float LeanAngle = 20f;
    public float LeanSpeed = 8f;

    public float WalkingForwardLean = 5f;
    public float RunningForwardLean = 12f;

    private float _currentLeanX;
    private float _currentLeanZ;
    private float _previousLean;

    private InputAction _moveAction;
    private InputAction _sprintAction;
    private Rigidbody _rigidBody;

    private Vector3 _moveValue;
    private float _sprintValue;
    private Vector3 _movementVector;
    private float _currentSpeed;
    private Quaternion _targetRotation;
    public Animator _animator;

    private bool isCasting;
    private bool isReeling;

    public static bool movementLocked = false;
    private bool hasControl = true;
    private bool isForcedWalking;

    public static void LockMovement(bool shouldLock)
    {
        movementLocked = shouldLock;
    }

    public void ChangeControl(bool canControl)
    {
        hasControl = canControl;
    }

    public void StartCast()
    {
        isCasting = true;
    }

    public void EndCast()
    {
        isCasting = false;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _targetRotation = transform.rotation;

        _moveAction = InputSystem.actions.FindAction("Move");
        _rigidBody = GetComponent<Rigidbody>();
        _sprintAction = InputSystem.actions.FindAction("Sprint");

        movementLocked = false;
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
        _currentSpeed = movementLocked ? 0 : _currentSpeed;

        // Camera-relative movement
        _movementVector = hasControl ? (cameraForward * _moveValue.y + cameraRight * _moveValue.x).normalized : Vector3.zero;

        // Rotate player toward movement
        float targetLeanX = 0f;
        float targetLeanZ = 0f;

        bool isWalking = _movementVector.sqrMagnitude > 0.01f && !movementLocked && hasControl;
        bool isRunning = _movementVector.sqrMagnitude > 0.01f && _sprintValue > 0 && !movementLocked;
        isReeling = Mouse.current.leftButton.isPressed;

        //FishingRod.transform.parent = isCasting ? FishingRodFishingParent.transform : FishingRodParent.transform;

        if (!hasControl)
        {
            _animator.SetBool("Walking", isForcedWalking);
            _animator.SetBool("Running", false);
            return;
        }

        if (isWalking)
        {
            Quaternion targetRotation = Quaternion.LookRotation(_movementVector);

            float turnAngle = Vector3.SignedAngle(
                transform.forward,
                _movementVector,
                Vector3.up
            );

            targetLeanZ = Mathf.Clamp(
                -turnAngle / 90f * (LeanAngle * _currentSpeed),
                -LeanAngle * _currentSpeed,
                LeanAngle * _currentSpeed
            );

            // Optional forward lean while moving
            targetLeanX = isRunning
            ? RunningForwardLean
            : WalkingForwardLean;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                RotationSpeed * Time.deltaTime
            );
        }

        // Smoothly return BOTH axes to neutral
        _currentLeanX = Mathf.Lerp(
            _currentLeanX,
            targetLeanX,
            LeanSpeed * Time.deltaTime
        );

        _currentLeanZ = Mathf.Lerp(
            _currentLeanZ,
            targetLeanZ,
            LeanSpeed * Time.deltaTime
        );

        // Apply lean while preserving Y rotation
        Vector3 currentEuler = transform.eulerAngles;

        transform.rotation = Quaternion.Euler(
            _currentLeanX,
            currentEuler.y,
            _currentLeanZ
        );

        _animator.SetBool("Walking", isWalking);
        _animator.SetBool("Running", isRunning);
        _animator.SetBool("Casting", isCasting && !isRunning);
        _animator.SetBool("Reeling", isReeling && !isRunning);

        _animator.SetFloat("ReelSpeed", isReeling ? 1f : 0f);

        //FishingRod.transform.localPosition = isCasting ? FishingRodOffset2 : FishingRodOffset1;
    }

    public void ForceMovement(Vector3 direction)
    {
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
        {
            isForcedWalking = false;
            return;
        }

        isForcedWalking = true;

        Quaternion targetRotation = Quaternion.LookRotation(direction);

        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            RotationSpeed * Time.deltaTime
        );
    }

    [Header("Ground Check & Gravity")]
    [SerializeField] private float _groundCheckDistance = 1.1f; // Adjust to half your player height + 0.1f
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _fallMultiplier = 2.5f; // Total gravity multiplier when airborne

    void FixedUpdate()
    {
        bool isGrounded = Physics.Raycast(transform.position, Vector3.down, _groundCheckDistance, _groundLayer);

        // Only apply extra gravity when airborne
        if (!isGrounded)
        {
            // Since Use Gravity is checked (1x), add (_fallMultiplier - 1f) for extra pull
            _rigidBody.AddForce(Physics.gravity * (_fallMultiplier - 1f), ForceMode.Acceleration);
        }

        _rigidBody.linearVelocity = new Vector3(
            _movementVector.x * _currentSpeed,
            _rigidBody.linearVelocity.y,
            _movementVector.z * _currentSpeed
        );
    }
}
