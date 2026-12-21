using UnityEngine;

// A gentle breeze with occasional gusts that moves the net and sends wind streaks across the screen
public class BreezeController : MonoBehaviour
{
    [Header("What the breeze moves")]
    [Tooltip("Leave empty to find every cloth in the scene automatically (e.g. the goal net).")]
    [SerializeField] private Cloth[] cloths;
    [SerializeField] private ParticleSystem windStreaks;

    [Header("Wind")]
    [Tooltip("World direction the breeze blows towards.")]
    [SerializeField] private Vector3 windDirection = Vector3.right;
    [SerializeField] private float calmStrength = 1f;
    [SerializeField] private float gustStrength = 8f;
    [Tooltip("How often gusts come. Lower = slower, longer gusts.")]
    [SerializeField] private float gustFrequency = 0.25f;
    [Tooltip("Extra random flutter on top of the gusts (0 = none).")]
    [SerializeField] private float flutterAmount = 0.5f;

    [Header("Wind streaks")]
    [SerializeField] private float calmStreaksPerSecond = 0.2f;
    [SerializeField] private float gustStreaksPerSecond = 2f;

    private void Start()
    {
        // Runs after GoalNetBuilder has built the net in Awake, so the panels exist by now
        if (cloths == null || cloths.Length == 0)
        {
            cloths = FindObjectsByType<Cloth>();
        }
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;
        float gust = GetGust();
        float windStrength = Mathf.Lerp(calmStrength, gustStrength, gust);
        Vector3 wind = windDirection.normalized * windStrength;

        foreach (Cloth cloth in cloths)
        {
            cloth.externalAcceleration = wind;
            cloth.randomAcceleration = wind * flutterAmount;
        }

        if (windStreaks != null)
        {
            ParticleSystem.EmissionModule emission = windStreaks.emission;
            emission.rateOverTime = Mathf.Lerp(calmStreaksPerSecond, gustStreaksPerSecond, gust);
        }
    }

    // 0 = calm, 1 = strongest gust. Perlin noise gives smooth, natural-feeling changes.
    private float GetGust()
    {
        float noise = Mathf.PerlinNoise(Time.time * gustFrequency, 0f);

        // Squaring keeps it calm most of the time, with an occasional stronger gust
        return noise * noise;
    }
}