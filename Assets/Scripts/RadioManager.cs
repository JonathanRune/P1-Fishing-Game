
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
    [Header("Radio")]
    public AudioSource radioSource;
    public RadioStation currentStation;
    public List<RadioStation> stations = new List<RadioStation>();

    private int currentSongIndex = 0;
    private bool isRadioPlaying = false;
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

    private int currentStationIndex = 0;
    private bool isRadioOpen = false;

    [Header("Audio")]
    [SerializeField] private float fadeInDuration = 2f;

    private float targetVolume;
    private float fadeTimer;
    private bool isFadingIn;

    private void Start()
    {
        targetVolume = radioSource.volume;

        radioStartTime = Time.timeAsDouble;

        radioUI.SetActive(false);

        volumeSlider.value = targetVolume;
        volumeSlider.onValueChanged.AddListener(SetVolume);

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
        {
            PlaySong();
        }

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
            ToggleRadio();
        }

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

    private void PlaySong()
    {
        if (radioSource == null || currentStation == null)
            return;

        List<AudioClip> validSongs =
            currentStation.songs.FindAll(song => song != null);

        if (validSongs.Count == 0)
        {
            isRadioPlaying = false;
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

        // Avoid restarting the same song if Update detects it is still playing.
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
        isRadioOpen = !isRadioOpen;
        radioUI.SetActive(isRadioOpen);
    }

    private void NextStation()
    {
        if (stations.Count == 0)
            return;

        int nextIndex = (currentStationIndex + 1) % stations.Count;

        ChangeStation(nextIndex);
    }

    private void PreviousStation()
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

        if (!isFadingIn)
            radioSource.volume = targetVolume;
    }

    private void OnDestroy()
    {
        if (volumeSlider != null)
            volumeSlider.onValueChanged.RemoveListener(SetVolume);
    }
}