using UnityEngine;
using UnityEngine.InputSystem;

public class DifficultyManager : MonoBehaviour
{
    [SerializeField] private DifficultyLevel[] levels;

    private int currentLevelIndex;
    private GUIStyle debugTextStyle;

    public DifficultyLevel CurrentLevel
    {
        get
        {
            CampaignManager campaign = CampaignManager.Instance;

            if (campaign != null && !campaign.IsSeasonFinished)
            {
                return campaign.CurrentDay.difficulty;
            }

            return levels[currentLevelIndex];
        }
    }

    private void Update()
    {

        if (CampaignManager.Instance != null)
        {
            return;
        }
        
        //Just For DEBUG Press 1.2.3 to switch levels
        for (int levelIndex = 0; levelIndex < levels.Length && levelIndex < 9; levelIndex++)
        {
            Key levelKey = (Key)((int)Key.Digit1 + levelIndex);

            if (Keyboard.current[levelKey].wasPressedThisFrame)
            {
                currentLevelIndex = levelIndex;
            }
        }
    }

    private void OnGUI()
    {
        if (!DebugText.Show) return;
        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 32 };
        }
        
        GUI.Label(new Rect(20,120,600,50), CurrentLevel.displayName, debugTextStyle);
    }
}
