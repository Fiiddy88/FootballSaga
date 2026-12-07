using UnityEngine;
using UnityEngine.InputSystem;

public class AttemptSequence : MonoBehaviour
{
    private enum AttemptState
    {
        WaitingToStart,
        Passing,
        Shooting
    }

    [Header("References")] 
    [SerializeField] private BallController ball;
    [SerializeField] private DifficultyManager difficulty;
    [SerializeField] private Transform passer;
    [SerializeField] private Transform lessley;
    [SerializeField] private GoalKeeperController goalkeeper;

    [Header("Lessley shot")] 
    [SerializeField] private ShotType[] shotTypes;
    [SerializeField] private Transform[] goalTargetZones;

    [Header("Pass")] 
    [SerializeField] private float passSpeed = 15f;
    [SerializeField] private float receiveRadius = 1f;
    [SerializeField] private float reciveDistanceInFront = 0.6f;
    
    private AttemptState currentState = AttemptState.WaitingToStart;
    private ShotType currentShotType;
    private Transform currentTargetZone;
    private GUIStyle debugTextStyle;

    private void Start()
    {
        PrepareAttempt();
    }

    private void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            PrepareAttempt();
            return;
        }

        if (currentState == AttemptState.WaitingToStart && Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            PlayPass();
        }
    }

    private void FixedUpdate()
    {
        if (currentState == AttemptState.Passing && IsBallAtLessley())
        {
            TakeShot();
        }
    }

    private void PrepareAttempt()
        {
            ball.PlaceAt(GetPasserBallPosition());
            goalkeeper.ResetPosition();
            currentState = AttemptState.WaitingToStart;
            currentShotType = null;
        }

        private void PlayPass()
        {
            Vector3 passVelocity = ShotAimSolver.SolveLaunchVelocity(
                ball.Settings,
                ball.Position,
                GetReceivePoint(),
                passSpeed,
                Vector3.zero,
                Time.fixedDeltaTime);

            ball.Kick(passVelocity, Vector3.zero, enableCounterSpin: false);
            currentState = AttemptState.Passing;
        }

        private void TakeShot()
        {
            currentShotType = shotTypes[Random.Range(0, shotTypes.Length)];
            currentTargetZone = goalTargetZones[Random.Range(0, goalTargetZones.Length)];

            DifficultyLevel level = difficulty.CurrentLevel;
            float shotSpeed = currentShotType.shotSpeed * level.shotSpeedMultiplier;
            float sideSpin = currentShotType.sideSpin * level.shotSpinMultiplier;

            float spinDirection = Random.value < 0.5f ? -1f : 1f;
            Vector3 shotSpin = Vector3.up * (sideSpin * spinDirection);

            Vector3 launchVelocity = ShotAimSolver.SolveLaunchVelocity(
                ball.Settings,
                ball.Position,
                currentTargetZone.position,
                shotSpeed,
                shotSpin,
                Time.fixedDeltaTime);

            ball.Kick(launchVelocity, shotSpin, enableCounterSpin: true);
            goalkeeper.StartTrackingBall();
            currentState = AttemptState.Shooting;
        }

        private bool IsBallAtLessley()
        {
            return Vector3.Distance(ball.Position, GetReceivePoint()) <= receiveRadius;
        }
        
        private Vector3 GetPasserBallPosition()
        {
            Vector3 directionToLessley = GetFlatDirection(passer.position, lessley.position);
            Vector3 ballSpot = passer.position + directionToLessley * 0.6f;
            ballSpot.y = ball.Settings.ballRadius;
            return ballSpot;
        }

        private Vector3 GetReceivePoint()
        {
            Vector3 directionToPasser = GetFlatDirection(lessley.position, passer.position);
            Vector3 recivePoint = lessley.position + directionToPasser * reciveDistanceInFront;
            recivePoint.y = ball.Settings.ballRadius;
            return recivePoint;
        }

        private static Vector3 GetFlatDirection(Vector3 from, Vector3 to)
        {
            Vector3 direction = to - from;
            direction.y = 0f;
            return direction.normalized;
        }

        private void OnGUI()
        {
            if (debugTextStyle == null)
            {
                debugTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 32 };
            }

            string attemptText = currentState switch
            {
                AttemptState.WaitingToStart => "Press Space to start",
                AttemptState.Passing => "Pass To Lessley",
                _ => $"{currentShotType.displayName} -> {currentTargetZone.name}"
            };
        
            GUI.Label(new Rect(20, 70,1000, 50), attemptText, debugTextStyle);
        }
}
