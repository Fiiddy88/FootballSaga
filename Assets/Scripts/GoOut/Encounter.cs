using System;
using UnityEngine;

public enum ChoiceOutcome
{
    Good,
    Neutral,
    Bad
}

public enum Speaker
{
    Ronald,
    Person
}

// One line of the conversation and who says it
[Serializable]
public class DialogueLine
{
    public Speaker speaker;
    [TextArea(2, 4)] public string text;
}

// One of the three answers the player can give
[Serializable]
public class EncounterChoice
{
    public string answerText;
    public ChoiceOutcome outcome;
    [TextArea(2, 5)] public string responseText;

    [Tooltip("Optional. Extra lines after the answer, played like the normal conversation (Next button, portraits light up). " +
             "If there are any, the response text is played first as the person's line.")]
    public DialogueLine[] followUpLines;
}

// One meeting with a person at a location: a conversation, then three answers
[CreateAssetMenu(fileName = "NewEncounter", menuName = "FootballSaga/Go Out/Encounter")]
public class Encounter : ScriptableObject
{
    public EncounterPerson person;
    [Tooltip("1 = first time you meet this person, 2 = second time, and so on.")]
    [Min(1)] public int meetingNumber = 1;
    public EncounterLocation location;
    public DialogueLine[] dialogueLines;
    public EncounterChoice[] choices = new EncounterChoice[3];
}