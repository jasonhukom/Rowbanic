using UnityEngine;

namespace Rowbanic.Content
{
    /// <summary>Metadata marker used by the Rowbanic scene builder and QA tools.</summary>
    public sealed class RowbanicChapterSceneMarker : MonoBehaviour
    {
        [SerializeField] private string chapterId = string.Empty;
        [SerializeField] private string displayTitle = string.Empty;
        public string ChapterId => chapterId;
        public string DisplayTitle => displayTitle;
        public void Configure(string id, string title) { chapterId = id; displayTitle = title; }
    }
}
