using UnityEngine;

// A background player: stands in his spot watching the ball.
// When a shot is fired he jogs a few metres towards the ball.
// When the next attempt starts he jogs back to his spot (no snapping).
// Purely visual (no collider), so he never affects play.
[RequireComponent(typeof(PlayerAnimation))]
public class ExtraPlayer : MonoBehaviour
{
    private enum ExtraState
    {
        Standing,
        WaitingToReact,
        Chasing,
        Returning
    }

    [SerializeField] private Transform ball;

    [Header("Movement")]
    [Tooltip("How far (metres) he jogs towards the ball after a shot.")]
    [SerializeField] private float chaseDistance = 3f;
    [Tooltip("Jogging speed (metres per second).")]
    [SerializeField] private float jogSpeed = 3f;
    [Tooltip("Random delay (seconds) before he reacts, so they don't all start at once.")]
    [SerializeField] private float maxReactionDelay = 0.3f;

    private PlayerAnimation playerAnimation;
    private Vector3 homePosition;
    private ExtraState state = ExtraState.Standing;
    private float distanceJogged;
    private float reactionTimer;

    private void Awake()
    {
        playerAnimation = GetComponent<PlayerAnimation>();
        homePosition = transform.position;

        // A prefab can't keep a link to the scene's ball, so find it if it's missing
        if (ball == null)
        {
            BallController sceneBall = FindAnyObjectByType<BallController>();
            if (sceneBall != null)
            {
                ball = sceneBall.transform;
            }
        }
    }

    private void OnEnable()
    {
        AttemptSequence.TurnStarted += JogBackToSpot;
        AttemptSequence.ShotFired += ReactToShot;
    }

    private void OnDisable()
    {
        AttemptSequence.TurnStarted -= JogBackToSpot;
        AttemptSequence.ShotFired -= ReactToShot;
    }

    private void Start()
    {
        StandAndWatch();
    }

    private void Update()
    {
        switch (state)
        {
            case ExtraState.WaitingToReact:
                reactionTimer -= Time.deltaTime;
                if (reactionTimer <= 0f)
                {
                    StartChasing();
                }

                break;

            case ExtraState.Chasing:
                UpdateChase();
                break;

            case ExtraState.Returning:
                UpdateReturn();
                break;
        }
    }

    private void ReactToShot()
    {
        reactionTimer = Random.Range(0f, maxReactionDelay);
        state = ExtraState.WaitingToReact;
    }

    private void StartChasing()
    {
        distanceJogged = 0f;
        state = ExtraState.Chasing;
        playerAnimation.PlayRun();
    }

    private void UpdateChase()
    {
        if (ball == null)
        {
            StandAndWatch();
            return;
        }

        Vector3 directionToBall = ball.position - transform.position;
        directionToBall.y = 0f;
        directionToBall.Normalize();

        float stepThisFrame = jogSpeed * Time.deltaTime;
        transform.position += directionToBall * stepThisFrame;
        playerAnimation.FaceTowards(transform.position + directionToBall);
        distanceJogged += stepThisFrame;

        if (distanceJogged >= chaseDistance)
        {
            StandAndWatch();
        }
    }

    private void JogBackToSpot()
    {
        Vector3 toHome = homePosition - transform.position;
        toHome.y = 0f;

        // Already home: just stand
        if (toHome.magnitude < 0.05f)
        {
            StandAndWatch();
            return;
        }

        state = ExtraState.Returning;
        playerAnimation.PlayRun();
        playerAnimation.FaceTowards(homePosition);
    }

    private void UpdateReturn()
    {
        Vector3 toHome = homePosition - transform.position;
        toHome.y = 0f;

        float stepThisFrame = jogSpeed * Time.deltaTime;

        if (toHome.magnitude <= stepThisFrame)
        {
            transform.position = new Vector3(homePosition.x, transform.position.y, homePosition.z);
            StandAndWatch();
            return;
        }

        transform.position += toHome.normalized * stepThisFrame;
    }

    private void StandAndWatch()
    {
        state = ExtraState.Standing;
        playerAnimation.PlayIdle();

        if (ball != null)
        {
            playerAnimation.FaceTowards(ball);
        }
    }
}