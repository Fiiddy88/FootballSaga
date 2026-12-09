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
    
    [Header("Net")]
    [SerializeField] private float netStopDistance = 0.8f;
    
    private bool isCaughtInNet;
    private float netDecleration;
    
    private BallSimulation simulation;
    private bool counterSpinEnabled;
    private float shotSpinDirection;
    private float playerSpinThisShot;
    private GUIStyle debugTextStyle;

    public BallSettings Settings => settings;
    public Vector3 Position => simulation.Position;
    public Vector3 Velocity => simulation.Velocity;
    public bool PlayerHasInterfered => playerSpinThisShot != 0f;

    private void Awake()
    {
        simulation = new BallSimulation(settings, transform.position);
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
        isCaughtInNet = false;
        
        if (ballTrail != null)
        {
            ballTrail.Clear();
        }
    }

    public void Kick(Vector3 kickVelocity, Vector3 kickSpin, bool enableCounterSpin)
    {
        simulation.Kick(kickVelocity, kickSpin);
        shotSpinDirection = Mathf.Sign(kickSpin.y);
        counterSpinEnabled = enableCounterSpin;
        playerSpinThisShot = 0f;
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

    private void ApplyCounterSpin()
    {
        float mouseHorizontalMovment = Mouse.current.delta.ReadValue().x;
        if (Mathf.Abs(mouseHorizontalMovment) <= mouseDeadzonePixels)
        {
            return;
        }
        
        float spinPerPixel = difficulty.CurrentLevel.counterSpinPerMousePixel;
        float spinChange = mouseHorizontalMovment * spinPerPixel;

        bool swipeHelpsTheCurve = Mathf.Sign(spinChange) == shotSpinDirection;
        if (swipeHelpsTheCurve)
        {
            return;
        }
        
        simulation.AddSpin(Vector3.up * spinChange, maxSpin);
        playerSpinThisShot += spinChange;

    }

    private void OnGUI()
    {
        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) {fontSize = 32};
        }
        
        GUI.Label(
            new Rect(20, 20, 800, 50),
            $"Spin: {simulation.Spin.y:F1} (your counter: {playerSpinThisShot:F1})",
            debugTextStyle);
        
    }
}
