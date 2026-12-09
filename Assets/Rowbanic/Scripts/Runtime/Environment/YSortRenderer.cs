using UnityEngine;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Standard sorting order bands and deterministic Y-sort calculation for 2D adventure layers.
    /// </summary>
    public static class EnvironmentSortBands
    {
        public const int BaseGroundOrder = -20000;
        public const int GroundTransitionOrder = -19500;
        public const int GroundDecalOrder = -19000;
        public const int WaterBaseOrder = -17000;
        public const int WaterOverlayOrder = -16800;
        public const int WaterDecalOrder = -16600;
        public const int GroundShadowOrder = -16400;
        public const int BridgeDeckOrder = -16000;
        public const float YSortPrecision = 100f;
        public const int MinDynamicOrder = -12000;
        public const int MaxDynamicOrder = 12000;

        /// <summary>
        /// Converts a world-space ground contact Y coordinate into a 2D sortingOrder.
        /// Lower Y (further south / closer to camera) receives a higher sortingOrder.
        /// </summary>
        public static int ComputeYSortOrder(float anchorWorldY, int orderOffset = 0)
        {
            int yOrder = -Mathf.RoundToInt(anchorWorldY * YSortPrecision);
            return Mathf.Clamp(yOrder + orderOffset, MinDynamicOrder, MaxDynamicOrder);
        }
    }

    /// <summary>
    /// Dynamically updates SpriteRenderer.sortingOrder from ground-contact Y position.
    /// Stationary objects compute once on Awake/Start; moving actors update only when Y changes.
    /// </summary>
    public sealed class YSortRenderer : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private Transform anchorTransform;
        [SerializeField] private float footOffsetY;
        [SerializeField] private int orderOffset;
        [SerializeField] private bool isStaticObject;

        private float _lastSortedY = float.NaN;
        private int _lastOrder = int.MinValue;

        public float AnchorWorldY =>
            (anchorTransform != null ? anchorTransform.position.y : transform.position.y) + footOffsetY;

        public void Configure(
            SpriteRenderer renderer,
            float footYOffset = 0f,
            int additionalOrderOffset = 0,
            bool isStatic = false,
            Transform customAnchor = null)
        {
            targetRenderer = renderer;
            anchorTransform = customAnchor;
            footOffsetY = footYOffset;
            orderOffset = additionalOrderOffset;
            isStaticObject = isStatic;
            _lastSortedY = float.NaN;
            _lastOrder = int.MinValue;

            if (targetRenderer != null)
                targetRenderer.sortingLayerName = "Default";

            ApplySortOrder(force: true);
        }

        private void Awake()
        {
            if (targetRenderer == null)
                targetRenderer = GetComponent<SpriteRenderer>();

            if (targetRenderer != null)
                targetRenderer.sortingLayerName = "Default";

            ApplySortOrder(force: true);
        }

        private void Start()
        {
            ApplySortOrder(force: true);
            if (isStaticObject)
                enabled = false;
        }

        private void LateUpdate()
        {
            ApplySortOrder(force: false);
        }

        public void ApplySortOrder(bool force)
        {
            if (targetRenderer == null)
                return;

            float anchorY = AnchorWorldY;
            if (!force && Mathf.Abs(anchorY - _lastSortedY) < 0.0005f)
                return;

            _lastSortedY = anchorY;
            int computed = EnvironmentSortBands.ComputeYSortOrder(anchorY, orderOffset);
            if (force || computed != _lastOrder)
            {
                _lastOrder = computed;
                targetRenderer.sortingOrder = computed;
            }
        }
    }
}
