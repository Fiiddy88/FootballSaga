using System.IO;
using UnityEngine;

public static class SaveSystem
{
    private const string SaveFileName = "campaign_save.json";
    private static string SaveFilePath => Path.Combine(Application.persistentDataPath, SaveFileName);
    public static bool HasSave => File.Exists(SaveFilePath);

    public static void Save(CampaignSaveData data)
    {
        string json = JsonUtility.ToJson(data, prettyPrint: true);
        File.WriteAllText(SaveFilePath, json);
        Debug.Log($"Game saved to {SaveFilePath}");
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
            string json = File.ReadAllText(SaveFilePath);
            data = JsonUtility.FromJson<CampaignSaveData>(json);
            return data != null;
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"Could not read save file: {exception.Message}");
            return false;
        }
    }

    public static void DeleteSave()
    {
        if (HasSave)
        {
            File.Delete(SaveFilePath);
        }
    }
}