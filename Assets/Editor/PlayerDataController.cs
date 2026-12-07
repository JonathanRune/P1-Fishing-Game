
using UnityEditor;
using UnityEngine;

public class PlayerDataController : EditorWindow
{
    private FishDatabase fishDatabase;
    
    [MenuItem("Tools/Player Data Controller")]
    public static void ShowWindow()
    {
        GetWindow<PlayerDataController>("Player Data");
    }

    private void OnGUI()
    {
        GUILayout.Space(10);

        GUILayout.Label("Player Data Controller", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox(
            "Manage your local player save data.",
            MessageType.Info
        );

        GUILayout.Space(10);

        // Current data
        GUILayout.Label("Player Statistics", EditorStyles.boldLabel);

        EditorGUILayout.LabelField(
            "Doubloons",
            PlayerData.Data.Doubloons.ToString()
        );

        EditorGUILayout.LabelField(
            "Luck Multiplier",
            PlayerData.Data.luckMultiplier.ToString("F2") + "x"
        );

        EditorGUILayout.LabelField("Fishing Speed", PlayerData.GetFishSpeedMultiplier().ToString("F2") + "s");

        EditorGUILayout.LabelField("Catch Speed Multiplier", PlayerData.GetCatchSpeedMultiplier().ToString("F2") + "x");

        EditorGUILayout.LabelField(
            "Tutorial Progress",
            PlayerData.Data.TutorialProgress.ToString()
        );

        EditorGUILayout.LabelField(
            "Fish Count",
            PlayerData.Data.Inventory.Fish.Count.ToString()
        );

        EditorGUILayout.LabelField(
            "Fishing Speed",
            PlayerData.Data.fishSpeedMultiplier.ToString("F2")
        );

        EditorGUILayout.LabelField(
            "Catching Speed",
            PlayerData.Data.catchSpeedMultipler.ToString("F2")
        );

        GUILayout.Space(15);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        // Reset functions
        GUILayout.Label("Reset Operations", EditorStyles.boldLabel);

        if (GUILayout.Button("Wipe All Data"))
        {
            if (EditorUtility.DisplayDialog(
                "Wipe All Data",
                "Are you sure you want to delete ALL player data?",
                "Wipe",
                "Cancel"))
            {
                PlayerData.WipeData();
            }
        }

        if (GUILayout.Button("Wipe Fish"))
        {
            if (EditorUtility.DisplayDialog(
                "Wipe Fish",
                "Remove all fish from the inventory?",
                "Wipe",
                "Cancel"))
            {
                PlayerData.WipeFish();
            }
        }

        GUILayout.Space(10);
        EditorGUILayout.LabelField("Individual Resets", EditorStyles.boldLabel);

        if (GUILayout.Button("Reset Luck Multiplier"))
            PlayerData.ResetLuckMultiplier();

        if (GUILayout.Button("Reset Fishing Speed"))
            PlayerData.ResetSpeedMultiplier();

        if (GUILayout.Button("Reset Catch Speed"))
            PlayerData.ResetCatchMultiplier();

        if (GUILayout.Button("Reset Doubloons"))
            PlayerData.ResetDoubloons();

        if (GUILayout.Button("Reset Tutorial Progress"))
            PlayerData.ResetTutorialProgress();

        if (GUILayout.Button("Reset Fishing Speed"))
            PlayerData.ResetFishingSpeed();

        if (GUILayout.Button("Reset Catching Speed"))
            PlayerData.ResetCatchingSpeed();

        GUILayout.Space(15);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);


        GUILayout.Space(15);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);

        GUILayout.Label("Inventory Operations", EditorStyles.boldLabel);

        fishDatabase = (FishDatabase)EditorGUILayout.ObjectField(
            "Fish Database",
            fishDatabase,
            typeof(FishDatabase),
            true
        );

        using (new EditorGUI.DisabledScope(fishDatabase == null))
        {
            if (GUILayout.Button("Give All Fish"))
            {
                if (PlayerData.GiveAllFish(fishDatabase))
                {
                    Debug.Log("Successfully granted all fish.");
                    Repaint();
                }
            }
        }

        if (fishDatabase == null)
        {
            EditorGUILayout.HelpBox(
                "Assign a Fish Database to give all fish.",
                MessageType.Warning
            );
        }

        // Save operations
        GUILayout.Label("Save Operations", EditorStyles.boldLabel);

        if (GUILayout.Button("Save Game"))
            PlayerData.SaveGameData();

        if (GUILayout.Button("Reload Save"))
            PlayerData.LoadGameData();

        GUILayout.Space(10);
    }

    private void Update()
    {
        if (EditorApplication.isPlaying)
            Repaint();
    }
}