using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Shows a comic-style story chapter: one panel at a time, picture + typed-out caption.
// Click / Space / Enter: finish the text, or go to the next panel. Esc / Skip: skip the chapter.
public class StoryViewer : MonoBehaviour
{
    [Tooltip("Shown when you press Play in this scene directly (no campaign running).")]
    [SerializeField] private StoryChapter testChapter;

    [Header("UI")]
    [SerializeField] private Image panelPicture;
    [SerializeField] private CanvasGroup panelGroup;
    [SerializeField] private GameObject captionBox;
    [SerializeField] private TMP_Text captionText;
    [Tooltip("Optional, e.g. 2 / 5")]
    [SerializeField] private TMP_Text pageText;

    [Header("Feel")]
    [SerializeField] private float fadeTime = 0.35f;
    [Tooltip("How much the picture slowly zooms in while it's shown (0.05 = 5%).")]
    [SerializeField] private float slowZoomAmount = 0.05f;
    [Tooltip("How long (seconds) the slow zoom takes.")]
    [SerializeField] private float slowZoomTime = 8f;
    [Tooltip("Caption typing speed (letters per second).")]
    [SerializeField] private float lettersPerSecond = 45f;

    private StoryChapter chapter;
    private int panelIndex;
    private Coroutine panelRoutine;
    private bool isTyping;
    private bool isFading;
    private float zoomTimer;
    private bool hasFinished;

    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        CampaignManager campaign = CampaignManager.Instance;
        chapter = campaign != null && campaign.PendingStory != null ? campaign.PendingStory : testChapter;

        if (chapter == null || chapter.panels == null || chapter.panels.Length == 0)
        {
            Finish();
            return;
        }

        panelIndex = 0;
        panelRoutine = StartCoroutine(ShowPanel(isFirstPanel: true));
    }

    private void Update()
    {
        if (hasFinished)
        {
            return;
        }

        UpdateSlowZoom();

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
        {
            SkipStory();
            return;
        }

        bool nextPressed = (mouse != null && mouse.leftButton.wasPressedThisFrame)
                           || (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame
                                                    || keyboard.enterKey.wasPressedThisFrame));

        if (!nextPressed || isFading)
        {
            return;
        }

        if (isTyping)
        {
            // First press: show the whole caption at once
            isTyping = false;
            captionText.maxVisibleCharacters = int.MaxValue;
            return;
        }

        GoToNextPanel();
    }

    // Hooked to the Skip button
    public void SkipStory()
    {
        Finish();
    }

    private void GoToNextPanel()
    {
        panelIndex++;

        if (panelIndex >= chapter.panels.Length)
        {
            Finish();
            return;
        }

        if (panelRoutine != null)
        {
            StopCoroutine(panelRoutine);
        }

        panelRoutine = StartCoroutine(ShowPanel(isFirstPanel: false));
    }

    private IEnumerator ShowPanel(bool isFirstPanel)
    {
        isFading = true;

        if (!isFirstPanel)
        {
            yield return Fade(1f, 0f);
        }

        StoryChapter.StoryPanel panel = chapter.panels[panelIndex];
        panelPicture.sprite = panel.picture;
        panelPicture.enabled = panel.picture != null;
        zoomTimer = 0f;
        UpdateSlowZoom();

        bool hasCaption = !string.IsNullOrEmpty(panel.caption);
        captionBox.SetActive(hasCaption);
        captionText.text = panel.caption;
        captionText.maxVisibleCharacters = 0;

        if (pageText != null)
        {
            pageText.text = $"{panelIndex + 1} / {chapter.panels.Length}";
        }

        yield return Fade(0f, 1f);
        isFading = false;

        if (hasCaption)
        {
            yield return TypeCaption();
        }
    }

    private IEnumerator Fade(float fromAlpha, float toAlpha)
    {
        float elapsed = 0f;
        while (elapsed < fadeTime)
        {
            elapsed += Time.deltaTime;
            panelGroup.alpha = Mathf.Lerp(fromAlpha, toAlpha, elapsed / fadeTime);
            yield return null;
        }

        panelGroup.alpha = toAlpha;
    }

    private IEnumerator TypeCaption()
    {
        isTyping = true;
        captionText.ForceMeshUpdate();
        int totalLetters = captionText.textInfo.characterCount;
        float lettersShown = 0f;

        while (isTyping && lettersShown < totalLetters)
        {
            lettersShown += lettersPerSecond * Time.deltaTime;
            captionText.maxVisibleCharacters = Mathf.FloorToInt(lettersShown);
            yield return null;
        }

        captionText.maxVisibleCharacters = int.MaxValue;
        isTyping = false;
    }

    private void UpdateSlowZoom()
    {
        zoomTimer += Time.deltaTime;
        float zoomProgress = Mathf.Clamp01(zoomTimer / slowZoomTime);
        panelPicture.rectTransform.localScale = Vector3.one * (1f + slowZoomAmount * zoomProgress);
    }

    private void Finish()
    {
        if (hasFinished)
        {
            return;
        }

        hasFinished = true;

        if (CampaignManager.Instance != null)
        {
            CampaignManager.Instance.FinishStory();
        }
        else
        {
            Debug.Log("StoryViewer: chapter finished (no CampaignManager in this test).");
        }
    }
}