using UnityEngine;

namespace Rowbanic.UI
{
    /// <summary>
    /// Pure safe-area anchor math separated from MonoBehaviour for deterministic EditMode testing.
    /// </summary>
    public static class SafeAreaMath
    {
        public static void ComputeNormalizedAnchors(
            Rect safeArea,
            int screenWidth,
            int screenHeight,
            out Vector2 anchorMin,
            out Vector2 anchorMax)
        {
            if (screenWidth <= 0 || screenHeight <= 0)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
                return;
            }

            Vector2 min = safeArea.position;
            Vector2 max = safeArea.position + safeArea.size;

            min.x = Mathf.Clamp01(min.x / screenWidth);
            min.y = Mathf.Clamp01(min.y / screenHeight);
            max.x = Mathf.Clamp01(max.x / screenWidth);
            max.y = Mathf.Clamp01(max.y / screenHeight);

            anchorMin = min;
            anchorMax = max;
        }
    }

    /// <summary>
    /// Adjusts RectTransform anchors to Screen.safeArea for notched mobile displays while staying
    /// full-screen on PC monitors.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect _lastSafeArea = Rect.zero;
        private Vector2Int _lastScreenSize = Vector2Int.zero;

        private void Awake()
        {
            _rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged();
        }

        private void Update()
        {
            ApplyIfChanged();
        }

        public void ApplyIfChanged()
        {
            if (_rectTransform == null)
                _rectTransform = GetComponent<RectTransform>();

            Rect currentSafeArea = Screen.safeArea;
            Vector2Int currentSize = new Vector2Int(Screen.width, Screen.height);

            if (currentSafeArea == _lastSafeArea && currentSize == _lastScreenSize)
                return;

            _lastSafeArea = currentSafeArea;
            _lastScreenSize = currentSize;

            SafeAreaMath.ComputeNormalizedAnchors(
                currentSafeArea,
                currentSize.x,
                currentSize.y,
                out Vector2 anchorMin,
                out Vector2 anchorMax);

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
