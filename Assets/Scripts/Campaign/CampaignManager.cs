using UnityEngine;
using UnityEngine.SceneManagement;

public class CampaignManager : MonoBehaviour
{
    public static CampaignManager Instance { get; private set; }

    [SerializeField] private SeasonData season;

    [Header("Scenes")] 
    [SerializeField] private string startSceneName = "StartScreen";
    [SerializeField] private string matchSceneName = "TestScene";
    [SerializeField] private string endingSceneName = "Ending";
    

    private GUIStyle debugTextStyle;

    public CampaignState State { get; private set; }
    public bool IsSeasonFinished => State.CurrentDayIndex >= season.days.Length;
    public DayDefinition CurrentDay => IsSeasonFinished ? null : season.days[State.CurrentDayIndex];
    public int TotalDays => season.days.Length;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        State = new CampaignState();
    }

    public void StartNewCampaign()
    {
        State = new CampaignState();
        SaveSystem.Save(State.ToSaveData());
        SceneManager.LoadScene(matchSceneName);
    }

    public bool ContinueCampaign()
    {
        if (!SaveSystem.TryLoad(out CampaignSaveData saveData))
        {
            return false;
        }

        CampaignState loadedState = CampaignState.FromSaveData(saveData);

        if (loadedState.CurrentDayIndex >= TotalDays)
        {
            SaveSystem.DeleteSave();
            return false;
        }
        
        State = loadedState;
        SceneManager.LoadScene(matchSceneName);
        return true;
    }

    public void CompleteCurrentDay()
    {
        State.AdvanceDay();

        if (IsSeasonFinished)
        {
            SaveSystem.DeleteSave();
            SceneManager.LoadScene(endingSceneName);
            return;
        }
        
        SaveSystem.Save(State.ToSaveData());
        SceneManager.LoadScene(matchSceneName);
    }

    public void ReturnToStartScreen()
    {
        SceneManager.LoadScene(startSceneName);
    }

    private void OnGUI()
    {
        if (SceneManager.GetActiveScene().name != matchSceneName)
        {
            return;
        }
        
        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 28 };
        }

        string dayText = IsSeasonFinished
            ? "SEASON FINISHED"
            : $"{CurrentDay.displayName} ({State.CurrentDayIndex + 1}/{TotalDays}) {CurrentDay.dayType} {CurrentDay.competitionName}";

        string seasonText = $"Lessley this season: {State.LessleyGoals}/{State.LessleyShots} goals";

        GUI.Label(new Rect(20, Screen.height - 100, 1600, 40), dayText, debugTextStyle);
        GUI.Label(new Rect(20, Screen.height - 60, 1600, 40), seasonText, debugTextStyle);
    }
}
            