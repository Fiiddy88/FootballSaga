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

// One attempt in a match: which spot in the scene, and what kind
[Serializable]
public class AttemptDefinition
{
    [Tooltip("The exact name of an AttemptSpot object in the Match scene.")]
    public string spotName;
    public AttemptType type;
}

[Serializable]
public class DayDefinition
{
    public string displayName;
    public DayType dayType;
    public string competitionName;
    public DifficultyLevel difficulty;
    [Tooltip("Lessley's attempts. Normal match: usually 3. Rival match: one per shot (5).")]
    public AttemptDefinition[] attempts;
    [Tooltip("Rival match only: Ronald's attempts, one per shot (5). Spots at Ronald's end of the pitch.")]
    public AttemptDefinition[] ronaldAttempts;
}

[CreateAssetMenu(fileName = "NewSeason", menuName = "FootballSaga/Season Data")]
public class SeasonData : ScriptableObject
{
    public DayDefinition[] days;
}