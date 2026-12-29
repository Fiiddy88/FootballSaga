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
    [Header("Kits")]
    [Tooltip("The opponents' kit on a normal day (ignored on rival days, when Ronald's team plays).")]
    public KitColors opponentKit;
    [Tooltip("Optional: Lessley's team wears this today instead of their usual kit (e.g. the World Cup final).")]
    public KitColors lessleyKitOverride;
    [Tooltip("Optional: Ronald's team wears this today instead of their usual kit.")]
    public KitColors ronaldKitOverride;
    [Header("Story after this day's match (optional)")]
    [Tooltip("Plays after the match if Ronald won (rival days).")]
    public StoryChapter storyIfRonaldWins;
    [Tooltip("Plays after the match if Ronald lost or drew.")]
    public StoryChapter storyIfRonaldLoses;
}

[CreateAssetMenu(fileName = "NewSeason", menuName = "FootballSaga/Season Data")]
public class SeasonData : ScriptableObject
{
    public DayDefinition[] days;
}