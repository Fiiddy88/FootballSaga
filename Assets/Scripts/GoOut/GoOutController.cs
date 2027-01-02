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
    [SerializeField] private float goodBoost = 0.03f;
    [SerializeField] private float badPenalty = 0.03f;

    [Header("Finishing someone's story")]
    [Tooltip("Extra boost for Ronald after the LAST meeting with a person (e.g. meeting 4), unless that last answer was bad.")]
    [SerializeField] private float storyCompleteBonus = 0.2f;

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

    // After an answer with follow-up lines: the lines still to play, and the result to show afterwards
    private DialogueLine[] followUpToPlay;
    private int followUpIndex;
    private string pendingResultText;
    private bool isPlayingFollowUp;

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
        isPlayingFollowUp = false;

        ShowEncounterDetails();
        goOutPanel.SetActive(true);
        ShowCurrentLine();
    }

    // Hooked to the Next button
    public void ShowNextLine()
    {
        if (isPlayingFollowUp)
        {
            followUpIndex++;

            if (followUpIndex >= followUpToPlay.Length)
            {
                FinishEncounter(pendingResultText);
                return;
            }

            ShowFollowUpLine();
            return;
        }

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

        // The last meeting with this person: a big reward for seeing their story through
        bool finishedTheirStory = currentEncounter.meetingNumber >= GetLastMeetingNumber(currentEncounter);
        if (finishedTheirStory && choice.outcome != ChoiceOutcome.Bad)
        {
            state.ChangeRonald(storyCompleteBonus, storyCompleteBonus);
            effectText += $"\n\n{currentEncounter.person.displayName} will never forget this.\nBONUS: Ronald's Curve and Power +{ToPercent(storyCompleteBonus)}%";
        }

        // Empty follow-up lines are skipped, so unfinished placeholders never show up in the game
        List<DialogueLine> writtenFollowUps = new List<DialogueLine>();

        if (choice.followUpLines != null)
        {
            foreach (DialogueLine followUpLine in choice.followUpLines)
            {
                if (followUpLine != null && !string.IsNullOrWhiteSpace(followUpLine.text))
                {
                    writtenFollowUps.Add(followUpLine);
                }
            }
        }

        if (writtenFollowUps.Count == 0)
        {
            FinishEncounter($"{choice.responseText}\n\n{effectText}");
            return;
        }

        // Play the response as the person's line, then the follow-up lines, then show only the stat change
        List<DialogueLine> linesToPlay = new List<DialogueLine>();

        if (!string.IsNullOrWhiteSpace(choice.responseText))
        {
            linesToPlay.Add(new DialogueLine { speaker = Speaker.Person, text = choice.responseText });
        }

        linesToPlay.AddRange(writtenFollowUps);

        followUpToPlay = linesToPlay.ToArray();
        followUpIndex = 0;
        pendingResultText = effectText;
        isPlayingFollowUp = true;
        ShowFollowUpLine();
    }

    private void FinishEncounter(string resultText)
    {
        isPlayingFollowUp = false;
        goOutPanel.SetActive(false);
        hubMenu.ShowResult(resultText);
    }

    // A follow-up line: always a Next button, never the answers
    private void ShowFollowUpLine()
    {
        DialogueLine line = followUpToPlay[followUpIndex];
        dialogueText.text = line.text;
        ShowSpeaker(line.speaker);

        nextButton.SetActive(true);

        foreach (GameObject answerButton in answerButtons)
        {
            answerButton.SetActive(false);
        }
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

    // The highest meeting number any encounter has for this person (their last conversation)
    private int GetLastMeetingNumber(Encounter encounterToCheck)
    {
        int lastMeetingNumber = 0;

        foreach (Encounter encounter in encounters)
        {
            if (encounter != null && encounter.person == encounterToCheck.person)
            {
                lastMeetingNumber = Mathf.Max(lastMeetingNumber, encounter.meetingNumber);
            }
        }

        return lastMeetingNumber;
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