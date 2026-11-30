using UnityEngine;

[CreateAssetMenu(fileName = "NewShotType", menuName = "FootballSaga/Shot Type")]
public class ShotType : ScriptableObject
{
    public string displayName = "Shot";
    public float shotSpeed = 25F;
    public float sideSpin = 10f;
}