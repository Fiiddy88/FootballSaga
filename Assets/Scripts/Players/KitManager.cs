using UnityEngine;

// Decides which kit each team wears today.
// Lessley's team and Ronald's team have fixed kits (a day can override them, e.g. Day 10).
// On normal days the other team wears that day's opponent kit; on rival days it's Ronald's team.
public class KitManager : MonoBehaviour
{
    public static KitManager Instance { get; private set; }

    [SerializeField] private KitColors lessleyTeamKit;
    [SerializeField] private KitColors ronaldTeamKit;
    [Tooltip("Used on a normal day that has no opponent kit set (and when testing the scene on its own).")]
    [SerializeField] private KitColors fallbackOpponentKit;
    [SerializeField] private Color skinColor = new Color(0.95f, 0.8f, 0.65f);

    public Color SkinColor => skinColor;

    private void Awake()
    {
        Instance = this;
    }

    public KitColors GetKit(KitTeam team)
    {
        DayDefinition today = GetToday();

        if (team == KitTeam.LessleysTeam)
        {
            return today != null && today.lessleyKitOverride != null ? today.lessleyKitOverride : lessleyTeamKit;
        }
        
        if (team == KitTeam.RonaldsTeam)
        {
            return today != null && today.ronaldKitOverride != null ? today.ronaldKitOverride : ronaldTeamKit;
        }

        bool isRivalDay = today != null && today.dayType == DayType.RivalMatch;

        if (isRivalDay)
        {
            return today.ronaldKitOverride != null ? today.ronaldKitOverride : ronaldTeamKit;
        }

        return today != null && today.opponentKit != null ? today.opponentKit : fallbackOpponentKit;
    }

    private static DayDefinition GetToday()
    {
        CampaignManager campaign = CampaignManager.Instance;
        if (campaign == null || campaign.IsSeasonFinished)
        {
            return null;
        }

        return campaign.CurrentDay;
    }
}