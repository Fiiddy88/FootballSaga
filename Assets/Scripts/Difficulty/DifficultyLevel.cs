using UnityEngine;

[CreateAssetMenu(fileName = "NewDifficultyLevel", menuName = "FootballSaga/DifficultyLevel")]
public class DifficultyLevel : ScriptableObject
{
    public string displayName = "Level 1";

    [Header("Level Structure")] 
    [Range(3, 5)] public int attemptsInLevel = 3;
    
    [Header("Lessleys shots")]
    public float shotSpeedMultiplier = 1f;
    public float shotSpinMultiplier = 1f;

    [Header("Remote")] [Tooltip("How much spin is added Lower = Harder")]
    public float counterSpinPerMousePixel = 0.02f;

}
