using UnityEngine;

// A place in the scene where one of Lessley's attempts happens.
// The object's NAME is what the season data refers to (e.g. "Pass_LeftEdge").
public class AttemptSpot : MonoBehaviour
{
    [SerializeField] private Transform lessleySpot;
    [Tooltip("Where the passer / crosser stands. Not needed for free kicks or solo.")]
    [SerializeField] private Transform passerSpot;
    [Tooltip("Where the wall stands. Only used for free kicks.")]
    [SerializeField] private Transform wallSpot;

    public string SpotName => gameObject.name;
    public Transform LessleySpot => lessleySpot;
    public Transform PasserSpot => passerSpot;
    public Transform WallSpot => wallSpot;

    // Coloured spheres in the Scene view: cyan = Lessley, yellow = passer, red = wall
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
    }
}