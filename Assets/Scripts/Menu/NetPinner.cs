using UnityEngine;

// Pins the edges of a cloth net to the goal frame, so only the middle can move
[RequireComponent(typeof(Cloth))]
public class NetPinner : MonoBehaviour
{
    [SerializeField] private bool pinTopEdge = true;
    [SerializeField] private bool pinSideEdges = true;
    [SerializeField] private bool pinBottomEdge = false;

    [Tooltip("How far (metres) the loose parts of the net may move from where they started.")]
    [SerializeField] private float looseMaxDistance = 0.6f;

    [Tooltip("How close (metres) a vertex must be to an edge to count as part of it.")]
    [SerializeField] private float edgeTolerance = 0.05f;

    private void Awake()
    {
        Cloth cloth = GetComponent<Cloth>();
        Mesh netMesh = GetComponent<SkinnedMeshRenderer>().sharedMesh;
        Vector3[] meshVertices = netMesh.vertices;

        // Find the net's edges in world space
        float highestPoint = float.MinValue;
        float lowestPoint = float.MaxValue;
        float leftMostLocalX = float.MaxValue;
        float rightMostLocalX = float.MinValue;

        foreach (Vector3 localVertex in meshVertices)
        {
            float worldHeight = transform.TransformPoint(localVertex).y;
            highestPoint = Mathf.Max(highestPoint, worldHeight);
            lowestPoint = Mathf.Min(lowestPoint, worldHeight);
            leftMostLocalX = Mathf.Min(leftMostLocalX, localVertex.x);
            rightMostLocalX = Mathf.Max(rightMostLocalX, localVertex.x);
        }

        // Pinned vertices may not move at all, the rest may move a little
        ClothSkinningCoefficient[] coefficients = cloth.coefficients;

        for (int vertexIndex = 0; vertexIndex < coefficients.Length; vertexIndex++)
        {
            Vector3 localVertex = meshVertices[vertexIndex];
            float worldHeight = transform.TransformPoint(localVertex).y;

            bool isTopEdge = pinTopEdge && worldHeight >= highestPoint - edgeTolerance;
            bool isBottomEdge = pinBottomEdge && worldHeight <= lowestPoint + edgeTolerance;
            bool isSideEdge = pinSideEdges &&
                (Mathf.Abs(localVertex.x - leftMostLocalX) < edgeTolerance ||
                 Mathf.Abs(localVertex.x - rightMostLocalX) < edgeTolerance);

            bool isPinned = isTopEdge || isBottomEdge || isSideEdge;
            coefficients[vertexIndex].maxDistance = isPinned ? 0f : looseMaxDistance;
        }

        cloth.coefficients = coefficients;
    }
}