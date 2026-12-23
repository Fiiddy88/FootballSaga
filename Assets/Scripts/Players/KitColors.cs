using UnityEngine;

// One team's kit: shirt, shorts and boots, plus the keeper's colours.
[CreateAssetMenu(menuName = "FootballSaga/Kit Colors", fileName = "Kit")]
public class KitColors : ScriptableObject
{
    public string displayName;

    [Header("Outfield players")]
    public Color shirtColor = Color.white;
    public Color shortsColor = Color.white;
    public Color bootsColor = Color.black;
    [Header("Shirt stripes (0 = plain shirt)")]
    public Color stripeColor = Color.white;
    [Tooltip("How many stripes across the shirt. 0 = no stripes. Try 4-10 and adjust.")]
    public float stripeDensity = 0f;

    [Header("Goalkeeper")]
    public Color keeperShirtColor = Color.green;
    public Color keeperShortsColor = Color.black;
}