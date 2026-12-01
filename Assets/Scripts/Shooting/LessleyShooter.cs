using UnityEngine;
using UnityEngine.InputSystem;

public class LessleyShooter : MonoBehaviour
{
    [SerializeField] private BallController ball;
    [SerializeField] private DifficultyManager difficulty;
    [SerializeField] private ShotType[] shotTypes;
    [SerializeField] private Transform[] goalTargetZones;

    private ShotType currentShotType;
    private Transform currentTargetZone;
    private GUIStyle debugTextStyle;

    private void Update()
    {
        if (Keyboard.current.spaceKey.wasPressedThisFrame && ball.IsReadyToShoot)
        {
            TakeShot();
        }
    }

    private void TakeShot()
    {
        currentShotType = shotTypes[Random.Range(0, shotTypes.Length)];
        currentTargetZone = goalTargetZones[Random.Range(0, goalTargetZones.Length)];

        DifficultyLevel level = difficulty.CurrentLevel;
        float shotSpeed = currentShotType.shotSpeed * level.shotSpeedMultiplier;
        float sideSpin = currentShotType.sideSpin * level.shotSpinMultiplier;

        float spinDirection = Random.value < 0.5f ? -1f : 1f;
        Vector3 shotSpin = Vector3.up * (sideSpin * spinDirection);

        Vector3 launchVelocity = ShotAimSolver.SolveLaunchVelocity(
            ball.Settings,
            ball.StartPosition,
            currentTargetZone.position,
            shotSpeed,
            shotSpin,
            Time.fixedDeltaTime);

        ball.Launch(launchVelocity, shotSpin);
    }

    private void OnGUI()
    {
        if (currentShotType == null)
        {
            return;
        }

        if (debugTextStyle == null)
        {
            debugTextStyle = new GUIStyle(GUI.skin.label) { fontSize = 32 };
        }
        
        GUI.Label(
            new Rect(20, 70, 800, 50),
            $"{currentShotType.displayName} -> {currentTargetZone.name}",
            debugTextStyle);
    }
}