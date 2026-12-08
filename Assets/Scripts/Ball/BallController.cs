using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [SerializeField] private BallSettings settings = new BallSettings();
    [SerializeField] private TrailRenderer ballTrail;
    [SerializeField] private DifficultyManager difficulty;
    
    [Header("Counter-Spin")] 
    [SerializeField] private float maxSpin = 60f;

    private BallSimulation simulation;
    private bool counterSpinEnabled;
    private float shotSpinDirection;
    private GUIStyle debugTextStyle;

    public BallSettings Settings => settings;
    public Vector3 Position => simulation.Position;
    public Vector3 Velocity => simulation.Velocity;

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
        transform.position = simulation.Position;
    }

    public void PlaceAt(Vector3 newPosition)
    {
        simulation.ResetTo(newPosition);
        transform.position = newPosition;
        counterSpinEnabled = false;
        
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
    }

    private void ApplyCounterSpin()
    {
        float mouseHorizontalMovment = Mouse.current.delta.ReadValue().x;
        float spinPerPixel = difficulty.CurrentLevel.counterSpinPerMousePixel;
        float spinChange = mouseHorizontalMovment * spinPerPixel;

        bool swipeHelpsTheCurve = Mathf.Sign(spinChange) == shotSpinDirection;
        if (spinChange == 0f || swipeHelpsTheCurve)
        {
            return;
        }
        
        simulation.AddSpin(Vector3.up * spinChange, maxSpin);

    }

    private void OnGUI()
    {
        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) {fontSize = 32};
        }
        
        GUI.Label(new Rect(20, 20, 400, 50), $"Spin: {simulation.Spin.y:F1}", debugTextStyle);
    }
}
