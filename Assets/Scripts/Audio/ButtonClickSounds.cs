using UnityEngine;
using UnityEngine.UI;

public class ButtonClickSounds : MonoBehaviour
{
    private void Awake()
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);

        foreach (Button button in buttons)
        {
            button.onClick.AddListener(PlayClick);
        }
    }

    private void PlayClick()
    {
        AudioManager.Play(SoundEffect.UIClick);
    }
}