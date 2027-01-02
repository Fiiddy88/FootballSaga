using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// The tutorial: Ronald tests his trick ball at the training ground.
// Ronald, his passer and a keeper (plus Lessley and his passer for lesson 1). Each lesson has a coach text:
//   Make it miss       - LESSLEY shoots AT goal, the player swipes against the curve so it misses
//   Bend it in         - Ronald shoots WIDE, the player swipes to curve it into the goal
//   Choose and bend    - the player picks Placement (1) or Power (2) first, then bends it in
// A failed lesson is repeated (up to a few tries, then it moves on so nobody gets stuck).
public class TutorialDirector : MonoBehaviour
{
    public enum LessonType
    {
        MakeItMiss,
        BendItIn,
        ChooseAndBendItIn
    }

    [System.Serializable]
    public class Lesson
    {
        public string title;
        public LessonType type;
        [Tooltip("Lessley (and his passer) take this lesson's shot instead of Ronald. Used for Make it miss.")]
        public bool lessleyShoots;
        [TextArea(2, 4)] public string introText;
        [TextArea(2, 4)] public string successText;
        [TextArea(2, 4)] public string failText;
    }

    private enum TutorialState
    {
        ShowingIntro,
        ChoosingShot,
        Passing,
        WindingUp,
        Shooting,
        ShowingResult,
        Finished
    }

    [Header("Lessons")]
    [SerializeField] private Lesson[] lessons =
    {
        new Lesson
        {
            title = "LESSON 1 - MAKE IT MISS",
            type = LessonType.MakeItMiss,
            lessleyShoots = true,
            introText = "Lessley is shooting with Ronald's trick ball. When the shot curves, swipe the mouse the way the arrow shows to bend it the other way. Make Lessley MISS.",
            successText = "He missed! That's what you'll do to Lessley all season.",
            failText = "It went in. Swipe the way the arrow points, as soon as the shot is taken. Try again!"
        },
        new Lesson
        {
            title = "LESSON 2 - BEND IT IN",
            type = LessonType.BendItIn,
            introText = "Now the other way round. Ronald shoots wide on purpose. Swipe to curve it back INTO the goal.",
            successText = "Goal! That's how Ronald scores in the rival matches.",
            failText = "Just wide. Swipe a bit earlier, and keep swiping until the bar fills up."
        },
        new Lesson
        {
            title = "LESSON 3 - PLACEMENT OR POWER",
            type = LessonType.ChooseAndBendItIn,
            introText = "In rival matches you pick the shot. Placement goes wider but is easier to bend. Power is closer but faster. Press 1 or 2, then bend it in!",
            successText = "Perfect. You're ready. Time to ruin Lessley's season...",
            failText = "Missed. Try the other shot type and see which one suits you."
        }
    };

    [Header("Final screen")]
    [SerializeField] private string finishedTitle = "TRAINING COMPLETE";
    [TextArea(2, 4)]
    [SerializeField] private string finishedText = "The trick ball works. Lessley has no idea what's coming...";
    [SerializeField] private string finishedPrompt = "Press SPACE to begin the season";

    [Tooltip("After this many failed tries, the lesson moves on anyway.")]
    [SerializeField] private int maxTriesPerLesson = 3;

    [Header("Players and ball")]
    [SerializeField] private BallController ball;
    [SerializeField] private Transform ronald;
    [SerializeField] private Transform passer;

    [Tooltip("Lessley and his passer, used in lessons with 'Lessley Shoots' ticked. They take Ronald's and the passer's spots.")]
    [SerializeField] private Transform lessley;
    [SerializeField] private Transform lessleyPasser;
    [SerializeField] private GoalKeeperController keeper;
    [SerializeField] private BallCameraFollow cameraFollow;
    [Tooltip("Tick if the camera must look the other way to see Ronald's goal (as on Ronald's turns in a match).")]
    [SerializeField] private bool flipCamera = true;
    [SerializeField] private SlowMotion slowMotion;

