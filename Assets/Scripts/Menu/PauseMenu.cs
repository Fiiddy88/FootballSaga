using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Esc pauses the match: Resume, Options, Quit to Menu.
// Other scripts check PauseMenu.IsPaused to ignore input while paused.
public class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }

    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private SlowMotion slowMotion;
    [SerializeField] private string menuSceneName = "StartScreen";
    
    private CursorLockMode lockModeBeforePause;
    private bool cursorVisibleBeforePause;

    private void Start()
    {
        IsPaused = false;
        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);
    }

    private void Update()
    {
        if (Keyboard.current == null || !Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return;
        }

        if (!IsPaused)
        {
            Pause();
        }
        else if (optionsPanel.activeSelf)
        {
            CloseOptions();
        }
        else
        {
            Resume();
        }
    }

    public void Pause()
    {
        IsPaused = true;
        pausePanel.SetActive(true);
        optionsPanel.SetActive(false);
        ApplyTimeScale();
        
        lockModeBeforePause = Cursor.lockState;
        cursorVisibleBeforePause = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        IsPaused = false;
        pausePanel.SetActive(false);
        optionsPanel.SetActive(false);
        ApplyTimeScale();
        
        Cursor.lockState = lockModeBeforePause;
        Cursor.visible = cursorVisibleBeforePause;
    }

    public void OpenOptions()
    {
        pausePanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void CloseOptions()
    {
        optionsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void QuitToMenu()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuSceneName);
        
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void ApplyTimeScale()
    {
        if (slowMotion != null)
        {
            slowMotion.Apply();
        }
        else
        {
            Time.timeScale = IsPaused ? 0f : 1f;
        }
    }

    private void OnDestroy()
    {
        IsPaused = false;
    }
}