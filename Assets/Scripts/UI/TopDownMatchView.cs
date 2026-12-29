using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Football Manager-style 2D match view.
// Before each attempt, dots on a top-down pitch build up the attack (with commentary),
// then it cuts to the 3D attempt. Enter skips it.
// Lessley's team attacks to the right; on Ronald's turns his team attacks to the left.
public class TopDownMatchView : MonoBehaviour
{
    [SerializeField] private AttemptSequence attemptSequence;

    [Header("UI")]
    [Tooltip("The whole view (dim background + pitch). Hidden when not playing.")]
    [SerializeField] private GameObject viewPanel;
    [Tooltip("The pitch image. Dots are placed inside it.")]
    [SerializeField] private RectTransform pitchArea;
    [Tooltip("A UI Image (the PlayerDot sprite) used as the template for all 22 players.")]
    [SerializeField] private Image playerDotPrefab;
    [SerializeField] private RectTransform ballDot;
    [Tooltip("Ring that marks Lessley / Ronald.")]
    [SerializeField] private RectTransform shooterRing;
    [SerializeField] private TMP_Text commentaryText;

    [Header("Scoreboard")]
    [Tooltip("Team names and score, e.g. Lessley FC  1 - 0  Riverside FC")]
    [SerializeField] private TMP_Text scoreboardText;
    [Tooltip("The match clock, e.g. 23'")]
    [SerializeField] private TMP_Text clockText;
    [Tooltip("The clock runs from this minute (first attempt) to the last minute (last attempt).")]
    [SerializeField] private int firstMinute = 4;
    [SerializeField] private int lastMinute = 88;
    [Tooltip("How long (seconds) the clock takes to tick up to this attempt's minute.")]
    [SerializeField] private float clockTickDuration = 3f;

    [Header("Skipping")]
    [Tooltip("Untick to always play the build-up to the end.")]
    [SerializeField] private bool canSkip = true;

    [Header("Pitch image")]
    [Tooltip("The dark frame around the playing area, as a fraction of the image (TopDownPitch.png: 0.126 / 0.069).")]
    [SerializeField] private float pitchInsetX = 0.126f;
    [SerializeField] private float pitchInsetY = 0.069f;

    [Header("Timing (seconds)")]
    [SerializeField] private float passDuration = 0.7f;
    [SerializeField] private float pauseBetweenPasses = 0.15f;
    [SerializeField] private float finalMoveDuration = 1.0f;
    [SerializeField] private float finalHoldTime = 1.1f;

    [Header("Movement")]
    [Tooltip("How far up the pitch (fraction of its length) the attacking team pushes during the build-up.")]
    [SerializeField] private float attackPush = 0.14f;
    [Tooltip("How far the defending team drops back.")]
    [SerializeField] private float defenceDropBack = 0.07f;
    [Tooltip("How much the defenders shift towards the ball's side.")]
    [SerializeField] private float defenceSlide = 0.12f;

    [Header("Fallback colours (if there's no KitManager)")]
    [SerializeField] private Color attackingFallbackColor = new Color(0.2f, 0.4f, 0.9f);
    [SerializeField] private Color defendingFallbackColor = new Color(0.9f, 0.25f, 0.2f);
    [SerializeField] private Color keeperFallbackColor = new Color(0.3f, 0.9f, 0.3f);

    // Positions as fractions of the pitch: x = 0 own goal, 1 = the goal being attacked; y = 0 bottom, 1 top.
    // Attacking team in a 4-3-3.
    private static readonly Vector2[] AttackingFormation =
    {
        new Vector2(0.05f, 0.5f),                                                   // 0 keeper
        new Vector2(0.24f, 0.14f), new Vector2(0.21f, 0.38f),
        new Vector2(0.21f, 0.62f), new Vector2(0.24f, 0.86f),                       // 1-4 defenders
        new Vector2(0.44f, 0.27f), new Vector2(0.40f, 0.5f), new Vector2(0.44f, 0.73f), // 5-7 midfield
        new Vector2(0.68f, 0.16f),                                                  // 8 right winger
        new Vector2(0.70f, 0.5f),                                                   // 9 striker (Lessley / Ronald)
        new Vector2(0.68f, 0.84f)                                                   // 10 left winger
    };

