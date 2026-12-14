using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class AttemptSequence : MonoBehaviour
{
    private enum AttemptState
    {
        WaitingToStart,
        Passing,
        Dribbling,
        Shooting,
        RonaldTurn,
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
    [SerializeField] private BallCameraFollow cameraFollow;

    [Header("Lessley shot")] [SerializeField]
    private ShotType[] shotTypes;

    [SerializeField] private Transform[] goalTargetZones;

    [Header("Pass")] [SerializeField] private float passSpeed = 15f;
    [SerializeField] private float receiveRadius = 1f;
    [SerializeField] private float reciveDistanceInFront = 0.6f;
    [Tooltip("If the ball hasn't reached Lessley after this many seconds, the attempt restarts.")]
    [SerializeField] private float maxPassTime = 3f;

    [Header("Cross")]
    [SerializeField] private float crossSpeed = 14f;
    [Tooltip("How high (metres) Lessley meets the ball with his head.")]
    [SerializeField] private float headHeight = 1.8f;
    [SerializeField] private ShotType headerShot;

    [Header("Solo")]
    [Tooltip("How fast Lessley runs while dribbling (metres per second).")]
    [SerializeField] private float dribbleSpeed = 6f;
    [Tooltip("Each touch sends the ball this much faster than Lessley runs.")]
    [SerializeField] private float touchSpeedMultiplier = 1.5f;
    [Tooltip("Lessley touches the ball again when it's closer than this in front of him.")]
    [SerializeField] private float touchDistance = 0.8f;

    [Header("Free kick")]
    [SerializeField] private Transform wall;
    [Tooltip("How far from the ball the wall stands (real football: 9.15 m).")]
    [SerializeField] private float wallDistance = 9.15f;
    [Tooltip("Turn the wall if it stands the wrong way (try 0 or 90).")]
    [SerializeField] private float wallYawOffset = 0f;
    [SerializeField] private ShotType freeKickShot;
    [Tooltip("Where free kicks aim, e.g. the top corners. Leave empty to use the normal target zones.")]
    [SerializeField] private Transform[] freeKickTargetZones;

    [Header("Result")] [SerializeField] private float maxShotTime = 4f;
    [SerializeField] private float ballStoppedSpeed = 0.5f;
    [SerializeField] private float resultDisplayTime = 2f;

    [Header("Rival match")]
    [SerializeField] private int rivalShotsEach = 5;
    [SerializeField] private GameObject rivalUI;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text turnText;
    [SerializeField] private TMP_Text messageText;

    [Header("Ronald's end of the pitch")]
    [SerializeField] private Transform ronaldShotSpot;
    [SerializeField] private Collider ronaldGoalZone;
    [SerializeField] private GoalKeeperController ronaldGoalkeeper;

    [Header("Ronald shot")]
    [SerializeField] private ShotType ronaldPlacementShot;
    [SerializeField] private ShotType ronaldPowerShot;
    [Tooltip("How far outside the post (metres) a Placement shot is aimed.")]
    [SerializeField] private float placementOutsideDistance = 1.2f;
    [Tooltip("How far outside the post (metres) a Power shot is aimed.")]
    [SerializeField] private float powerOutsideDistance = 0.5f;
    [Tooltip("Small curve away from the goal, so the player has something to bend back in.")]
    [SerializeField] private float ronaldOutwardSpin = 3f;
    [Tooltip("How strong the player's swipe is on Ronald's shots (before his Curve stat).")]
    [SerializeField] private float ronaldCurveControl = 1.5f;
    [Tooltip("Max spin the player can add to curve Ronald's shot in (before his Curve stat).")]
    [SerializeField] private float ronaldMaxCurveIn = 25f;
    [Range(0f, 1f)] [SerializeField] private float ronaldMinHeight = 0.2f;
    [Range(0f, 1f)] [SerializeField] private float ronaldMaxHeight = 0.7f;

    [Header("Keeper on Ronald's shots")]
    [SerializeField] private float rivalKeeperSpeedMultiplier = 0.6f;
    [SerializeField] private float rivalKeeperExtraDelay = 0.15f;

    private CampaignManager campaign;
    private AttemptState currentState = AttemptState.WaitingToStart;
    private ShotType currentShotType;
    private Transform currentTargetZone;

    private float shotTimer;
    private float passTimer;
    private float resultTimer;
    private bool lastAttemptWasGoal;

    private int attemptsPlayed;
    private int savesThisLevel;
    private int goalsThisLevel;

    // Today's attempts (from the season data) and the spots in the scene
    private readonly List<AttemptDefinition> todaysAttempts = new List<AttemptDefinition>();
    private readonly Dictionary<string, AttemptSpot> spotsByName = new Dictionary<string, AttemptSpot>();
    private Vector3 defaultLessleyPosition;
    private Vector3 defaultPasserPosition;
    private AttemptDefinition currentAttempt;
    private AttemptSpot currentSpot;
    private Vector3 dribbleEndPosition;

    // Rival match
    private bool isRivalMatch;
    private bool isRonaldsTurn;
    private bool lastShotWasRonald;
    private int rivalTurnsPlayed;
    private int lessleyRivalGoals;
    private int ronaldRivalGoals;

    private GUIStyle debugTextStyle;
    private GUIStyle resultTextStyle;

    private int TotalRivalTurns => rivalShotsEach * 2;
    private bool RonaldWon => ronaldRivalGoals > lessleyRivalGoals;
    private Collider CurrentGoalZone => isRonaldsTurn ? ronaldGoalZone : goalZone;
    private bool IsFreeKick => IsAttemptType(AttemptType.FreeKick);
    private bool IsCross => IsAttemptType(AttemptType.Cross);
    private bool IsSolo => IsAttemptType(AttemptType.Solo);

    // With attempts in the season data, the list decides how many. Otherwise the difficulty level does.
    private int TotalAttempts => todaysAttempts.Count > 0
        ? todaysAttempts.Count
        : difficulty.CurrentLevel.attemptsInLevel;

    private bool IsAttemptType(AttemptType type)
    {
        return !isRonaldsTurn && currentAttempt != null && currentAttempt.type == type;
    }

    private void Start()
    {
        defaultLessleyPosition = lessley.position;
        defaultPasserPosition = passer.position;

        if (wall != null)
        {
            wall.gameObject.SetActive(false);
        }

        campaign = CampaignManager.Instance;
        if (campaign != null && campaign.IsSeasonFinished)
        {
            currentState = AttemptState.SeasonOver;
            return;
        }

        isRivalMatch = campaign != null && campaign.CurrentDay.dayType == DayType.RivalMatch;

        if (rivalUI != null)
        {
            rivalUI.SetActive(isRivalMatch);
        }

        LoadTodaysAttempts();
        PrepareNextTurn();
    }

    private void Update()
    {
        bool canRestartAttempt = currentState == AttemptState.WaitingToStart
                                 || currentState == AttemptState.Passing
                                 || currentState == AttemptState.Dribbling
                                 || currentState == AttemptState.Shooting;

        if (Keyboard.current.rKey.wasPressedThisFrame && canRestartAttempt)
        {
            PrepareNextTurn();
            return;
        }

        switch (currentState)
        {
            case AttemptState.WaitingToStart:
                if (Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    StartAttempt();
                }

                break;

            case AttemptState.RonaldTurn:
                if (Keyboard.current.digit1Key.wasPressedThisFrame)
                {
                    TakeRonaldShot(ronaldPlacementShot, placementOutsideDistance);
                }
                else if (Keyboard.current.digit2Key.wasPressedThisFrame)
                {
                    TakeRonaldShot(ronaldPowerShot, powerOutsideDistance);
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

        if (isRivalMatch)
        {
            UpdateRivalUI();
        }
    }

    private void FixedUpdate()
    {
        switch (currentState)
        {
            case AttemptState.Passing:
                UpdatePass();
                break;

            case AttemptState.Dribbling:
                UpdateDribble();
                break;

            case AttemptState.Shooting:
                CheckShotResult();
                break;
        }
    }

    // Space pressed: what happens depends on the attempt type
    private void StartAttempt()
    {
        if (IsFreeKick)
        {
            TakeShot();
        }
        else if (IsCross)
        {
            PlayCross();
        }
        else if (IsSolo)
        {
            currentState = AttemptState.Dribbling;
        }
        else
        {
            PlayPass();
        }
    }

    private void UpdatePass()
    {
        bool ballHasArrived = IsCross ? IsBallAtHead() : IsBallAtLessley();

        if (ballHasArrived)
        {
            TakeShot();
            return;
        }

        // A pass or cross that never reaches Lessley doesn't count: try again
        passTimer += Time.fixedDeltaTime;
        if (passTimer > maxPassTime)
        {
            PrepareAttempt();
        }
    }

    // Lessley runs towards his shooting spot, pushing the ball ahead of him, then shoots
    private void UpdateDribble()
    {
        Vector3 toEnd = dribbleEndPosition - lessley.position;
        toEnd.y = 0f;

        float stepThisFrame = dribbleSpeed * Time.fixedDeltaTime;

        if (toEnd.magnitude <= stepThisFrame)
        {
            lessley.position = new Vector3(dribbleEndPosition.x, lessley.position.y, dribbleEndPosition.z);
            TakeShot();
            return;
        }

        Vector3 runDirection = toEnd.normalized;
        lessley.position += runDirection * stepThisFrame;

        // Touch the ball forward again when he catches up with it
        float ballDistanceAhead = Vector3.Dot(ball.Position - lessley.position, runDirection);
        if (ballDistanceAhead < touchDistance)
        {
            Vector3 touchVelocity = runDirection * (dribbleSpeed * touchSpeedMultiplier);
            ball.Kick(touchVelocity, Vector3.zero, enableCounterSpin: false);
        }
    }

    // Reads today's attempts from the season data and finds every AttemptSpot in the scene
    private void LoadTodaysAttempts()
    {
        todaysAttempts.Clear();
        spotsByName.Clear();

        foreach (AttemptSpot spot in FindObjectsByType<AttemptSpot>())
        {
            spotsByName[spot.SpotName] = spot;
        }

        if (campaign == null || isRivalMatch || campaign.CurrentDay.attempts == null)
        {
            return;
        }

        todaysAttempts.AddRange(campaign.CurrentDay.attempts);
    }

    // Normal match: always Lessley. Rival match: Lessley and Ronald take turns, Lessley first.
    private void PrepareNextTurn()
    {
        isRonaldsTurn = isRivalMatch && rivalTurnsPlayed % 2 == 1;

        if (isRonaldsTurn)
        {
            PrepareRonaldShot();
        }
        else
        {
            PrepareAttempt();
        }
    }

    private void PrepareAttempt()
    {
        MovePlayersToCurrentSpot();
        SetUpWall();

        // Free kicks and solo runs have no pass, so the passer isn't needed
        passer.gameObject.SetActive(!IsFreeKick && !IsSolo);

        Vector3 ballStart;
        if (IsFreeKick)
        {
            ballStart = GetFreeKickBallPosition();
        }
        else if (IsSolo)
        {
            ballStart = GetDribbleBallPosition();
        }
        else
        {
            ballStart = GetPasserBallPosition();
        }

        ball.PlaceAt(ballStart);
        ResetKeepers();
        SetCameraFlipped(false);
        currentState = AttemptState.WaitingToStart;
        currentShotType = null;
    }

    // Moves Lessley and the passer to the spot of the current attempt (or back to where they started)
    private void MovePlayersToCurrentSpot()
    {
        currentAttempt = attemptsPlayed < todaysAttempts.Count ? todaysAttempts[attemptsPlayed] : null;
        currentSpot = null;

        Vector3 lessleyTarget = defaultLessleyPosition;
        Vector3 passerTarget = defaultPasserPosition;

        if (currentAttempt != null)
        {
            if (spotsByName.TryGetValue(currentAttempt.spotName, out AttemptSpot spot))
            {
                currentSpot = spot;

                if (spot.LessleySpot != null)
                {
                    lessleyTarget = spot.LessleySpot.position;
                }

                if (spot.PasserSpot != null)
                {
                    passerTarget = spot.PasserSpot.position;
                }
            }
            else
            {
                Debug.LogWarning($"AttemptSequence: no AttemptSpot called '{currentAttempt.spotName}' in the scene.");
            }
        }

        // Solo: Lessley starts at the dribble start and runs to his shooting spot
        dribbleEndPosition = lessleyTarget;
        if (IsSolo && currentSpot != null && currentSpot.DribbleStartSpot != null)
        {
            lessleyTarget = currentSpot.DribbleStartSpot.position;
        }

        // Keep their own height, only move them across the pitch
        lessley.position = new Vector3(lessleyTarget.x, lessley.position.y, lessleyTarget.z);
        passer.position = new Vector3(passerTarget.x, passer.position.y, passerTarget.z);
    }

    // Shows the wall on free kicks: between the ball and the goal, facing the ball
    private void SetUpWall()
    {
        if (wall == null)
        {
            return;
        }

        wall.gameObject.SetActive(IsFreeKick);

        if (!IsFreeKick)
        {
            return;
        }

        Vector3 ballSpot = GetFreeKickBallPosition();
        Vector3 directionToGoal = GetFlatDirection(ballSpot, goalZone.bounds.center);

        Vector3 wallPosition = currentSpot != null && currentSpot.WallSpot != null
            ? currentSpot.WallSpot.position
            : ballSpot + directionToGoal * wallDistance;
        wallPosition.y = wall.position.y;

        // The wall's capsules stand in a line along its own Z axis, across the shot's path
        Vector3 acrossTheShot = Vector3.Cross(Vector3.up, directionToGoal);

        wall.position = wallPosition;
        wall.rotation = Quaternion.LookRotation(acrossTheShot) * Quaternion.Euler(0f, wallYawOffset, 0f);
    }

    private void PrepareRonaldShot()
    {
        Vector3 shotSpot = ronaldShotSpot.position;
        shotSpot.y = ball.Settings.ballRadius;

        if (wall != null)
        {
            wall.gameObject.SetActive(false);
        }

        passer.gameObject.SetActive(true);
        ball.PlaceAt(shotSpot);
        ResetKeepers();
        SetCameraFlipped(true);
        currentState = AttemptState.RonaldTurn;
        currentShotType = null;
    }

    private void ResetKeepers()
    {
        goalkeeper.ResetPosition();

        if (ronaldGoalkeeper != null)
        {
            ronaldGoalkeeper.ResetPosition();
        }
    }

    private void SetCameraFlipped(bool flipped)
    {
        if (cameraFollow != null)
        {
            cameraFollow.SetViewFlipped(flipped);
        }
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
        passTimer = 0f;
        currentState = AttemptState.Passing;
    }

    // A lifted ball from the wing towards Lessley's head
    private void PlayCross()
    {
        Vector3 crossVelocity = ShotAimSolver.SolveLaunchVelocity(
            ball.Settings,
            ball.Position,
            GetHeadPoint(),
            crossSpeed,
            Vector3.zero,
            Time.fixedDeltaTime);

        ball.Kick(crossVelocity, Vector3.zero, enableCounterSpin: false);
        passTimer = 0f;
        currentState = AttemptState.Passing;
    }

    private void TakeShot()
    {
        bool hasFreeKickZones = freeKickTargetZones != null && freeKickTargetZones.Length > 0;

        if (IsFreeKick)
        {
            currentShotType = freeKickShot != null ? freeKickShot : shotTypes[Random.Range(0, shotTypes.Length)];
            Transform[] zones = hasFreeKickZones ? freeKickTargetZones : goalTargetZones;
            currentTargetZone = zones[Random.Range(0, zones.Length)];
        }
        else if (IsCross)
        {
            currentShotType = headerShot != null ? headerShot : shotTypes[Random.Range(0, shotTypes.Length)];
            currentTargetZone = goalTargetZones[Random.Range(0, goalTargetZones.Length)];
        }
        else
        {
            currentShotType = shotTypes[Random.Range(0, shotTypes.Length)];
            currentTargetZone = goalTargetZones[Random.Range(0, goalTargetZones.Length)];
        }

        DifficultyLevel level = difficulty.CurrentLevel;
        float lessleySpeed = campaign != null ? campaign.State.LessleySpeed : 1f;
        float lessleySpin = campaign != null ? campaign.State.LessleySpin : 1f;
        float shotSpeed = currentShotType.shotSpeed * level.shotSpeedMultiplier * lessleySpeed;
        float sideSpin = currentShotType.sideSpin * level.shotSpinMultiplier * lessleySpin;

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

    // Ronald aims outside the post of HIS goal with a slight outward curve. The player curves it back in.
    private void TakeRonaldShot(ShotType shotType, float outsideDistance)
    {
        currentShotType = shotType;

        float ronaldPower = campaign != null ? campaign.State.RonaldPower : 1f;
        float ronaldCurve = campaign != null ? campaign.State.RonaldCurve : 1f;

        Bounds goalBounds = ronaldGoalZone.bounds;
        bool goalRunsAlongZ = goalBounds.size.z > goalBounds.size.x;
        Vector3 acrossGoal = goalRunsAlongZ ? Vector3.forward : Vector3.right;
        float halfGoalWidth = (goalRunsAlongZ ? goalBounds.size.z : goalBounds.size.x) / 2f;

        float side = Random.value < 0.5f ? -1f : 1f;
        float heightFraction = Random.Range(ronaldMinHeight, ronaldMaxHeight);

        Vector3 targetPoint = goalBounds.center + acrossGoal * (side * (halfGoalWidth + outsideDistance));
        targetPoint.y = goalBounds.min.y + goalBounds.size.y * heightFraction;

        // Find which spin direction curves the ball away from the goal
        Vector3 shotDirection = GetFlatDirection(ball.Position, targetPoint);
        Vector3 outwardDirection = acrossGoal * side;
        Vector3 curveFromPositiveSpin = Vector3.Cross(Vector3.up, shotDirection);
        float outwardSpinSign = Mathf.Sign(Vector3.Dot(curveFromPositiveSpin, outwardDirection));
        Vector3 shotSpin = Vector3.up * (ronaldOutwardSpin * outwardSpinSign);

        float shotSpeed = shotType.shotSpeed * ronaldPower;

        Vector3 launchVelocity = ShotAimSolver.SolveLaunchVelocity(
            ball.Settings,
            ball.Position,
            targetPoint,
            shotSpeed,
            shotSpin,
            Time.fixedDeltaTime);

        ball.Kick(launchVelocity, shotSpin, enableCounterSpin: true,
            counterSpinMultiplier: ronaldCurveControl * ronaldCurve,
            maxCounterSpin: ronaldMaxCurveIn * ronaldCurve);
        ronaldGoalkeeper.StartTrackingShot(rivalKeeperSpeedMultiplier, rivalKeeperExtraDelay);

        shotTimer = 0f;
        currentState = AttemptState.Shooting;
    }

    private void CheckShotResult()
    {
        shotTimer += Time.fixedDeltaTime;

        if (CurrentGoalZone.bounds.Contains(ball.Position))
        {
            ball.CatchInNet();
            FinishCurrentShot(wasGoal: true);
            return;
        }

        bool ballHasStopped = shotTimer > 0.5f && ball.Velocity.magnitude < ballStoppedSpeed;
        bool shotTookTooLong = shotTimer > maxShotTime;

        if (ballHasStopped || shotTookTooLong)
        {
            FinishCurrentShot(wasGoal: false);
        }
    }

    private void FinishCurrentShot(bool wasGoal)
    {
        if (isRonaldsTurn)
        {
            FinishRonaldShot(wasGoal);
        }
        else
        {
            FinishAttempt(wasGoal);
        }
    }

    // Lessley's shot is done (normal or rival match)
    private void FinishAttempt(bool wasGoal)
    {
        lastAttemptWasGoal = wasGoal;
        lastShotWasRonald = false;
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

        if (isRivalMatch)
        {
            rivalTurnsPlayed++;

            if (wasGoal)
            {
                lessleyRivalGoals++;
            }
        }

        resultTimer = resultDisplayTime;
        currentState = AttemptState.ShowingResult;
    }

    private void FinishRonaldShot(bool scored)
    {
        lastAttemptWasGoal = scored;
        lastShotWasRonald = true;
        rivalTurnsPlayed++;

        if (scored)
        {
            ronaldRivalGoals++;
        }

        resultTimer = resultDisplayTime;
        currentState = AttemptState.ShowingResult;
    }

    private void GoToNextAttemptOrEndLevel()
    {
        if (isRivalMatch)
        {
            if (rivalTurnsPlayed < TotalRivalTurns)
            {
                PrepareNextTurn();
                return;
            }

            EndRivalMatch();
            return;
        }

        if (attemptsPlayed < TotalAttempts)
        {
            PrepareAttempt();
            return;
        }

        currentState = AttemptState.MatchOver;
    }

    // A draw counts as a loss: Ronald has to score more than Lessley
    private void EndRivalMatch()
    {
        if (campaign != null)
        {
            campaign.State.RecordRivalMatch(RonaldWon);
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

    private void UpdateRivalUI()
    {
        int shotNumber = Mathf.Min(rivalTurnsPlayed / 2 + 1, rivalShotsEach);
        scoreText.text = $"LESSLEY {lessleyRivalGoals} - {ronaldRivalGoals} RONALD";

        switch (currentState)
        {
            case AttemptState.WaitingToStart:
                turnText.text = $"Shot {shotNumber}/{rivalShotsEach} - Lessley to shoot (Space)";
                messageText.text = "";
                break;

            case AttemptState.Passing:
            case AttemptState.Dribbling:
                turnText.text = $"Shot {shotNumber}/{rivalShotsEach} - Lessley shoots!";
                messageText.text = "";
                break;

            case AttemptState.Shooting:
                turnText.text = isRonaldsTurn
                    ? $"Shot {shotNumber}/{rivalShotsEach} - Curve it in!"
                    : $"Shot {shotNumber}/{rivalShotsEach} - Lessley shoots!";
                messageText.text = "";
                break;

            case AttemptState.RonaldTurn:
                turnText.text = $"Shot {shotNumber}/{rivalShotsEach} - Ronald: 1 = Placement, 2 = Power";
                messageText.text = "";
                break;

            case AttemptState.ShowingResult:
                if (lastShotWasRonald)
                {
                    messageText.text = lastAttemptWasGoal ? "RONALD SCORES!" : "RONALD MISSES...";
                }
                else
                {
                    messageText.text = lastAttemptWasGoal ? "LESSLEY SCORES..." : "SAVED!";
                }

                break;

            case AttemptState.MatchOver:
                turnText.text = "Press Space to continue";

                if (RonaldWon)
                {
                    messageText.text = "RONALD WINS!";
                }
                else if (ronaldRivalGoals == lessleyRivalGoals)
                {
                    messageText.text = "DRAW...\nNot good enough.";
                }
                else
                {
                    messageText.text = "LESSLEY WINS...";
                }

                break;
        }
    }

    private bool IsBallAtLessley()
    {
        return Vector3.Distance(ball.Position, GetReceivePoint()) <= receiveRadius;
    }

    private bool IsBallAtHead()
    {
        return Vector3.Distance(ball.Position, GetHeadPoint()) <= receiveRadius;
    }

    private Vector3 GetPasserBallPosition()
    {
        Vector3 directionToLessley = GetFlatDirection(passer.position, lessley.position);
        Vector3 ballSpot = passer.position + directionToLessley * 0.6f;
        ballSpot.y = ball.Settings.ballRadius;
        return ballSpot;
    }

    // Free kick: the ball lies just in front of Lessley, towards the goal
    private Vector3 GetFreeKickBallPosition()
    {
        Vector3 directionToGoal = GetFlatDirection(lessley.position, goalZone.bounds.center);
        Vector3 ballSpot = lessley.position + directionToGoal * reciveDistanceInFront;
        ballSpot.y = ball.Settings.ballRadius;
        return ballSpot;
    }

    // Solo: the ball starts at Lessley's feet, in the direction he's going to run
    private Vector3 GetDribbleBallPosition()
    {
        Vector3 runDirection = GetFlatDirection(lessley.position, dribbleEndPosition);
        Vector3 ballSpot = lessley.position + runDirection * reciveDistanceInFront;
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

    // Cross: the ball is met at head height, just in front of Lessley
    private Vector3 GetHeadPoint()
    {
        Vector3 headPoint = GetReceivePoint();
        headPoint.y = headHeight;
        return headPoint;
    }

    private static Vector3 GetFlatDirection(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        direction.y = 0f;
        return direction.normalized;
    }

    private void OnGUI()
    {
        // The rival match uses the scoreboard UI instead
        if (isRivalMatch)
        {
            return;
        }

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

        string attemptInfo = currentAttempt != null ? $"{currentAttempt.type} @ {currentAttempt.spotName}" : "Default spot";

        string attemptText = currentState switch
        {
            AttemptState.WaitingToStart => $"Press Space to start  ({attemptInfo})",
            AttemptState.Passing => IsCross ? "Cross to Lessley" : "Pass To Lessley",
            AttemptState.Dribbling => "Lessley dribbles...",
            AttemptState.Shooting => $"{currentShotType.displayName} -> {currentTargetZone.name}",
            _ => ""
        };
        GUI.Label(new Rect(20, 70, 1400, 50), attemptText, debugTextStyle);

        GUI.Label(
            new Rect(20, 170, 1000, 50),
            $"Attempt {Mathf.Min(attemptsPlayed + 1, TotalAttempts)}/{TotalAttempts} Saved: {savesThisLevel} Goals: {goalsThisLevel}",
            debugTextStyle);

        if (currentState == AttemptState.ShowingResult)
        {
            GUI.Label(centreRect, lastAttemptWasGoal ? "GOAL!!!" : "SAVED", resultTextStyle);
        }
        else if (currentState == AttemptState.MatchOver)
        {
            GUI.Label(
                centreRect,
                $"MATCH OVER!!\nYou Stopped {savesThisLevel}  of {TotalAttempts}\nSpace for next day",
                resultTextStyle);
        }
    }
}