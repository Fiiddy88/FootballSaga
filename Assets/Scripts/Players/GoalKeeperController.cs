using UnityEngine;

// The goalkeeper, moving like a real one:
// 1. Reading: after a short reaction he shuffles towards where the ball will cross his line.
// 2. Diving: when the ball is about to arrive he commits and jumps towards that spot in an arc
//    (up for high balls, down for low balls), slightly forwards off his line.
// 3. Landing: after the dive he falls to the ground and lands on his side.
//
// Lessley's shots: he is "beaten" (dives just short) unless the player has touched the ball.
// Once the player has touched it, he goes all out to save it.
// Ronald's shots: he always tries to save.
//
// With a model: the invisible collider does the leaning (the saving), the visible model
// stays upright, follows the dive path and plays the dive animation.
public class GoalKeeperController : MonoBehaviour
{
    private enum KeeperPhase
    {
        Waiting,
        Reading,
        Diving,
        Landing
    }

    [SerializeField] private BallController ball;

    [SerializeField] private Transform leftDiveTarget;
    [SerializeField] private Transform rightDiveTarget;

    [Header("Reading the shot")]
    [SerializeField] private float reactionDelay = 0.2f;
    [Tooltip("While the ball is far away he takes small steps towards where it's heading (metres per second).")]
    [SerializeField] private float shuffleSpeed = 1.5f;
    [Tooltip("He commits to his dive when the ball is this many seconds from his line. Lower = later but more accurate.")]
    [SerializeField] private float diveCommitTime = 0.45f;

    [Header("Dive")]
    [Tooltip("Fastest he can travel sideways in a dive (metres per second).")]
    [SerializeField] private float diveSpeed = 7f;
    [Tooltip("The shortest a dive can take (seconds).")]
    [SerializeField] private float minDiveDuration = 0.25f;
    [Tooltip("He dives slightly forwards, off his line (metres).")]
    [SerializeField] private float diveForwardDistance = 0.3f;
    [Tooltip("If the ball comes closer to him than this (metres sideways), he doesn't dive: he just catches or jumps.")]
    [SerializeField] private float noDiveDistance = 0.5f;
    [Tooltip("How far (degrees) he leans in a dive for normal/high balls.")]
    [SerializeField] private float maxDiveLean = 70f;
    [Tooltip("How far (degrees) he leans in a dive for low balls. 90 = flat.")]
    [SerializeField] private float lowDiveLean = 85f;
    [Tooltip("How far (metres) sideways he has to dive to lean all the way.")]
    [SerializeField] private float fullLeanDistance = 2.5f;

    [Header("Jump and fall")]
    [Tooltip("How high (metres) he can jump.")]
    [SerializeField] private float maxJumpHeight = 1f;
    [Tooltip("Balls above this height (metres above his starting point) make him jump.")]
    [SerializeField] private float jumpStartHeight = 0.8f;
    [Tooltip("Balls lower than this (metres above the ground) make him dive low.")]
    [SerializeField] private float lowBallHeight = 0.7f;
    [Tooltip("How fast he falls back to the ground after a dive (metres per second, per second).")]
    [SerializeField] private float fallAcceleration = 25f;
    [Tooltip("How far (degrees) he's leaning when he lies on his side after a dive.")]
    [SerializeField] private float landedLean = 88f;
    [SerializeField] private float landingLeanSpeed = 200f;

    [Header("Saving Lessley's shots (after the player touched the ball)")]
    [Tooltip("How much faster he dives once the player has touched Lessley's shot.")]
    [SerializeField] private float saveSpeedMultiplier = 1.4f;

    [Header("Beaten (Lessley scores)")]
    [Tooltip("How far (metres) the keeper ends up from the ball when he's beaten. Smaller = closer near-miss.")]
    [SerializeField] private float beatenMissDistance = 0.9f;

