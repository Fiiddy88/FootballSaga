using UnityEngine;
using UnityEngine.Serialization;

// A place in the scene where one attempt happens (Lessley's or Ronald's).
// The object's NAME is what the season data refers to (e.g. "Pass_Left").
public class AttemptSpot : MonoBehaviour
{
    [Tooltip("Where the shooter (Lessley or Ronald) shoots from.")]
    [FormerlySerializedAs("lessleySpot")]
    [SerializeField] private Transform shooterSpot;
    [Tooltip("Where the passer / crosser stands. Not needed for free kicks or solo.")]
    [SerializeField] private Transform passerSpot;
    [Tooltip("Where the wall stands. Only used for free kicks (optional, otherwise 9.15 m in front of the ball).")]
    [SerializeField] private Transform wallSpot;
    [Tooltip("Where the shooter starts his dribble. Only used for solo attempts.")]
    [SerializeField] private Transform dribbleStartSpot;

    public string SpotName => gameObject.name;
    public Transform ShooterSpot => shooterSpot;
    public Transform PasserSpot => passerSpot;
    public Transform WallSpot => wallSpot;
    public Transform DribbleStartSpot => dribbleStartSpot;

    // Coloured shapes in the Scene view: cyan = shooter, yellow = passer, red = wall, green = dribble start
    private void OnDrawGizmos()
    {
        if (shooterSpot != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(shooterSpot.position + Vector3.up * 0.5f, 0.5f);
        }

        if (passerSpot != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(passerSpot.position + Vector3.up * 0.5f, 0.5f);

            if (shooterSpot != null)
            {
                Gizmos.DrawLine(passerSpot.position + Vector3.up * 0.5f, shooterSpot.position + Vector3.up * 0.5f);
            }
        }

        if (wallSpot != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawCube(wallSpot.position + Vector3.up * 0.9f, new Vector3(0.5f, 1.8f, 2f));
        }

        if (dribbleStartSpot != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(dribbleStartSpot.position + Vector3.up * 0.5f, 0.5f);

            if (shooterSpot != null)
            {
                Gizmos.DrawLine(dribbleStartSpot.position + Vector3.up * 0.5f, shooterSpot.position + Vector3.up * 0.5f);
            }
        }
    }
}