using UnityEngine;

namespace Rowbanic.Story
{
    /// <summary>
    /// Optional Unity ScriptableObject wrapper allowing designers to author chapters in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Rowbanic/Story/Chapter Definition", fileName = "StoryChapter")]
    public sealed class StoryChapterAsset : ScriptableObject
    {
        [SerializeField] private StoryChapterData chapterData = new StoryChapterData();

        public StoryChapterData Data => chapterData;
    }
}
