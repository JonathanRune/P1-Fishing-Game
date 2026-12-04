using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[System.Serializable]
public class RadioStation
{
    public string stationName;
    public List<AudioClip> songs = new List<AudioClip>();
}

public class RadioManager : MonoBehaviour
{
    public AudioSource radioSource;

    public RadioStation currentStation;
    public List<RadioStation> stations = new List<RadioStation>();

    private int currentSongIndex = 0;
    private bool isRadioPlaying = false;
    private double radioStartTime;

    [Header("Radio UI")]
    [SerializeField] private GameObject radioUI;
    [SerializeField] private TMPro.TMP_Text stationNameText;
    [SerializeField] private UnityEngine.UI.Slider volumeSlider;

    private int currentStationIndex = 0;
    private bool isRadioOpen = false;

    void Start()
    {
        radioStartTime = Time.timeAsDouble;
        if (stations.Count > 0)
        {
            currentStation = stations[0];
            PlaySong();
        }

        radioUI.SetActive(false);

        volumeSlider.value = radioSource.volume;
        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    void Update()
    {
        // Automatically play the next song when one finishes.
        if (isRadioPlaying && !radioSource.isPlaying)
        {
            NextSong();
        }

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            Debug.Log("Toggled");
            ToggleRadio();
        }

        if (!isRadioOpen)
            return;

        if (Keyboard.current.rightArrowKey.wasPressedThisFrame)
        {
            NextStation();
        }

        if (Keyboard.current.leftArrowKey.wasPressedThisFrame)
        {
            PreviousStation();
        }
    }

    void PlaySong()
    {
        if (currentStation == null || currentStation.songs.Count == 0)
            return;

        if (radioSource == null)
            return;

        double elapsedTime = Time.timeAsDouble - radioStartTime;

        double totalDuration = 0;

        foreach (AudioClip song in currentStation.songs)
        {
            if (song != null)
                totalDuration += song.length;
        }

        if (totalDuration <= 0)
            return;

        double position = elapsedTime % totalDuration;

        currentSongIndex = 0;

        while (position >= currentStation.songs[currentSongIndex].length)
        {
            position -= currentStation.songs[currentSongIndex].length;
            currentSongIndex++;
        }

        AudioClip clip = currentStation.songs[currentSongIndex];

        radioSource.Stop();
        radioSource.clip = clip;
        radioSource.time = (float)position;
        radioSource.Play();

        isRadioPlaying = true;
    }

    void NextSong()
    {
        PlaySong();
    }

    void ChangeStation(string stationName)
    {
        foreach (RadioStation station in stations)
        {
            if (station.stationName == stationName)
            {
                currentStation = station;
                currentSongIndex = 0;

                stationNameText.text = station.stationName;

                PlaySong();
                return;
            }
        }

        Debug.LogWarning("Station not found: " + stationName);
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

        currentStationIndex++;

        if (currentStationIndex >= stations.Count)
            currentStationIndex = 0;

        ChangeStation(stations[currentStationIndex].stationName);
    }

    private void PreviousStation()
    {
        if (stations.Count == 0)
            return;

        currentStationIndex--;

        if (currentStationIndex < 0)
            currentStationIndex = stations.Count - 1;

        ChangeStation(stations[currentStationIndex].stationName);
    }

    private void SetVolume(float volume)
    {
        radioSource.volume = volume;
    }
}