    [Header("The goal")]
    [SerializeField] private Collider goalZone;
    [Tooltip("Target zones INSIDE the goal (for the Make it miss shots).")]
    [SerializeField] private Transform[] goalTargetZones;

    [Header("Shots")]
    [SerializeField] private ShotType placementShot;
    [SerializeField] private ShotType powerShot;
    [SerializeField] private float passSpeed = 15f;
    [SerializeField] private float receiveRadius = 1f;
    [SerializeField] private float receiveDistanceInFront = 0.6f;
    [SerializeField] private float maxPassTime = 3f;
    [Tooltip("Seconds from the start of the kick animation until the foot hits the ball.")]
    [SerializeField] private float kickContactDelay = 0.4f;

    [Header("Bend it in (same idea as Ronald's shots in a match)")]
    [SerializeField] private float placementOutsideDistance = 1.2f;
    [SerializeField] private float powerOutsideDistance = 0.5f;
    [SerializeField] private float outwardSpin = 3f;
    [SerializeField] private float curveControl = 1.5f;
    [SerializeField] private float maxCurveIn = 25f;
    [Range(0f, 1f)] [SerializeField] private float minHeight = 0.2f;
    [Range(0f, 1f)] [SerializeField] private float maxHeight = 0.6f;
    [SerializeField] private float keeperSpeedMultiplier = 0.5f;
    [SerializeField] private float keeperExtraDelay = 0.2f;

    [Tooltip("Lesson 1 (Make it miss): should the keeper dive? Off = he stays put, so the shot is a sure goal unless the player bends it out.")]
    [SerializeField] private bool keeperDivesOnMakeItMiss = false;

    [Header("Result")]
    [SerializeField] private float maxShotTime = 4f;
    [SerializeField] private float ballStoppedSpeed = 0.5f;

    [Header("UI")]
    [Tooltip("Optional background panel behind the lesson title and coach text. Hidden together with them during the shot.")]
    [SerializeField] private GameObject lessonPanel;
    [SerializeField] private TMP_Text lessonTitleText;
    [SerializeField] private TMP_Text coachText;
    [SerializeField] private TMP_Text promptText;
    [Tooltip("Shown while the player picks Placement / Power (optional).")]
    [SerializeField] private GameObject shotChoicePanel;

    private TutorialState state;
    private int lessonIndex;
    private int failedTries;
    private bool lastShotSucceeded;
    private float passTimer;
    private float windUpTimer;
    private float shotTimer;
    private ShotType chosenShot;
    private float chosenOutsideDistance;
    private readonly GoalLineJudge goalLine = new GoalLineJudge();
    private Vector3 ronaldStartPosition;
    private Quaternion ronaldStartRotation;
    private Quaternion passerStartRotation;
    private Vector3 passerStartPosition;

    private Lesson CurrentLesson => lessons[lessonIndex];
    private bool CurrentLessonBendsIn => CurrentLesson.type != LessonType.MakeItMiss;

    private void Start()
    {
        ronaldStartPosition = ronald.position;
        passerStartPosition = passer.position;
        ronaldStartRotation = ronald.rotation;
        passerStartRotation = passer.rotation;

        if (cameraFollow != null)
        {
            cameraFollow.SetViewFlipped(flipCamera);
        }

        lessonIndex = 0;
        failedTries = 0;
        StartLessonAttempt();
    }

    private void Update()
    {
        if (PauseMenu.IsPaused)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        switch (state)
        {
            case TutorialState.ShowingIntro:
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    BeginAttempt();
                }

                break;

            case TutorialState.ChoosingShot:
                if (keyboard.digit1Key.wasPressedThisFrame)
                {
                    ChooseShot(placementShot, placementOutsideDistance);
                }
                else if (keyboard.digit2Key.wasPressedThisFrame)
                {
                    ChooseShot(powerShot, powerOutsideDistance);
                }

                break;

            case TutorialState.ShowingResult:
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    ContinueAfterResult();
                }