    [Header("Model and animation (optional)")]
    [Tooltip("The visible model (a child). Stays upright and plays the animations.")]
    [SerializeField] private Transform keeperModel;
    [SerializeField] private Animator keeperAnimator;
    [Tooltip("Where the dive animation starts (0 = beginning, 1 = end). Raise it to skip a long wind-up.")]
    [SerializeField] private float diveAnimationStartTime = 0f;
    [Tooltip("Tick if he dives the opposite way from where he's going.")]
    [SerializeField] private bool swapDiveSides;
    [SerializeField] private float animationBlendTime = 0.1f;

    private const string IdleState = "Idle";
    private const string DiveLeftState = "DiveLeft";
    private const string DiveRightState = "DiveRight";

    // How the keeper predicts the ball's path (seconds per step, and how far ahead)
    private const float PredictionStep = 0.02f;
    private const float MaxPredictionTime = 3f;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Collider keeperCollider;

    private Quaternion modelStartRotation;
    private float modelHeightOffset;

    private float groundHeight;
    private float bodyHalfLength;
    private float bodyRadius;

    // Points from his goal line out towards the pitch
    private Vector3 pitchDirection;

    private KeeperPhase phase = KeeperPhase.Waiting;
    private float reactionTimer;
    private float speedMultiplier = 1f;
    private bool alwaysTrackBall;

    private Vector3 beatenDivePosition;
    private float beatenDiveHeight;

    // The current dive
    private Vector3 diveStartPosition;
    private Vector3 diveEndPosition;
    private float diveStartHeight;
    private float diveDuration;
    private float diveProgress;
    private float diveRise;
    private bool diveIsLow;
    private float diveLeanTarget;
    private float fallSpeed;
    private float currentLean;

    private float LyingHeight => groundHeight + bodyRadius;

    private void Awake()
    {
        startPosition = transform.position;
        startRotation = transform.rotation;
        keeperCollider = GetComponent<Collider>();

        // Measure his body so a low dive lands him on the ground, not under it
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

        if (keeperModel != null)
        {
            modelStartRotation = keeperModel.rotation;
            modelHeightOffset = keeperModel.position.y - startPosition.y;
        }
    }

    private void FixedUpdate()
    {
        if (phase == KeeperPhase.Waiting)
        {
            return;
        }

        // Lessley's shot that the player has touched: go all out to save it
        bool isSavingLessleysShot = !alwaysTrackBall && ball.PlayerHasInterfered;
        bool shouldTrackBall = alwaysTrackBall || isSavingLessleysShot;

        if (keeperCollider != null && shouldTrackBall)
        {
            keeperCollider.enabled = true;
        }

        switch (phase)
        {
            case KeeperPhase.Reading:
                UpdateReading(shouldTrackBall, isSavingLessleysShot);
                break;

            case KeeperPhase.Diving:
                UpdateDive();
                break;

            case KeeperPhase.Landing:
                UpdateLanding();
                break;
        }
    }

    // The model stands upright and follows the dive path and jump (but not the collider's lean or drop)
    private void LateUpdate()
    {
        if (keeperModel == null)
        {
            return;
        }

        float jumpHeight = Mathf.Max(0f, transform.position.y - startPosition.y);
        keeperModel.rotation = modelStartRotation;
        keeperModel.position = new Vector3(
            transform.position.x,
            startPosition.y + modelHeightOffset + jumpHeight,
            transform.position.z);
    }

    // ---------------- Phases ----------------

