using UnityEngine;

namespace Rowbanic.PackTools
{
    /// <summary>Loops a short sprite array (portals, sun idle, sparkles).</summary>
    [RequireComponent(typeof(SpriteRenderer)), AddComponentMenu("Rowbanic/Sprite Loop Animator")]
    public class SpriteLoopAnimator : MonoBehaviour
    {
        public Sprite[] frames = new Sprite[0];
        public float framesPerSecond = 6f;
        SpriteRenderer sr; float t;
        void Awake() { sr = GetComponent<SpriteRenderer>(); }
        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            t += Time.deltaTime * framesPerSecond;
            sr.sprite = frames[((int)t) % frames.Length];
        }
    }
}
