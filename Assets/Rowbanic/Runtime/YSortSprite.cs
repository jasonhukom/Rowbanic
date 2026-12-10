using UnityEngine;

namespace Rowbanic.PackTools
{
    /// <summary>Top-down depth sorting: lower on screen = drawn in front. Pivot must be at the feet (the importer does this).</summary>
    [RequireComponent(typeof(SpriteRenderer)), AddComponentMenu("Rowbanic/Y Sort Sprite")]
    public class YSortSprite : MonoBehaviour
    {
        public bool isStatic;
        public int offset;
        SpriteRenderer sr;
        void Awake() { sr = GetComponent<SpriteRenderer>(); Apply(); }
        void LateUpdate() { if (!isStatic) Apply(); }
        void Apply() { sr.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100f) + offset; }
    }
}
