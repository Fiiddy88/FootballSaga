using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// The match interface: attempt info, score (rival days), big result messages,
// prompts, Ronald's shot choice and the spin indicator. Reads everything from
// AttemptSequence and BallController, so the game logic doesn't need to know about the UI.
public class MatchHUD : MonoBehaviour
{
    [Header("Sources")]
    [SerializeField] private AttemptSequence attemptSequence;
    [SerializeField] private BallController ball;

    [Header("Top")]
    [SerializeField] private GameObject scorePanel;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text infoText;

    [Header("Centre")]
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text subMessageText;
    [Tooltip("How big a new message starts before shrinking to normal size.")]
    [SerializeField] private float messagePopScale = 1.4f;
    [SerializeField] private float messagePopSpeed = 8f;

    [Header("Bottom")]
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private GameObject ronaldChoicePanel;

    [Header("Spin indicator")]
    [SerializeField] private GameObject spinPanel;
    [Tooltip("The small 3D football filmed by the preview camera.")]
    [SerializeField] private Transform spinPreviewBall;
    [Tooltip("How fast the preview ball turns compared with the real spin (1 = real speed).")]
    [SerializeField] private float previewSpinSpeed = 0.5f;
    [SerializeField] private Image swipeLeftArrow;
    [SerializeField] private Image swipeRightArrow;
    [Tooltip("Blue arrow: swipe this way.")]
    [SerializeField] private Sprite arrowNormalSprite;
    [Tooltip("Red arrow: you swiped the wrong way and are locked for a moment.")]
    [SerializeField] private Sprite arrowLockedSprite;
    [SerializeField] private Image counterFill;
    [Tooltip("Optional text shown while locked.")]
    [SerializeField] private GameObject lockedText;

    private string shownMessage = "";

    private AttemptSequence.AttemptState State => attemptSequence.State;

    private void Update()
    {
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            DebugText.Show = !DebugText.Show;
        }

        UpdateTop();
        UpdateCentre();
        UpdateBottom();
        UpdateSpinIndicator();
    }

    private void UpdateTop()
    {
        bool isRival = attemptSequence.IsRivalMatch;
        scorePanel.SetActive(isRival);

        if (isRival)
        {
            scoreText.text = $"{attemptSequence.LessleyRivalGoals} - {attemptSequence.RonaldRivalGoals}";
        }

        if (State == AttemptSequence.AttemptState.SeasonOver)
        {
            infoText.text = "";
            return;
        }

        if (isRival)
        {
            string shooter = attemptSequence.IsRonaldsTurn ? "RONALD" : "LESSLEY";
            infoText.text = $"SHOT {attemptSequence.RivalShotNumber}/{attemptSequence.RivalShotsEach} - {shooter}";
        }
        else
        {
            string typeLabel = GetAttemptTypeLabel();
            string typeText = typeLabel.Length > 0 ? $" - {typeLabel}" : "";
            infoText.text = $"ATTEMPT {attemptSequence.AttemptNumber}/{attemptSequence.TotalAttempts}{typeText}";
        }
    }

    private void UpdateCentre()
    {
        string message = "";
        string subMessage = "";

        switch (State)
        {
            case AttemptSequence.AttemptState.ShowingResult:
                if (attemptSequence.LastShotWasRonald)
                {
                    message = attemptSequence.LastAttemptWasGoal ? "RONALD SCORES!" : "RONALD MISSES...";
                }
                else
                {
                    message = attemptSequence.LastAttemptWasGoal ? "LESSLEY SCORES..." : "SAVED!";
                }

                break;

            case AttemptSequence.AttemptState.MatchOver:
                if (attemptSequence.IsRivalMatch)
                {
                    if (attemptSequence.RonaldWon)
                    {
                        message = "RONALD WINS!";
                    }
                    else if (attemptSequence.RivalDraw)
                    {
                        message = "DRAW...";
                        subMessage = "Not good enough.";
                    }
                    else
                    {
                        message = "LESSLEY WINS...";
                    }
                }
                else
                {
                    message = "FULL TIME";
                    subMessage = $"You stopped {attemptSequence.SavesThisMatch} of {attemptSequence.TotalAttempts}";
                }

                break;

            case AttemptSequence.AttemptState.SeasonOver:
                message = "SEASON OVER";
                break;
        }

        // A new message "pops" in big and shrinks to normal size
        if (message != shownMessage)
        {
            shownMessage = message;
            messageText.text = message;

            if (message.Length > 0)
            {
                messageText.rectTransform.localScale = Vector3.one * messagePopScale;
            }
        }

        messageText.rectTransform.localScale = Vector3.Lerp(
            messageText.rectTransform.localScale,
            Vector3.one,
            messagePopSpeed * Time.deltaTime);

        subMessageText.text = subMessage;
    }

    private void UpdateBottom()
    {
        ronaldChoicePanel.SetActive(State == AttemptSequence.AttemptState.RonaldTurn);

        promptText.text = State switch
        {
            AttemptSequence.AttemptState.WaitingToStart => "Press SPACE to start",
            AttemptSequence.AttemptState.Passing => attemptSequence.CurrentAttemptType == AttemptType.Cross
                ? "Here comes the cross..."
                : "Here comes the pass...",
            AttemptSequence.AttemptState.Dribbling => "Lessley is on the run...",
            AttemptSequence.AttemptState.Shooting => attemptSequence.IsRonaldsTurn
                ? "Swipe to curve it IN!"
                : "Swipe to stop the shot!",
            AttemptSequence.AttemptState.RonaldTurn => "Choose Ronald's shot",
            AttemptSequence.AttemptState.MatchOver => "Press SPACE to continue",
            _ => ""
        };
    }

    // A live 3D ball spinning with the real shot, an arrow showing which way to swipe,
    // and a bar showing how much counter-spin has been built up
    private void UpdateSpinIndicator()
    {
        bool showIndicator = State == AttemptSequence.AttemptState.Shooting && ball.CounterSpinEnabled;
        spinPanel.SetActive(showIndicator);

        if (!showIndicator)
        {
            return;
        }

        float spinDegreesThisFrame = ball.CurrentSpin * Mathf.Rad2Deg * previewSpinSpeed * Time.deltaTime;
        spinPreviewBall.Rotate(Vector3.up, spinDegreesThisFrame, Space.World);

        bool swipeRight = ball.CorrectSwipeIsRight;
        swipeRightArrow.gameObject.SetActive(swipeRight);
        swipeLeftArrow.gameObject.SetActive(!swipeRight);

        Sprite arrowSprite = ball.IsLockedOut ? arrowLockedSprite : arrowNormalSprite;
        swipeRightArrow.sprite = arrowSprite;
        swipeLeftArrow.sprite = arrowSprite;

        counterFill.fillAmount = ball.CounterLimit > 0f ? ball.CounterAmount / ball.CounterLimit : 0f;

        if (lockedText != null)
        {
            lockedText.SetActive(ball.IsLockedOut);
        }
    }

    private string GetAttemptTypeLabel()
    {
        return attemptSequence.CurrentAttemptType switch
        {
            AttemptType.Pass => "PASS",
            AttemptType.FreeKick => "FREE KICK",
            AttemptType.Cross => "CROSS",
            AttemptType.Solo => "SOLO RUN",
            _ => ""
        };
    }
}