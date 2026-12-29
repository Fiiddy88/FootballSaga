using System.Globalization;
using TMPro;
using UnityEngine;

// Football Manager-style match report, shown at the final whistle.
// Stats come from AttemptSequence; Continue goes on to the next day.
public class MatchReport : MonoBehaviour
{
    [SerializeField] private AttemptSequence attemptSequence;

    [Header("UI")]
    [SerializeField] private GameObject reportPanel;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text lessleyStatsText;
    [SerializeField] private TMP_Text ronaldStatsText;
    [Tooltip("The header above the right column: RONALD on rival days, the keeper on normal days.")]
    [SerializeField] private TMP_Text rightHeaderText;
    [SerializeField] private TMP_Text manOfTheMatchText;
    [SerializeField] private TMP_Text summaryText;

    [Header("Ratings (out of 10)")]
    [SerializeField] private float worstRating = 3f;
    [SerializeField] private float bestRating = 9.8f;
    [Tooltip("A little randomness so ratings feel like FM, not a formula.")]
    [SerializeField] private float ratingWobble = 0.3f;

    private bool hasShownReport;

    private void Start()
    {
        reportPanel.SetActive(false);
    }

    private void Update()
    {
        if (hasShownReport || attemptSequence.State != AttemptSequence.AttemptState.MatchOver)
        {
            return;
        }

        hasShownReport = true;
        ShowReport();
    }

    // Hooked to the Continue button
    public void Continue()
    {
        attemptSequence.ContinueToNextDay();
    }

    private void ShowReport()
    {
        reportPanel.SetActive(true);

        int lessleyShots = attemptSequence.LessleyShotsTaken;
        int lessleyGoals = attemptSequence.LessleyGoals;
        int shotsStopped = lessleyShots - lessleyGoals;

        float lessleyScoringShare = Share(lessleyGoals, lessleyShots);
        float stoppingShare = Share(shotsStopped, lessleyShots);
        float lessleyRating = MakeRating(lessleyScoringShare);
        float ronaldRating;

        titleText.text = BuildTitle();

        if (attemptSequence.IsRivalMatch)
        {
            int ronaldShots = attemptSequence.RivalShotsEach;
            int ronaldGoals = attemptSequence.RonaldRivalGoals;

            // Ronald is rated on both scoring and stopping Lessley
            float ronaldScoringShare = Share(ronaldGoals, ronaldShots);
            ronaldRating = MakeRating((ronaldScoringShare + stoppingShare) / 2f);

            scoreText.text = $"LESSLEY  {lessleyGoals} - {ronaldGoals}  RONALD";
            lessleyStatsText.text = $"Shots: {lessleyShots}\nGoals: {lessleyGoals}\nRating: {FormatRating(lessleyRating)}";
            ronaldStatsText.text = $"Shots: {ronaldShots}\nGoals: {ronaldGoals}\nShots stopped: {shotsStopped}\nRating: {FormatRating(ronaldRating)}";
           summaryText.text = RivalSummary();
        }
        else
        {
            ronaldRating = MakeRating(stoppingShare);

            scoreText.text = $"LESSLEY  {lessleyGoals} / {lessleyShots}";
            lessleyStatsText.text = $"Shots: {lessleyShots}\nGoals: {lessleyGoals}\nRating: {FormatRating(lessleyRating)}";
            ronaldStatsText.text = $"Saves: {shotsStopped}\nRating: {FormatRating(ronaldRating)}";
            summaryText.text = NormalSummary(lessleyScoringShare);
        }
        string rightPlayerName = attemptSequence.IsRivalMatch ? "Ronald" : "Kepa";
        if (rightHeaderText != null)
        {
            rightHeaderText.text = rightPlayerName.ToUpper();
        }

        string manOfTheMatch = ronaldRating > lessleyRating ? rightPlayerName : "Lessley";
        manOfTheMatchText.text = $"Man of the Match: {manOfTheMatch}";
    }

    private static string BuildTitle()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.IsSeasonFinished)
        {
            return "MATCH REPORT";
        }

        DayDefinition today = campaign.CurrentDay;
        string title = $"{today.displayName}  ·  {today.competitionName}";

        bool hasOpponentName = today.dayType != DayType.RivalMatch
                               && today.opponentKit != null
                               && !string.IsNullOrEmpty(today.opponentKit.displayName);
        if (hasOpponentName)
        {
            title += $"  ·  vs {today.opponentKit.displayName}";
        }

        return title;
    }

    private string RivalSummary()
    {
        if (attemptSequence.RonaldWon)
        {
            return "Ronald takes the win. For once, Lessley leaves the pitch in silence.";
        }

        if (attemptSequence.RivalDraw)
        {
            return "A draw... and in Ronald's world, a draw is a loss.";
        }

        return "Lessley wins again. The crowd chants his name. Ronald does not.";
    }

    private static string NormalSummary(float lessleyScoringShare)
    {
        if (lessleyScoringShare >= 1f)
        {
            return "Lessley was unstoppable. Ronald's sabotage failed completely.";
        }

        if (lessleyScoringShare <= 0f)
        {
            return "Lessley had a nightmare. Nothing went in. Ronald smiles quietly.";
        }

        if (lessleyScoringShare >= 0.5f)
        {
            return "Lessley did enough. The papers will love him tomorrow.";
        }

        return "A frustrating day for Lessley. Somehow, the ball just wouldn't behave.";
    }

    private float MakeRating(float share)
    {
        float rating = Mathf.Lerp(worstRating, bestRating, share) + Random.Range(-ratingWobble, ratingWobble);
        return Mathf.Clamp(rating, 1f, 10f);
    }

    private static float Share(int part, int total)
    {
        return total > 0 ? (float)part / total : 0f;
    }
    // Always "7.4", never "7,4", whatever language the PC uses
    private static string FormatRating(float rating)
    {
        return rating.ToString("0.0", CultureInfo.InvariantCulture);
    }
}