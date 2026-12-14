using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;
using UnityEngine.EventSystems;

[System.Serializable]
public class RadioStation
{
    public string stationName;
    public List<AudioClip> songs = new List<AudioClip>();
    public Sprite stationCover;
}

public class RadioManager : MonoBehaviour
{
    [SerializeField] ShopController ShopController;
    [SerializeField] TutorialManager tutorialManager;
    [SerializeField] private FishIndexController fishIndexController;

    [Header("Radio")]
    public AudioSource radioSource;
    public RadioStation currentStation;
    public List<RadioStation> stations = new List<RadioStation>();

    private int currentSongIndex;
    private bool isRadioPlaying;
    private double radioStartTime;

    [Header("Radio UI")]
    [SerializeField] private GameObject radioUI;
    [SerializeField] private TMP_Text stationNameText;
    [SerializeField] private TMP_Text NextNameText;
    [SerializeField] private TMP_Text PreviousNameText;

    [SerializeField] private Image currentCover;
    [SerializeField] private Image nextCover;
    [SerializeField] private Image previousCover;

    [SerializeField] private Slider volumeSlider;

    [SerializeField] private TMP_Text PlayingSong;
    [SerializeField] private TMP_Text UpNext;
    [SerializeField] private Image UpNextBackdrop;
    [SerializeField] private float upNextTime = 5f;

    private int currentStationIndex;
    private bool isRadioOpen;
    public bool IsBlockingInput => isRadioOpen;

    [Header("Audio")]
    [SerializeField] private float fadeInDuration = 2f;

    private float targetVolume;
    private float fadeTimer;
    private bool isFadingIn;

    [Header("Carousel Animation")]
    [SerializeField] private RectTransform previousStationPanel;
    [SerializeField] private RectTransform currentStationPanel;
    [SerializeField] private RectTransform nextStationPanel;

    [SerializeField] private float slideDuration = 0.3f;

    private Vector2 previousPosition;
    private Vector2 currentPosition;
    private Vector2 nextPosition;

    private bool isAnimating;
    private Sequence carouselSequence;

    private void ClearUISelection()
    {
        if (EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void Start()
    {
        if (radioSource == null)
            return;

        targetVolume = PlayerData.GetMusicVolume();
        radioSource.volume = targetVolume;
        radioStartTime = Time.timeAsDouble;

        if (radioUI != null)
            radioUI.SetActive(false);

        if (volumeSlider != null)
        {
            volumeSlider.value = targetVolume;
            volumeSlider.onValueChanged.AddListener(SetVolume);
        }

        if (stations.Count == 0)
            return;

        currentStationIndex = GetChannelIndexByName(
            PlayerData.Data.radioChannelName
        );

        if (currentStationIndex < 0)
            currentStationIndex = 0;

        currentStation = stations[currentStationIndex];

        // Cache original carousel positions.
        previousPosition = previousStationPanel.anchoredPosition;
        currentPosition = currentStationPanel.anchoredPosition;
        nextPosition = nextStationPanel.anchoredPosition;

        UpdateStationUI();
        PlaySong();
    }

    private void Update()
    {
        if (isRadioPlaying && !radioSource.isPlaying)
            PlaySong();

        if (isRadioPlaying)
            UpdateUpNext();

        if (isFadingIn)
        {
            fadeTimer += Time.deltaTime;

            float t = fadeInDuration <= 0f
                ? 1f
                : Mathf.Clamp01(fadeTimer / fadeInDuration);

            radioSource.volume = Mathf.Lerp(0f, targetVolume, t);

            if (t >= 1f)
                isFadingIn = false;
        }

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            ClearUISelection();
            ToggleRadio();
            return;
        }

        if (!isRadioOpen)
            return;

        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            ClearUISelection();
            ToggleRadio();
            return;
        }

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            NextStation();

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            PreviousStation();
    }

