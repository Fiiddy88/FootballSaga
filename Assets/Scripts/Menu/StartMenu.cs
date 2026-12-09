using TMPro;
using UnityEngine;

public class StartMenu : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private GameObject confirmNewGamePanel;
    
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

        BeginNewGame();
    }

    public void ConfirmNewGame()
    {
        BeginNewGame();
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

    private void BeginNewGame()
    {
        if (!HasCampaignManager())
        {
            return;
        }
        
        CampaignManager.Instance.StartNewCampaign();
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
