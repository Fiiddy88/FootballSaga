using UnityEngine;

// The goalkeeper: slides along his goal line, dives (leans) towards the ball and jumps for high balls.
// Low balls: he drops to the ground and stretches out almost flat, so he can reach the bottom corners.
// Lessley's shots: he is "beaten" (just misses) unless the player has touched the ball.
// Once the player has touched it, he goes all out to save it (faster, reads the ball further ahead).
// Ronald's shots: he always tries to save.
public class GoalKeeperController : MonoBehaviour
{
    [SerializeField] private BallController ball;

    [SerializeField] private Transform leftDiveTarget;
    [SerializeField] private Transform rightDiveTarget;

    [Header("Movement")]
    [SerializeField] private float diveSpeed = 5f;
    [SerializeField] private float reactionDelay = 0.2f;
    [Tooltip("How far ahead (seconds) the keeper reads where the ball is going when he tries to save it.")]
    [SerializeField] private float anticipationTime = 0.3f;

    [Header("Saving Lessley's shots (after the player touched the ball)")]
    [Tooltip("How much faster he dives once the player has touched Lessley's shot.")]
    [SerializeField] private float saveSpeedMultiplier = 1.6f;
    [Tooltip("How far ahead (seconds) he reads the ball on those saves.")]
    [SerializeField] private float saveAnticipationTime = 0.45f;

    [Header("Beaten (Lessley scores)")]
    [Tooltip("How far (metres) the keeper ends up from the ball when he's beaten. Smaller = closer near-miss.")]
    [SerializeField] private float beatenMissDistance = 0.9f;

    [Header("Dive look")]
    [Tooltip("How far (degrees) he leans at full stretch for normal/high balls.")]
    [SerializeField] private float maxDiveLean = 60f;
    [Tooltip("How far (metres) from the middle he has to be to lean all the way.")]
    [SerializeField] private float fullLeanDistance = 2.5f;
    [Tooltip("How fast he leans over (degrees per second).")]
    [SerializeField] private float leanSpeed = 300f;

    [Header("Low dive (bottom corners)")]
    [Tooltip("Balls lower than this (metres above the ground) make him dive low.")]
    [SerializeField] private float lowBallHeight = 0.7f;
    [Tooltip("How far (degrees) he leans on a low dive. 90 = lying flat.")]
    [SerializeField] private float lowDiveLean = 85f;

    [Header("Jump")]
    [Tooltip("How high (metres) he can jump.")]
    [SerializeField] private float maxJumpHeight = 1f;
    [SerializeField] private float jumpSpeed = 5f;
    [Tooltip("Balls above this height (metres above his starting point) make him jump.")]
    [SerializeField] private float jumpStartHeight = 0.8f;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Collider keeperCollider;

    private float groundHeight;
    private float bodyHalfLength;
    private float bodyRadius;

    private Vector3 beatenDivePosition;
    private float beatenDiveHeight;
    private float reactionTimer;
    private float currentDiveSpeed;
    private float currentLean;
    private bool isDivingLow;
    private bool isActive;
    private bool alwaysTrackBall;

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        keeperCollider = GetComponent<Collider>();

        // Measure his body so the low dive lands him on the ground, not under it
        if (keeperCollider != null)
        {
            Bounds bodyBounds = keeperCollider.bounds;
            groundHeight = bodyBounds.min.y;
            bodyHalfLength = bodyBounds.extents.y;
            bodyRadius = Mathf.Min(bodyBounds.extents.x, bodyBounds.extents.z);
        }
        else
        {
            groundHeight = startPosition.y - 1f;
            bodyHalfLength = 1f;
            bodyRadius = 0.4f;
        }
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

        // Lessley's shot that the player has touched: go all out to save it
        bool isSavingLessleysShot = !alwaysTrackBall && ball.PlayerHasInterfered;
        bool shouldTrackBall = alwaysTrackBall || isSavingLessleysShot;

        if (keeperCollider != null && shouldTrackBall)
        {
            keeperCollider.enabled = true;
        }

        float speedThisFrame = isSavingLessleysShot ? currentDiveSpeed * saveSpeedMultiplier : currentDiveSpeed;

        Vector3 horizontalTarget;
        float targetBallHeight;

        if (shouldTrackBall)
        {
            // Move to where the ball is about to be, not where it is now
            float lookAhead = isSavingLessleysShot ? saveAnticipationTime : anticipationTime;
            Vector3 anticipatedBallPosition = ball.Position + ball.Velocity * lookAhead;
            horizontalTarget = GetClosestPointOnReach(anticipatedBallPosition);
            targetBallHeight = anticipatedBallPosition.y;
        }
        else
        {
            horizontalTarget = beatenDivePosition;
            targetBallHeight = beatenDiveHeight;
        }

        isDivingLow = IsLowBall(targetBallHeight);

