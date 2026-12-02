using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

// https://www.youtube.com/watch?v=iFJeg9AzN2Y
public class Logging : MonoBehaviour
{
    // counter for the amount fished
    private float FihingTimes;

    // stopwatch to time how long the game has been running
    private Stopwatch sw = new Stopwatch();

    // path of the file
    private string path;

    // temporarily stores the log in memory
    private StringBuilder logBuffer = new StringBuilder();

    [Header("Logging")]
    public float saveInterval = 15f;

    private float saveTimer;
    private FishingCastManager fishingCastManager;

    void StartText()
    {
        // create a file if it doesn't exist
        if (!File.Exists(path))
        {
            File.WriteAllText(path, "Log");
        }

        // content of the file
        string StartContent = "\n \n \nLogin Time: " + DateTime.Now + "\n \n";

        // starting the stopwatch
        sw.Start();

        // adding the text to the buffer
        logBuffer.Append(StartContent);
        SaveLog();
    }

    void EndText()
    {
        // content of the file
        string FishingTimesSTRING = "Fish Caught: " + FihingTimes + "\n";

        string EndContent = "Logoff Time: " + DateTime.Now + "\n";

        // stopping the stopwatch and formatting it
        sw.Stop();
        TimeSpan ts = sw.Elapsed;
        string TotalTime = "Total Time: " + String.Format("{0:00}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds) + "\n \n";

        // adding the text to the buffer
        logBuffer.Append(FishingTimesSTRING + TotalTime + EndContent);

        // saving remaining logs before closing the game
        SaveLog();
    }

    void Start()
    {
        path = Path.Combine(Application.persistentDataPath, "Log.txt");

        StartText();

        // subscribing to the fishing events
        fishingCastManager = GetComponent<FishingCastManager>();

        fishingCastManager.FihType += FishingCastManager_fihType;
        fishingCastManager.FihRarity += FishingCastManager_fihRarity;
    }

    void Update()
    {
        // saves the log at an interval instead of every time a fish is caught
        saveTimer += Time.unscaledDeltaTime;

        if (saveTimer >= saveInterval)
        {
            saveTimer = 0f;
            SaveLog();
        }
    }

    private void SaveLog()
    {
        // no reason to write to the file if nothing has changed
        if (logBuffer.Length == 0)
            return;

        File.AppendAllText(path, logBuffer.ToString());
        logBuffer.Clear();
    }

    private void OnApplicationQuit()
    {
        EndText();
    }

    private void OnDestroy()
    {
        // unsubscribing from the events
        if (fishingCastManager != null)
        {
            fishingCastManager.FihType -= FishingCastManager_fihType;
            fishingCastManager.FihRarity -= FishingCastManager_fihRarity;
        }
    }

    // when fihType event is called it'll update the log with the caught fish
    private void FishingCastManager_fihType(string type)
    {
        string Type = "Type: " + type + "\n \n";

        logBuffer.Append(Type);

        Debug.Log("Log Updated(Fish Type)");

        // adds one to the counter for the amount of fish caught during the session
        FihingTimes++;
    }

    // -//- fihRarity
    private void FishingCastManager_fihRarity(string rarity)
    {
        string Type = "Rarity: " + rarity + "\n";

        logBuffer.Append(Type);

        Debug.Log("Log Updated(Fish Rarity)");
    }
}