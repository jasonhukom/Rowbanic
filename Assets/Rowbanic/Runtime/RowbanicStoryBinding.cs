using System;
using UnityEngine;

namespace Rowbanic.PackTools
{
    [Serializable]
    public class AltStart
    {
        public string[] requireFlags;
        public string startNode;
    }

    public enum BindingKind { Npc, TriggerZone, ChapterExit, PlayerSpawn }

    /// <summary>
    /// Plain data carrier written by RowbanicSceneBuilder from the chapter JSON "scene" block.
    /// Your StoryNpcInteractable / StoryTriggerZone2D / ChapterExitPortal fields are filled directly when
    /// their serialized names match; this component is the always-present fallback/adapter so no placement data is lost.
    /// </summary>
    [DisallowMultipleComponent, AddComponentMenu("Rowbanic/Story Binding (data carrier)")]
    public class RowbanicStoryBinding : MonoBehaviour
    {
        public BindingKind kind;
        public string id;
        public string characterId;
        public string startNode;
        public string[] requireFlags = new string[0];
        public string[] hideIfFlags = new string[0];
        public string[] onEnterSetFlags = new string[0];
        public bool once = true;
        public bool autoStart = true;
        public string nextChapterId;
        public AltStart[] altStarts = new AltStart[0];

        /// <summary>Returns the first altStart whose flags are all set, otherwise startNode.</summary>
        public string ResolveStartNode(Func<string, bool> hasFlag)
        {
            if (altStarts != null)
                foreach (var a in altStarts)
                {
                    bool ok = true;
                    if (a.requireFlags != null) foreach (var f in a.requireFlags) if (!hasFlag(f)) { ok = false; break; }
                    if (ok) return a.startNode;
                }
            return startNode;
        }

        public bool IsVisible(Func<string, bool> hasFlag)
        {
            if (requireFlags != null) foreach (var f in requireFlags) if (!hasFlag(f)) return false;
            if (hideIfFlags != null) foreach (var f in hideIfFlags) if (hasFlag(f)) return false;
            return true;
        }
    }
}
