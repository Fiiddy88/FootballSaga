using TMPro;
using UnityEngine;

public class StartMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject confirmNewGamePanel;
    [SerializeField] private GameObject storyPromptPanel;
    
    [Header("Buttons")]
    [SerializeField] private GameObject continueButton;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        titleText.text = LastEndingStorage.GetGameTitle();
        
        continueButton.SetActive(SaveSystem.HasSave);

        ShowMainPanel();
    }
    
    public void StartGame()
    {
        if (SaveSystem.HasSave)
        {
            mainPanel.SetActive(false);
            confirmNewGamePanel.SetActive(true);
            return;
        }

        ShowStoryPrompt();
    }

    // "Yes, overwrite my save" → now ask about the story
    public void ConfirmNewGame()
    {
        ShowStoryPrompt();
    }

    // Story prompt buttons
    public void PlayWithStory()
    {
        BeginNewGame(withStoryAndTutorial: true);
    }

    public void SkipStory()
    {
        BeginNewGame(withStoryAndTutorial: false);
    }

    private void ShowStoryPrompt()
    {
        mainPanel.SetActive(false);
        confirmNewGamePanel.SetActive(false);
        storyPromptPanel.SetActive(true);
    }

    public void ContinueGame()
    {
        if (!HasCampaignManager())
        {
            return;
        }

        bool continued = CampaignManager.Instance.ContinueCampaign();

        if (!continued)
        {
            continueButton.SetActive(false);
        }
    }

    public void OpenOptions()
    {
        mainPanel.SetActive(false);
        optionsPanel.SetActive(true);
    }

    public void ShowMainPanel()
    {
        mainPanel.SetActive(true);
        optionsPanel.SetActive(false);
        confirmNewGamePanel.SetActive(false);
    }
    
    public void QuitGame()
    {
#if  UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void BeginNewGame(bool withStoryAndTutorial)
    {
        if (!HasCampaignManager())
        {
            return;
        }

        CampaignManager.Instance.StartNewCampaign(withStoryAndTutorial);
    }

    private bool HasCampaignManager()
    {
        if (CampaignManager.Instance == null)
        {
            Debug.LogError("No CampaingManager found");
            return false;
        }

        return true;
    }
}
