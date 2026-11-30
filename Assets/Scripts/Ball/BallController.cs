using UnityEngine;
using UnityEngine.InputSystem;

public class BallController : MonoBehaviour
{
    [SerializeField] private BallSettings settings = new BallSettings();
    [SerializeField] private Transform goalTarget;
    [SerializeField] private float shotSpeed = 25f;
    [SerializeField] private float shotLiftAngle = 8f;

    private BallSimulation simulation;
    private Vector3 startPosition;
    private bool hasBeenShot;

    private void Awake()
    {
        startPosition = transform.position;
        simulation = new BallSimulation(settings, startPosition);
    }

    private void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame && !hasBeenShot)
        {
            Shoot();
        }

        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            simulation.ResetTo(startPosition);
            hasBeenShot = false;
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

        simulation.Kick(shotDirection * shotSpeed);
        hasBeenShot = true;
    }
}