    // Watches the ball, shuffles towards it, and commits to a dive when it's about to arrive
    private void UpdateReading(bool shouldTrackBall, bool isSavingLessleysShot)
    {
        if (reactionTimer > 0f)
        {
            reactionTimer -= Time.fixedDeltaTime;
            return;
        }

        bool ballIsComing = TryPredictBallCrossing(out Vector3 crossingPoint, out float timeToLine);

        Vector3 diveTarget;
        float targetHeight;

        if (shouldTrackBall)
        {
            if (!ballIsComing)
            {
                return;
            }

            diveTarget = GetClosestPointOnReach(crossingPoint);
            targetHeight = crossingPoint.y;
        }
        else
        {
            diveTarget = beatenDivePosition;
            targetHeight = beatenDiveHeight;
        }

        if (ballIsComing && timeToLine <= diveCommitTime)
        {
            float multiplier = speedMultiplier * (isSavingLessleysShot ? saveSpeedMultiplier : 1f);
            StartDive(diveTarget, targetHeight, timeToLine, multiplier);
            return;
        }

        // Small steps towards where the ball is heading
        Vector3 shuffleTarget = new Vector3(diveTarget.x, startPosition.y, diveTarget.z);
        transform.position = Vector3.MoveTowards(transform.position, shuffleTarget, shuffleSpeed * Time.fixedDeltaTime);
    }

    private void StartDive(Vector3 target, float targetHeight, float timeToLine, float multiplier)
    {
        diveStartPosition = Flat(transform.position);
        diveStartHeight = transform.position.y;

        Vector3 diveEnd = Flat(target);
        float sideOffset = Vector3.Dot(diveEnd - startPosition, GetReachDirection());
        bool divesSideways = Mathf.Abs(sideOffset) >= noDiveDistance;

        if (divesSideways)
        {
            diveEnd += pitchDirection * diveForwardDistance;
        }

        diveEndPosition = diveEnd;

        // He arrives when the ball does, unless he's too slow to get there in time
        float travelDistance = Vector3.Distance(diveStartPosition, diveEndPosition);
        float fastestPossible = travelDistance / (diveSpeed * multiplier);
        diveDuration = Mathf.Max(minDiveDuration, timeToLine, fastestPossible);

        diveIsLow = IsLowBall(targetHeight);
        diveRise = diveIsLow
            ? 0f
            : Mathf.Clamp(targetHeight - (startPosition.y + jumpStartHeight), 0f, maxJumpHeight);

        float leanAmount = divesSideways ? Mathf.Clamp01(Mathf.Abs(sideOffset) / fullLeanDistance) : 0f;
        float leanLimit = diveIsLow ? lowDiveLean : maxDiveLean;
        diveLeanTarget = Mathf.Sign(sideOffset) * leanAmount * leanLimit;

        diveProgress = 0f;
        phase = KeeperPhase.Diving;

        if (divesSideways)
        {
            PlayDiveAnimation(sideOffset > 0f);
        }
    }

    // Travels along the dive: sideways and forwards, rising for high balls, dropping for low balls
    private void UpdateDive()
    {
        diveProgress = Mathf.Min(1f, diveProgress + Time.fixedDeltaTime / diveDuration);

        Vector3 flatPosition = Vector3.Lerp(diveStartPosition, diveEndPosition, diveProgress);

        float height = diveIsLow
            ? Mathf.Lerp(diveStartHeight, LyingHeight, diveProgress)
            : startPosition.y + diveRise * Mathf.Sin(diveProgress * Mathf.PI * 0.5f);

        transform.position = new Vector3(flatPosition.x, height, flatPosition.z);

        currentLean = diveLeanTarget * diveProgress;
        ApplyLean(GetReachDirection());

        if (diveProgress >= 1f)
        {
            fallSpeed = 0f;
            phase = KeeperPhase.Landing;
        }
    }

    // After the dive: falls to the ground and lies on his side (or lands on his feet if he didn't dive)
    private void UpdateLanding()
    {
        bool hasDived = Mathf.Abs(diveLeanTarget) > 1f;
        float restHeight = hasDived ? LyingHeight : startPosition.y;
        float restLean = hasDived ? Mathf.Sign(diveLeanTarget) * landedLean : 0f;

        fallSpeed += fallAcceleration * Time.fixedDeltaTime;

        Vector3 position = transform.position;
        position.y = Mathf.MoveTowards(position.y, restHeight, fallSpeed * Time.fixedDeltaTime);
        transform.position = position;

        currentLean = Mathf.MoveTowards(currentLean, restLean, landingLeanSpeed * Time.fixedDeltaTime);
        ApplyLean(GetReachDirection());
    }

