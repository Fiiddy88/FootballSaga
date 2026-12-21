using System.Collections;
using UnityEngine;

// Slows the whole game down for a moment right after a shot, so the player can see
// which way the ball curves and react. Then eases back to normal speed.
public class SlowMotion : MonoBehaviour
{
    [Tooltip("How slow the game runs during the effect (0.3 = 30% speed).")]
    [Range(0.05f, 1f)] [SerializeField] private float slowTimeScale = 0.3f;
    [Tooltip("How long (real seconds) the game stays slow.")]
    [SerializeField] private float slowDuration = 0.7f;
    [Tooltip("How long (real seconds) it takes to speed back up.")]
    [SerializeField] private float recoverDuration = 0.4f;

    private float normalFixedDeltaTime;
    private Coroutine slowMotionRoutine;

    private void Awake()
    {
        normalFixedDeltaTime = Time.fixedDeltaTime;
    }

    public void Play()
    {
        if (slowMotionRoutine != null)
        {
            StopCoroutine(slowMotionRoutine);
        }

        slowMotionRoutine = StartCoroutine(SlowMotionRoutine());
    }

    // Back to normal speed straight away (e.g. when an attempt is restarted)
    public void Cancel()
    {
        if (slowMotionRoutine != null)
        {
            StopCoroutine(slowMotionRoutine);
            slowMotionRoutine = null;
        }

        SetTimeScale(1f);
    }

    private IEnumerator SlowMotionRoutine()
    {
        SetTimeScale(slowTimeScale);

        // Real time, so the wait isn't slowed down by the effect itself
        yield return new WaitForSecondsRealtime(slowDuration);

        float elapsed = 0f;
        while (elapsed < recoverDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / recoverDuration);
            SetTimeScale(Mathf.Lerp(slowTimeScale, 1f, progress));
            yield return null;
        }

        SetTimeScale(1f);
        slowMotionRoutine = null;
    }

    // The physics step is scaled too, so the ball moves smoothly instead of stuttering
    private void SetTimeScale(float timeScale)
    {
        Time.timeScale = timeScale;
        Time.fixedDeltaTime = normalFixedDeltaTime * timeScale;
    }

    // Safety: never leave the game stuck in slow motion (e.g. when the scene changes)
    private void OnDisable()
    {
        SetTimeScale(1f);
    }
}