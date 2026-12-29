using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps track of the campaign between scenes and decides which scene comes next
public class CampaignManager : MonoBehaviour
{
    // What happens when the story scene finishes
    private enum AfterStory
    {
        PlayTutorial,
        ContinueCampaign
    }

    public static CampaignManager Instance { get; private set; }

    [SerializeField] private SeasonData season;

    [Header("Story")]
    [Tooltip("Plays when a new game starts (if the player chose to see the story).")]
    [SerializeField] private StoryChapter introStory;

    [Header("Scenes")]
    [SerializeField] private string startSceneName = "StartScreen";
    [SerializeField] private string hubSceneName = "Hub";
    [SerializeField] private string matchSceneName = "Match";
    [SerializeField] private string endingSceneName = "Ending";
    [SerializeField] private string storySceneName = "Story";
    [SerializeField] private string tutorialSceneName = "Tutorial";

    private AfterStory afterStory = AfterStory.ContinueCampaign;

    public CampaignState State { get; private set; }
    public int TotalDays => season.days.Length;
    public bool IsSeasonFinished => State.CurrentDayIndex >= TotalDays;
    public bool IsLastDay => State.CurrentDayIndex >= TotalDays - 1;
    public DayDefinition CurrentDay => season.days[Mathf.Clamp(State.CurrentDayIndex, 0, TotalDays - 1)];

    // The story scene reads this to know which chapter to show
    public StoryChapter PendingStory { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // A fresh campaign, so scenes can be tested directly with Play
        State = new CampaignState();
    }

    // withStoryAndTutorial: true = intro story, then the tutorial, then Day 1
    public void StartNewCampaign(bool withStoryAndTutorial)
    {
        State = new CampaignState();
        SaveSystem.Save(State.ToSaveData());

        if (!withStoryAndTutorial)
        {
            LoadSceneForCurrentPhase();
            return;
        }

        if (introStory != null)
        {
            PlayStory(introStory, AfterStory.PlayTutorial);
        }
        else
        {
            SceneManager.LoadScene(tutorialSceneName);
        }
    }

    public bool ContinueCampaign()
    {
        if (!SaveSystem.TryLoad(out CampaignSaveData data))
        {
            return false;
        }

        if (data.currentDayIndex < 0 || data.currentDayIndex >= TotalDays)
        {
            SaveSystem.DeleteSave();
            return false;
        }

        State = CampaignState.FromSaveData(data);
        LoadSceneForCurrentPhase();
        return true;
    }

    // Called by the hub's Continue / Show Ending button
    public void FinishHubVisit()
    {
        if (State.CurrentPhase == DayPhase.HubBeforeMatch)
        {
            State.CurrentPhase = DayPhase.Match;
            SaveSystem.Save(State.ToSaveData());
            LoadSceneForCurrentPhase();
            return;
        }

        // After-match hub or finale: the day is over
        FinishDay();
    }

    // Called by AttemptSequence when the match is over.
    // ronaldWon picks the story version on rival days (no story = straight to the hub).
    public void FinishMatch(bool ronaldWon = false)
    {
        StoryChapter storyAfterMatch = ronaldWon ? CurrentDay.storyIfRonaldWins : CurrentDay.storyIfRonaldLoses;

        // After the last match there's no normal hub, only the finale
        State.CurrentPhase = IsLastDay ? DayPhase.Finale : DayPhase.HubAfterMatch;
        SaveSystem.Save(State.ToSaveData());

        if (storyAfterMatch != null)
        {
            PlayStory(storyAfterMatch, AfterStory.ContinueCampaign);
            return;
        }

        LoadSceneForCurrentPhase();
    }

    // Called by the story scene when the last panel has been shown (or skipped)
    public void FinishStory()
    {
        PendingStory = null;

        if (afterStory == AfterStory.PlayTutorial)
        {
            SceneManager.LoadScene(tutorialSceneName);
            return;
        }

        LoadSceneForCurrentPhase();
    }

    // Called by the tutorial scene when training is done (or skipped)
    public void FinishTutorial()
    {
        LoadSceneForCurrentPhase();
    }

    public void ReturnToStartScreen()
    {
        SceneManager.LoadScene(startSceneName);
    }

    private void PlayStory(StoryChapter chapter, AfterStory whatComesNext)
    {
        PendingStory = chapter;
        afterStory = whatComesNext;
        SceneManager.LoadScene(storySceneName);
    }

    // Moves to the next day, or to the ending if the season is over
    private void FinishDay()
    {
        State.AdvanceDay();

        if (IsSeasonFinished)
        {
            SaveSystem.DeleteSave();
            SceneManager.LoadScene(endingSceneName);
            return;
        }

        SaveSystem.Save(State.ToSaveData());
        LoadSceneForCurrentPhase();
    }

    // The match phase loads the match scene; every other phase uses the hub scene
    private void LoadSceneForCurrentPhase()
    {
        string sceneToLoad = State.CurrentPhase == DayPhase.Match ? matchSceneName : hubSceneName;
        SceneManager.LoadScene(sceneToLoad);
    }

    private void OnGUI()
    {
        if (!DebugText.Show) return;

        if (SceneManager.GetActiveScene().name != matchSceneName)
        {
            return;
        }

        GUI.Label(new Rect(10, 330, 800, 30),
            $"Day {State.CurrentDayIndex + 1}/{TotalDays}: {CurrentDay.displayName} ({CurrentDay.competitionName})");
        GUI.Label(new Rect(10, 355, 800, 30),
            $"Lessley speed {State.LessleySpeed:0.00}, spin {State.LessleySpin:0.00}");
    }
}