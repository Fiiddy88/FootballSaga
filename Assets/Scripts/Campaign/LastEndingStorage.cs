using UnityEngine;

public static class LastEndingStorage
{
    private const string LastEndingKey = "LastEnding";

    public static void Save(EndingType ending)
    {
        PlayerPrefs.SetInt(LastEndingKey, (int)ending);
        PlayerPrefs.Save();
    }

    public static bool TryGetLastEnding(out EndingType ending)
    {
        if (!PlayerPrefs.HasKey(LastEndingKey))
        {
            ending = EndingType.Bad;
            return false;
        }

        ending = (EndingType)PlayerPrefs.GetInt(LastEndingKey);
        return true;
    }

    public static string GetGameTitle()
    {
        bool lastEndingWasSecret = TryGetLastEnding(out EndingType lastEnding) && lastEnding == EndingType.Secret;
        return lastEndingWasSecret ? "I LOVE LESSLEY" : "I HATE LESSLEY";
    }
}