    // Defending team in a 4-4-2, defending the goal at x = 1.
    private static readonly Vector2[] DefendingFormation =
    {
        new Vector2(0.96f, 0.5f),                                                   // 0 keeper
        new Vector2(0.82f, 0.18f), new Vector2(0.84f, 0.4f),
        new Vector2(0.84f, 0.6f), new Vector2(0.82f, 0.82f),                        // 1-4 defenders
        new Vector2(0.64f, 0.15f), new Vector2(0.62f, 0.38f),
        new Vector2(0.62f, 0.62f), new Vector2(0.64f, 0.85f),                       // 5-8 midfield
        new Vector2(0.44f, 0.4f), new Vector2(0.44f, 0.6f)                          // 9-10 strikers
    };

    private const int KeeperIndex = 0;
    private const int ShooterIndex = 9;
    private const int RightWingerIndex = 8;
    private const int LeftWingerIndex = 10;
    private const int FoulingDefenderIndex = 2;

    private readonly List<RectTransform> attackingDots = new List<RectTransform>();
    private readonly List<RectTransform> defendingDots = new List<RectTransform>();

    // Extra offsets for single players (the shooter running, a defender making a tackle)
    private readonly Dictionary<RectTransform, Vector2> playerExtraOffset = new Dictionary<RectTransform, Vector2>();

    private Coroutine buildUpRoutine;
    private bool isPlaying;
    private int finishedOnFrame = -1;
    private bool attackIsToTheLeft;
    private float attackProgress;
    private float ballSideY = 0.5f;

    // The match clock: it ticks from the minute shown last time up to this attempt's minute
    private int displayedMinute;
    private int targetMinute;
    private float clockTimer;
    private float secondsPerMinute;

    // AttemptSequence waits while this is true. It also stays true for the frame the view closes,
    // so the Space press that skipped it doesn't also start the attempt.
    public bool IsBlocking => isPlaying || Time.frameCount == finishedOnFrame;

    private void Awake()
    {
        viewPanel.SetActive(false);
    }

    private void OnEnable()
    {
        AttemptSequence.TurnStarted += PlayBuildUp;
    }

    private void OnDisable()
    {
        AttemptSequence.TurnStarted -= PlayBuildUp;
    }

    private void Update()
    {
        if (!isPlaying || PauseMenu.IsPaused)
        {
            return;
        }

        TickClock();

        // Only Enter skips (Space starts attempts, so it would be too easy to skip by accident)
        bool enterPressed = Keyboard.current != null
                            && (Keyboard.current.enterKey.wasPressedThisFrame
                                || Keyboard.current.numpadEnterKey.wasPressedThisFrame);

        if (canSkip && enterPressed)
        {
            Finish();
        }
    }

    // ---------------- Starting and stopping ----------------

    private void PlayBuildUp()
    {
        if (buildUpRoutine != null)
        {
            StopCoroutine(buildUpRoutine);
        }

        viewPanel.SetActive(true);
        isPlaying = true;
        attackIsToTheLeft = attemptSequence.IsRonaldsTurn;

        CreateDotsIfNeeded();
        ColourTeams();
        playerExtraOffset.Clear();
        attackProgress = 0f;
        ballSideY = 0.5f;
        PlaceEveryone();
        UpdateScoreboard();

        buildUpRoutine = StartCoroutine(BuildUpSequence());
    }

    private void Finish()
    {
        if (buildUpRoutine != null)
        {
            StopCoroutine(buildUpRoutine);
            buildUpRoutine = null;
        }

        displayedMinute = targetMinute;
        ShowClock();

        viewPanel.SetActive(false);
        isPlaying = false;
        finishedOnFrame = Time.frameCount;
    }

    // ---------------- The build-up ----------------

