using UnityEngine;

// Builds a classic goal net (roof, sloping back and two sides) out of cloth panels when the game starts.
// Local space of this object: X = backwards from the goal line, Y = up, Z = across the goal.
public class GoalNetBuilder : MonoBehaviour
{
    [Header("Goal size (metres)")]
    [SerializeField] private float goalWidth = 7.32f;
    [SerializeField] private float goalHeight = 2.44f;

    [Header("Net shape (metres behind the goal line)")]
    [Tooltip("How far the flat roof goes back from the crossbar.")]
    [SerializeField] private float roofDepth = 0.8f;
    [Tooltip("How far back the net meets the ground.")]
    [SerializeField] private float groundDepth = 2f;

    [Header("Look")]
    [SerializeField] private Material netMaterial;
    [Tooltip("Size of one net square in metres. Set the material's Tiling to 1, 1.")]
    [SerializeField] private float netSquareSize = 0.15f;
    [Tooltip("Cloth points per metre. Higher = smoother movement, but heavier to simulate.")]
    [SerializeField] private float pointsPerMetre = 3f;

    [Header("Cloth")]
    [Tooltip("How far (metres) the middle of each panel may billow.")]
    [SerializeField] private float looseMaxDistance = 0.5f;
    [SerializeField] private float clothDamping = 0.1f;
    [Tooltip("Optional: the ball's collider, so the net bulges when the ball hits it.")]
    [SerializeField] private SphereCollider ballCollider;

    private void Awake()
    {
        BuildNet();
    }

    private void BuildNet()
    {
        float halfWidth = goalWidth / 2f;

        // The corners of the net, in this object's local space
        Vector3 postBottomLeft = new Vector3(0f, 0f, -halfWidth);
        Vector3 postBottomRight = new Vector3(0f, 0f, halfWidth);
        Vector3 crossbarLeft = new Vector3(0f, goalHeight, -halfWidth);
        Vector3 crossbarRight = new Vector3(0f, goalHeight, halfWidth);
        Vector3 roofBackLeft = new Vector3(roofDepth, goalHeight, -halfWidth);
        Vector3 roofBackRight = new Vector3(roofDepth, goalHeight, halfWidth);
        Vector3 groundBackLeft = new Vector3(groundDepth, 0f, -halfWidth);
        Vector3 groundBackRight = new Vector3(groundDepth, 0f, halfWidth);

        CreatePanel("NetRoof", crossbarLeft, crossbarRight, roofBackRight, roofBackLeft);
        CreatePanel("NetBack", roofBackLeft, roofBackRight, groundBackRight, groundBackLeft);
        CreatePanel("NetSideLeft", postBottomLeft, crossbarLeft, roofBackLeft, groundBackLeft);
        CreatePanel("NetSideRight", postBottomRight, crossbarRight, roofBackRight, groundBackRight);
    }

    // Builds one four-cornered cloth panel. Corners go around the panel: A -> B -> C -> D.
    private void CreatePanel(string panelName, Vector3 cornerA, Vector3 cornerB, Vector3 cornerC, Vector3 cornerD)
    {
        float lengthAcross = Mathf.Max(Vector3.Distance(cornerA, cornerB), Vector3.Distance(cornerD, cornerC));
        float lengthDown = Mathf.Max(Vector3.Distance(cornerA, cornerD), Vector3.Distance(cornerB, cornerC));

        int columns = Mathf.Max(2, Mathf.CeilToInt(lengthAcross * pointsPerMetre));
        int rows = Mathf.Max(2, Mathf.CeilToInt(lengthDown * pointsPerMetre));

        Mesh panelMesh = BuildGridMesh(cornerA, cornerB, cornerC, cornerD, columns, rows, lengthAcross, lengthDown);

        GameObject panelObject = new GameObject(panelName);
        panelObject.transform.SetParent(transform, false);

        SkinnedMeshRenderer panelRenderer = panelObject.AddComponent<SkinnedMeshRenderer>();
        panelRenderer.sharedMesh = panelMesh;
        panelRenderer.sharedMaterial = netMaterial;

        Cloth cloth = panelObject.AddComponent<Cloth>();
        cloth.damping = clothDamping;
        cloth.enableContinuousCollision = true;

        if (ballCollider != null)
        {
            cloth.sphereColliders = new[] { new ClothSphereColliderPair(ballCollider) };
        }

        PinPanelEdges(cloth, columns, rows);
    }

