using System.IO;
using UnityEngine;
using System;
using System.Collections.Generic;
using System.Linq;

[Serializable]
public class SaveData
{
    public InventoryData Inventory = new InventoryData();
    public int Doubloons = 0;
    public int TutorialProgress = 0;
    public float luckMultiplier = 1f;
    public float fishSpeedMultiplier = 1f;
    public float catchSpeedMultipler = 0.05f;
    public string radioChannelName = "Nova Radio";
    public float MusicVolume = 0.25f;
    public List<string> DiscoveredFih = new List<string>();
    public List<ScenePositionData> ScenePositions = new List<ScenePositionData>();
}

public static class PlayerData
{
    public const string FILENAME_SAVEDATA = "savedata.json";
    private static string SavePath =>
        Path.Combine(Application.persistentDataPath, FILENAME_SAVEDATA);

    public static SaveData Data = new SaveData();

    public static event Action OnInventoryChanged;

    public static void NotifyInventoryChanged() => OnInventoryChanged?.Invoke();

    public static bool HasDiscoveredFish(string fishID)
    {
        if (Data.DiscoveredFih == null)
            Data.DiscoveredFih = new List<string>();

        return Data.DiscoveredFih.Contains(fishID);
    }

    public static bool SellFish(FishData fish, FishDatabase database)
    {
        if (fish == null || database == null)
            return false;

        FishDefinition definition = database.GetFish(fish.ID);

        if (definition == null)
            return false;

        int price = Mathf.RoundToInt(
            definition.CalculatePrice(fish.WEIGHT)
        );

        if (price < 0)
            return false;

        if (!Data.Inventory.Fish.Remove(fish))
            return false;

        Data.Doubloons += price;

        SaveGameData();
        NotifyInventoryChanged();

        return true;
    }

    public static void SellAllFish(FishDatabase database)
    {
        int total = 0;

        for (int i = Data.Inventory.Fish.Count - 1; i >= 0; i--)
        {
            FishData fish = Data.Inventory.Fish[i];
            FishDefinition definition = database.GetFish(fish.ID);

            if (definition == null)
                continue;

            int price = Mathf.RoundToInt(
                definition.CalculatePrice(fish.WEIGHT)
            );

            if (price < 0)
                continue;

            total += price;
            Data.Inventory.Fish.RemoveAt(i);
        }

        Data.Doubloons += total;

        SaveGameData();
        NotifyInventoryChanged();
    }

    public static int GetLuckUpgradePrice()
    {
        float luck = Data.luckMultiplier;

        int x = Mathf.RoundToInt((luck - 1f) / 0.25f);

        return Mathf.RoundToInt(10f * Mathf.Pow(1.25f, x));
    }

    public static int GetSpeedUpgradePrice()
    {
        float fishSpeed = Data.fishSpeedMultiplier;

        int x = Mathf.RoundToInt((fishSpeed - 1f) / 0.25f);

        return Mathf.RoundToInt(10f * Mathf.Pow(1.25f, x));
    }

    public static int GetCatchUpgradePrice()
    {
        float catchSpeed = Data.catchSpeedMultipler;

        int x = Mathf.RoundToInt((catchSpeed - 0.05f) / 0.05f);

        return Mathf.RoundToInt(10f * Mathf.Pow(1.25f, x));
    }

    public static bool CanAfford(float a, float b)
    {
        return a >= b;
    }

    public static void AddFish(FishDefinition fish, float weight)
    {
        if (fish == null)
            return;

        Data.Inventory.Fish.Add(new FishData
        {
            ID = fish.ID,
            WEIGHT = weight
        });

        // Make sure the list exists
        if (Data.DiscoveredFih == null)
            Data.DiscoveredFih = new List<string>();

        // Register species only once
        //Debug.Log($"Fish ID: [{fish.ID}]");
        //Debug.Log($"Discovered list: [{string.Join(", ", Data.DiscoveredFih)}]");
        //Debug.Log($"Already discovered: {Data.DiscoveredFih.Contains(fish.ID)}");

        if (!Data.DiscoveredFih.Contains(fish.ID))
        {
            //Debug.Log("ENTERED DISCOVERY IF");

            Data.DiscoveredFih.Add(fish.ID);

            //Debug.Log($"Discovered new fish: {fish.ID}");
        }

        //FishIndex.RegisterCatch(fish);

        SaveGameData();
        OnInventoryChanged?.Invoke();
    }

    public static void SaveGameData()
    {
        Directory.CreateDirectory(Application.persistentDataPath);

        string json = JsonUtility.ToJson(Data, true);

        File.WriteAllText(SavePath, json);

        Debug.Log($"Game saved to: {SavePath}");
    }

