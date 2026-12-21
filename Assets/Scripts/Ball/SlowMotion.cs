using UnityEngine;

// Slows time down right after a shot so the player can see where to swipe.
// Works together with the pause menu: while paused, time is 0, and the slow motion
// continues where it left off when the game resumes.
public class SlowMotion : MonoBehaviour
{
    [SerializeField] private float slowTimeScale = 0.3f;
    [Tooltip("How long (real seconds) it stays slow.")]
    [SerializeField] private float slowDuration = 0.7f;
    [Tooltip("How long (real seconds) it takes to get back to normal speed.")]
    [SerializeField] private float recoverDuration = 0.4f;

    private float defaultFixedDeltaTime;
    private float effectTimer;
    private float currentScale = 1f;
    private bool isPlaying;

    private void Awake()
    {
        defaultFixedDeltaTime = Time.fixedDeltaTime;
    }

    public void Play()
    {
        effectTimer = 0f;
        isPlaying = true;
        currentScale = slowTimeScale;
        Apply();
    }

    public void Cancel()
    {
        isPlaying = false;
        currentScale = 1f;
        Apply();
    }

    private void Update()
    {
        if (!isPlaying || PauseMenu.IsPaused)
        {
            return;
        }

        effectTimer += Time.unscaledDeltaTime;

        if (effectTimer <= slowDuration)
        {
            currentScale = slowTimeScale;
        }
        else
        {
            float recoverProgress = (effectTimer - slowDuration) / recoverDuration;

            if (recoverProgress >= 1f)
            {
                currentScale = 1f;
                isPlaying = false;
            }
            else
            {
                currentScale = Mathf.Lerp(slowTimeScale, 1f, recoverProgress);
            }
        }

        Apply();
    }

    // Sets the game speed: 0 while paused, otherwise the slow motion speed (or normal)
    public void Apply()
    {
        float scale = PauseMenu.IsPaused ? 0f : currentScale;
        Time.timeScale = scale;

        // Physics steps must never be 0, so only scale them while the game is running
        if (scale > 0f)
        {
            Time.fixedDeltaTime = defaultFixedDeltaTime * scale;
        }
    }

    private void OnDisable()
    {
        Time.timeScale = 1f;
        Time.fixedDeltaTime = defaultFixedDeltaTime;
    }
}