    // ---------------- Starting and resetting ----------------

    public void ResetPosition()
    {
        transform.position = startPosition;
        transform.rotation = startRotation;
        currentLean = 0f;
        phase = KeeperPhase.Waiting;

        if (keeperCollider != null)
        {
            keeperCollider.enabled = true;
        }

        if (keeperAnimator != null)
        {
            keeperAnimator.CrossFade(IdleState, animationBlendTime);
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
        speedMultiplier = 1f;
        alwaysTrackBall = false;
        UpdatePitchDirection();
        phase = KeeperPhase.Reading;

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
        speedMultiplier = diveSpeedMultiplier;
        alwaysTrackBall = true;
        UpdatePitchDirection();
        phase = KeeperPhase.Reading;

        if (keeperCollider != null)
        {
            keeperCollider.enabled = true;
        }
    }

    // ---------------- Helpers ----------------

    // Works out which way is "out to the pitch" from his line (the side the ball is on)
    private void UpdatePitchDirection()
    {
        Vector3 lineNormal = Vector3.Cross(Vector3.up, GetReachDirection());

        if (Vector3.Dot(ball.Position - startPosition, lineNormal) < 0f)
        {
            lineNormal = -lineNormal;
        }

        pitchDirection = lineNormal;
    }

    // Runs a copy of the ball's flight (with its curve) to see where and when it crosses his line
    private bool TryPredictBallCrossing(out Vector3 crossingPoint, out float timeToLine)
    {
        crossingPoint = Vector3.zero;
        timeToLine = 0f;

        BallSimulation prediction = new BallSimulation(ball.Settings, ball.Position, collisionsEnabled: false);
        prediction.Kick(ball.Velocity, Vector3.up * ball.CurrentSpin);

        float elapsedTime = 0f;
        Vector3 previousPosition = prediction.Position;
        float previousDistance = Vector3.Dot(previousPosition - startPosition, pitchDirection);

        if (previousDistance <= 0f)
        {
            return false;
        }

        while (elapsedTime < MaxPredictionTime)
        {
            prediction.Step(PredictionStep);
            elapsedTime += PredictionStep;

            Vector3 newPosition = prediction.Position;
            float newDistance = Vector3.Dot(newPosition - startPosition, pitchDirection);

            if (newDistance <= 0f)
            {
                float crossingFraction = previousDistance / (previousDistance - newDistance);
                crossingPoint = Vector3.Lerp(previousPosition, newPosition, crossingFraction);
                timeToLine = elapsedTime - PredictionStep * (1f - crossingFraction);
                return true;
            }

            previousPosition = newPosition;
            previousDistance = newDistance;
        }

        return false;
    }

    private void PlayDiveAnimation(bool towardsRightTarget)
    {
        if (keeperAnimator == null)
        {
            return;
        }

        if (swapDiveSides)
        {
            towardsRightTarget = !towardsRightTarget;
        }

        string diveState = towardsRightTarget ? DiveRightState : DiveLeftState;
        keeperAnimator.CrossFade(diveState, animationBlendTime, 0, diveAnimationStartTime);
    }

    private bool IsLowBall(float ballHeight)
    {
        return ballHeight - groundHeight < lowBallHeight;
    }

    private void ApplyLean(Vector3 reachDirection)
    {
        float leanRadians = currentLean * Mathf.Deg2Rad;
        Vector3 leanedUp = Vector3.up * Mathf.Cos(leanRadians) + reachDirection * Mathf.Sin(leanRadians);
        transform.rotation = Quaternion.FromToRotation(Vector3.up, leanedUp) * startRotation;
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

    // The same point at his standing height (for moving across the ground)
    private Vector3 Flat(Vector3 point)
    {
        return new Vector3(point.x, startPosition.y, point.z);
    }
}