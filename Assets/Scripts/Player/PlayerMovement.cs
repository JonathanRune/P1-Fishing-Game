
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    public float Speed = 10f;
    public float RunSpeed = 12f;
    public float RotationSpeed = 15f;

    [Header("References")]
    public Transform CameraTransform;
    public GameObject FishingRod;
    public Animator _animator;

    [SerializeField] private Transform CharacterModel;
    private Quaternion _initialModelRotation;

    [Header("Lean Settings")]
    public float LeanAngle = 20f;
    public float LeanSpeed = 8f;

    public float WalkingForwardLean = 5f;
    public float RunningForwardLean = 12f;

    [Header("Ground Check & Gravity")]
    [SerializeField] private float _groundCheckDistance = 1.1f;
    [SerializeField] private LayerMask _groundLayer;
    [SerializeField] private float _fallMultiplier = 2.5f;

    // Components
    private Rigidbody _rigidBody;
    private InputAction _moveAction;
    private InputAction _sprintAction;

    // Movement
    private Vector2 _moveValue;
    private Vector3 _movementVector;
    private float _sprintValue;
    private float _currentSpeed;
    private Quaternion _targetRotation;

    // Visual leaning
    private float _currentLeanX;
    private float _currentLeanZ;
    private Quaternion _initialVisualRotation;

    // Animation states
    private bool isWalking;
    private bool isRunning;
    private bool isCasting;
    private bool isReeling;

    // Control states
    public static bool movementLocked = false;

    private bool hasControl = true;
    private bool isForcedWalking;
    private bool isGrounded;

    void Awake()
    {
        _rigidBody = GetComponent<Rigidbody>();

        _rigidBody.interpolation =
            RigidbodyInterpolation.Interpolate;

        //_rigidBody.constraints &= ~RigidbodyConstraints.FreezeRotationY;

        //_rigidBody.constraints |= RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

        _targetRotation = _rigidBody.rotation;

        if (_animator != null)
            _animator.applyRootMotion = false;

        if (CharacterModel == transform)
        {
            Debug.LogError(
                "CharacterModel cannot be the Player itself!"
            );

            CharacterModel = null;
        }

        if (CharacterModel != null)
            _initialModelRotation = CharacterModel.localRotation;
    }

    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        _moveAction = InputSystem.actions.FindAction("Move");
        _sprintAction = InputSystem.actions.FindAction("Sprint");

        movementLocked = false;
    }

    void Update()
    {
        ReadInput();
        CalculateMovement();
        UpdateAnimations();
    }

    void FixedUpdate()
    {
        HandleGravity();
        ApplyMovement();
        ApplyRotation();
    }

    void LateUpdate()
    {
        UpdateVisualLean();
    }

    // INPUT

    private void ReadInput()
    {
        Vector3 input = _moveAction.ReadValue<Vector3>();

        _moveValue = new Vector2(input.x, input.z);
        _sprintValue = _sprintAction.ReadValue<float>();

        isReeling = Mouse.current != null &&
                    Mouse.current.leftButton.isPressed;
    }

    // MOVEMENT

    private void CalculateMovement()
    {
        if (!hasControl || movementLocked)
        {
            _movementVector = Vector3.zero;
            _currentSpeed = 0f;

            isWalking = false;
            isRunning = false;

            return;
        }

        Vector3 cameraForward = CameraTransform.forward;
        Vector3 cameraRight = CameraTransform.right;

        cameraForward.y = 0f;
        cameraRight.y = 0f;

        cameraForward.Normalize();
        cameraRight.Normalize();

        _movementVector =
            cameraForward * _moveValue.y +
            cameraRight * _moveValue.x;

        _movementVector.Normalize();

        isWalking = _movementVector.sqrMagnitude > 0.01f;
        isRunning = isWalking && _sprintValue > 0f;

        _currentSpeed = isRunning ? RunSpeed : Speed;

        if (isWalking)
        {
            _targetRotation = Quaternion.LookRotation(_movementVector);
        }
    }

    private void ApplyMovement()
    {
        Vector3 velocity = _rigidBody.linearVelocity;

        if (!hasControl || movementLocked)
        {
            velocity.x = 0f;
            velocity.z = 0f;
        }
        else
        {
            velocity.x = _movementVector.x * _currentSpeed;
            velocity.z = _movementVector.z * _currentSpeed;
        }

        _rigidBody.linearVelocity = velocity;
    }

    private void ApplyRotation()
    {
        if ((!hasControl || movementLocked) && !isForcedWalking)
            return;

        if (!isWalking && !isForcedWalking)
            return;

        Quaternion rotation = Quaternion.Slerp(
            _rigidBody.rotation,
            _targetRotation,
            RotationSpeed * Time.fixedDeltaTime
        );

        _rigidBody.MoveRotation(rotation);
    }

    // VISUAL LEAN

    private void UpdateVisualLean()
    {
        if (CharacterModel == null)
            return;

        float targetLeanX = 0f;
        float targetLeanZ = 0f;

        if (isWalking && hasControl && !movementLocked)
        {
            float turnAngle = Vector3.SignedAngle(
                transform.forward,
                _movementVector,
                Vector3.up
            );

            targetLeanZ = -Mathf.Clamp(
                turnAngle / 45f,
                -1f,
                1f
            ) * LeanAngle;

            targetLeanX = isRunning
                ? RunningForwardLean
                : WalkingForwardLean;
        }

        float smoothing = 1f - Mathf.Exp(
            -LeanSpeed * Time.deltaTime
        );

        _currentLeanX = Mathf.Lerp(
            _currentLeanX,
            targetLeanX,
            smoothing
        );

        _currentLeanZ = Mathf.Lerp(
            _currentLeanZ,
            targetLeanZ,
            smoothing
        );

        CharacterModel.localRotation =
            Quaternion.Euler(
                _currentLeanX,
                0f,
                _currentLeanZ
            ) * _initialModelRotation;
    }

    // ANIMATIONS

    private void UpdateAnimations()
    {
        if (_animator == null)
            return;

        if (!hasControl)
        {
            _animator.SetBool("Walking", isForcedWalking);
            _animator.SetBool("Running", false);

            return;
        }

        _animator.SetBool("Walking", isWalking);
        _animator.SetBool("Running", isRunning);

        _animator.SetBool(
            "Casting",
            isCasting && !isRunning
        );

        _animator.SetBool(
            "Reeling",
            isReeling && !isRunning
        );

        _animator.SetFloat(
            "ReelSpeed",
            isReeling ? 1f : 0f
        );
    }

    // GRAVITY

    private void HandleGravity()
    {
        isGrounded = Physics.Raycast(
            _rigidBody.position,
            Vector3.down,
            _groundCheckDistance,
            _groundLayer,
            QueryTriggerInteraction.Ignore
        );

        if (!isGrounded)
        {
            _rigidBody.AddForce(
                Physics.gravity * (_fallMultiplier - 1f),
                ForceMode.Acceleration
            );
        }
    }

    // EXTERNAL CONTROL

    public static void LockMovement(bool shouldLock)
    {
        movementLocked = shouldLock;
    }

    public void ChangeControl(bool canControl)
    {
        hasControl = canControl;

        if (canControl)
            isForcedWalking = false;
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

        _targetRotation = Quaternion.LookRotation(
            direction.normalized
        );
    }

    public void StartCast()
    {
        isCasting = true;
    }

    public void EndCast()
    {
        isCasting = false;
    }

    // DEBUG

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Application.isPlaying && isGrounded
            ? Color.green
            : Color.red;

        Gizmos.DrawLine(
            transform.position,
            transform.position +
            Vector3.down * _groundCheckDistance
        );
    }
}
