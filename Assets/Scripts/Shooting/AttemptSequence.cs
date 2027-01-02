using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class AttemptSequence : MonoBehaviour
{
    public enum AttemptState
    {
        WaitingToStart,
        Passing,
        Dribbling,
        Shooting,
        RonaldTurn,
        ShowingResult,
        MatchOver,
        SeasonOver,
        WindingUp
    }
    
    // Background players listen to these (e.g. ExtraPlayer)
    public static event System.Action TurnStarted;
    public static event System.Action ShotFired;

    [Header("References")] [SerializeField]
    private BallController ball;

    [SerializeField] private DifficultyManager difficulty;
    [SerializeField] private Transform passer;
    [SerializeField] private Transform lessley;
    [SerializeField] private GoalKeeperController goalkeeper;
    [SerializeField] private Collider goalZone;
    [SerializeField] private BallCameraFollow cameraFollow;
    [SerializeField] private TopDownMatchView topDownView;

    [Header("Lessley shot")] [SerializeField]
    private ShotType[] shotTypes;

    [SerializeField] private Transform[] goalTargetZones;

    [Header("Pass")] [SerializeField] private float passSpeed = 15f;
    [SerializeField] private float receiveRadius = 1f;
    [SerializeField] private float reciveDistanceInFront = 0.6f;
    [Tooltip("If the ball hasn't reached the shooter after this many seconds, the attempt restarts.")]
    [SerializeField] private float maxPassTime = 3f;

    [Header("Cross")]
    [SerializeField] private float crossSpeed = 14f;
    [Tooltip("How high (metres) the shooter meets the ball with his head.")]
    [SerializeField] private float headHeight = 1.8f;
    [SerializeField] private ShotType headerShot;

    [Header("Solo")]
    [Tooltip("How fast the shooter runs while dribbling (metres per second).")]
    [SerializeField] private float dribbleSpeed = 6f;
    [Tooltip("Each touch sends the ball this much faster than the shooter runs.")]
    [SerializeField] private float touchSpeedMultiplier = 1.5f;
    [Tooltip("The shooter touches the ball again when it's closer than this in front of him.")]
    [SerializeField] private float touchDistance = 0.8f;

    [Header("Free kick")]
    [SerializeField] private Transform wall;
    [Tooltip("How far from the ball the wall stands (real football: 9.15 m).")]
    [SerializeField] private float wallDistance = 9.15f;
    [Tooltip("Turn the wall if it stands the wrong way (try 0 or 90).")]
    [SerializeField] private float wallYawOffset = 0f;
    [SerializeField] private ShotType freeKickShot;
    [Tooltip("Where Lessley's free kicks aim, e.g. the top corners. Leave empty to use the normal target zones.")]
    [SerializeField] private Transform[] freeKickTargetZones;

    [Header("Shot wind-up")]
    [Tooltip("Seconds from the start of the kick animation until the foot hits the ball. The ball waits at his feet this long.")]
    [SerializeField] private float kickContactDelay = 0.4f;
    [Tooltip("Same for headers. 0 = the header happens straight away.")]
    [SerializeField] private float headerContactDelay = 0f;

    [Header("Result")]
    [SerializeField] private float maxShotTime = 4f;
    [SerializeField] private SlowMotion slowMotion;
    [SerializeField] private float ballStoppedSpeed = 0.5f;
    [SerializeField] private float resultDisplayTime = 2f;

    [Header("Rival match")]
    [SerializeField] private int rivalShotsEach = 5;

    [Header("Ronald's end of the pitch")]
    [SerializeField] private Transform ronald;
    [Tooltip("The teammate who passes / crosses to Ronald. Leave empty to use the normal passer.")]
    [SerializeField] private Transform ronaldPasser;
    [Tooltip("Where Ronald shoots from when a rival day has no Ronald attempts listed.")]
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
    [Tooltip("Ronald's free kicks aim higher, so they can get over the wall.")]
    [Range(0f, 1f)] [SerializeField] private float ronaldFreeKickMinHeight = 0.5f;
    [Range(0f, 1f)] [SerializeField] private float ronaldFreeKickMaxHeight = 0.9f;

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
    private float windUpTimer;
    private bool lastAttemptWasGoal;

    private int attemptsPlayed;
    private int savesThisLevel;
    private int goalsThisLevel;

    // Today's attempts (from the season data) and the spots in the scene
    private readonly List<AttemptDefinition> lessleyAttempts = new List<AttemptDefinition>();
    private readonly List<AttemptDefinition> ronaldAttempts = new List<AttemptDefinition>();
    private readonly Dictionary<string, AttemptSpot> spotsByName = new Dictionary<string, AttemptSpot>();
    private Vector3 defaultLessleyPosition;
    private Vector3 defaultPasserPosition;
    private Vector3 defaultRonaldPasserPosition;
    private AttemptDefinition currentAttempt;
    private AttemptSpot currentSpot;
    private Vector3 dribbleEndPosition;

    // Ronald's choice for the current shot (Placement or Power)
    private ShotType ronaldChosenShot;
    private float ronaldOutsideDistance;

    // Rival match
    private bool isRivalMatch;
    private bool isRonaldsTurn;
    private bool lastShotWasRonald;
    private int rivalTurnsPlayed;
    private int lessleyRivalGoals;
    private int ronaldRivalGoals;

    // Decides when a shot has gone wide/over the goal line, so it can't count as a goal afterwards
    private readonly GoalLineJudge goalLine = new GoalLineJudge();

    private GUIStyle debugTextStyle;

    // ---------- Read by the match UI (MatchHUD) ----------
    public AttemptState State => currentState;
    public bool IsRivalMatch => isRivalMatch;
    public bool IsRonaldsTurn => isRonaldsTurn;
    public bool LastShotWasRonald => lastShotWasRonald;
    public bool LastAttemptWasGoal => lastAttemptWasGoal;
    public int RivalTurnsPlayed => rivalTurnsPlayed;
    public int TotalRivalTurnCount => TotalRivalTurns;
    public int AttemptNumber => Mathf.Min(attemptsPlayed + 1, TotalAttempts);
    public int SavesThisMatch => savesThisLevel;
    public int RivalShotNumber => Mathf.Min(rivalTurnsPlayed / 2 + 1, rivalShotsEach);
    public int RivalShotsEach => rivalShotsEach;
    public int LessleyShotsTaken => attemptsPlayed;
    public int LessleyGoals => goalsThisLevel;
    public int LessleyRivalGoals => lessleyRivalGoals;
    public int RonaldRivalGoals => ronaldRivalGoals;
    public bool RonaldWon => ronaldRivalGoals > lessleyRivalGoals;
    public bool RivalDraw => ronaldRivalGoals == lessleyRivalGoals;
    public AttemptType? CurrentAttemptType => currentAttempt == null ? null : currentAttempt.type;

    // With attempts in the season data, the list decides how many. Otherwise the difficulty level does.
    public int TotalAttempts => lessleyAttempts.Count > 0
        ? lessleyAttempts.Count
        : difficulty.CurrentLevel.attemptsInLevel;
    // ------------------------------------------------------

    private int TotalRivalTurns => rivalShotsEach * 2;

    // Whoever is shooting this turn, who passes to him, and the goal he's shooting at
    private Transform Shooter => isRonaldsTurn ? ronald : lessley;
    private Transform Passer => isRonaldsTurn && ronaldPasser != null ? ronaldPasser : passer;
    private Collider CurrentGoalZone => isRonaldsTurn ? ronaldGoalZone : goalZone;

    private bool IsFreeKick => IsAttemptType(AttemptType.FreeKick);
    private bool IsCross => IsAttemptType(AttemptType.Cross);
    private bool IsSolo => IsAttemptType(AttemptType.Solo);

    // A rival day without Ronald attempts listed: he just shoots from his spot, like before
    private bool RonaldShootsStraightAway => isRonaldsTurn && currentAttempt == null;

    private bool IsAttemptType(AttemptType type)
    {
        return currentAttempt != null && currentAttempt.type == type;
    }

    private void Start()
    {
        defaultLessleyPosition = lessley.position;
        defaultPasserPosition = passer.position;
        defaultRonaldPasserPosition = ronaldPasser != null ? ronaldPasser.position : passer.position;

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

        // Ronald and his passer only take part in rival matches
        ronald.gameObject.SetActive(isRivalMatch);

        if (ronaldPasser != null)
        {
            ronaldPasser.gameObject.SetActive(isRivalMatch);
        }

        LoadTodaysAttempts();
        PrepareNextTurn();
        AudioManager.Play(SoundEffect.Whistle);
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;
        if (topDownView != null && topDownView.IsBlocking) return;
        bool canRestartAttempt = currentState == AttemptState.WaitingToStart
                                 || currentState == AttemptState.Passing
                                 || currentState == AttemptState.Dribbling
                                 || currentState == AttemptState.WindingUp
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
                    ChooseRonaldShot(ronaldPlacementShot, placementOutsideDistance);
                }
                else if (Keyboard.current.digit2Key.wasPressedThisFrame)
                {
                    ChooseRonaldShot(ronaldPowerShot, powerOutsideDistance);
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
        switch (currentState)
        {
            case AttemptState.Passing:
                UpdatePass();
                break;

            case AttemptState.Dribbling:
                UpdateDribble();
                break;

            case AttemptState.WindingUp:
                UpdateWindUp();
                break;

            case AttemptState.Shooting:
                CheckShotResult();
                break;
        }
    }

    // ---------------- Setting up a turn ----------------

    // Reads today's attempts from the season data and finds every AttemptSpot in the scene
    private void LoadTodaysAttempts()
    {
        lessleyAttempts.Clear();
        ronaldAttempts.Clear();
        spotsByName.Clear();

        foreach (AttemptSpot spot in FindObjectsByType<AttemptSpot>())
        {
            spotsByName[spot.SpotName] = spot;
        }

        if (campaign == null)
        {
            return;
        }

        DayDefinition today = campaign.CurrentDay;

        if (today.attempts != null)
        {
            lessleyAttempts.AddRange(today.attempts);
        }

        if (isRivalMatch && today.ronaldAttempts != null)
        {
            ronaldAttempts.AddRange(today.ronaldAttempts);
        }
    }

    // Normal match: always Lessley. Rival match: Lessley and Ronald take turns, Lessley first.
    private void PrepareNextTurn()
    {
        if (slowMotion != null)
        {
            slowMotion.Cancel();
        }

        isRonaldsTurn = isRivalMatch && rivalTurnsPlayed % 2 == 1;

        MovePlayersToCurrentSpot();
        SetUpWall();

        // Free kicks, solo runs and Ronald's straight shots have no pass, so the passer isn't needed
        Passer.gameObject.SetActive(!IsFreeKick && !IsSolo && !RonaldShootsStraightAway);

        ball.PlaceAt(GetBallStartPosition());
        ResetKeepers();
        ResetPlayerAnimations();
        SetCameraFlipped(isRonaldsTurn);

        currentState = isRonaldsTurn ? AttemptState.RonaldTurn : AttemptState.WaitingToStart;
        currentShotType = null;
        TurnStarted?.Invoke();
    }

    // Moves the shooter (and his passer) to the spot of the current attempt
    private void MovePlayersToCurrentSpot()
    {
        List<AttemptDefinition> attemptList = isRonaldsTurn ? ronaldAttempts : lessleyAttempts;
        int attemptIndex = isRivalMatch ? rivalTurnsPlayed / 2 : attemptsPlayed;

        currentAttempt = attemptIndex < attemptList.Count ? attemptList[attemptIndex] : null;
        currentSpot = null;

        Vector3 shooterTarget = isRonaldsTurn ? ronaldShotSpot.position : defaultLessleyPosition;
        Vector3 passerTarget = isRonaldsTurn ? defaultRonaldPasserPosition : defaultPasserPosition;

        if (currentAttempt != null)
        {
            if (spotsByName.TryGetValue(currentAttempt.spotName, out AttemptSpot spot))
            {
                currentSpot = spot;

                if (spot.ShooterSpot != null)
                {
                    shooterTarget = spot.ShooterSpot.position;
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

        // Solo: the shooter starts at the dribble start and runs to his shooting spot
        dribbleEndPosition = shooterTarget;
        if (IsSolo && currentSpot != null && currentSpot.DribbleStartSpot != null)
        {
            shooterTarget = currentSpot.DribbleStartSpot.position;
        }

        // Keep their own height, only move them across the pitch
        Shooter.position = new Vector3(shooterTarget.x, Shooter.position.y, shooterTarget.z);
        Passer.position = new Vector3(passerTarget.x, Passer.position.y, passerTarget.z);
    }

    // Shows the wall on free kicks: between the ball and the goal being shot at, facing the ball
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
        Vector3 directionToGoal = GetFlatDirection(ballSpot, CurrentGoalZone.bounds.center);

        Vector3 wallPosition = currentSpot != null && currentSpot.WallSpot != null
            ? currentSpot.WallSpot.position
            : ballSpot + directionToGoal * wallDistance;
        wallPosition.y = wall.position.y;

        // The wall's capsules stand in a line along its own Z axis, across the shot's path
        Vector3 acrossTheShot = Vector3.Cross(Vector3.up, directionToGoal);

        wall.position = wallPosition;
        wall.rotation = Quaternion.LookRotation(acrossTheShot) * Quaternion.Euler(0f, wallYawOffset, 0f);
    }

    private Vector3 GetBallStartPosition()
    {
        if (IsFreeKick || RonaldShootsStraightAway)
        {
            return GetFreeKickBallPosition();
        }

        if (IsSolo)
        {
            return GetDribbleBallPosition();
        }

        return GetPasserBallPosition();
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

    // ---------------- Playing a turn ----------------

    // Ronald's turn: the player picks Placement or Power, then the attempt plays out
    private void ChooseRonaldShot(ShotType shotType, float outsideDistance)
    {
        ronaldChosenShot = shotType;
        ronaldOutsideDistance = outsideDistance;
        StartAttempt();
    }

    // What happens next depends on the attempt type (same for Lessley and Ronald)
    private void StartAttempt()
    {
        if (IsFreeKick || RonaldShootsStraightAway)
        {
            ShootNow();
        }
        else if (IsCross)
        {
            PlayCross();
        }
        else if (IsSolo)
        {
            currentState = AttemptState.Dribbling;
            Animate(Shooter, shooterAnimation =>
            {
                shooterAnimation.PlayRun();
                shooterAnimation.FaceTowards(dribbleEndPosition);
            });
        }
        else
        {
            PlayPass();
        }
    }

    // The ball has reached the shooter: stop it at his feet and start the kick animation.
    // The real shot happens when his foot reaches the ball (after the contact delay).
    private void ShootNow()
    {
        float contactDelay = IsCross ? headerContactDelay : kickContactDelay;

        Animate(Shooter, shooterAnimation =>
        {
            shooterAnimation.FaceTowards(CurrentGoalZone.transform);
            if (IsCross)
            {
                shooterAnimation.PlayHeader();
            }
            else
            {
                shooterAnimation.PlayKick();
            }
        });

        if (contactDelay <= 0f)
        {
            ShootTheBall();
            return;
        }

        // Ground ball: stop it where it is so it waits for the foot
        if (!IsCross)
        {
            ball.PlaceAt(ball.Position);
        }

        windUpTimer = contactDelay;
        currentState = AttemptState.WindingUp;
    }

    private void UpdateWindUp()
    {
        windUpTimer -= Time.fixedDeltaTime;
        if (windUpTimer <= 0f)
        {
            ShootTheBall();
        }
    }

    private void ShootTheBall()
    {
        if (isRonaldsTurn)
        {
            TakeRonaldShot();
        }
        else
        {
            TakeShot();
        }
    }

    private void PlaySlowMotion()
    {
        if (slowMotion != null)
        {
            slowMotion.Play();
        }
    }

    private void UpdatePass()
    {
        bool ballHasArrived = IsCross ? IsBallAtHead() : IsBallAtShooter();

        if (ballHasArrived)
        {
            ShootNow();
            return;
        }

        // A pass or cross that never reaches the shooter doesn't count: try again
        passTimer += Time.fixedDeltaTime;
        if (passTimer > maxPassTime)
        {
            PrepareNextTurn();
        }
    }

    // The shooter runs towards his shooting spot, pushing the ball ahead of him, then shoots
    private void UpdateDribble()
    {
        Vector3 toEnd = dribbleEndPosition - Shooter.position;
        toEnd.y = 0f;

        float stepThisFrame = dribbleSpeed * Time.fixedDeltaTime;

        if (toEnd.magnitude <= stepThisFrame)
        {
            Shooter.position = new Vector3(dribbleEndPosition.x, Shooter.position.y, dribbleEndPosition.z);
            ShootNow();
            return;
        }

        Vector3 runDirection = toEnd.normalized;
        Shooter.position += runDirection * stepThisFrame;

        // Touch the ball forward again when he catches up with it
        float ballDistanceAhead = Vector3.Dot(ball.Position - Shooter.position, runDirection);
        if (ballDistanceAhead < touchDistance)
        {
            Vector3 touchVelocity = runDirection * (dribbleSpeed * touchSpeedMultiplier);
            ball.Kick(touchVelocity, Vector3.zero, enableCounterSpin: false);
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
        AudioManager.Play(SoundEffect.Kick);
        Animate(Passer, passerAnimation => passerAnimation.PlayPass());
        passTimer = 0f;
        currentState = AttemptState.Passing;
    }

    // A lifted ball from the wing towards the shooter's head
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
        AudioManager.Play(SoundEffect.Kick);
        Animate(Passer, passerAnimation => passerAnimation.PlayPass());
        passTimer = 0f;
        currentState = AttemptState.Passing;
    }

    // Lessley's shot: aimed inside the goal, the player tries to make it miss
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

        goalLine.StartShot(goalZone.bounds, ball.Position);
        ball.Kick(launchVelocity, shotSpin, enableCounterSpin: true);
        AudioManager.Play(SoundEffect.Kick);
        goalkeeper.StartShot(currentTargetZone.position);

        PlaySlowMotion();
        ShotFired?.Invoke();

        shotTimer = 0f;
        currentState = AttemptState.Shooting;
    }

    // Ronald's shot: aimed outside the post of HIS goal with a slight outward curve.
    // The player curves it back in. Works from a pass, cross (header), free kick or dribble.
    private void TakeRonaldShot()
    {
        ShotType chosenShot = ronaldChosenShot != null ? ronaldChosenShot : ronaldPlacementShot;
        float outsideDistance = ronaldChosenShot != null ? ronaldOutsideDistance : placementOutsideDistance;

        // A header uses the header's speed; Placement/Power only decides how far outside he aims
        if (IsCross && headerShot != null)
        {
            currentShotType = headerShot;
        }
        else if (IsFreeKick && freeKickShot != null)
        {
            currentShotType = freeKickShot;
        }
        else
        {
            currentShotType = chosenShot;
        }

        float ronaldPower = campaign != null ? campaign.State.RonaldPower : 1f;
        float ronaldCurve = campaign != null ? campaign.State.RonaldCurve : 1f;

        Bounds goalBounds = ronaldGoalZone.bounds;
        bool goalRunsAlongZ = goalBounds.size.z > goalBounds.size.x;
        Vector3 acrossGoal = goalRunsAlongZ ? Vector3.forward : Vector3.right;
        float halfGoalWidth = (goalRunsAlongZ ? goalBounds.size.z : goalBounds.size.x) / 2f;

        float side = Random.value < 0.5f ? -1f : 1f;
        float heightFraction = IsFreeKick
            ? Random.Range(ronaldFreeKickMinHeight, ronaldFreeKickMaxHeight)
            : Random.Range(ronaldMinHeight, ronaldMaxHeight);

        Vector3 targetPoint = goalBounds.center + acrossGoal * (side * (halfGoalWidth + outsideDistance));
        targetPoint.y = goalBounds.min.y + goalBounds.size.y * heightFraction;

        // Find which spin direction curves the ball away from the goal
        Vector3 shotDirection = GetFlatDirection(ball.Position, targetPoint);
        Vector3 outwardDirection = acrossGoal * side;
        Vector3 curveFromPositiveSpin = Vector3.Cross(Vector3.up, shotDirection);
        float outwardSpinSign = Mathf.Sign(Vector3.Dot(curveFromPositiveSpin, outwardDirection));
        Vector3 shotSpin = Vector3.up * (ronaldOutwardSpin * outwardSpinSign);

        float shotSpeed = currentShotType.shotSpeed * ronaldPower;

        Vector3 launchVelocity = ShotAimSolver.SolveLaunchVelocity(
            ball.Settings,
            ball.Position,
            targetPoint,
            shotSpeed,
            shotSpin,
            Time.fixedDeltaTime);

        goalLine.StartShot(ronaldGoalZone.bounds, ball.Position);
        ball.Kick(launchVelocity, shotSpin, enableCounterSpin: true,
            counterSpinMultiplier: ronaldCurveControl * ronaldCurve,
            maxCounterSpin: ronaldMaxCurveIn * ronaldCurve);
        AudioManager.Play(SoundEffect.Kick);
        ronaldGoalkeeper.StartTrackingShot(rivalKeeperSpeedMultiplier, rivalKeeperExtraDelay);

        PlaySlowMotion();
        ShotFired?.Invoke();

        shotTimer = 0f;
        currentState = AttemptState.Shooting;
    }

    // ---------------- Results ----------------

    private void CheckShotResult()
    {
        shotTimer += Time.fixedDeltaTime;

        // Once the ball has gone wide or over the goal line it's a miss,
        // even if it bounces off the stands and rolls into the back of the net
        bool shotHasMissed = goalLine.HasMissed(ball.Position);

        if (!shotHasMissed && CurrentGoalZone.bounds.Contains(ball.Position))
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
        Animate(Shooter, shooterAnimation =>
        {
            if (wasGoal)
            {
                shooterAnimation.PlayCelebrate();
            }
            else
            {
                shooterAnimation.PlayDisappointed();
            }
        });

        if (wasGoal)
        {
            AudioManager.Play(SoundEffect.NetHit);
            AudioManager.Play(SoundEffect.CrowdCheer);
        }
        else
        {
            AudioManager.Play(SoundEffect.CrowdGroan);
        }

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
            PrepareNextTurn();
            return;
        }

        AudioManager.Play(SoundEffect.Whistle);
        currentState = AttemptState.MatchOver;
    }

    // A draw counts as a loss: Ronald has to score more than Lessley
    private void EndRivalMatch()
    {
        if (campaign != null)
        {
            campaign.State.RecordRivalMatch(RonaldWon);
        }

        AudioManager.Play(SoundEffect.Whistle);
        currentState = AttemptState.MatchOver;
    }
    
    // Called by the match report's Continue button
    public void ContinueToNextDay()
    {
        if (currentState == AttemptState.MatchOver)
        {
            GoToNextDay();
        }
    }

    private void GoToNextDay()
    {
        if (campaign != null)
        {
            campaign.FinishMatch(RonaldWon);
        }
        else
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    // ---------------- Animations ----------------

    // Runs an animation command on a player, if he has a PlayerAnimation (the capsules don't)
    private static void Animate(Transform player, System.Action<PlayerAnimation> command)
    {
        if (player == null)
        {
            return;
        }

        PlayerAnimation playerAnimation = player.GetComponent<PlayerAnimation>();
        if (playerAnimation != null)
        {
            command(playerAnimation);
        }
    }

    // New turn: everyone stands, the shooter watches the ball, the passer looks at the shooter
    private void ResetPlayerAnimations()
    {
        Animate(Shooter, shooterAnimation =>
        {
            shooterAnimation.PlayIdle();
            shooterAnimation.FaceTowards(ball.transform);
        });

        Animate(Passer, passerAnimation =>
        {
            passerAnimation.PlayIdle();
            passerAnimation.FaceTowards(Shooter);
        });
    }

    // ---------------- Positions ----------------

    private bool IsBallAtShooter()
    {
        return Vector3.Distance(ball.Position, GetReceivePoint()) <= receiveRadius;
    }

    private bool IsBallAtHead()
    {
        return Vector3.Distance(ball.Position, GetHeadPoint()) <= receiveRadius;
    }

    private Vector3 GetPasserBallPosition()
    {
        Vector3 directionToShooter = GetFlatDirection(Passer.position, Shooter.position);
        Vector3 ballSpot = Passer.position + directionToShooter * 0.6f;
        ballSpot.y = ball.Settings.ballRadius;
        return ballSpot;
    }

    // Free kick (or a straight shot): the ball lies just in front of the shooter, towards the goal
    private Vector3 GetFreeKickBallPosition()
    {
        Vector3 directionToGoal = GetFlatDirection(Shooter.position, CurrentGoalZone.bounds.center);
        Vector3 ballSpot = Shooter.position + directionToGoal * reciveDistanceInFront;
        ballSpot.y = ball.Settings.ballRadius;
        return ballSpot;
    }

    // Solo: the ball starts at the shooter's feet, in the direction he's going to run
    private Vector3 GetDribbleBallPosition()
    {
        Vector3 runDirection = GetFlatDirection(Shooter.position, dribbleEndPosition);
        Vector3 ballSpot = Shooter.position + runDirection * reciveDistanceInFront;
        ballSpot.y = ball.Settings.ballRadius;
        return ballSpot;
    }

    private Vector3 GetReceivePoint()
    {
        Vector3 directionToPasser = GetFlatDirection(Shooter.position, Passer.position);
        Vector3 recivePoint = Shooter.position + directionToPasser * reciveDistanceInFront;
        recivePoint.y = ball.Settings.ballRadius;
        return recivePoint;
    }

    // Cross: the ball is met at head height, just in front of the shooter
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

    // Developer info only (F1). The real interface is MatchHUD.
    private void OnGUI()
    {
        if (!DebugText.Show)
        {
            return;
        }

        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 28 };
        }

        string shooterName = isRonaldsTurn ? "Ronald" : "Lessley";
        string attemptInfo = currentAttempt != null ? $"{currentAttempt.type} @ {currentAttempt.spotName}" : "Default spot";
        string shotInfo = currentShotType != null && currentTargetZone != null
            ? $"{currentShotType.displayName} -> {currentTargetZone.name}"
            : "";

        GUI.Label(new Rect(20, 70, 1600, 40), $"{shooterName}  |  State: {currentState}  |  {attemptInfo}  |  {shotInfo}", debugTextStyle);
    }
}