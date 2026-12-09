using UnityEngine;

namespace Rowbanic.Dialogue
{
    /// <summary>
    /// Optional Unity ScriptableObject wrapper allowing designers to author dialogue in the Inspector.
    /// </summary>
    [CreateAssetMenu(menuName = "Rowbanic/Dialogue/Sequence", fileName = "DialogueSequence")]
    public sealed class DialogueSequenceAsset : ScriptableObject
    {
        [SerializeField] private DialogueSequenceData sequenceData = new DialogueSequenceData();

        public DialogueSequenceData Data => sequenceData;
    }
}
