using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Runs a Go Out encounter in the hub: pick an encounter, play the conversation, let the player answer
public class GoOutController : MonoBehaviour
{
    [Header("Encounters")]
    [SerializeField] private Encounter[] encounters;

    [Header("Ronald")]
    [SerializeField] private string ronaldName = "Ronald";
    [SerializeField] private Sprite ronaldPortrait;

    [Header("Effects on Ronald")]
    [SerializeField] private float goodBoost = 0.2f;
    [SerializeField] private float badPenalty = 0.1f;

    [Header("UI")]
    [SerializeField] private HubMenu hubMenu;
    [SerializeField] private GameObject goOutPanel;
    [SerializeField] private Image ronaldPortraitImage;
    [SerializeField] private Image personPortraitImage;
    [SerializeField] private TMP_Text speakerNameText;
    [SerializeField] private TMP_Text locationText;
    [SerializeField] private TMP_Text dialogueText;
    [SerializeField] private GameObject nextButton;
    [SerializeField] private GameObject[] answerButtons;
    [SerializeField] private TMP_Text[] answerTexts;

    [Header("Portrait highlight")]
    [SerializeField] private Color speakingColor = Color.white;
    [SerializeField] private Color listeningColor = new Color(0.35f, 0.35f, 0.35f, 1f);

    private Encounter currentEncounter;
    private EncounterChoice[] shuffledChoices;
    private int currentLineIndex;

    public bool HasEncounterAvailable => GetAvailableEncounters().Count > 0;

    private void Awake()
    {
        goOutPanel.SetActive(false);
    }

    // Called by HubMenu when the player presses Go Out
    public void StartEncounter()
    {
        List<Encounter> available = GetAvailableEncounters();

        if (available.Count == 0)
        {
            hubMenu.ShowResult("Nobody's around tonight. Ronald goes home early.");
            return;
        }

        currentEncounter = available[Random.Range(0, available.Count)];
        shuffledChoices = ShuffleChoices(currentEncounter.choices);
        currentLineIndex = 0;

        ShowEncounterDetails();
        goOutPanel.SetActive(true);
        ShowCurrentLine();
    }

    // Hooked to the Next button
    public void ShowNextLine()
    {
        currentLineIndex++;
        ShowCurrentLine();
    }

    // Hooked to the answer buttons, with 0, 1 or 2 as the parameter
    public void ChooseAnswer(int answerIndex)
    {
        EncounterChoice choice = shuffledChoices[answerIndex];
        CampaignState state = CampaignManager.Instance.State;

        state.RecordMeeting(currentEncounter.person.name);

        string effectText;

        switch (choice.outcome)
        {
            case ChoiceOutcome.Good:
                state.ChangeRonald(goodBoost, goodBoost);
                effectText = $"Ronald's Curve and Power +{ToPercent(goodBoost)}%";
                break;

            case ChoiceOutcome.Bad:
                state.ChangeRonald(-badPenalty, -badPenalty);
                effectText = $"Ronald's Curve and Power -{ToPercent(badPenalty)}%";
                break;

            default:
                effectText = "Nothing changed.";
                break;
        }

        goOutPanel.SetActive(false);
        hubMenu.ShowResult($"{choice.responseText}\n\n{effectText}");
    }

    private void ShowEncounterDetails()
    {
        EncounterLocation location = currentEncounter.location;

        locationText.text = location != null ? location.displayName : "";
        ronaldPortraitImage.sprite = ronaldPortrait;
        personPortraitImage.sprite = currentEncounter.person.portrait;

        if (location != null && location.background != null)
        {
            hubMenu.SetBackground(location.background);
        }
    }

    private void ShowCurrentLine()
    {
        DialogueLine[] lines = currentEncounter.dialogueLines;
        bool hasLines = lines != null && lines.Length > 0;
        bool isLastLine = !hasLines || currentLineIndex >= lines.Length - 1;

        if (hasLines)
        {
            DialogueLine line = lines[Mathf.Min(currentLineIndex, lines.Length - 1)];
            dialogueText.text = line.text;
            ShowSpeaker(line.speaker);
        }
        else
        {
            dialogueText.text = "";
        }

        // When the answers come up, it's Ronald's turn to talk
        if (isLastLine)
        {
            ShowSpeaker(Speaker.Ronald);
        }

        nextButton.SetActive(!isLastLine);

        for (int buttonIndex = 0; buttonIndex < answerButtons.Length; buttonIndex++)
        {
            bool showButton = isLastLine && buttonIndex < shuffledChoices.Length;
            answerButtons[buttonIndex].SetActive(showButton);

            if (showButton)
            {
                answerTexts[buttonIndex].text = shuffledChoices[buttonIndex].answerText;
            }
        }
    }

    // Lights up whoever is talking and dims the other one
    private void ShowSpeaker(Speaker speaker)
    {
        bool ronaldIsTalking = speaker == Speaker.Ronald;

        speakerNameText.text = ronaldIsTalking ? ronaldName : currentEncounter.person.displayName;
        ronaldPortraitImage.color = ronaldIsTalking ? speakingColor : listeningColor;
        personPortraitImage.color = ronaldIsTalking ? listeningColor : speakingColor;
    }

    // Only encounters that are the next meeting for their person can be picked
    private List<Encounter> GetAvailableEncounters()
    {
        List<Encounter> available = new List<Encounter>();

        if (CampaignManager.Instance == null)
        {
            return available;
        }

        CampaignState state = CampaignManager.Instance.State;

        foreach (Encounter encounter in encounters)
        {
            if (encounter == null || encounter.person == null)
            {
                continue;
            }

            int nextMeetingNumber = state.TimesMet(encounter.person.name) + 1;

            if (encounter.meetingNumber == nextMeetingNumber)
            {
                available.Add(encounter);
            }
        }

        return available;
    }

    // Puts the answers in random order so the good one isn't always in the same spot
    private static EncounterChoice[] ShuffleChoices(EncounterChoice[] originalChoices)
    {
        EncounterChoice[] shuffled = (EncounterChoice[])originalChoices.Clone();

        for (int index = shuffled.Length - 1; index > 0; index--)
        {
            int swapIndex = Random.Range(0, index + 1);
            (shuffled[index], shuffled[swapIndex]) = (shuffled[swapIndex], shuffled[index]);
        }

        return shuffled;
    }

    private static int ToPercent(float value)
    {
        return Mathf.RoundToInt(value * 100f);
    }
}