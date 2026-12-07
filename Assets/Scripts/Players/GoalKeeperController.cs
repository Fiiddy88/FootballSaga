using UnityEngine;

public class GoalKeeperController : MonoBehaviour
{
    [SerializeField] private BallController ball;

    [SerializeField] private Transform leftDiveTarget;
    [SerializeField] private Transform rightDiveTarget;

    [SerializeField] private float diveSpeed = 5f;
    [SerializeField] private float reactionDelay = 0.2f;

    private Vector3 startPosition;
    private float reactionTimer;
    private bool isTracking;

    private void Awake()
    {
        startPosition = transform.position;
    }

    private void FixedUpdate()
    {
        if (!isTracking)
        {
            return;
        }

        if (reactionTimer > 0f)
        {
            reactionTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector3 targetPosition = GetClosestPointOnReach(ball.Position);

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            diveSpeed * Time.fixedDeltaTime);

    }

    public void ResetPosition()
    {
        transform.position = startPosition;
        isTracking = false;
    }

    public void StartTrackingBall()
    {
        reactionTimer = reactionDelay;
        isTracking = true;
    }

    private Vector3 GetClosestPointOnReach(Vector3 ballposition)
    {
        Vector3 reachStart = leftDiveTarget.position;
        Vector3 reachEnd = rightDiveTarget.position;
        reachStart.y = startPosition.y;
        reachEnd.y = startPosition.y;

        Vector3 reachLine = reachEnd - reachStart;
        float positionAlongReach = Vector3.Dot(ballposition - reachStart, reachLine) / reachLine.sqrMagnitude;
        positionAlongReach = Mathf.Clamp01(positionAlongReach);

        return reachStart + reachLine * positionAlongReach;
    }
}