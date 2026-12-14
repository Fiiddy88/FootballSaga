using UnityEngine;

// A place in the scene where one of Lessley's attempts happens.
// The object's NAME is what the season data refers to (e.g. "Pass_LeftEdge").
public class AttemptSpot : MonoBehaviour
{
    [Tooltip("Where Lessley shoots from.")]
    [SerializeField] private Transform lessleySpot;
    [Tooltip("Where the passer / crosser stands. Not needed for free kicks or solo.")]
    [SerializeField] private Transform passerSpot;
    [Tooltip("Where the wall stands. Only used for free kicks (optional, otherwise 9.15 m in front of the ball).")]
    [SerializeField] private Transform wallSpot;
    [Tooltip("Where Lessley starts his dribble. Only used for solo attempts.")]
    [SerializeField] private Transform dribbleStartSpot;

    public string SpotName => gameObject.name;
    public Transform LessleySpot => lessleySpot;
    public Transform PasserSpot => passerSpot;
    public Transform WallSpot => wallSpot;
    public Transform DribbleStartSpot => dribbleStartSpot;

    // Coloured shapes in the Scene view: cyan = Lessley, yellow = passer, red = wall, green = dribble start
    private void OnDrawGizmos()
    {
        if (lessleySpot != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(lessleySpot.position + Vector3.up * 0.5f, 0.5f);
        }

        if (passerSpot != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawSphere(passerSpot.position + Vector3.up * 0.5f, 0.5f);

            if (lessleySpot != null)
            {
                Gizmos.DrawLine(passerSpot.position + Vector3.up * 0.5f, lessleySpot.position + Vector3.up * 0.5f);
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

            if (lessleySpot != null)
            {
                Gizmos.DrawLine(dribbleStartSpot.position + Vector3.up * 0.5f, lessleySpot.position + Vector3.up * 0.5f);
            }
        }
    }
}