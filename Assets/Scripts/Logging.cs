using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

// https://www.youtube.com/watch?v=iFJeg9AzN2Y
public class Logging : MonoBehaviour
{
    
    public float logInterval = 15f;
    private float logTime;
    

    private void Update()
    {
        logTime += Time.deltaTime;
        if (logTime >= logInterval)
        {
            logTime = 0f;
            LogUpdated();
        } 
    }

    StringBuilder stringBuilder = new StringBuilder();
    
    // counter for the amount fished
    private float FihingTimes;
    
    // makes the code a bit more compact
    private FishingCastManager fishingCastManager;
    
    //stopwatch to time how long the game has been running
    private Stopwatch sw = new Stopwatch();
    
    //path of the file
    String path = Application.dataPath + "/Log.txt";
    void StartText()
    {
        //Create a file if it dosen't exits 
        if (!File.Exists(path))
        {
            File.WriteAllText(path, "Log");
        }
        //Content of the file
        
        string StartContent = "\n \n \nLogin Time: " + DateTime.Now + "\n \n";
        
        //Starting the Stopwatch
        sw.Start();
        
        //Adding the text to the file
        File.AppendAllText(path, StartContent);

    }

    void EndText()
    {
        //Content of the file
        string FishingTimesSTRING = "Fish Caught: " + FihingTimes + "\n";
        string EndContent = "Logoff Time: " + DateTime.Now + "\n";
        
        //Stopping the Stopwatch, and formatting it so it looks nice [:
        sw.Stop();
        TimeSpan ts = sw.Elapsed;
        string TotalTime = "Total Time: " + String.Format("{0:00}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds) + "\n \n";
        
        //Adding the text to the file
        File.AppendAllText(path, FishingTimesSTRING +TotalTime + EndContent);
        
    }
    
    
    void Start()
    {
        StartText();
        //subscribing to the fih events 
        fishingCastManager = GetComponent<FishingCastManager>();
        
        fishingCastManager.FihType += FishingCastManager_fihType;
        fishingCastManager.FihRarity += FishingCastManager_fihRarity;

    }
    
    private void OnApplicationQuit()
    {
        LogUpdated();
        EndText();
    }

    private void LogUpdated()
    {
        if (stringBuilder.Length == 0)
        {
            return;
        }
        File.AppendAllText(path, stringBuilder.ToString());
        stringBuilder.Clear();
    }
    
    //when fihType event is call it'll update the log with the caught fish
    private void FishingCastManager_fihType(string type)
    {
        string Type = "Type: " + type + "\n";
        stringBuilder.AppendLine(Type);
        Debug.Log("Log Updated(Fish Type)");
        // adds one the counter for the amount of fish you caught during the session
        FihingTimes++;
    }
    
    // -//- fihRarity
    private void FishingCastManager_fihRarity(string rarity)
    {
        string Rarity = "Rarity: " + rarity;
        stringBuilder.AppendLine(Rarity);
    }

    private void OnDestroy()
    {
        //un subscribing form the events
        fishingCastManager.FihType -= FishingCastManager_fihType;
        fishingCastManager.FihRarity -= FishingCastManager_fihRarity;
    }
}
