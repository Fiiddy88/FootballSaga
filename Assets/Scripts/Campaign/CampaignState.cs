public class CampaignState
{
    public int CurrentDayIndex { get; private set; }
    
    //HUB STATS
    public float RonaldCurve { get; set; } = 1f;
    public float RonaldPower { get; set; } = 1f;
    public float LessleySpeed { get; set; } = 1f;
    public float LessleySpin { get; set; } = 1f;
    
    //SEASON TOTAL
    public int LessleyShots { get; private set; }
    public int LessleyGoals { get; private set; }
    public int RivalMatchesPlayed { get; private set; }
    public int RivalMatchesWon { get; private set; }

    public float LessleyScoringRate => LessleyShots == 0 ? 0f : (float)LessleyGoals / LessleyShots;
    public bool LessleyScoredEveryShot => LessleyShots > 0 && LessleyGoals == LessleyShots;

    public void RecordLessleyShot(bool wasGoal)
    {
        LessleyShots++;
        if (wasGoal)
        {
            LessleyGoals++;
        }
    }

    public void RecordRivalMatch(bool ronaldWon)
    {
        RivalMatchesPlayed++;
        if (ronaldWon)
        {
            RivalMatchesWon++;
        }
    }

    public void AdvanceDay()
    {
        CurrentDayIndex++;
    }

    public CampaignSaveData ToSaveData()
    {
        return new CampaignSaveData
        {
            currentDayIndex = CurrentDayIndex,
            ronaldCurve = RonaldCurve,
            ronaldPower = RonaldPower,
            lessleySpeed = LessleySpeed,
            lessleySpin = LessleySpin,
            lessleyShots = LessleyShots,
            lessleyGoals = LessleyGoals,
            rivalMatchesPlayed = RivalMatchesPlayed,
            rivalMatchesWon = RivalMatchesWon
        };
    }

    public static CampaignState FromSaveData(CampaignSaveData data)
    {
        return new CampaignState
        {
            CurrentDayIndex = data.currentDayIndex,
            RonaldCurve = data.ronaldCurve,
            RonaldPower = data.ronaldPower,
            LessleySpeed = data.lessleySpeed,
            LessleySpin = data.lessleySpin,
            LessleyShots = data.lessleyShots,
            LessleyGoals = data.lessleyGoals,
            RivalMatchesPlayed = data.rivalMatchesPlayed,
            RivalMatchesWon = data.rivalMatchesWon
        };
    }
}
