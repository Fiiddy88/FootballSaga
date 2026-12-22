using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Every sound effect in the game. Add new ones at the END of the list
// (adding in the middle shifts the Inspector setup).
public enum SoundEffect
{
    Kick,
    NetHit,
    PostHit,
    KeeperSave,
    Whistle,
    CrowdCheer,
    CrowdGroan,
    UIClick,
    StatUp,
    StatDown
}

// Plays all sounds and music. Lives across scenes (one copy only).
// Any script can play a sound with: AudioManager.Play(SoundEffect.Kick);
// Volumes (master / music / effects) are saved between sessions.
public class AudioManager : MonoBehaviour
{
    [Serializable]
    private class SoundEntry
    {
        public SoundEffect sound;
        [Tooltip("If there are several clips, one is picked at random each time.")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 1f;
    }

    public static AudioManager Instance { get; private set; }

    [Header("Sound effects")]
    [SerializeField] private List<SoundEntry> soundEffects = new List<SoundEntry>();

    [Header("Music and crowd")]
    [SerializeField] private AudioClip hubMusic;
    [SerializeField] private AudioClip startScreenMusic;
    [Tooltip("Optional. Leave empty for just the crowd in matches.")]
    [SerializeField] private AudioClip matchMusic;
    [SerializeField] private AudioClip crowdLoop;
    [Range(0f, 1f)] [SerializeField] private float musicBaseVolume = 0.4f;
    [Range(0f, 1f)] [SerializeField] private float crowdBaseVolume = 0.5f;

    [Header("Scenes")]
    [SerializeField] private string matchSceneName = "Match";
    [SerializeField] private string startSceneName = "StartScreen";

    private const string MasterVolumeKey = "MasterVolume";
    private const string MusicVolumeKey = "MusicVolume";
    private const string EffectsVolumeKey = "EffectsVolume";

    private AudioSource musicSource;
    private AudioSource crowdSource;
    private AudioSource effectsSource;
    private Dictionary<SoundEffect, SoundEntry> soundLookup;

    public float MasterVolume { get; private set; }
    public float MusicVolume { get; private set; }
    public float EffectsVolume { get; private set; }

    private void Awake()
    {
        // Only one AudioManager: if one already exists (from an earlier scene), remove this copy
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource = CreateSource(true);
        crowdSource = CreateSource(true);
        effectsSource = CreateSource(false);

        soundLookup = new Dictionary<SoundEffect, SoundEntry>();
        foreach (SoundEntry entry in soundEffects)
        {
            soundLookup[entry.sound] = entry;
        }

        MasterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);
        MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, 1f);
        EffectsVolume = PlayerPrefs.GetFloat(EffectsVolumeKey, 1f);
        ApplyLoopVolumes();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        UpdateLoopsForScene(SceneManager.GetActiveScene().name);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (Instance != this)
        {
            return;
        }

        // Cut any effects still playing (e.g. crowd cheers) so they don't carry into the next scene
        effectsSource.Stop();

        UpdateLoopsForScene(scene.name);
    }
    
    private void UpdateLoopsForScene(string sceneName)
    {
        bool isMatch = sceneName == matchSceneName;
        bool isStartScreen = sceneName == startSceneName;

        AudioClip music;
        if (isMatch)
        {
            music = matchMusic;
        }
        else if (isStartScreen && startScreenMusic != null)
        {
            music = startScreenMusic;
        }
        else
        {
            music = hubMusic;
        }

        PlayLoop(musicSource, music);
        PlayLoop(crowdSource, isMatch ? crowdLoop : null);
    }
    
    private AudioSource CreateSource(bool loops)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.loop = loops;
        source.playOnAwake = false;
        return source;
    }

    private void PlayLoop(AudioSource source, AudioClip clip)
    {
        if (clip == null)
        {
            source.Stop();
            source.clip = null;
            return;
        }

        // Same music already playing (e.g. hub -> hub): don't restart it
        if (source.clip == clip && source.isPlaying)
        {
            return;
        }

        source.clip = clip;
        source.Play();
    }

    // Call from any script: AudioManager.Play(SoundEffect.Kick);
    public static void Play(SoundEffect sound)
    {
        if (Instance != null)
        {
            Instance.PlayEffect(sound);
        }
    }

    private void PlayEffect(SoundEffect sound)
    {
        if (!soundLookup.TryGetValue(sound, out SoundEntry entry))
        {
            return;
        }

        if (entry.clips == null || entry.clips.Length == 0)
        {
            return;
        }

        AudioClip clip = entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
        if (clip == null)
        {
            return;
        }

        effectsSource.PlayOneShot(clip, entry.volume * EffectsVolume * MasterVolume);
    }

    public void SetMasterVolume(float volume)
    {
        MasterVolume = volume;
        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        ApplyLoopVolumes();
    }

    public void SetMusicVolume(float volume)
    {
        MusicVolume = volume;
        PlayerPrefs.SetFloat(MusicVolumeKey, volume);
        ApplyLoopVolumes();
    }

    public void SetEffectsVolume(float volume)
    {
        EffectsVolume = volume;
        PlayerPrefs.SetFloat(EffectsVolumeKey, volume);
        ApplyLoopVolumes();
    }

    // The crowd counts as an effect, so the Effects slider controls it too
    private void ApplyLoopVolumes()
    {
        musicSource.volume = musicBaseVolume * MusicVolume * MasterVolume;
        crowdSource.volume = crowdBaseVolume * EffectsVolume * MasterVolume;
    }
}