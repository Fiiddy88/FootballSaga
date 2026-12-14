using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class AttemptSequence : MonoBehaviour
{
    private enum AttemptState
    {
        WaitingToStart,
        Passing,
        Shooting,
        ShowingResult,
        MatchOver,
        SeasonOver
    }

    [Header("References")] [SerializeField]
    private BallController ball;

    [SerializeField] private DifficultyManager difficulty;
    [SerializeField] private Transform passer;
    [SerializeField] private Transform lessley;
    [SerializeField] private GoalKeeperController goalkeeper;
    [SerializeField] private Collider goalZone;

    [Header("Lessley shot")] [SerializeField]
    private ShotType[] shotTypes;

    [SerializeField] private Transform[] goalTargetZones;

    [Header("Pass")] [SerializeField] private float passSpeed = 15f;
    [SerializeField] private float receiveRadius = 1f;
    [SerializeField] private float reciveDistanceInFront = 0.6f;

    [Header("Result")] [SerializeField] private float maxShotTime = 4f;
    [SerializeField] private float ballStoppedSpeed = 0.5f;
    [SerializeField] private float resultDisplayTime = 2f;

    private CampaignManager campaign;
    private AttemptState currentState = AttemptState.WaitingToStart;
    private ShotType currentShotType;
    private Transform currentTargetZone;

    private float shotTimer;
    private float resultTimer;
    private bool lastAttemptWasGoal;

    private int attemptsPlayed;
    private int savesThisLevel;
    private int goalsThisLevel;

    private GUIStyle debugTextStyle;
    private GUIStyle resultTextStyle;


    private void Start()
    {
        campaign = CampaignManager.Instance;
        if (campaign != null && campaign.IsSeasonFinished)
        {
            currentState = AttemptState.SeasonOver;
            return;
        }

        PrepareAttempt();
    }

    private void Update()
    {

        bool canRestartAttempt = currentState == AttemptState.WaitingToStart
                                 || currentState == AttemptState.Passing
                                 || currentState == AttemptState.Shooting;

        if (Keyboard.current.rKey.wasPressedThisFrame && canRestartAttempt)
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

            case AttemptState.MatchOver:
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    GoToNextDay();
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
        float lessleySpeed = CampaignManager.Instance != null ? CampaignManager.Instance.State.LessleySpeed : 1f;
        float lessleySpin = CampaignManager.Instance != null ? CampaignManager.Instance.State.LessleySpin : 1f;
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
        goalkeeper.StartShot(currentTargetZone.position);

        shotTimer = 0f;
        currentState = AttemptState.Shooting;
    }

    private void CheckShotResult()
    {
        shotTimer += Time.fixedDeltaTime;

        if (goalZone.bounds.Contains(ball.Position))
        {
            ball.CatchInNet();
            FinishAttempt(wasGoal: true);
            return;
        }

        bool ballHasStopped = shotTimer > 0.5f && ball.Velocity.magnitude < ballStoppedSpeed;
        bool shotTookTooLong = shotTimer > maxShotTime;

        if (ballHasStopped || shotTookTooLong)
        {
            FinishAttempt(wasGoal: false);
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

        if (campaign != null)
        {
            campaign.State.RecordLessleyShot(wasGoal);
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

        currentState = AttemptState.MatchOver;
    }

    private void GoToNextDay()
    {
        if (campaign != null)
        {
            campaign.FinishMatch();
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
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

        Rect centreRect = new Rect(0, Screen.height * 0.3f, Screen.width, 300);
        if (currentState == AttemptState.SeasonOver)
        {
            string seasonText = campaign != null
                ? $"SEASON OVER\nLessley Scored {campaign.State.LessleyGoals} of {campaign.State.LessleyShots}"
                : "SEASON OVER";

            GUI.Label(centreRect, seasonText, resultTextStyle);
            return;
        }

        string attemptText = currentState switch
        {
            AttemptState.WaitingToStart => "Press Space to start",
            AttemptState.Passing => "Pass To Lessley",
            AttemptState.Shooting => $"{currentShotType.displayName} -> {currentTargetZone.name}",
            _ => ""
        };
        GUI.Label(new Rect(20, 70, 1000, 50), attemptText, debugTextStyle);

        int totalAttempts = difficulty.CurrentLevel.attemptsInLevel;
        GUI.Label(
            new Rect(20, 170, 1000, 50),
            $"Attempt {Mathf.Min(attemptsPlayed + 1, totalAttempts)}/{totalAttempts} Saved: {savesThisLevel} Goals: {goalsThisLevel}",
            debugTextStyle);

        if (currentState == AttemptState.ShowingResult)
        {
            GUI.Label(centreRect, lastAttemptWasGoal ? "GOAL!!!" : "SAVED", resultTextStyle);
        }
        else if (currentState == AttemptState.MatchOver)
        {
            GUI.Label(
                centreRect,
                $"MATCH OVER!!\nYou Stopped {savesThisLevel}  of {totalAttempts}\nSpace for next day",
                resultTextStyle);
        }
    }
}