    private Mesh BuildGridMesh(
        Vector3 cornerA, Vector3 cornerB, Vector3 cornerC, Vector3 cornerD,
        int columns, int rows, float lengthAcross, float lengthDown)
    {
        int pointsAcross = columns + 1;
        int pointsDown = rows + 1;

        Vector3[] vertices = new Vector3[pointsAcross * pointsDown];
        Vector2[] uvs = new Vector2[vertices.Length];
        int[] triangles = new int[columns * rows * 6];

        for (int row = 0; row < pointsDown; row++)
        {
            float downFraction = (float)row / rows;

            for (int column = 0; column < pointsAcross; column++)
            {
                float acrossFraction = (float)column / columns;
                int vertexIndex = row * pointsAcross + column;

                // Blend between the four corners to get this point on the panel
                Vector3 topEdgePoint = Vector3.Lerp(cornerA, cornerB, acrossFraction);
                Vector3 bottomEdgePoint = Vector3.Lerp(cornerD, cornerC, acrossFraction);
                vertices[vertexIndex] = Vector3.Lerp(topEdgePoint, bottomEdgePoint, downFraction);

                // UVs in metres divided by square size, so every net square is the same size
                uvs[vertexIndex] = new Vector2(
                    acrossFraction * lengthAcross / netSquareSize,
                    downFraction * lengthDown / netSquareSize);
            }
        }

        int triangleIndex = 0;
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < columns; column++)
            {
                int topLeft = row * pointsAcross + column;
                int topRight = topLeft + 1;
                int bottomLeft = topLeft + pointsAcross;
                int bottomRight = bottomLeft + 1;

                triangles[triangleIndex++] = topLeft;
                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = topRight;

                triangles[triangleIndex++] = topRight;
                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = bottomRight;
            }
        }

        Mesh mesh = new Mesh { name = "GoalNetPanel" };
        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    // The edges of each panel are tied to the frame, the ground or the next panel. Only the middle moves.
    private void PinPanelEdges(Cloth cloth, int columns, int rows)
    {
        int pointsAcross = columns + 1;
        ClothSkinningCoefficient[] coefficients = cloth.coefficients;

        for (int vertexIndex = 0; vertexIndex < coefficients.Length; vertexIndex++)
        {
            int column = vertexIndex % pointsAcross;
            int row = vertexIndex / pointsAcross;

            bool isOnEdge = column == 0 || column == columns || row == 0 || row == rows;
            coefficients[vertexIndex].maxDistance = isOnEdge ? 0f : looseMaxDistance;
        }

        cloth.coefficients = coefficients;
    }

    // Draws the net's outline in the Scene view, so it can be placed before pressing Play
    private void OnDrawGizmos()
    {
        float halfWidth = goalWidth / 2f;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.white;

        for (int side = -1; side <= 1; side += 2)
        {
            float acrossPosition = halfWidth * side;
            Vector3 postBottom = new Vector3(0f, 0f, acrossPosition);
            Vector3 crossbar = new Vector3(0f, goalHeight, acrossPosition);
            Vector3 roofBack = new Vector3(roofDepth, goalHeight, acrossPosition);
            Vector3 groundBack = new Vector3(groundDepth, 0f, acrossPosition);

            Gizmos.DrawLine(postBottom, crossbar);
            Gizmos.DrawLine(crossbar, roofBack);
            Gizmos.DrawLine(roofBack, groundBack);
            Gizmos.DrawLine(groundBack, postBottom);
        }

        Gizmos.DrawLine(new Vector3(roofDepth, goalHeight, -halfWidth), new Vector3(roofDepth, goalHeight, halfWidth));
        Gizmos.DrawLine(new Vector3(groundDepth, 0f, -halfWidth), new Vector3(groundDepth, 0f, halfWidth));
    }
}