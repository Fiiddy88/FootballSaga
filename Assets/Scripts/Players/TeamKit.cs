using UnityEngine;

public enum KitTeam
{
    LessleysTeam,
    OtherTeam,
    RonaldsTeam
}

// Colours a player's model in his team's kit when the match starts.
// Other Team = the defending side: today's opponents, or Ronald's team on rival days.
public class TeamKit : MonoBehaviour
{
    [SerializeField] private KitTeam team;
    [SerializeField] private bool isGoalkeeper;
    [Tooltip("This player's hair colour (any part with 'Hair' in its name).")]
    [SerializeField] private Color hairColor = new Color(0.2f, 0.13f, 0.08f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int StripeColorId = Shader.PropertyToID("_StripeColor");
    private static readonly int StripeDensityId = Shader.PropertyToID("_StripeDensity");

    private void Start()
    {
        ApplyKit();
    }

    public void ApplyKit()
    {
        if (KitManager.Instance == null)
        {
            return;
        }

        KitColors kit = KitManager.Instance.GetKit(team);
        if (kit == null)
        {
            return;
        }

        Color shirtColor = isGoalkeeper ? kit.keeperShirtColor : kit.shirtColor;
        Color shortsColor = isGoalkeeper ? kit.keeperShortsColor : kit.shortsColor;
        Color skinColor = KitManager.Instance.SkinColor;

        foreach (Renderer bodyPart in GetComponentsInChildren<Renderer>(true))
        {
            Color partColor = bodyPart.name.Contains("Hair")
                ? hairColor
                : GetColorForPart(bodyPart.name, shirtColor, shortsColor, kit.bootsColor, skinColor);

            MaterialPropertyBlock colorBlock = new MaterialPropertyBlock();
            bodyPart.GetPropertyBlock(colorBlock);
            colorBlock.SetColor(BaseColorId, partColor);
            colorBlock.SetColor(ColorId, partColor);
            // Stripes only on the shirt (torso), never on the keeper
            bool isShirt = bodyPart.name.Contains("Torso");
            bool showStripes = isShirt && !isGoalkeeper;
            colorBlock.SetColor(StripeColorId, kit.stripeColor);
            colorBlock.SetFloat(StripeDensityId, showStripes ? kit.stripeDensity : 0f);
            bodyPart.SetPropertyBlock(colorBlock);
        }
    }

    // The model's parts are named e.g. CH_Default_Torso_Mesh, CH_Default_Boots_L_Mesh
    private static Color GetColorForPart(string partName, Color shirt, Color shorts, Color boots, Color skin)
    {
        if (partName.Contains("Boots"))
        {
            return boots;
        }

        if (partName.Contains("Hips") || partName.Contains("Leg"))
        {
            return shorts;
        }

        if (partName.Contains("Hand") || partName.Contains("Head"))
        {
            return skin;
        }

        // Torso, shoulders and arms
        return shirt;
    }
}