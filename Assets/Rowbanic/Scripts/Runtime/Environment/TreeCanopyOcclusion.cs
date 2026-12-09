using Rowbanic.Gameplay;
using UnityEngine;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Gently softens canopy alpha when Rowbanic walks directly behind a tree crown,
    /// while preserving canopy foreground sorting order above the player.
    /// </summary>
    public sealed class TreeCanopyOcclusion : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer canopyRenderer;
        [SerializeField] private Transform trunkAnchor;
        [SerializeField] private float playerFootOffsetY = -0.90f;
        [SerializeField] private float canopyHalfWidth = 1.2f;
        [SerializeField] private float canopyHeight = 2.65f;
        [SerializeField] private float occludedAlpha = 0.66f;
        [SerializeField] private float fadeSpeed = 8f;

        private Transform _playerTransform;
        private float _currentAlpha = 1f;

        public void Configure(
            SpriteRenderer renderer,
            Transform anchor,
            float halfWidth = 1.2f,
            float height = 2.65f,
            float occludedAlphaValue = 0.66f)
        {
            canopyRenderer = renderer;
            trunkAnchor = anchor;
            canopyHalfWidth = halfWidth;
            canopyHeight = height;
            occludedAlpha = occludedAlphaValue;
        }

        private void Start()
        {
            if (canopyRenderer == null)
                canopyRenderer = GetComponent<SpriteRenderer>();

            TopDownPlayerController2D player = FindFirstObjectByType<TopDownPlayerController2D>();
            if (player != null)
                _playerTransform = player.transform;
        }

        private void LateUpdate()
        {
            if (canopyRenderer == null || trunkAnchor == null)
                return;

            if (_playerTransform == null)
            {
                TopDownPlayerController2D player = FindFirstObjectByType<TopDownPlayerController2D>();
                if (player == null)
                    return;

                _playerTransform = player.transform;
            }

            float trunkY = trunkAnchor.position.y;
            float trunkX = trunkAnchor.position.x;
            float playerFootY = _playerTransform.position.y + playerFootOffsetY;
            float playerX = _playerTransform.position.x;

            bool behindCanopy = playerFootY > trunkY + 0.05f &&
                                playerFootY < trunkY + canopyHeight &&
                                Mathf.Abs(playerX - trunkX) < canopyHalfWidth;

            float targetAlpha = behindCanopy ? occludedAlpha : 1f;
            if (!Mathf.Approximately(_currentAlpha, targetAlpha))
            {
                _currentAlpha = Mathf.MoveTowards(_currentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);
                Color c = canopyRenderer.color;
                c.a = _currentAlpha;
                canopyRenderer.color = c;
            }
        }
    }
}