    private IEnumerator BuildUpSequence()
    {
        string shooterName = attemptSequence.IsRonaldsTurn ? "Ronald" : "Lessley";
        string attackingTeam = GetTeamName(attacking: true);
        AttemptType attemptType = attemptSequence.CurrentAttemptType ?? AttemptType.Pass;

        // Who the ball goes through on the way up: a defender, a midfielder, then a winger or midfielder
        int firstPasser = Random.Range(1, 5);
        int secondPasser = Random.Range(5, 8);
        bool buildDownTheRight = Random.value < 0.5f;
        int widePlayer = buildDownTheRight ? RightWingerIndex : LeftWingerIndex;

        int ballCarrier = firstPasser;
        PlaceBallAt(attackingDots[ballCarrier]);
        commentaryText.text = $"{attackingTeam} build from the back...";
        yield return Wait(0.6f);

        yield return Pass(ballCarrier, secondPasser, 0.35f);
        ballCarrier = secondPasser;
        commentaryText.text = "...it's worked into midfield...";
        yield return Wait(pauseBetweenPasses);

        switch (attemptType)
        {
            case AttemptType.Cross:
                yield return Pass(ballCarrier, widePlayer, 0.8f);
                commentaryText.text = "...out wide, he looks up...";
                yield return RunWithBall(widePlayer, new Vector2(0.13f, 0f), 0.9f);
                commentaryText.text = $"The cross comes in for {shooterName}!";
                yield return Pass(widePlayer, ShooterIndex, 1f, lofted: true);
                break;

            case AttemptType.FreeKick:
                yield return Pass(ballCarrier, ShooterIndex, 0.75f);
                commentaryText.text = $"{shooterName} turns his man...";
                yield return Tackle();
                commentaryText.text = $"Foul on {shooterName}! Free kick in a dangerous spot.";
                break;

            case AttemptType.Solo:
                yield return Pass(ballCarrier, ShooterIndex, 0.7f);
                commentaryText.text = $"{shooterName} picks it up and runs at the defence!";
                yield return RunWithBall(ShooterIndex, new Vector2(0.06f, -0.03f), 1f);
                break;

            default:
                yield return Pass(ballCarrier, widePlayer, 0.7f);
                commentaryText.text = "...switched out to the flank...";
                yield return Wait(pauseBetweenPasses);
                yield return Pass(widePlayer, ShooterIndex, 1f);
                commentaryText.text = $"...and it finds {shooterName} on the edge of the box!";
                break;
        }

        yield return Wait(finalHoldTime);
        Finish();
    }

