using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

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
    [SerializeField] private float upNextTime = 5f;

    private int currentStationIndex;
    private bool isRadioOpen;
    public bool IsBlockingInput => isRadioOpen;

    [Header("Audio")]
    [SerializeField] private float fadeInDuration = 2f;

    private float targetVolume;
    private float fadeTimer;
    private bool isFadingIn;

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
            ToggleRadio();

        if (!isRadioOpen)
            return;

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
            NextStation();

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
            PreviousStation();
    }

    public RadioStation GetChannelByName(string name)
    {
        return stations.Find(station => station.stationName == name);
    }

    public int GetChannelIndexByName(string name)
    {
        return stations.FindIndex(station => station.stationName == name);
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

        // Only show UpNext when the current song is nearly finished.
        UpNext.text = "";
    }

    private void UpdateUpNext()
    {
        if (radioSource.clip == null || currentStation == null)
            return;

        float timeRemaining = radioSource.clip.length - radioSource.time;

        if (timeRemaining > upNextTime)
        {
            UpNext.text = "";
            return;
        }

        List<AudioClip> validSongs = GetValidSongs();

        if (validSongs.Count == 0)
            return;

        int nextIndex = (currentSongIndex + 1) % validSongs.Count;

        UpNext.text = $"Up next: {validSongs[nextIndex].name}";
    }

    private void UpdateStationUI()
    {
        if (stations.Count == 0)
            return;

        int nextIndex = (currentStationIndex + 1) % stations.Count;
        int previousIndex =
            (currentStationIndex - 1 + stations.Count) % stations.Count;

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

        PlayerData.SetRadioChannelName(currentStation.stationName);

        UpdateStationUI();
        PlaySong();
    }

    private void ToggleRadio()
    {
        if (!isRadioOpen &&
            (shopControllerIsOpen() ||
             (fishIndexController != null && fishIndexController.IsBlockingInput)))
            return;

        isRadioOpen = !isRadioOpen;
        tutorialManager.AdvanceTutorial(TutorialConditions.Enter);

        if (radioUI != null)
            radioUI.SetActive(isRadioOpen);

        Cursor.lockState = isRadioOpen
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = isRadioOpen;
    }

    private bool shopControllerIsOpen()
    {
        return ShopController != null && ShopController.IsBlockingInput;
    }

    public void NextStation()
    {
        if (stations.Count == 0)
            return;

        int nextIndex = (currentStationIndex + 1) % stations.Count;

        ChangeStation(nextIndex);
    }

    public void PreviousStation()
    {
        if (stations.Count == 0)
            return;

        int previousIndex =
            (currentStationIndex - 1 + stations.Count) % stations.Count;

        ChangeStation(previousIndex);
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
    }
}