using System.Collections.Generic;
using UnityEngine;

// Where in the day the player is
public enum DayPhase
{
    HubBeforeMatch = 0,
    Match = 1,
    HubAfterMatch = 2,
    Finale = 3
}

// All progress in one campaign: current day, stats, results and who Ronald has met
public class CampaignState
{
    public const float MinStat = 0.5f;
    public const float MaxStat = 2f;

    public int CurrentDayIndex { get; private set; }
    public DayPhase CurrentPhase { get; set; } = DayPhase.HubBeforeMatch;

    public float RonaldCurve { get; set; } = 1f;
    public float RonaldPower { get; set; } = 1f;
    public float LessleySpeed { get; set; } = 1f;
    public float LessleySpin { get; set; } = 1f;

    public int LessleyShots { get; private set; }
    public int LessleyGoals { get; private set; }
    public int RivalMatchesPlayed { get; private set; }
    public int RivalMatchesWon { get; private set; }

    public float LessleyScoringRate => LessleyShots == 0 ? 0f : (float)LessleyGoals / LessleyShots;
    public bool LessleyScoredEveryShot => LessleyShots > 0 && LessleyGoals == LessleyShots;

    // One entry per meeting, e.g. "PersonA" twice = met Person A two times
    private readonly List<string> metPeople = new List<string>();

    public void RecordLessleyShot(bool wasGoal)
    {
        LessleyShots++;

        if (wasGoal)
        {
            LessleyGoals++;
        }
    }

    public void RecordRivalMatch(bool won)
    {
        RivalMatchesPlayed++;

        if (won)
        {
            RivalMatchesWon++;
        }
    }

    public void RecordMeeting(string personId)
    {
        metPeople.Add(personId);
    }

    public int TimesMet(string personId)
    {
        int count = 0;

        foreach (string metPerson in metPeople)
        {
            if (metPerson == personId)
            {
                count++;
            }
        }

        return count;
    }

    public void AdvanceDay()
    {
        CurrentDayIndex++;
        CurrentPhase = DayPhase.HubBeforeMatch;
    }

    // Positive numbers make Ronald better, negative make him worse
    public void ChangeRonald(float curveChange, float powerChange)
    {
        RonaldCurve = Mathf.Clamp(RonaldCurve + curveChange, MinStat, MaxStat);
        RonaldPower = Mathf.Clamp(RonaldPower + powerChange, MinStat, MaxStat);
    }

    // Negative numbers make Lessley worse (slower, less curve)
    public void ChangeLessley(float speedChange, float spinChange)
    {
        LessleySpeed = Mathf.Clamp(LessleySpeed + speedChange, MinStat, MaxStat);
        LessleySpin = Mathf.Clamp(LessleySpin + spinChange, MinStat, MaxStat);
    }

    public CampaignSaveData ToSaveData()
    {
        return new CampaignSaveData
        {
            currentDayIndex = CurrentDayIndex,
            dayPhase = (int)CurrentPhase,
            ronaldCurve = RonaldCurve,
            ronaldPower = RonaldPower,
            lessleySpeed = LessleySpeed,
            lessleySpin = LessleySpin,
            lessleyShots = LessleyShots,
            lessleyGoals = LessleyGoals,
            rivalMatchesPlayed = RivalMatchesPlayed,
            rivalMatchesWon = RivalMatchesWon,
            metPeople = new List<string>(metPeople)
        };
    }

    public static CampaignState FromSaveData(CampaignSaveData data)
    {
        CampaignState state = new CampaignState
        {
            CurrentDayIndex = data.currentDayIndex,
            CurrentPhase = (DayPhase)data.dayPhase,
            RonaldCurve = data.ronaldCurve,
            RonaldPower = data.ronaldPower,
            LessleySpeed = data.lessleySpeed,
            LessleySpin = data.lessleySpin,
            LessleyShots = data.lessleyShots,
            LessleyGoals = data.lessleyGoals,
            RivalMatchesPlayed = data.rivalMatchesPlayed,
            RivalMatchesWon = data.rivalMatchesWon
        };

        if (data.metPeople != null)
        {
            state.metPeople.AddRange(data.metPeople);
        }

        return state;
    }
}