    private void AnimateStation(int direction)
    {
        if (isAnimating || stations.Count <= 1)
            return;

        isAnimating = true;

        int targetIndex =
            (currentStationIndex + direction + stations.Count)
            % stations.Count;

        Vector2 leftExit =
            previousPosition - (currentPosition - previousPosition);

        Vector2 rightExit =
            nextPosition + (nextPosition - currentPosition);

        RectTransform outgoingPanel = direction > 0
            ? previousStationPanel
            : nextStationPanel;

        RectTransform incomingPanel = direction > 0
            ? nextStationPanel
            : previousStationPanel;

        Vector2 exitPosition = direction > 0
            ? leftExit
            : rightExit;

        Vector2 entryPosition = direction > 0
            ? rightExit
            : leftExit;

        Vector2 sidePosition = direction > 0
            ? previousPosition
            : nextPosition;

        Vector2 destination = direction > 0
            ? nextPosition
            : previousPosition;

        int newStationIndex =
            (targetIndex + direction + stations.Count)
            % stations.Count;

        carouselSequence = DOTween.Sequence();

        // Move current station towards the side.
        carouselSequence.Join(
            currentStationPanel
                .DOAnchorPos(sidePosition, slideDuration)
                .SetEase(Ease.Linear)
        );

        // Move the selected station towards the centre.
        carouselSequence.Join(
            incomingPanel
                .DOAnchorPos(currentPosition, slideDuration)
                .SetEase(Ease.Linear)
        );

        // Move the outgoing station out, wrap it, and bring it back.
        Sequence wrapSequence = DOTween.Sequence();

        wrapSequence.Append(
            outgoingPanel
                .DOAnchorPos(exitPosition, slideDuration * 0.5f)
                .SetEase(Ease.Linear)
        );

        wrapSequence.AppendCallback(() =>
        {
            outgoingPanel.anchoredPosition = entryPosition;

            RadioStation newStation = stations[newStationIndex];

            if (direction > 0)
            {
                previousCover.sprite = newStation.stationCover;
                PreviousNameText.text = newStation.stationName;
            }
            else
            {
                nextCover.sprite = newStation.stationCover;
                NextNameText.text = newStation.stationName;
            }
        });

        wrapSequence.Append(
            outgoingPanel
                .DOAnchorPos(destination, slideDuration * 0.5f)
                .SetEase(Ease.Linear)
        );

        carouselSequence.Join(wrapSequence);

        carouselSequence.OnComplete(() =>
        {
            ChangeStation(targetIndex);
            ResetCarouselPositions();

            isAnimating = false;
        });
    }

    private void ResetCarouselPositions()
    {
        previousStationPanel.anchoredPosition = previousPosition;
        currentStationPanel.anchoredPosition = currentPosition;
        nextStationPanel.anchoredPosition = nextPosition;
    }

    public RadioStation GetChannelByName(string name)
    {
        return stations.Find(
            station => station.stationName == name
        );
    }

    public int GetChannelIndexByName(string name)
    {
        return stations.FindIndex(
            station => station.stationName == name
        );
    }

    private List<AudioClip> GetValidSongs()
    {
        if (currentStation == null || currentStation.songs == null)
            return new List<AudioClip>();

        return currentStation.songs.FindAll(song => song != null);
    }

    private void PlaySong()
    {
        if (radioSource == null || currentStation == null)
            return;

        List<AudioClip> validSongs = GetValidSongs();

        if (validSongs.Count == 0)
        {
            isRadioPlaying = false;

            if (PlayingSong != null)
                PlayingSong.text = "No song playing";

            if (UpNext != null)
                UpNext.text = "";

            return;
        }

        double totalDuration = 0;

        foreach (AudioClip song in validSongs)
            totalDuration += song.length;

        if (totalDuration <= 0)
            return;

        double elapsedTime = Time.timeAsDouble - radioStartTime;
        double position = elapsedTime % totalDuration;

        currentSongIndex = 0;

        while (position >= validSongs[currentSongIndex].length)
        {
            position -= validSongs[currentSongIndex].length;
            currentSongIndex++;
        }

        AudioClip clip = validSongs[currentSongIndex];

        if (radioSource.clip == clip && radioSource.isPlaying)
            return;

        radioSource.Stop();
        radioSource.clip = clip;
        radioSource.time = (float)position;

        radioSource.volume = 0f;
        radioSource.Play();

        fadeTimer = 0f;
        isFadingIn = true;
        isRadioPlaying = true;

        UpdateSongUI(validSongs);
    }

