using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Controls the Chapter 1 river bridge visual deck and water crossing blocker based on story progress.
    /// When unbuilt, the water crossing blocks Rowbanic; once built, the wooden deck opens safe passage.
    /// </summary>
    public sealed class RiverBridgeController : MonoBehaviour
    {
        [SerializeField] private string requiredBuiltFlag = "ch01_bridge_complete";
        [SerializeField] private GameObject builtDeckRoot;
        [SerializeField] private GameObject unbuiltPostsRoot;
        [SerializeField] private Collider2D unbuiltWaterBlocker;

        private bool _isBuilt;

        public bool IsBuilt => _isBuilt;

        public void Configure(
            string builtFlag,
            GameObject deckRoot,
            GameObject postsRoot,
            Collider2D waterCrossingBlocker)
        {
            requiredBuiltFlag = string.IsNullOrWhiteSpace(builtFlag) ? "ch01_bridge_complete" : builtFlag;
            builtDeckRoot = deckRoot;
            unbuiltPostsRoot = postsRoot;
            unbuiltWaterBlocker = waterCrossingBlocker;
            RefreshState();
        }

        private void Start()
        {
            if (GameServices.Story != null)
                GameServices.Story.OnFlagChanged += HandleFlagChanged;

            RefreshState();
        }

        private void OnDestroy()
        {
            if (GameServices.Story != null)
                GameServices.Story.OnFlagChanged -= HandleFlagChanged;
        }

        private void HandleFlagChanged(string flagKey, bool value)
        {
            if (flagKey == requiredBuiltFlag)
                RefreshState();
        }

        public void RefreshState()
        {
            bool built = GameServices.Story != null && GameServices.Story.HasFlag(requiredBuiltFlag);
            _isBuilt = built;

            if (builtDeckRoot != null)
                builtDeckRoot.SetActive(built);

            if (unbuiltPostsRoot != null)
                unbuiltPostsRoot.SetActive(!built);

            if (unbuiltWaterBlocker != null)
                unbuiltWaterBlocker.enabled = !built;
        }
    }
}
