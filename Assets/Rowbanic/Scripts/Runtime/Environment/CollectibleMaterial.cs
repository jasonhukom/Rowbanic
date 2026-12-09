using Rowbanic.Core;
using Rowbanic.Gameplay;
using UnityEngine;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Pickable Layer-4 environmental material (wildflower, mushroom, river stone, herb, timber).
    /// Clearly distinguished from non-collectible scenery by a subtle animated glint and interactable prompt.
    /// </summary>
    public sealed class CollectibleMaterial : MonoBehaviour, IInteractable
    {
        [SerializeField] private string worldObjectId = string.Empty;
        [SerializeField] private string itemId = "wildflower";
        [SerializeField] private string displayName = "Wildflower";
        [SerializeField] private int amount = 1;
        [SerializeField] private SpriteRenderer itemRenderer;
        [SerializeField] private SpriteRenderer glintRenderer;
        [SerializeField] private bool hideAfterCollect = true;

        private Collider2D _triggerCollider;
        private bool _collected;
        private bool _playingPickupAnim;
        private float _pickupTimer;
        private float _glintPhase;
        private Vector3 _baseGlintLocalPos;
        private Vector3 _baseItemLocalPos;

        public string DisplayPrompt => _collected ? string.Empty : $"Collect {displayName}";
        public Transform InteractionTransform => transform;

        public void Configure(
            string uniqueWorldId,
            string materialItemId,
            string materialDisplayName,
            SpriteRenderer renderer,
            SpriteRenderer glint,
            int quantity = 1,
            bool hideOnCollect = true)
        {
            worldObjectId = uniqueWorldId ?? string.Empty;
            itemId = materialItemId ?? "wildflower";
            displayName = materialDisplayName ?? "Material";
            amount = Mathf.Max(1, quantity);
            itemRenderer = renderer;
            glintRenderer = glint;
            hideAfterCollect = hideOnCollect;

            if (glintRenderer != null)
                _baseGlintLocalPos = glintRenderer.transform.localPosition;
            if (itemRenderer != null)
                _baseItemLocalPos = itemRenderer.transform.localPosition;
        }

        private void Awake()
        {
            _glintPhase = (transform.position.x * 0.73f) + (transform.position.y * 1.19f);

            _triggerCollider = GetComponent<Collider2D>();
            if (_triggerCollider == null)
            {
                CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 1.05f;
                _triggerCollider = trigger;
            }
            else
            {
                _triggerCollider.isTrigger = true;
            }

            if (itemRenderer == null)
                itemRenderer = GetComponentInChildren<SpriteRenderer>();

            if (glintRenderer != null)
                _baseGlintLocalPos = glintRenderer.transform.localPosition;
            if (itemRenderer != null)
                _baseItemLocalPos = itemRenderer.transform.localPosition;
        }

        private void Start()
        {
            if (GameServices.Story != null &&
                !string.IsNullOrEmpty(worldObjectId) &&
                GameServices.Story.HasCollectedWorldItem(worldObjectId))
            {
                _collected = true;
                ApplyAlreadyCollectedState();
            }
        }

        private void Update()
        {
            if (_playingPickupAnim)
            {
                _pickupTimer += Time.deltaTime;
                float t = Mathf.Clamp01(_pickupTimer / 0.22f);
                if (itemRenderer != null)
                {
                    itemRenderer.transform.localPosition = _baseItemLocalPos + new Vector3(0f, t * 0.45f, 0f);
                    Color c = itemRenderer.color;
                    c.a = 1f - t;
                    itemRenderer.color = c;
                }

                if (t >= 1f)
                {
                    _playingPickupAnim = false;
                    if (hideAfterCollect)
                        gameObject.SetActive(false);
                }

                return;
            }

            if (_collected || glintRenderer == null)
                return;

            float pulse = Mathf.Sin(Time.time * 3.6f + _glintPhase);
            glintRenderer.transform.localPosition = _baseGlintLocalPos + new Vector3(0f, pulse * 0.06f, 0f);
            float scale = 0.72f + 0.22f * pulse;
            glintRenderer.transform.localScale = new Vector3(scale, scale, 1f);
            Color gc = glintRenderer.color;
            gc.a = 0.65f + 0.35f * Mathf.Abs(pulse);
            glintRenderer.color = gc;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !_collected &&
                   (GameServices.Bootstrapper == null ||
                    GameServices.Bootstrapper.CurrentState == GameState.Playing);
        }

        public void Interact(GameObject interactor)
        {
            if (_collected)
                return;

            bool recorded = GameServices.Story == null ||
                            GameServices.Story.CollectWorldItem(worldObjectId, itemId, displayName, amount);
            if (!recorded)
                return;

            _collected = true;
            if (_triggerCollider != null)
                _triggerCollider.enabled = false;

            if (glintRenderer != null)
                glintRenderer.enabled = false;

            GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxInteract);

            int total = GameServices.Story != null ? GameServices.Story.GetTotalInventoryCount() : amount;
            int itemCount = GameServices.Story != null ? GameServices.Story.GetInventoryCount(itemId) : amount;
            Rowbanic.UI.HudController hud = FindFirstObjectByType<Rowbanic.UI.HudController>();
            hud?.ShowToast($"+{amount} {displayName} ({itemCount} | Bag: {total})", 2.0f);

            _playingPickupAnim = true;
            _pickupTimer = 0f;
        }

        private void ApplyAlreadyCollectedState()
        {
            if (_triggerCollider != null)
                _triggerCollider.enabled = false;
            if (glintRenderer != null)
                glintRenderer.enabled = false;
            if (hideAfterCollect)
                gameObject.SetActive(false);
        }
    }
}