    private IEnumerator Wait(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            PlaceEveryone();
            yield return null;
        }
    }

    // Moves the ball from one attacker to another while the teams shift up the pitch
    // progressAfterPass: how far the whole attack has moved up the pitch after this pass (0-1)
    private IEnumerator Pass(int fromIndex, int toIndex, float progressAfterPass, bool lofted = false)
    {
        RectTransform passer = attackingDots[fromIndex];
        RectTransform receiver = attackingDots[toIndex];
        float progressBefore = attackProgress;
        float elapsed = 0f;
        float duration = lofted ? passDuration * 1.4f : passDuration;
        Vector2 ballStart = passer.anchoredPosition;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);
            float smoothProgress = Mathf.SmoothStep(0f, 1f, progress);

            attackProgress = Mathf.Lerp(progressBefore, progressAfterPass, smoothProgress);
            PlaceEveryone();

            ballDot.anchoredPosition = Vector2.Lerp(ballStart, receiver.anchoredPosition, smoothProgress);
            ballSideY = ToFraction(ballDot.anchoredPosition).y;

            // A lofted ball (cross) grows in the middle of its flight, as if it's in the air
            float height = lofted ? Mathf.Sin(progress * Mathf.PI) : 0f;
            ballDot.localScale = Vector3.one * (1f + height * 0.8f);
            yield return null;
        }

        ballDot.localScale = Vector3.one;
        PlaceBallAt(receiver);
    }

    // A player carries the ball forward (dribbling) by an extra offset
    private IEnumerator RunWithBall(int playerIndex, Vector2 runOffset, float progressAfterRun)
    {
        RectTransform runner = attackingDots[playerIndex];
        float progressBefore = attackProgress;
        float elapsed = 0f;

        while (elapsed < finalMoveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / finalMoveDuration));

            attackProgress = Mathf.Lerp(progressBefore, progressAfterRun, progress);
            playerExtraOffset[runner] = runOffset * progress;
            PlaceEveryone();
            PlaceBallAt(runner);
            yield return null;
        }
    }

    // A defender steps across into the shooter
    private IEnumerator Tackle()
    {
        RectTransform shooter = attackingDots[ShooterIndex];
        RectTransform defender = defendingDots[FoulingDefenderIndex];
        float elapsed = 0f;

        while (elapsed < finalMoveDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / finalMoveDuration));

            playerExtraOffset.TryGetValue(shooter, out Vector2 shooterOffset);
            Vector2 tackleSpot = AttackingSpot(ShooterIndex) + shooterOffset + new Vector2(0.015f, 0.02f);
            playerExtraOffset[defender] = (tackleSpot - DefendingSpot(FoulingDefenderIndex)) * progress;

            PlaceEveryone();
            PlaceBallAt(shooter);
            yield return null;
        }
    }

    // ---------------- Placing the players ----------------

    // Where a player stands right now, before any extra offset (as a fraction of the pitch)
    private Vector2 AttackingSpot(int index)
    {
        Vector2 spot = AttackingFormation[index];
        if (index != KeeperIndex)
        {
            spot.x += attackPush * attackProgress;
        }

        return spot;
    }

    private Vector2 DefendingSpot(int index)
    {
        Vector2 spot = DefendingFormation[index];
        if (index != KeeperIndex)
        {
            // Defenders drop back and slide towards the side the ball is on
            spot.x += defenceDropBack * attackProgress;
            spot.y += (ballSideY - 0.5f) * defenceSlide;
        }

        return spot;
    }

    private void PlaceEveryone()
    {
        for (int index = 0; index < attackingDots.Count; index++)
        {
            PlaceDot(attackingDots[index], AttackingSpot(index));
        }

        for (int index = 0; index < defendingDots.Count; index++)
        {
            PlaceDot(defendingDots[index], DefendingSpot(index));
        }

        if (shooterRing != null && attackingDots.Count > ShooterIndex)
        {
            shooterRing.anchoredPosition = attackingDots[ShooterIndex].anchoredPosition;
        }
    }

    private void PlaceDot(RectTransform dot, Vector2 formationSpot)
    {
        if (playerExtraOffset.TryGetValue(dot, out Vector2 extraOffset))
        {
            formationSpot += extraOffset;
        }

        formationSpot.x = Mathf.Clamp01(formationSpot.x);
        formationSpot.y = Mathf.Clamp01(formationSpot.y);
        dot.anchoredPosition = ToPitchPosition(formationSpot);
    }

    private void PlaceBallAt(RectTransform player)
    {
        // The ball sits just in front of the player's feet, in the direction of attack
        float forward = attackIsToTheLeft ? -1f : 1f;
        ballDot.anchoredPosition = player.anchoredPosition + new Vector2(forward * 14f, -6f);
    }

    // Formation fraction (attacking-team view) -> position inside the pitch image
    private Vector2 ToPitchPosition(Vector2 fraction)
    {
        if (attackIsToTheLeft)
        {
            fraction.x = 1f - fraction.x;
        }

        Rect pitchRect = pitchArea.rect;
        float playableWidth = pitchRect.width * (1f - 2f * pitchInsetX);
        float playableHeight = pitchRect.height * (1f - 2f * pitchInsetY);

        return new Vector2(
            (fraction.x - 0.5f) * playableWidth,
            (fraction.y - 0.5f) * playableHeight);
    }

    // Position inside the pitch image -> formation fraction (attacking-team view)
    private Vector2 ToFraction(Vector2 pitchPosition)
    {
        Rect pitchRect = pitchArea.rect;
        float playableWidth = pitchRect.width * (1f - 2f * pitchInsetX);
        float playableHeight = pitchRect.height * (1f - 2f * pitchInsetY);

        Vector2 fraction = new Vector2(
            pitchPosition.x / playableWidth + 0.5f,
            pitchPosition.y / playableHeight + 0.5f);

        if (attackIsToTheLeft)
        {
            fraction.x = 1f - fraction.x;
        }

        return fraction;
    }

    // ---------------- Teams ----------------

    private void CreateDotsIfNeeded()
    {
        if (attackingDots.Count > 0)
        {
            return;
        }

        for (int index = 0; index < AttackingFormation.Length; index++)
        {
            attackingDots.Add(CreateDot($"Attacker {index}"));
        }

        for (int index = 0; index < DefendingFormation.Length; index++)
        {
            defendingDots.Add(CreateDot($"Defender {index}"));
        }

        // Ring and ball on top of the players
        if (shooterRing != null)
        {
            shooterRing.SetAsLastSibling();
        }

        ballDot.SetAsLastSibling();
    }

    private RectTransform CreateDot(string dotName)
    {
        Image dot = Instantiate(playerDotPrefab, pitchArea);
        dot.name = dotName;
        dot.gameObject.SetActive(true);
        RectTransform dotTransform = dot.rectTransform;
        dotTransform.anchorMin = new Vector2(0.5f, 0.5f);
        dotTransform.anchorMax = new Vector2(0.5f, 0.5f);
        return dotTransform;
    }

    private void ColourTeams()
    {
        KitTeam attackingTeam = attemptSequence.IsRonaldsTurn ? KitTeam.OtherTeam : KitTeam.LessleysTeam;
        KitTeam defendingTeam = attemptSequence.IsRonaldsTurn ? KitTeam.LessleysTeam : KitTeam.OtherTeam;

        ColourDots(attackingDots, attackingTeam, attackingFallbackColor);
        ColourDots(defendingDots, defendingTeam, defendingFallbackColor);
    }

    private void ColourDots(List<RectTransform> dots, KitTeam team, Color fallbackColor)
    {
        KitColors kit = KitManager.Instance != null ? KitManager.Instance.GetKit(team) : null;
        Color outfieldColor = kit != null ? kit.shirtColor : fallbackColor;
        Color keeperColor = kit != null ? kit.keeperShirtColor : keeperFallbackColor;

        for (int index = 0; index < dots.Count; index++)
        {
            dots[index].GetComponent<Image>().color = index == KeeperIndex ? keeperColor : outfieldColor;
        }
    }

    private string GetTeamName(bool attacking)
    {
        bool isLessleysTeam = attacking != attemptSequence.IsRonaldsTurn;
        return isLessleysTeam ? LessleysTeamName() : OtherTeamName();
    }

    private string LessleysTeamName()
    {
        return GetKitName(KitTeam.LessleysTeam, "Lessley's team");
    }

    private string OtherTeamName()
    {
        return GetKitName(KitTeam.OtherTeam, attemptSequence.IsRivalMatch ? "Ronald's team" : "The opponents");
    }

    private static string GetKitName(KitTeam team, string fallbackName)
    {
        KitColors kit = KitManager.Instance != null ? KitManager.Instance.GetKit(team) : null;
        return kit != null && !string.IsNullOrEmpty(kit.displayName) ? kit.displayName : fallbackName;
    }

    // ---------------- Scoreboard ----------------

    // Lessley's team is always on the left (they attack to the right), the other team on the right
    private void UpdateScoreboard()
    {
        int lessleysTeamGoals = attemptSequence.IsRivalMatch ? attemptSequence.LessleyRivalGoals : attemptSequence.LessleyGoals;
        int otherTeamGoals = attemptSequence.IsRivalMatch ? attemptSequence.RonaldRivalGoals : 0;

        if (scoreboardText != null)
        {
            scoreboardText.text = $"{LessleysTeamName()}   {lessleysTeamGoals} - {otherTeamGoals}   {OtherTeamName()}";
        }

        targetMinute = Mathf.Max(displayedMinute, GetMatchMinute());
        clockTimer = 0f;
        secondsPerMinute = clockTickDuration / Mathf.Max(1, targetMinute - displayedMinute);
        ShowClock();
    }

    // Moves the clock up one minute at a time, spread over clockTickDuration
    private void TickClock()
    {
        if (displayedMinute >= targetMinute)
        {
            return;
        }

        clockTimer += Time.deltaTime;
        while (clockTimer >= secondsPerMinute && displayedMinute < targetMinute)
        {
            clockTimer -= secondsPerMinute;
            displayedMinute++;
        }

        ShowClock();
    }

    private void ShowClock()
    {
        if (clockText != null)
        {
            clockText.text = $"{displayedMinute}'";
        }
    }

    // The clock moves forward with each attempt, spread evenly over the match
    private int GetMatchMinute()
    {
        int turnsPlayed = attemptSequence.IsRivalMatch ? attemptSequence.RivalTurnsPlayed : attemptSequence.LessleyShotsTaken;
        int totalTurns = attemptSequence.IsRivalMatch ? attemptSequence.TotalRivalTurnCount : attemptSequence.TotalAttempts;

        float matchProgress = totalTurns > 1 ? (float)turnsPlayed / (totalTurns - 1) : 0f;
        return Mathf.RoundToInt(Mathf.Lerp(firstMinute, lastMinute, Mathf.Clamp01(matchProgress)));
    }
}