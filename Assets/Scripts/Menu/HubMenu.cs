using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The hub between matches: pick Training, Sabotage or Go Out, see the result, then continue.
// After the last match it shows the finale instead, with a "Show Ending" button.
public class HubMenu : MonoBehaviour
{
    [Header("Background")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private Sprite beforeMatchBackground;
    [SerializeField] private Sprite afterMatchBackground;
    [Tooltip("Optional. Uses the after-match background if empty.")]
    [SerializeField] private Sprite finaleBackground;

    [Header("Texts")]
    [SerializeField] private TMP_Text dayText;
    [SerializeField] private TMP_Text statsText;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private TMP_Text continueButtonText;

    [Header("Panels and buttons")]
    [SerializeField] private GameObject choicePanel;
    [SerializeField] private GameObject resultPanel;
    [SerializeField] private Button goOutButton;

    [Header("Go Out")]
    [SerializeField] private GoOutController goOut;

    [Header("Training")]
    [SerializeField] private float trainingBoost = 0.1f;

    [Header("Sabotage")]
    [SerializeField] private float sabotageAmount = 0.05f;

    [Header("Finale")]
    [TextArea(4, 10)]
    [SerializeField] private string finaleDialogue = "The final whistle blows. It's over.\nWhatever happens now... you did everything you could.";
    [SerializeField] private string continueLabel = "Continue";
    [SerializeField] private string showEndingLabel = "Show Ending";

    private CampaignManager campaign;

    private DayPhase CurrentPhase => campaign.State.CurrentPhase;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        campaign = CampaignManager.Instance;

        if (campaign == null)
        {
            Debug.LogError("HubMenu: no CampaignManager in the scene.");
            return;
        }

        ShowBackground();
        ShowDayInfo();
        UpdateStats();

        if (CurrentPhase == DayPhase.Finale)
        {
            ShowFinale();
            return;
        }

        SetContinueLabel(continueLabel);
        goOutButton.interactable = goOut != null && goOut.HasEncounterAvailable;
        choicePanel.SetActive(true);
        resultPanel.SetActive(false);
    }

    // Hooked to the Training button
    public void ChooseTraining()
    {
        campaign.State.ChangeRonald(trainingBoost, trainingBoost);
        ShowResult($"Ronald trained hard all day.\nCurve and Power +{ToPercent(trainingBoost)}%");
    }

    // Hooked to the Sabotage button
    public void ChooseSabotage()
    {
        campaign.State.ChangeLessley(-sabotageAmount, -sabotageAmount);
        ShowResult($"You loosened the studs on Lessley's boots...\nLessley's Speed and Spin -{ToPercent(sabotageAmount)}%");
    }

    // Hooked to the Go Out button
    public void ChooseGoOut()
    {
        choicePanel.SetActive(false);
        statsText.gameObject.SetActive(false);
        goOut.StartEncounter();
    }

    // Hooked to the Continue button (says "Show Ending" in the finale)
    public void Continue()
    {
        campaign.FinishHubVisit();
    }

    // Also used by GoOutController when an encounter is over
    public void ShowResult(string message)
    {
        resultText.text = message;
        UpdateStats();
        statsText.gameObject.SetActive(true);
        choicePanel.SetActive(false);
        resultPanel.SetActive(true);
    }

    // Used by GoOutController to show the encounter's location
    public void SetBackground(Sprite background)
    {
        if (backgroundImage == null || background == null)
        {
            return;
        }

        backgroundImage.sprite = background;
        backgroundImage.color = Color.white;
    }

    private void ShowFinale()
    {
        resultText.text = finaleDialogue;
        SetContinueLabel(showEndingLabel);
        choicePanel.SetActive(false);
        resultPanel.SetActive(true);
    }

    private void ShowBackground()
    {
        Sprite background = CurrentPhase switch
        {
            DayPhase.HubBeforeMatch => beforeMatchBackground,
            DayPhase.Finale => finaleBackground != null ? finaleBackground : afterMatchBackground,
            _ => afterMatchBackground
        };

        SetBackground(background);
    }

    private void ShowDayInfo()
    {
        DayDefinition day = campaign.CurrentDay;

        string phaseText = CurrentPhase switch
        {
            DayPhase.HubBeforeMatch => "Before the match",
            DayPhase.Finale => "Full time",
            _ => "After the match"
        };

        dayText.text = $"Day {campaign.State.CurrentDayIndex + 1}: {day.displayName}\n{day.competitionName} - {phaseText}";
    }

    private void UpdateStats()
    {
        CampaignState state = campaign.State;

        statsText.text =
            $"RONALD\nCurve: {ToPercent(state.RonaldCurve)}%\nPower: {ToPercent(state.RonaldPower)}%\n\n" +
            $"LESSLEY\nSpeed: {ToPercent(state.LessleySpeed)}%\nSpin: {ToPercent(state.LessleySpin)}%";
    }

    private void SetContinueLabel(string label)
    {
        if (continueButtonText != null)
        {
            continueButtonText.text = label;
        }
    }

    private static int ToPercent(float value)
    {
        return Mathf.RoundToInt(value * 100f);
    }
}