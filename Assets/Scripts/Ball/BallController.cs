using System.Security;
using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [SerializeField] private BallSettings settings = new BallSettings();
    [SerializeField] private Transform goalTarget;
    [SerializeField] private TrailRenderer ballTrail;
    
    [Header("Shot")]
    [SerializeField] private float shotSpeed = 25f;
    [SerializeField] private float shotLiftAngle = 8f;
    [SerializeField] private float shotSideSpin = 15f;

    [Header("Counter-Spin")] 
    [SerializeField] private float spinPerMousePixel = 0.05F;
    [SerializeField] private float maxSpin = 40f;

    private BallSimulation simulation;
    private Vector3 startPosition;
    private bool hasBeenShot;
    private GUIStyle debugTextStyle;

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
        if (Keyboard.current.spaceKey.wasPressedThisFrame && !hasBeenShot)
        {
            Shoot();
        }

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

    private void Shoot()
    {
        Vector3 directionToGoal = goalTarget.position - transform.position;
        directionToGoal.y = 0f;
        directionToGoal.Normalize();

        float liftAmount = Mathf.Tan(shotLiftAngle * Mathf.Deg2Rad);
        Vector3 shotDirection = (directionToGoal + Vector3.up * liftAmount).normalized;

        Vector3 shotSpin = Vector3.up * shotSideSpin;

        simulation.Kick(shotDirection * shotSpeed, shotSpin);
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
