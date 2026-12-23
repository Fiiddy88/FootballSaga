using UnityEngine;

// Plays a player's animations and turns him to face something.
// Put this on the player object (e.g. TestLessley). The Animator is on his Model child.
// AttemptSequence calls these methods; the player itself has no logic.
public class PlayerAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;

    [Header("Blending")]
    [Tooltip("How long (0-1 of the next animation) one animation blends into the next.")]
    [SerializeField] private float crossFadeTime = 0.1f;

    [Header("Where each animation starts (0 = beginning, 1 = end)")]
    [Tooltip("Starts the kick partway into the swing, so the foot meets the ball when the code kicks it.")]
    [SerializeField] private float kickStartTime = 0.3f;
    [SerializeField] private float passStartTime = 0.3f;
    [SerializeField] private float headerStartTime = 0.3f;

    [Header("Turning")]
    [Tooltip("How fast he turns to face something (degrees per second).")]
    [SerializeField] private float turnSpeed = 720f;

    private const string IdleState = "Idle";
    private const string RunState = "Run";
    private const string KickState = "Kick";
    private const string PassState = "Pass";
    private const string HeaderState = "Header";
    private const string CelebrateState = "Celebrate";
    private const string DisappointedState = "Disappointed";

    private Transform lookTargetObject;
    private Vector3 lookTargetPoint;
    private bool hasLookTarget;

    public void PlayIdle() => PlayState(IdleState, 0f);
    public void PlayRun() => PlayState(RunState, 0f);
    public void PlayKick() => PlayState(KickState, kickStartTime);
    public void PlayPass() => PlayState(PassState, passStartTime);
    public void PlayHeader() => PlayState(HeaderState, headerStartTime);
    public void PlayCelebrate() => PlayState(CelebrateState, 0f);
    public void PlayDisappointed() => PlayState(DisappointedState, 0f);

    // Keep turning towards a moving object (e.g. the ball)
    public void FaceTowards(Transform target)
    {
        lookTargetObject = target;
        hasLookTarget = target != null;
    }

    // Turn towards a fixed point (e.g. where he's running to)
    public void FaceTowards(Vector3 point)
    {
        lookTargetObject = null;
        lookTargetPoint = point;
        hasLookTarget = true;
    }

    private void PlayState(string stateName, float startTime)
    {
        if (animator == null)
        {
            return;
        }

        animator.CrossFade(stateName, crossFadeTime, 0, startTime);
    }

    private void Update()
    {
        if (!hasLookTarget)
        {
            return;
        }

        Vector3 targetPosition = lookTargetObject != null ? lookTargetObject.position : lookTargetPoint;
        Vector3 directionToTarget = targetPosition - transform.position;
        directionToTarget.y = 0f;

        if (directionToTarget.sqrMagnitude < 0.01f)
        {
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(directionToTarget);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
    }
}