    public static void LoadGameData()
    {
        if (!File.Exists(SavePath))
        {
            //Debug.Log("No save file found. Creating new save.");

            Data = new SaveData();
            SaveGameData();
            return;
        }

        string json = File.ReadAllText(SavePath);

        Data = JsonUtility.FromJson<SaveData>(json);

        if (Data.DiscoveredFih == null)
            Data.DiscoveredFih = new List<string>();

        SaveGameData();

        //Debug.Log("Game loaded.");
    }

    public static void AddCoins(int amount)
    {
        if (amount <= 0)
            return;

        Data.Doubloons += amount;

        SaveGameData();
    }

    public static bool RemoveCoins(int amount)
    {
        if (amount <= 0 || Data.Doubloons < amount)
            return false;

        Data.Doubloons -= amount;

        SaveGameData();
        return true;
    }

    private static float GetCoins()
    {
        return Data.Doubloons;
    }

    public static void SetLuckMultiplier(float newValue)
    {
        Data.luckMultiplier = newValue;
        SaveGameData();
    }

    public static float GetLuckMultiplier()
    {
        return Data.luckMultiplier;
    }

    public static void SetFishSpeedMultiplier(float newValue)
    {
        Data.fishSpeedMultiplier = newValue;
        SaveGameData();
    }

    public static float GetFishSpeedMultiplier()
    {
        return Data.fishSpeedMultiplier;
    }

    public static void SetCatchSpeedMultiplier(float newValue)
    {
        Data.catchSpeedMultipler = newValue;
        SaveGameData();
    }

    public static float GetCatchSpeedMultiplier()
    {
        return Data.catchSpeedMultipler;
    }

    public static string GetRadioChannelName()
    {
        return Data.radioChannelName;
    }

    public static void SetRadioChannelName(string radioName)
    {
        Data.radioChannelName = radioName;
        SaveGameData();
    }

    public static float GetMusicVolume()
    {
        return Data.MusicVolume;
    }

    public static void SetMusicVolume(float newVolume)
    {
        Data.MusicVolume = newVolume;
        SaveGameData();
    }

    public static bool WipeData()
    {
        Data = new SaveData();
        SaveGameData();
        return true;
    }

    public static bool WipeFish()
    {
        if (Data.Inventory == null)
            return false;

        Data.Inventory.Fish.Clear();
        SaveGameData();
        return true;
    }

    public static bool GiveAllFish(FishDatabase database)
    {
        if (Data.Inventory == null || database == null)
            return false;

        foreach (FishDefinition fish in database.Fish)
        {
            if (fish == null)
                continue;

            Data.Inventory.Fish.Add(new FishData
            {
                ID = fish.ID,
                WEIGHT = UnityEngine.Random.Range(
                    fish.MinWeight,
                    fish.MaxWeight
                )
            });

            if (!HasDiscoveredFish(fish.ID))
                Data.DiscoveredFih.Add(fish.ID);
        }

        SaveGameData();
        NotifyInventoryChanged();

        return true;
    }

    public static bool ResetLuckMultiplier()
    {
        Data.luckMultiplier = 1f;
        SaveGameData();
        return true;
    }

    public static bool ResetSpeedMultiplier()
    {
        Data.fishSpeedMultiplier = 1f;
        SaveGameData();
        return true;
    }

    public static bool ResetCatchMultiplier()
    {
        Data.catchSpeedMultipler = 0.05f;
        SaveGameData();
        return true;
    }

    public static bool ResetDoubloons()
    {
        Data.Doubloons = 0;
        SaveGameData();
        return true;
    }

    public static bool ResetTutorialProgress()
    {
        Data.TutorialProgress = 0;
        SaveGameData();
        return true;
    }

    public static bool ResetFishingSpeed()
    {
        Data.fishSpeedMultiplier = 1f;
        SaveGameData();
        return true;
    }

    public static bool ResetCatchingSpeed()
    {
        Data.catchSpeedMultipler = 0.3f;
        SaveGameData();
        return true;
    }

    public static void SaveScenePosition(
    string sceneName,
    Transform player,
    Transform camera)
    {
        ScenePositionData scene = Data.ScenePositions.Find(
            s => s.SceneName == sceneName
        );

        if (scene == null)
        {
            scene = new ScenePositionData();
            scene.SceneName = sceneName;

            Data.ScenePositions.Add(scene);
        }

        scene.Position = player.position;
        scene.Rotation = player.rotation;

        if (camera != null)
        {
            scene.CameraPosition = camera.position;
            scene.CameraRotation = camera.rotation;
            scene.HasCameraData = true;
        }

        SaveGameData();
    }

    public static ScenePositionData GetScenePosition(string sceneName)
    {
        return Data.ScenePositions.Find(
            s => s.SceneName == sceneName
        );
    }
}