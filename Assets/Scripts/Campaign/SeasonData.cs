using System;
using UnityEngine;

public enum DayType
{
    NormalMatch,
    RivalMatch
}

public enum AttemptType
{
    Pass,
    FreeKick,
    Cross,
    Solo
}

// One of Lessley's attempts in a match: what kind, and which spot in the scene
[Serializable]
public class AttemptDefinition
{
    public AttemptType type;
    [Tooltip("The exact name of an AttemptSpot object in the Match scene.")]
    public string spotName;
}

[Serializable]
public class DayDefinition
{
    public string displayName;
    public DayType dayType;
    public string competitionName;
    public DifficultyLevel difficulty;
    [Tooltip("Lessley's attempts this day (normal matches). Leave empty to use the old setup.")]
    public AttemptDefinition[] attempts;
}

[CreateAssetMenu(fileName = "NewSeason", menuName = "FootballSaga/Season Data")]
public class SeasonData : ScriptableObject
{
    public DayDefinition[] days;
}