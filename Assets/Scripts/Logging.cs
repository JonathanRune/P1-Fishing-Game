using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

// https://www.youtube.com/watch?v=iFJeg9AzN2Y
public class Logging : MonoBehaviour
{
    // counter for the amount fished
    private float FihingTimes;
    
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
        string StartContent = "\n \n \nLogin Time: " + System.DateTime.Now + "\n \n";
        
        //Starting the Stopwatch
        sw.Start();
        
        //Adding the text to the file
        File.AppendAllText(path, StartContent);

    }

    void EndText()
    {
        //Content of the file
        string FishingTimesSTRING = "Fish Caught: " + FihingTimes + "\n";
        
        // -//-
        string EndContent = "Logoff Time: " + System.DateTime.Now + "\n";
        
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
        
        //subscribing to the fihType event
        FishingCastManager fihType = GetComponent<FishingCastManager>();
        fihType.FihType += FishingCastManager_fihType;
        
        // -//- fihRarity
        FishingCastManager fihRarity = GetComponent<FishingCastManager>();
        fihRarity.FihRarity += FishingCastManager_fihRarity;

    }
    
    private void OnApplicationQuit()
    {
        EndText();
    }
    
    //when fihType event is call itll update the log with the caught fish
    private void FishingCastManager_fihType(string type)
    {
        string Type = "Type: " + type + "\n \n";
        File.AppendAllText(path,Type);
        Debug.Log("Log Updated(Fish Type)");
        // adds one the counter for the amount of fish you caught during the session
        FihingTimes++;
    }
    
    // -//- fihRarity
    private void FishingCastManager_fihRarity(string rarity)
    {
        string Type = "Rarity: " + rarity + "\n";
        File.AppendAllText(path,Type);
        Debug.Log("Log Updated(Fish Rarity)");
    }
}
