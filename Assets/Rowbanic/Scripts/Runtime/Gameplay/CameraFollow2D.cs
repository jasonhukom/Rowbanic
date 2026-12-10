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
        [SerializeField] private bool clampViewportExtents;
        [SerializeField] private Vector2 minBounds = new Vector2(-12f, -8f);
        [SerializeField] private Vector2 maxBounds = new Vector2(12f, 8f);

        private Vector3 _velocity;
        private Camera _camera;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
        }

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
                Vector2 effMin = minBounds;
                Vector2 effMax = maxBounds;

                if (clampViewportExtents)
                {
                    if (_camera == null)
                        _camera = GetComponent<Camera>();

                    if (_camera != null && _camera.orthographic)
                    {
                        float halfH = _camera.orthographicSize;
                        float halfW = halfH * _camera.aspect;
                        float width = maxBounds.x - minBounds.x;
                        float height = maxBounds.y - minBounds.y;

                        if (width <= halfW * 2f)
                            effMin.x = effMax.x = (minBounds.x + maxBounds.x) * 0.5f;
                        else
                        {
                            effMin.x += halfW;
                            effMax.x -= halfW;
                        }

                        if (height <= halfH * 2f)
                            effMin.y = effMax.y = (minBounds.y + maxBounds.y) * 0.5f;
                        else
                        {
                            effMin.y += halfH;
                            effMax.y -= halfH;
                        }
                    }
                }

                desired.x = Mathf.Clamp(desired.x, effMin.x, effMax.x);
                desired.y = Mathf.Clamp(desired.y, effMin.y, effMax.y);
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref _velocity, smoothTime);
        }
    }
}
