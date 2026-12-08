using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class AttemptSequence : MonoBehaviour
{
    private enum AttemptState
    {
        WaitingToStart,
        Passing,
        Shooting,
        ShowingResult,
        LevelOver,
        SeasonOver
    }

    [Header("References")] 
    [SerializeField] private BallController ball;
    [SerializeField] private DifficultyManager difficulty;
    [SerializeField] private Transform passer;
    [SerializeField] private Transform lessley;
    [SerializeField] private GoalKeeperController goalkeeper;
    [SerializeField] private Collider goalZone;

    [Header("Lessley shot")] 
    [SerializeField] private ShotType[] shotTypes;
    [SerializeField] private Transform[] goalTargetZones;

    [Header("Pass")] 
    [SerializeField] private float passSpeed = 15f;
    [SerializeField] private float receiveRadius = 1f;
    [SerializeField] private float reciveDistanceInFront = 0.6f;

    [Header("Result")] 
    [SerializeField] private float maxShotTime = 4f;
    [SerializeField] private float ballStoppedSpeed = 0.5f;
    [SerializeField] private float resultDisplayTime = 2f;
    
    private AttemptState currentState = AttemptState.WaitingToStart;
    private ShotType currentShotType;
    private Transform currentTargetZone;

    private float shotTimer;
    private float resultTimer;
    private bool lastAttemptWasGoal;

    private int attemptsPlayed;
    private int savesThisLevel;
    private int goalsThisLevel;

    private readonly List<int> savesPerLevel = new List<int>();
    
    private GUIStyle debugTextStyle;
    private GUIStyle resultTextStyle;
    
    public IReadOnlyList<int> SavesPerLevel => savesPerLevel;

    private void Start()
    {
        PrepareAttempt();
    }

    private void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame && currentState != AttemptState.SeasonOver)
        {
            PrepareAttempt();
            return;
        }

        switch (currentState)
        {
            case AttemptState.WaitingToStart:
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    PlayPass();
                }

                break;
            
            case AttemptState.ShowingResult:
                resultTimer -= Time.deltaTime;
                if (resultTimer <= 0f)
                {
                    GoToNextAttemptOrEndLevel();
                }
                break;
            
            case AttemptState.LevelOver:
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    StartNextLevel();
                }
                break;
        }
    }

    private void FixedUpdate()
    {
        if (currentState == AttemptState.Passing && IsBallAtLessley())
        {
            TakeShot();
        }
        else if (currentState == AttemptState.Shooting)
        {
            CheckShotResult();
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

            shotTimer = 0f;
            currentState = AttemptState.Shooting;
        }

        private void CheckShotResult()
        {
            shotTimer += Time.fixedDeltaTime;

            if (goalZone.bounds.Contains(ball.Position))
            {
                FinishAttempt(wasGoal: true);
                return;
            }

            bool ballHasStopped = shotTimer > 0.5f && ball.Velocity.magnitude < ballStoppedSpeed;
            bool shotTookTooLong = shotTimer > maxShotTime;

            if (ballHasStopped || shotTookTooLong)
            {
                FinishAttempt(wasGoal : false);
            }
        }

        private void FinishAttempt(bool wasGoal)
        {
            lastAttemptWasGoal = wasGoal;
            attemptsPlayed++;
            if (wasGoal)
            {
                goalsThisLevel++;
            }
            else
            {
                savesThisLevel++;
            }

            resultTimer = resultDisplayTime;
            currentState = AttemptState.ShowingResult;
        }

        private void GoToNextAttemptOrEndLevel()
        {
            if (attemptsPlayed < difficulty.CurrentLevel.attemptsInLevel)
            {
                PrepareAttempt();
                return;
            }
            
            savesPerLevel.Add(savesThisLevel);
            currentState = difficulty.IsOnLastLevel
                ? AttemptState.SeasonOver
                : AttemptState.LevelOver;
        }

        private void StartNextLevel()
        {
            difficulty.AdvanceToNextLevel();

            attemptsPlayed = 0;
            savesThisLevel = 0;
            goalsThisLevel = 0;
            PrepareAttempt();
        }

        private int GetTotalSaves()
        {
            int totalSaves = 0;
            foreach (int levelSaves in savesPerLevel)
            {
                totalSaves += levelSaves;
            }
            return totalSaves;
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
                resultTextStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 96,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
            }

            string attemptText = currentState switch
            {
                AttemptState.WaitingToStart => "Press Space to start",
                AttemptState.Passing => "Pass To Lessley",
                _ => $"{currentShotType.displayName} -> {currentTargetZone.name}"
            };
            GUI.Label(new Rect(20, 70,1000, 50), attemptText, debugTextStyle);

            int totalAttempts = difficulty.CurrentLevel.attemptsInLevel;
            GUI.Label(
                new Rect(20,170,1000,50),
                $"Attempt {Mathf.Min(attemptsPlayed + 1, totalAttempts)}/{totalAttempts} Saved: {savesThisLevel} Goals: {goalsThisLevel}",
                debugTextStyle);

            Rect centerRect = new Rect(0,Screen.height * 0.3f, Screen.width, 300);

            switch (currentState)
            {
                case AttemptState.ShowingResult:
                    GUI.Label(centerRect, lastAttemptWasGoal ? "GOAL!!!"  : "SAVED!!!", resultTextStyle);
                    break;
                
                case AttemptState.LevelOver:
                    GUI.Label(
                        centerRect,
                        $"LEVEL OVER \n You stopped {savesThisLevel} of {totalAttempts}\nSpace for next level",
                        resultTextStyle);
                    break;
                
                case AttemptState.SeasonOver:
                    GUI.Label(
                        centerRect,
                        $"SEASON OVER\nTotal stopped: {GetTotalSaves()}",
                        resultTextStyle);
                    break;
                    
            }

        }
}
