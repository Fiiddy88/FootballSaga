using UnityEngine;

// Random encounter
[CreateAssetMenu(fileName = "NewPerson", menuName = "FootballSaga/Go Out/Person")]
public class EncounterPerson : ScriptableObject
{
    public string displayName;
    public Sprite portrait;
}