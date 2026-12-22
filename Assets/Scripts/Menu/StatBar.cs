using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class StatBar : MonoBehaviour
{
    [Header("Parts")]
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text popupText;

    [Header("Range (1 = 100%)")]
    [SerializeField] private float minValue = 0.5f;
    [SerializeField] private float maxValue = 2f;

    [Header("Animation")]
    [SerializeField] private float fillAnimationTime = 0.6f;
    [SerializeField] private float popupDuration = 1.2f;
    [SerializeField] private float popupRiseDistance = 60f;
    [SerializeField] private float popupStartScale = 1.4f;
    [SerializeField] private Color increaseColour = new Color(0.31f, 0.9f, 0.35f);
    [SerializeField] private Color decreaseColour = new Color(1f, 0.3f, 0.25f);

    private float shownValue;
    private bool hasValue;
    private Vector2 popupStartPosition;
    private Coroutine fillRoutine;
    private Coroutine popupRoutine;

    private void Awake()
    {
        if (popupText != null)
        {
            popupStartPosition = popupText.rectTransform.anchoredPosition;
            popupText.gameObject.SetActive(false);
        }
    }
    
    public void SetValue(float value, bool animate)
    {
        if (!animate || !hasValue)
        {
            shownValue = value;
            hasValue = true;
            ShowFill(value);
            return;
        }

        float change = value - shownValue;
        if (Mathf.Abs(change) < 0.001f)
        {
            return;
        }

        if (fillRoutine != null)
        {
            StopCoroutine(fillRoutine);
        }

        fillRoutine = StartCoroutine(AnimateFill(shownValue, value));
        ShowPopup(change);
        shownValue = value;
    }

    private void ShowFill(float value)
    {
        fill.fillAmount = Mathf.InverseLerp(minValue, maxValue, value);
        valueText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }

    private IEnumerator AnimateFill(float fromValue, float toValue)
    {
        float elapsed = 0f;

        while (elapsed < fillAnimationTime)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, elapsed / fillAnimationTime);
            ShowFill(Mathf.Lerp(fromValue, toValue, progress));
            yield return null;
        }

        ShowFill(toValue);
    }

    private void ShowPopup(float change)
    {
        if (popupText == null)
        {
            return;
        }

        int changeInPercent = Mathf.RoundToInt(change * 100f);
        popupText.text = changeInPercent > 0 ? $"+{changeInPercent}" : $"{changeInPercent}";
        Color colour = changeInPercent > 0 ? increaseColour : decreaseColour;
        AudioManager.Play(changeInPercent > 0 ? SoundEffect.StatUp : SoundEffect.StatDown);

        if (popupRoutine != null)
        {
            StopCoroutine(popupRoutine);
        }

        popupRoutine = StartCoroutine(AnimatePopup(colour));
    }
    
    private IEnumerator AnimatePopup(Color colour)
    {
        RectTransform popupTransform = popupText.rectTransform;
        popupText.gameObject.SetActive(true);

        float elapsed = 0f;

        while (elapsed < popupDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / popupDuration);

            popupTransform.anchoredPosition = popupStartPosition + Vector2.up * (popupRiseDistance * progress);

            float scaleProgress = Mathf.Clamp01(progress * 4f);
            popupTransform.localScale = Vector3.one * Mathf.Lerp(popupStartScale, 1f, scaleProgress);

            colour.a = 1f - progress * progress;
            popupText.color = colour;

            yield return null;
        }

        popupText.gameObject.SetActive(false);
        popupTransform.anchoredPosition = popupStartPosition;
    }
}