        MoveTowardsTarget(horizontalTarget, targetBallHeight, speedThisFrame);
        UpdateDiveLean();
    }

    private bool IsLowBall(float ballHeight)
    {
        return ballHeight - groundHeight < lowBallHeight;
    }

    // Slides along the goal line, jumps for high balls and drops to the ground for low balls
    private void MoveTowardsTarget(Vector3 horizontalTarget, float targetBallHeight, float speed)
    {
        Vector3 currentPosition = transform.position;

        Vector3 flatCurrent = new Vector3(currentPosition.x, startPosition.y, currentPosition.z);
        Vector3 flatTarget = new Vector3(horizontalTarget.x, startPosition.y, horizontalTarget.z);
        Vector3 newFlatPosition = Vector3.MoveTowards(flatCurrent, flatTarget, speed * Time.fixedDeltaTime);

        float targetHeight;

        if (isDivingLow)
        {
            // The more he has leaned over, the closer to the ground his body goes
            float leanAmount = Mathf.Abs(Mathf.Sin(currentLean * Mathf.Deg2Rad));
            float lyingFlatHeight = groundHeight + bodyRadius;
            targetHeight = Mathf.Lerp(startPosition.y, lyingFlatHeight, leanAmount);
        }
        else
        {
            float heightAboveStart = targetBallHeight - (startPosition.y + jumpStartHeight);
            targetHeight = startPosition.y + Mathf.Clamp(heightAboveStart, 0f, maxJumpHeight);
        }

        float newHeight = Mathf.MoveTowards(currentPosition.y, targetHeight, jumpSpeed * Time.fixedDeltaTime);

        transform.position = new Vector3(newFlatPosition.x, newHeight, newFlatPosition.z);
    }

    // Leans towards the side he's diving to: the further out, the more he stretches
    private void UpdateDiveLean()
    {
        Vector3 reachDirection = GetReachDirection();
        float distanceFromMiddle = Vector3.Dot(transform.position - startPosition, reachDirection);
        float leanLimit = isDivingLow ? lowDiveLean : maxDiveLean;
        float targetLean = Mathf.Clamp(distanceFromMiddle / fullLeanDistance, -1f, 1f) * leanLimit;

        currentLean = Mathf.MoveTowards(currentLean, targetLean, leanSpeed * Time.fixedDeltaTime);
        ApplyLean(reachDirection);
    }

    private void ApplyLean(Vector3 reachDirection)
    {
        float leanRadians = currentLean * Mathf.Deg2Rad;
        Vector3 leanedUp = Vector3.up * Mathf.Cos(leanRadians) + reachDirection * Mathf.Sin(leanRadians);
        transform.rotation = Quaternion.FromToRotation(Vector3.up, leanedUp) * startRotation;
    }

    public void ResetPosition()
    {
        transform.position = startPosition;
        transform.rotation = startRotation;
        currentLean = 0f;
        isDivingLow = false;
        isActive = false;

        if (keeperCollider != null)
        {
            keeperCollider.enabled = true;
        }
    }

    // Lessley's shots: the keeper gets beaten (just misses) unless the player has touched the ball
    public void StartShot(Vector3 shotTargetPoint)
    {
        // Lying flat his body reaches further sideways, so a low near-miss needs more room
        float missDistance = beatenMissDistance;
        if (IsLowBall(shotTargetPoint.y))
        {
            missDistance += bodyHalfLength;
        }

        beatenDivePosition = GetBeatenDivePosition(shotTargetPoint, missDistance);
        beatenDiveHeight = shotTargetPoint.y;
        reactionTimer = reactionDelay;
        currentDiveSpeed = diveSpeed;
        alwaysTrackBall = false;
        isActive = true;

        // While "beaten" he can't accidentally save it with his stretched-out dive
        if (keeperCollider != null)
        {
            keeperCollider.enabled = false;
        }
    }

    // Ronald's shots: the keeper always tries to save, but can be slower and react later
    public void StartTrackingShot(float diveSpeedMultiplier, float extraReactionDelay)
    {
        reactionTimer = reactionDelay + extraReactionDelay;
        currentDiveSpeed = diveSpeed * diveSpeedMultiplier;
        alwaysTrackBall = true;
        isActive = true;

        if (keeperCollider != null)
        {
            keeperCollider.enabled = true;
        }
    }

    // Dives towards the shot but stops just short (or goes the wrong way if the shot is right at him)
    private Vector3 GetBeatenDivePosition(Vector3 shotTargetPoint, float missDistance)
    {
        Vector3 targetOnReach = GetClosestPointOnReach(shotTargetPoint);
        Vector3 reachDirection = GetReachDirection();

        float keeperOffsetFromShot = Vector3.Dot(startPosition - targetOnReach, reachDirection);

        if (Mathf.Abs(keeperOffsetFromShot) < missDistance)
        {
            Transform wrongSide = Random.value < 0.5f ? leftDiveTarget : rightDiveTarget;
            return GetClosestPointOnReach(wrongSide.position);
        }

        float sideKeeperIsOn = Mathf.Sign(keeperOffsetFromShot);
        Vector3 justShort = targetOnReach + reachDirection * (sideKeeperIsOn * missDistance);
        return GetClosestPointOnReach(justShort);
    }

    private Vector3 GetReachDirection()
    {
        Vector3 reachDirection = rightDiveTarget.position - leftDiveTarget.position;
        reachDirection.y = 0f;
        return reachDirection.normalized;
    }

    private Vector3 GetClosestPointOnReach(Vector3 ballPosition)
    {
        Vector3 reachStart = leftDiveTarget.position;
        Vector3 reachEnd = rightDiveTarget.position;
        reachStart.y = startPosition.y;
        reachEnd.y = startPosition.y;

        Vector3 reachLine = reachEnd - reachStart;
        float positionAlongReach = Vector3.Dot(ballPosition - reachStart, reachLine) / reachLine.sqrMagnitude;
        positionAlongReach = Mathf.Clamp01(positionAlongReach);

        return reachStart + reachLine * positionAlongReach;
    }
}