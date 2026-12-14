using UnityEngine;

// A place where an encounter happens, e.g. a gas station
[CreateAssetMenu(fileName = "NewLocation", menuName = "FootballSaga/Go Out/Location")]
public class EncounterLocation : ScriptableObject
{
    public string displayName;
    public Sprite background;
}