using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class UISoundManager : MonoBehaviour
{
    [Header("Sounds")]
    [SerializeField] private AudioClip clickSound;
    [SerializeField, Range(0f, 1f)] private float volume = 0.5f;
    
    [Header("Pitch Variation")]
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.1f;

    private AudioSource audioSource;
    private readonly List<RaycastResult> results = new();

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
            CheckUIClick();
    }

    private void CheckUIClick()
    {
        PointerEventData pointer = new(EventSystem.current);
        pointer.position = Mouse.current.position.ReadValue();

        results.Clear();
        EventSystem.current.RaycastAll(pointer, results);

        if (results.Count == 0)
            return;

        Selectable selectable = results[0].gameObject.GetComponentInParent<Selectable>();

        if (selectable != null && selectable.IsInteractable())
            PlayClick();
    }

    public void PlayClick()
    {
        audioSource.pitch = Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clickSound, volume);
    }
}