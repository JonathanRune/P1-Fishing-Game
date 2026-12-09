using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public class CameraZoom : MonoBehaviour
{
    [Header("References")]
    public CinemachineCamera Camera;
    [SerializeField] private FishIndexController fishIndexController;
    [SerializeField] private ShopController shopController;
    [SerializeField] private RadioManager radioManager;

    [Header("Zoom Settings")]
    public float ZoomSpeed = 0.5f;
    public float ZoomLerpSpeed = 5f;
    public float MinRadius = 2f;
    public float MaxRadius = 10f;

    private CinemachineOrbitalFollow _orbitalFollow;
    private CinemachineInputAxisController _inputAxisController;

    private float _targetRadius;

    void Start()
    {
        _orbitalFollow = Camera.GetComponent<CinemachineOrbitalFollow>();
        _inputAxisController = Camera.GetComponent<CinemachineInputAxisController>();

        _targetRadius = _orbitalFollow.Radius;
    }

    void Update()
    {
        // tjekker om fiskeindekset blokerer spillerens input
        bool blockInput = fishIndexController != null && fishIndexController.IsBlockingInput || shopController.IsBlockingInput || radioManager.IsBlockingInput;

        // deaktiverer kameraets rotation når indekset er åbent
        if (_inputAxisController != null)
            _inputAxisController.enabled = !blockInput;

        // stopper zoom og gemmer kameraets nuværende afstand
        if (blockInput)
        {
            _targetRadius = _orbitalFollow.Radius;
            return;
        }

        if (Mouse.current == null)
            return;

        float scroll = Mouse.current.scroll.ReadValue().y;

        _targetRadius -= scroll * ZoomSpeed;
        _targetRadius = Mathf.Clamp(_targetRadius, MinRadius, MaxRadius);

        _orbitalFollow.Radius = Mathf.Lerp(_orbitalFollow.Radius, _targetRadius, ZoomLerpSpeed * Time.deltaTime);
    }
}