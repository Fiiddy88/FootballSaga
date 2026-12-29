using UnityEngine;

// One comic-style story chapter: a list of panels, each a picture with a caption.
[CreateAssetMenu(menuName = "FootballSaga/Story Chapter", fileName = "Story")]
public class StoryChapter : ScriptableObject
{
    [System.Serializable]
    public class StoryPanel
    {
        public Sprite picture;
        [TextArea(2, 5)] public string caption;
    }

    public StoryPanel[] panels;
}