                break;

            case TutorialState.Finished:
                if (keyboard.spaceKey.wasPressedThisFrame)
                {
                    LeaveTutorial();
                }

                break;
        }
    }

    private void FixedUpdate()
    {
        switch (state)
        {
            case TutorialState.Passing:
                UpdatePass();
                break;

            case TutorialState.WindingUp:
                windUpTimer -= Time.fixedDeltaTime;
                if (windUpTimer <= 0f)
                {
                    TakeShot();
                }

                break;

            case TutorialState.Shooting:
                CheckShotResult();
                break;
        }
    }

    // Hooked to a Skip button (optional)
    public void SkipTutorial()
    {
        LeaveTutorial();
    }

    // ---------------- Lesson flow ----------------

    private void StartLessonAttempt()
    {
        if (slowMotion != null)
        {
            slowMotion.Cancel();
        }

        ShowCurrentPlayers();
        Shooter.SetPositionAndRotation(ronaldStartPosition, ronaldStartRotation);
        ActivePasser.SetPositionAndRotation(passerStartPosition, passerStartRotation);
        ball.PlaceAt(GetPasserBallPosition());
        keeper.ResetPosition();

        Animate(Shooter, shooterAnimation =>
        {
            shooterAnimation.PlayIdle();
            shooterAnimation.FaceTowards(ball.transform);
        });
        Animate(ActivePasser, passerAnimation =>
        {
            passerAnimation.PlayIdle();
            passerAnimation.FaceTowards(Shooter);
        });

        SetShotChoiceVisible(false);
        SetLessonTextVisible(true);
        lessonTitleText.text = CurrentLesson.title;
        coachText.text = CurrentLesson.introText;
        promptText.text = "Press SPACE to start";
        state = TutorialState.ShowingIntro;
    }

    private void BeginAttempt()
    {
        if (CurrentLesson.type == LessonType.ChooseAndBendItIn)
        {
            SetShotChoiceVisible(true);
            promptText.text = "1 = Placement     2 = Power";
            state = TutorialState.ChoosingShot;
            return;
        }

        chosenShot = placementShot;
        chosenOutsideDistance = placementOutsideDistance;
        PlayPass();
    }

    private void ChooseShot(ShotType shotType, float outsideDistance)
    {
        chosenShot = shotType;
        chosenOutsideDistance = outsideDistance;
        SetShotChoiceVisible(false);
        PlayPass();
    }

    private void ContinueAfterResult()
    {
        bool moveOn = lastShotSucceeded || failedTries >= maxTriesPerLesson;

        if (!moveOn)
        {
            StartLessonAttempt();
            return;
        }

        lessonIndex++;
        failedTries = 0;

        if (lessonIndex >= lessons.Length)
        {
            SetLessonTextVisible(true);
            lessonTitleText.text = finishedTitle;
            coachText.text = finishedText;
            promptText.text = finishedPrompt;
            state = TutorialState.Finished;
            return;
        }

        StartLessonAttempt();
    }

    private void LeaveTutorial()
    {
        state = TutorialState.Finished;

        if (slowMotion != null)
        {
            slowMotion.Cancel();
        }

        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.FinishTutorial();
        }
        else
        {
            Debug.Log("TutorialDirector: tutorial finished (no CampaignManager in this test).");
        }
    }

    // ---------------- Pass, wind-up, shot ----------------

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
        Animate(ActivePasser, passerAnimation => passerAnimation.PlayPass());

        promptText.text = "";
        SetLessonTextVisible(false);
        passTimer = 0f;
        state = TutorialState.Passing;
    }

    private void UpdatePass()
    {
        if (Vector3.Distance(ball.Position, GetReceivePoint()) <= receiveRadius)
        {
            StartWindUp();
            return;
        }

        passTimer += Time.fixedDeltaTime;
        if (passTimer > maxPassTime)
        {
            StartLessonAttempt();
        }
    }

    // The ball stops at Ronald's feet while he swings his leg
    private void StartWindUp()
    {
        Animate(Shooter, shooterAnimation =>
        {
            shooterAnimation.FaceTowards(goalZone.transform);
            shooterAnimation.PlayKick();
        });

        ball.PlaceAt(ball.Position);
        windUpTimer = kickContactDelay;
        state = TutorialState.WindingUp;
    }

    private void TakeShot()
    {
        goalLine.StartShot(goalZone.bounds, ball.Position);

        if (CurrentLessonBendsIn)
        {
            TakeShotAimedWide();
        }
        else
        {
            TakeShotAimedAtGoal();
        }

        AudioManager.Play(SoundEffect.Kick);
        if (slowMotion != null)
        {
            slowMotion.Play();
        }

        promptText.text = "SWIPE!";
        shotTimer = 0f;
        state = TutorialState.Shooting;
    }

    // Make it miss: a curling shot into the goal, the player bends it out
    private void TakeShotAimedAtGoal()
    {
        Transform targetZone = goalTargetZones[Random.Range(0, goalTargetZones.Length)];
        float spinDirection = Random.value < 0.5f ? -1f : 1f;
        Vector3 shotSpin = Vector3.up * (placementShot.sideSpin * spinDirection);

        Vector3 launchVelocity = ShotAimSolver.SolveLaunchVelocity(
            ball.Settings,
            ball.Position,
            targetZone.position,
            placementShot.shotSpeed,
            shotSpin,
            Time.fixedDeltaTime);

        ball.Kick(launchVelocity, shotSpin, enableCounterSpin: true);

        if (keeperDivesOnMakeItMiss)
        {
            keeper.StartShot(targetZone.position);
        }
    }

    // Bend it in: aimed just outside the post with a slight outward curve, the player bends it in
    private void TakeShotAimedWide()
    {
        Bounds goalBounds = goalZone.bounds;
        bool goalRunsAlongZ = goalBounds.size.z > goalBounds.size.x;
        Vector3 acrossGoal = goalRunsAlongZ ? Vector3.forward : Vector3.right;
        float halfGoalWidth = (goalRunsAlongZ ? goalBounds.size.z : goalBounds.size.x) / 2f;

        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 targetPoint = goalBounds.center + acrossGoal * (side * (halfGoalWidth + chosenOutsideDistance));
        targetPoint.y = goalBounds.min.y + goalBounds.size.y * Random.Range(minHeight, maxHeight);

        // Which spin direction curves the ball away from the goal
        Vector3 shotDirection = GetFlatDirection(ball.Position, targetPoint);
        Vector3 outwardDirection = acrossGoal * side;
        Vector3 curveFromPositiveSpin = Vector3.Cross(Vector3.up, shotDirection);
        float outwardSpinSign = Mathf.Sign(Vector3.Dot(curveFromPositiveSpin, outwardDirection));
        Vector3 shotSpin = Vector3.up * (outwardSpin * outwardSpinSign);

        Vector3 launchVelocity = ShotAimSolver.SolveLaunchVelocity(
            ball.Settings,
            ball.Position,
            targetPoint,
            chosenShot.shotSpeed,
            shotSpin,
            Time.fixedDeltaTime);

        ball.Kick(launchVelocity, shotSpin, enableCounterSpin: true,
            counterSpinMultiplier: curveControl,
            maxCounterSpin: maxCurveIn);
        keeper.StartTrackingShot(keeperSpeedMultiplier, keeperExtraDelay);
    }

    // ---------------- Result ----------------

    private void CheckShotResult()
    {
        shotTimer += Time.fixedDeltaTime;

        // Once the ball has gone wide or over, it can't become a goal (e.g. off the stands into the back of the net)
        bool shotHasMissed = goalLine.HasMissed(ball.Position);

        if (!shotHasMissed && goalZone.bounds.Contains(ball.Position))
        {
            ball.CatchInNet();
            FinishShot(wasGoal: true);
            return;
        }

        bool ballHasStopped = shotTimer > 0.5f && ball.Velocity.magnitude < ballStoppedSpeed;
        if (ballHasStopped || shotTimer > maxShotTime)
        {
            FinishShot(wasGoal: false);
        }
    }

    private void FinishShot(bool wasGoal)
    {
        // Make it miss succeeds on a miss; the bend-in lessons succeed on a goal
        lastShotSucceeded = CurrentLessonBendsIn ? wasGoal : !wasGoal;

        if (wasGoal)
        {
            AudioManager.Play(SoundEffect.NetHit);
        }

        // The shooter celebrates his own goals: Ronald when he scores, Lessley when the player fails to stop him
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

        SetLessonTextVisible(true);

        if (lastShotSucceeded)
        {
            coachText.text = CurrentLesson.successText;
            promptText.text = "Press SPACE to continue";
        }
        else
        {
            failedTries++;
            bool movingOnAnyway = failedTries >= maxTriesPerLesson;
            coachText.text = movingOnAnyway
                ? "Not quite, but you'll get the hang of it. Let's move on."
                : CurrentLesson.failText;
            promptText.text = movingOnAnyway ? "Press SPACE to continue" : "Press SPACE to try again";
        }

        state = TutorialState.ShowingResult;
    }

    // ---------------- Helpers ----------------

    // Hides the big lesson title and coach text while the ball is in play,
    // so they don't cover the shot. The prompt (SWIPE!) stays visible.
    private void SetLessonTextVisible(bool visible)
    {
        if (lessonPanel != null)
        {
            lessonPanel.SetActive(visible);
        }

        if (lessonTitleText != null)
        {
            lessonTitleText.gameObject.SetActive(visible);
        }

        if (coachText != null)
        {
            coachText.gameObject.SetActive(visible);
        }
    }

    // ---------------- Who is on the pitch ----------------

    private bool LessleyTakesThisLesson => CurrentLesson.lessleyShoots && lessley != null;

    private Transform Shooter => LessleyTakesThisLesson ? lessley : ronald;

    private Transform ActivePasser => LessleyTakesThisLesson && lessleyPasser != null ? lessleyPasser : passer;

    // Only the players of the current lesson are visible
    private void ShowCurrentPlayers()
    {
        bool lessleyOnPitch = LessleyTakesThisLesson;
        bool lessleyPasserOnPitch = lessleyOnPitch && lessleyPasser != null;

        ronald.gameObject.SetActive(!lessleyOnPitch);
        passer.gameObject.SetActive(!lessleyPasserOnPitch);

        if (lessley != null)
        {
            lessley.gameObject.SetActive(lessleyOnPitch);
        }

        if (lessleyPasser != null)
        {
            lessleyPasser.gameObject.SetActive(lessleyPasserOnPitch);
        }
    }

    private void SetShotChoiceVisible(bool visible)
    {
        if (shotChoicePanel != null)
        {
            shotChoicePanel.SetActive(visible);
        }
    }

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

    private Vector3 GetPasserBallPosition()
    {
        Vector3 directionToShooter = GetFlatDirection(ActivePasser.position, Shooter.position);
        Vector3 ballSpot = ActivePasser.position + directionToShooter * 0.6f;
        ballSpot.y = ball.Settings.ballRadius;
        return ballSpot;
    }

    private Vector3 GetReceivePoint()
    {
        Vector3 directionToPasser = GetFlatDirection(Shooter.position, ActivePasser.position);
        Vector3 receivePoint = Shooter.position + directionToPasser * receiveDistanceInFront;
        receivePoint.y = ball.Settings.ballRadius;
        return receivePoint;
    }

    private static Vector3 GetFlatDirection(Vector3 from, Vector3 to)
    {
        Vector3 direction = to - from;
        direction.y = 0f;
        return direction.normalized;
    }
}