using UnityEditor.Rendering;
using UnityEngine.InputSystem.HID;

public enum EndingType
{
    Bad = 0,
    Good = 1,
    WhatIf = 2,
    Secret = 3
}

public static class EndingCalculator
{
    public const int RivalWinsNeeded = 3;
    public const float MaxLessleyScoringRateForGood = 0.5f;

    public static EndingType DetermineEnding(CampaignState state)
    {
        //Secret ending, Lessly scores every time
        if (state.LessleyScoredEveryShot)
        {
            return EndingType.Secret;
        }

        //Bad ending, lost to many rival games
        bool wonEnoughRivalMatches = state.RivalMatchesWon >= RivalWinsNeeded;
        if (!wonEnoughRivalMatches)
        {
            return EndingType.Bad;
        }
        
        //Good Ending, Lessley scoed 50% or less, if not What if? ending
        return state.LessleyScoringRate <= MaxLessleyScoringRateForGood
            ? EndingType.Good
            : EndingType.WhatIf;

    }
}