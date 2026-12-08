using UnityEngine;

public enum DayType
{
    NormalMatch,
    RivalMatch
}

[System.Serializable]
public class DayDefinition
{
    public string displayName = "Day 1";
    public DayType dayType = DayType.NormalMatch;
    public string competitionName;
    public DifficultyLevel difficulty;
}

[CreateAssetMenu(fileName = "SeasonData", menuName = "FootballSaga/Season Data")]
public class SeasonData : ScriptableObject
{
    public DayDefinition[] days;
}