    private void UpdateSongUI(List<AudioClip> validSongs)
    {
        if (validSongs.Count == 0)
        {
            PlayingSong.text = "No song playing";
            UpNext.text = "";
            return;
        }

        AudioClip currentSong = validSongs[currentSongIndex];

        PlayingSong.text = currentSong.name;
        UpNext.text = "";
    }

    private void UpdateUpNext()
    {
        if (radioSource.clip == null || currentStation == null)
            return;

        float timeRemaining =
            radioSource.clip.length - radioSource.time;

        if (timeRemaining > upNextTime)
        {
            UpNext.text = "";
            UpNextBackdrop.enabled = false;
            return;
        }

        List<AudioClip> validSongs = GetValidSongs();

        if (validSongs.Count == 0)
            return;

        int nextIndex =
            (currentSongIndex + 1) % validSongs.Count;

        UpNextBackdrop.enabled = true;
        UpNext.text = $"Up next: {validSongs[nextIndex].name}";
    }

    private void UpdateStationUI()
    {
        if (stations.Count == 0)
            return;

        int nextIndex =
            (currentStationIndex + 1) % stations.Count;

        int previousIndex =
            (currentStationIndex - 1 + stations.Count)
            % stations.Count;

        currentStation = stations[currentStationIndex];

        stationNameText.text = currentStation.stationName;
        currentCover.sprite = currentStation.stationCover;

        NextNameText.text = stations[nextIndex].stationName;
        PreviousNameText.text = stations[previousIndex].stationName;

        nextCover.sprite = stations[nextIndex].stationCover;
        previousCover.sprite = stations[previousIndex].stationCover;

        if (stations.Count == 1)
        {
            NextNameText.text = "";
            PreviousNameText.text = "";

            nextCover.sprite = null;
            previousCover.sprite = null;
        }
    }

    private void ChangeStation(int index)
    {
        if (index < 0 || index >= stations.Count)
            return;

        currentStationIndex = index;
        currentStation = stations[currentStationIndex];

        PlayerData.SetRadioChannelName(
            currentStation.stationName
        );

        UpdateStationUI();
        PlaySong();
    }

    private void ToggleRadio()
    {
        if (isAnimating)
            return;

        if (!isRadioOpen &&
            (shopControllerIsOpen() ||
             (fishIndexController != null &&
              fishIndexController.IsBlockingInput)))
            return;

        isRadioOpen = !isRadioOpen;

        tutorialManager.AdvanceTutorial(
            TutorialConditions.Enter
        );

        if (radioUI != null)
            radioUI.SetActive(isRadioOpen);

        Cursor.lockState = isRadioOpen
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = isRadioOpen;
    }

    private bool shopControllerIsOpen()
    {
        return ShopController != null &&
               ShopController.IsBlockingInput;
    }

    public void NextStation()
    {
        ClearUISelection();
        AnimateStation(1);
    }

    public void PreviousStation()
    {
        ClearUISelection();
        AnimateStation(-1);
    }

    private void SetVolume(float volume)
    {
        targetVolume = volume;

        PlayerData.SetMusicVolume(volume);

        if (!isFadingIn && radioSource != null)
            radioSource.volume = targetVolume;
    }

    private void OnDestroy()
    {
        if (volumeSlider != null)
            volumeSlider.onValueChanged.RemoveListener(SetVolume);

        carouselSequence?.Kill();
    }
}