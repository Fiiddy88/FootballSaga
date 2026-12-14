using System;
using System.IO;
using UnityEngine;

// Saves and loads the campaign as a JSON file
public static class SaveSystem
{
    private const string FileName = "campaign_save.json";

    private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    public static bool HasSave => File.Exists(SavePath);

    public static void Save(CampaignSaveData data)
    {
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(SavePath, json);
        Debug.Log($"Saved campaign to {SavePath}");
    }

    public static bool TryLoad(out CampaignSaveData data)
    {
        data = null;

        if (!HasSave)
        {
            return false;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            data = JsonUtility.FromJson<CampaignSaveData>(json);
            return data != null;
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"Could not load save: {exception.Message}");
            return false;
        }
    }

    public static void DeleteSave()
    {
        if (HasSave)
        {
            File.Delete(SavePath);
        }
    }
}