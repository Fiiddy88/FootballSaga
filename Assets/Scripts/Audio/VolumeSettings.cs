using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Three sliders (Master, Music, Effects) that control the AudioManager.
// Put this on the Options panel. The values are saved automatically.
public class VolumeSettings : MonoBehaviour
{
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider effectsSlider;

    [Header("Optional percentage labels")]
    [SerializeField] private TMP_Text masterValueText;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text effectsValueText;

    private void Awake()
    {
        masterSlider.onValueChanged.AddListener(OnMasterChanged);
        musicSlider.onValueChanged.AddListener(OnMusicChanged);
        effectsSlider.onValueChanged.AddListener(OnEffectsChanged);
    }

    // Every time the panel opens, show the current (saved) volumes
    private void OnEnable()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null)
        {
            return;
        }

        masterSlider.SetValueWithoutNotify(audio.MasterVolume);
        musicSlider.SetValueWithoutNotify(audio.MusicVolume);
        effectsSlider.SetValueWithoutNotify(audio.EffectsVolume);

        ShowPercent(masterValueText, audio.MasterVolume);
        ShowPercent(musicValueText, audio.MusicVolume);
        ShowPercent(effectsValueText, audio.EffectsVolume);
    }

    private void OnMasterChanged(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMasterVolume(volume);
        }

        ShowPercent(masterValueText, volume);
    }

    private void OnMusicChanged(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(volume);
        }

        ShowPercent(musicValueText, volume);
    }

    private void OnEffectsChanged(float volume)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetEffectsVolume(volume);
        }

        ShowPercent(effectsValueText, volume);
    }

    private static void ShowPercent(TMP_Text label, float volume)
    {
        if (label != null)
        {
            label.text = $"{Mathf.RoundToInt(volume * 100f)}%";
        }
    }
}