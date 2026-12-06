using System;
using System.Diagnostics;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

// https://www.youtube.com/watch?v=iFJeg9AzN2Y   //cant get this to work, but it might be nessearry cus i think the other script dies on a new sean
[CreateAssetMenu(fileName = "LoggingtestSO", menuName = "Scriptable Objects/LoggingtestSO")]
public class LoggingtestSO : ScriptableObject
{
    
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
        string StartContent = "Login Time: " + System.DateTime.Now + "\n";
        //Starting the Stopwatch
        sw.Start();
        //Adding the text to the file
        File.AppendAllText(path, StartContent);

    }

    public void EndText()
    {
        //Content of the file
        string EndContent = "Logoff Time: " + System.DateTime.Now + "\n";
        //Stopping the Stopwatch, and formatting it so it looks nice [:
        sw.Stop();
        TimeSpan ts = sw.Elapsed;
        string TotalTime = "Total Time: " + String.Format("{0:00}:{1:00}:{2:00}", ts.Hours, ts.Minutes, ts.Seconds) + "\n";
        //Adding the text to the file
        File.AppendAllText(path, EndContent + TotalTime);
        
    }
    
    
    void Start()
    {
        StartText();
        //testing sum ignore this
        FishingCastManager fihType = GameObject.Find("FishingCastManager").GetComponent<FishingCastManager>();
        fihType.FihType += FishingCastManager_fihType; 
        
    }

    private void OnApplicationQuit()
    {
        EndText();
    }
    private void FishingCastManager_fihType(string type)
    {
        string Type = "Type: " + type + "\n";
        File.AppendAllText(path,Type);
        Debug.Log("Log Updated(Fish Type)");
    }
}

