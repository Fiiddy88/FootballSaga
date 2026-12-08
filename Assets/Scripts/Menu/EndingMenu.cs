using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class EndingMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text summaryText;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowSeasonSummary();
    }

    private void ShowSeasonSummary()
    {
        titleText.text = "SEASON OVER";

        CampaignManager campaign = CampaignManager.Instance;

        if (campaign == null)
        {
            summaryText.text = "(No Campaing)";
            return;
        }

        CampaignState state = campaign.State;
        int scoringPrecent = Mathf.RoundToInt(state.LessleyScoringRate * 100f);

        summaryText.text =
            $"Lessley scored {state.LessleyGoals} of {state.LessleyShots} shots ({scoringPrecent}%\n" +
            $"Rival matches won: {state.RivalMatchesWon} of {state.RivalMatchesPlayed}";
    }
    
    public void ReturnToMenu()
    {
        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.ReturnToStartScreen();
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }
}
