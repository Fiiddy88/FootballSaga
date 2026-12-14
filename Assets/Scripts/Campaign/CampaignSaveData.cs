using System;

[Serializable] public class CampaignSaveData
{
    public int saveVersion = 1;
    public int currentDayIndex;
    public int dayPhase;
    public float ronaldCurve;
    public float ronaldPower;
    public float lessleySpeed;
    public float lessleySpin;
    public int lessleyShots;
    public int lessleyGoals;
    public int rivalMatchesPlayed;
    public int rivalMatchesWon;
}