using Unity.Mathematics;
using UnityEngine;
using Random = UnityEngine.Random;

public class GoalKeeperController : MonoBehaviour
{
    [SerializeField] private BallController ball;

    [SerializeField] private Transform leftDiveTarget;
    [SerializeField] private Transform rightDiveTarget;

    [SerializeField] private float diveSpeed = 5f;
    [SerializeField] private float reactionDelay = 0.2f;

    [SerializeField] private float beatenMissDistance = 1.2f;

    private Vector3 startPosition;
    private Vector3 beatenDivePosition;
    private float reactionTimer;
    private bool isActive;

    private void Awake()
    {
        startPosition = transform.position;
    }

    private void FixedUpdate()
    {
        if (!isActive)
        {
            return;
        }

        if (reactionTimer > 0f)
        {
            reactionTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector3 targetPosition = ball.PlayerHasInterfered
            ? GetClosestPointOnReach(ball.Position)
            : beatenDivePosition;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPosition,
            diveSpeed * Time.fixedDeltaTime);

    }

    public void ResetPosition()
    {
        transform.position = startPosition;
        isActive = false;
    }

    public void StartShot(Vector3 shotTargetPoint)
    {
        beatenDivePosition = GetBeatenDivePosition(shotTargetPoint);
        reactionTimer = reactionDelay;
        isActive = true;
    }

    private Vector3 GetBeatenDivePosition(Vector3 shotTargetPoint)
    {
        Vector3 targetOnReach = GetClosestPointOnReach(shotTargetPoint);
        Vector3 reachDirection = GetReachDirection();

        float keeperOffsetFromShot = Vector3.Dot(startPosition - targetOnReach, reachDirection);

        if (Mathf.Abs(keeperOffsetFromShot) < beatenMissDistance)
        {
            Transform wrongSide = Random.value < 0.5f ? leftDiveTarget : rightDiveTarget;
            return GetClosestPointOnReach(wrongSide.position);
        }

        float sideKeeperIsOn = Mathf.Sign(keeperOffsetFromShot);
        Vector3 justShort = targetOnReach + reachDirection *(sideKeeperIsOn * beatenMissDistance);
        return GetClosestPointOnReach(justShort);
    }

    private Vector3 GetReachDirection()
    {
        Vector3 reachDirection = rightDiveTarget.position - leftDiveTarget.position;
        reachDirection.y = 0f;
        return reachDirection.normalized;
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