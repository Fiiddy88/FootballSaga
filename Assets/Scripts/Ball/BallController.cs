using System.Security;
using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [SerializeField] private BallSettings settings = new BallSettings();
    [SerializeField] private TrailRenderer ballTrail;
    
    [Header("Counter-Spin")] 
    [SerializeField] private float spinPerMousePixel = 0.05F;
    [SerializeField] private float maxSpin = 40f;

    private BallSimulation simulation;
    private Vector3 startPosition;
    private bool hasBeenShot;
    private GUIStyle debugTextStyle;

    public BallSettings Settings => settings;
    public Vector3 StartPosition => startPosition;
    public bool IsReadyToShoot => !hasBeenShot;

    private void Awake()
    {
        startPosition = transform.position;
        simulation = new BallSimulation(settings, startPosition);
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetBall();
        }

        if (hasBeenShot)
        {
            ApplyCounterSpin();
        }
    }

    private void FixedUpdate()
    {
        simulation.Step(Time.fixedDeltaTime);
        transform.position = simulation.Position;
    }

    public void Launch(Vector3 launchVelocity, Vector3 launchSpin)
    {
        if (hasBeenShot)
        {
            return;
        }
        
        simulation.Kick(launchVelocity,launchSpin);
        hasBeenShot = true;
    }

    private void ApplyCounterSpin()
    {
        float mouseHorizontalMovment = Mouse.current.delta.ReadValue().x;
        Vector3 extraSpin = Vector3.up * (mouseHorizontalMovment * spinPerMousePixel);
        simulation.AddSpin(extraSpin, maxSpin);

    }

    private void ResetBall()
    {
        simulation.ResetTo(startPosition);
        transform.position = startPosition;
        hasBeenShot = false;

        if (ballTrail != null)
        {
            ballTrail.Clear();
        }
    }

    private void OnGUI()
    {
        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) {fontSize = 32};
        }
        
        GUI.Label(new Rect(20, 20, 400, 50), $"Spin: {simulation.Spin.y:F1}");
    }
}
