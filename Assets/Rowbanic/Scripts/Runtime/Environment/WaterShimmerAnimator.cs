using System.Collections.Generic;
using UnityEngine;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Animates shallow water shimmer sprites gently across the river and ponds without GC allocations.
    /// </summary>
    public sealed class WaterShimmerAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite frameA;
        [SerializeField] private Sprite frameB;
        [SerializeField] private float swapInterval = 0.65f;

        private readonly List<SpriteRenderer> _targets = new List<SpriteRenderer>();
        private float _timer;
        private bool _useB;

        public void Initialize(Sprite spriteA, Sprite spriteB, float intervalSeconds = 0.65f)
        {
            frameA = spriteA;
            frameB = spriteB;
            swapInterval = Mathf.Max(0.15f, intervalSeconds);
        }

        public void Register(SpriteRenderer renderer)
        {
            if (renderer != null)
                _targets.Add(renderer);
        }

        private void Update()
        {
            if (frameA == null || frameB == null || _targets.Count == 0)
                return;

            _timer += Time.deltaTime;
            if (_timer < swapInterval)
                return;

            _timer -= swapInterval;
            _useB = !_useB;
            Sprite next = _useB ? frameB : frameA;

            for (int i = 0; i < _targets.Count; i++)
            {
                SpriteRenderer sr = _targets[i];
                if (sr != null)
                    sr.sprite = next;
            }
        }
    }
}
