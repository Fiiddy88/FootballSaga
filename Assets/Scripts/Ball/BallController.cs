using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [SerializeField] private BallSettings settings = new BallSettings();
    [SerializeField] private TrailRenderer ballTrail;
    [SerializeField] private DifficultyManager difficulty;
    
    [Header("Counter-Spin")] 
    [SerializeField] private float maxSpin = 60f;
    [SerializeField] private float mouseDeadzonePixels = 2f;
    [Tooltip("Max counter-spin = the shot's own spin times this. 0.6 = the player can take away 60% of the curve.")]
    [SerializeField] private float counterLimitFactor = 0.6f;
    [Tooltip("The player can always add at least this much counter-spin, even on shots with almost no curve.")]
    [SerializeField] private float minimumCounterLimit = 6f;
    [Tooltip("The fastest the player can reach full counter-spin, in seconds. Stops a quick flick from maxing it instantly.")]
    [SerializeField] private float minimumTimeToFullCounter = 0.4f;
    [Tooltip("Swiping the wrong way before any counter is built blocks swiping for this many seconds. Stops guessing.")]
    [SerializeField] private float wrongSwipeLockout = 0.4f;
    [Tooltip("How many pixels the wrong way (in one frame) counts as a guess.")]
    [SerializeField] private float wrongSwipePixels = 15f;
    
    [Header("Net")]
    [SerializeField] private float netStopDistance = 0.8f;
    
    private bool isCaughtInNet;
    private float netDecleration;
    
    private BallSimulation simulation;
    private bool counterSpinEnabled;
    private float shotSpinDirection;
    private float playerSpinThisShot;
    private float counterSpinMultiplier = 1f;
    private float counterLimitThisShot;
    private float lockoutTimer;
    private GUIStyle debugTextStyle;

    public BallSettings Settings => settings;
    public Vector3 Position => simulation.Position;
    public Vector3 Velocity => simulation.Velocity;
    public bool PlayerHasInterfered => playerSpinThisShot != 0f;

    // Read by the match UI (spin indicator)
    public bool CounterSpinEnabled => counterSpinEnabled;
    public float CurrentSpin => simulation.Spin.y;
    public float CounterAmount => Mathf.Abs(playerSpinThisShot);
    public float CounterLimit => counterLimitThisShot;
    public bool IsLockedOut => lockoutTimer > 0f;
    // Swiping right adds counter-spin when the shot's own spin is negative
    public bool CorrectSwipeIsRight => shotSpinDirection < 0f;

    private void Awake()
    {
        simulation = new BallSimulation(settings, transform.position);
        simulation.PlaysSounds = true;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (counterSpinEnabled)
        {
            ApplyCounterSpin();
        }
    }

    private void FixedUpdate()
    {
        simulation.Step(Time.fixedDeltaTime);
        if (isCaughtInNet)
        {
            simulation.SlowDownHorizontal(netDecleration * Time.fixedDeltaTime);
        }
        transform.position = simulation.Position;
        RotateBallVisual(Time.fixedDeltaTime);
    }

    public void PlaceAt(Vector3 newPosition)
    {
        simulation.ResetTo(newPosition);
        transform.position = newPosition;
        counterSpinEnabled = false;
        playerSpinThisShot = 0f;
        lockoutTimer = 0f;
        isCaughtInNet = false;
        
        if (ballTrail != null)
        {
            ballTrail.Clear();
        }
    }

    // The player can only add spin against the shot's curve.
    // counterSpinMultiplier makes each swipe stronger or weaker (e.g. Ronald's Curve stat).
    // maxCounterSpin: how much counter-spin is allowed in total. 0 = work it out from the shot's own spin.
    public void Kick(Vector3 kickVelocity, Vector3 kickSpin, bool enableCounterSpin,
        float counterSpinMultiplier = 1f, float maxCounterSpin = 0f)
    {
        simulation.Kick(kickVelocity, kickSpin);
        shotSpinDirection = Mathf.Sign(kickSpin.y);
        counterSpinEnabled = enableCounterSpin;
        this.counterSpinMultiplier = counterSpinMultiplier;
        playerSpinThisShot = 0f;
        lockoutTimer = 0f;

        counterLimitThisShot = maxCounterSpin > 0f
            ? maxCounterSpin
            : Mathf.Max(minimumCounterLimit, Mathf.Abs(kickSpin.y) * counterLimitFactor);
    }

    public void CatchInNet()
    {
        Vector3 horizontalVelocity = new Vector3(simulation.Velocity.x, 0f, simulation.Velocity.z);
        float speed = horizontalVelocity.magnitude;

        isCaughtInNet = true;
        netDecleration = (speed * speed) / (2f * netStopDistance);
    }

    private void RotateBallVisual(float deltaTime)
    {
        Vector3 angularVelocity = simulation.Spin;

        bool isOnGround = simulation.Position.y <= settings.ballRadius + 0.01f;
        if (isOnGround)
        {
            Vector3 groundVelocity = new Vector3(simulation.Velocity.x, 0f, simulation.Velocity.z);
            angularVelocity += Vector3.Cross(Vector3.up, groundVelocity) / settings.ballRadius;
        }

        float angularSpeed = angularVelocity.magnitude;
        if (angularSpeed < 0.001f)
        {
            return;
        }

        float rotationDegrees = angularSpeed * deltaTime * Mathf.Rad2Deg;
        Vector3 rotationAxis = angularVelocity / angularSpeed;
        transform.rotation = Quaternion.AngleAxis(rotationDegrees, rotationAxis) * transform.rotation;
    }

    // Rules for the player's swipe:
    // 1. Only the NET swipe counts: swiping back takes counter-spin away again.
    // 2. The total counter-spin is capped, so a shot can't be bent wildly off target.
    // 3. Counter-spin builds up over time, so a fast flick can't max it instantly.
    // 4. Swiping the wrong way before any counter is built (guessing) blocks swiping for a moment.
    private void ApplyCounterSpin()
    {
        if (lockoutTimer > 0f)
        {
            lockoutTimer -= Time.deltaTime;
            return;
        }

        float mouseHorizontalMovment = Mouse.current.delta.ReadValue().x;
        if (Mathf.Abs(mouseHorizontalMovment) <= mouseDeadzonePixels)
        {
            return;
        }
        
        float spinPerPixel = difficulty.CurrentLevel.counterSpinPerMousePixel * counterSpinMultiplier;
        float spinChange = mouseHorizontalMovment * spinPerPixel;

        // Positive numbers below mean "against the curve"
        float counterDirection = -shotSpinDirection;
        float swipeAgainstCurve = spinChange * counterDirection;
        float counterSoFar = playerSpinThisShot * counterDirection;

        bool isGuessingWrongWay = swipeAgainstCurve < 0f
                                  && counterSoFar <= 0f
                                  && Mathf.Abs(mouseHorizontalMovment) >= wrongSwipePixels;
        if (isGuessingWrongWay)
        {
            lockoutTimer = wrongSwipeLockout;
            return;
        }

        float maxBuildThisFrame = counterLimitThisShot / minimumTimeToFullCounter * Time.deltaTime;
        swipeAgainstCurve = Mathf.Min(swipeAgainstCurve, maxBuildThisFrame);

        float newCounter = Mathf.Clamp(counterSoFar + swipeAgainstCurve, 0f, counterLimitThisShot);
        float counterToApply = newCounter - counterSoFar;

        if (Mathf.Approximately(counterToApply, 0f))
        {
            return;
        }

        simulation.AddSpin(Vector3.up * (counterToApply * counterDirection), maxSpin);
        playerSpinThisShot = newCounter * counterDirection;
    }

    private void OnGUI()
    {
        if (!DebugText.Show)
        {
            return;
        }

        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) {fontSize = 32};
        }

        string lockedText = lockoutTimer > 0f ? "  LOCKED (wrong way!)" : "";
        
        GUI.Label(
            new Rect(20, 20, 1200, 50),
            $"Spin: {simulation.Spin.y:F1} (your counter: {Mathf.Abs(playerSpinThisShot):F1} / max {counterLimitThisShot:F1}){lockedText}",
            debugTextStyle);
    }
}