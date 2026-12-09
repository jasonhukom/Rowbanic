using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Smooth 2D camera follow with optional rectangular world bounds clamping.
    /// </summary>
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime = 0.14f;
        [SerializeField] private bool clampToBounds;
        [SerializeField] private Vector2 minBounds = new Vector2(-12f, -8f);
        [SerializeField] private Vector2 maxBounds = new Vector2(12f, 8f);

        private Vector3 _velocity;

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        public void SetBounds(Vector2 min, Vector2 max)
        {
            minBounds = min;
            maxBounds = max;
            clampToBounds = true;
        }

        private void LateUpdate()
        {
            if (target == null)
                return;

            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            if (clampToBounds)
            {
                desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
                desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
        }
    }
}
