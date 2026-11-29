using System.Collections.Generic;
using UnityEngine;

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

    void Start()
    {
        if (stations.Count > 0)
        {
            currentStation = stations[0];
            PlaySong();
        }
    }

    void Update()
    {
        // Automatically play the next song when one finishes.
        if (isRadioPlaying && !radioSource.isPlaying)
        {
            NextSong();
        }
    }

    void PlaySong()
    {
        if (currentStation == null || currentStation.songs.Count == 0)
            return;

        if (radioSource == null)
            return;

        radioSource.clip = currentStation.songs[currentSongIndex];
        radioSource.Play();

        isRadioPlaying = true;
    }

    void NextSong()
    {
        if (currentStation == null || currentStation.songs.Count == 0)
            return;

        currentSongIndex++;

        if (currentSongIndex >= currentStation.songs.Count)
            currentSongIndex = 0;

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
                PlaySong();
                return;
            }
        }

        Debug.LogWarning("Station not found: " + stationName);
    }
}