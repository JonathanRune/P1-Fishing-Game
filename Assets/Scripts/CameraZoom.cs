using UnityEngine;
using Unity.Cinemachine;
using UnityEngine.InputSystem;

public class CameraZoom : MonoBehaviour
{
    public CinemachineCamera Camera;

    public float ZoomSpeed = 0.5f;
    public float ZoomLerpSpeed = 5f;
    public float MinRadius = 2f;
    public float MaxRadius = 10f;

    private CinemachineOrbitalFollow _orbitalFollow;

    private float _targetRadius;

    void Start()
    {
        _orbitalFollow = Camera.GetComponent<CinemachineOrbitalFollow>();

        _targetRadius = _orbitalFollow.Radius;
    }

    void Update()
    {
        float scroll = Mouse.current.scroll.ReadValue().y;

        _targetRadius -= scroll * ZoomSpeed;

        _targetRadius = Mathf.Clamp(
            _targetRadius,
            MinRadius,
            MaxRadius
        );

        _orbitalFollow.Radius = Mathf.Lerp(
            _orbitalFollow.Radius,
            _targetRadius,
            ZoomLerpSpeed * Time.deltaTime
        );
    }
}