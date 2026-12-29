using UnityEngine;
using UnityEngine.UI;

// The swipe helper on its own (for scenes without AttemptSequence, like the tutorial):
// a 3D ball spinning with the shot, an arrow showing which way to swipe,
// and a bar showing how much counter-spin has been built up.
// Shows itself whenever the ball accepts the player's swipe.
public class SpinIndicator : MonoBehaviour
{
    [SerializeField] private BallController ball;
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

    private void Update()
    {
        bool showIndicator = ball.CounterSpinEnabled;
        spinPanel.SetActive(showIndicator);

        if (!showIndicator)
        {
            return;
        }

        if (spinPreviewBall != null)
        {
            float spinDegreesThisFrame = ball.CurrentSpin * Mathf.Rad2Deg * previewSpinSpeed * Time.deltaTime;
            spinPreviewBall.Rotate(Vector3.up, spinDegreesThisFrame, Space.World);
        }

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
}