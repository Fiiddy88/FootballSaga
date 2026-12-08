using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class EndingText
{
    public EndingType ending;
    public string title;
    [TextArea(3, 6)] public string description;
}

public class EndingMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text summaryText;

    [Header("Ending Text")] [SerializeField]
    private List<EndingText> endingTexts = new List<EndingText>
    {
        new EndingText
        {
            ending = EndingType.Bad,
            title = "FORGOTTEN",
            description = "Lessley is the greatest player of all time.\nRonald who? Nobody remembers you"
        },
        new EndingText
        {
            ending = EndingType.Good,
            title = "THE NEW GOAT",
            description = "Ronald is the greatest player of all time.\nLessley can only watch from the stands."
        },
        new EndingText
        {
            ending = EndingType.WhatIf,
            title = "THE PEOPLES CHAMP",
            description = "Lessley wins the greatest of all time award...\nbut the fans chose Ronald."
        },
        new EndingText
        {
            ending = EndingType.Secret,
            title = "I LOVE LESSLEY",
            description =
                "You can't deny it anymore, Lessley is the greatest of all time, and you are forgotten.\\nMaybe you were a fan all along?\""
        }
    };

    [Header("Debug")]
    [SerializeField] private bool forceEnding;
    [SerializeField] private EndingType forcedEnding = EndingType.Good;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        ShowEnding();
    }

    private void ShowEnding()
    {
        CampaignManager campaing = CampaignManager.Instance;

        EndingType ending;
        if (forceEnding)
        {
            ending = forcedEnding;
        }
        else if (campaing != null)
        {
            ending = EndingCalculator.DetermineEnding(campaing.State);
        }
        else
        {
            ending = EndingType.Bad;
        }
        
        LastEndingStorage.Save(ending);
        EndingText endingText = FindEndingText(ending);
        titleText.text = endingText != null ? endingText.title : ending.ToString();
        string description = endingText != null ? endingText.description : "";
        summaryText.text = description + "\n\n" + GetStatsText(campaing);
    }

    private EndingText FindEndingText(EndingType ending)
    {
        foreach (EndingText endingtText in endingTexts)
        {
            if (endingtText.ending == ending)
            {
                return endingtText;
            }
        }

        return null;
    }

    private static string GetStatsText(CampaignManager campaign)
    {
        if (campaign == null)
        {
            return "(No Campaing)";
        }
        
        CampaignState state = campaign.State;
        int scoringPrecent = Mathf.RoundToInt(state.LessleyScoringRate * 100f);
        
       return $"Lessley scored {state.LessleyGoals} of {state.LessleyShots} shots ({scoringPrecent}%)\n" +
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
