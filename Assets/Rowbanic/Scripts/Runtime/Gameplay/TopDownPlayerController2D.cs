using System;
using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Top-down 2D RPG movement controller driven by cross-platform IGameInputSource (PC & Mobile).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class TopDownPlayerController2D : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float sprintMultiplier = 1.45f;

        [Header("Optional Visuals")]
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;

        private static readonly int AnimMoveX = Animator.StringToHash("MoveX");
        private static readonly int AnimMoveY = Animator.StringToHash("MoveY");
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        private Rigidbody2D _body;
        private Vector2 _moveInput;
        private bool _isSprinting;
        private bool _hasAnimatorController;

        public Vector2 FacingDirection { get; private set; } = Vector2.down;

        public event Action OnActionExecuted;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            Sprite selectedCharacter = RowbanicCharacterSelection.LoadCurrentSprite();
            if (spriteRenderer != null && selectedCharacter != null)
                spriteRenderer.sprite = selectedCharacter;

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _hasAnimatorController = animator != null && animator.runtimeAnimatorController != null;
        }

        private void OnEnable()
        {
            if (GameServices.Input != null)
                GameServices.Input.OnAttackPressed += HandleActionPressed;
        }

        private void OnDisable()
        {
            if (GameServices.Input != null)
                GameServices.Input.OnAttackPressed -= HandleActionPressed;
        }

        private void Update()
        {
            if (!IsGameplayActive())
            {
                _moveInput = Vector2.zero;
                _isSprinting = false;
                UpdateVisuals(Vector2.zero);
                return;
            }

            _moveInput = GameServices.Input != null ? GameServices.Input.MoveVector : Vector2.zero;
            if (_moveInput.sqrMagnitude > 1f)
                _moveInput.Normalize();

            _isSprinting = GameServices.Input != null && GameServices.Input.IsSprintHeld;

            if (_moveInput.sqrMagnitude > 0.001f)
                FacingDirection = _moveInput.normalized;

            UpdateVisuals(_moveInput);
        }

        private void FixedUpdate()
        {
            if (!IsGameplayActive())
            {
                _body.linearVelocity = Vector2.zero;
                return;
            }

            float speed = moveSpeed * (_isSprinting ? sprintMultiplier : 1f);
            _body.linearVelocity = _moveInput * speed;
        }

        private bool IsGameplayActive()
        {
            return GameServices.Bootstrapper == null ||
                   GameServices.Bootstrapper.CurrentState == GameState.Playing;
        }

        private void HandleActionPressed()
        {
            if (!IsGameplayActive())
                return;

            OnActionExecuted?.Invoke();
        }

        private void UpdateVisuals(Vector2 move)
        {
            if (spriteRenderer != null && Mathf.Abs(move.x) > 0.05f)
                spriteRenderer.flipX = move.x < 0f;

            if (!_hasAnimatorController || animator == null)
                return;

            bool moving = move.sqrMagnitude > 0.01f;
            animator.SetFloat(AnimMoveX, FacingDirection.x);
            animator.SetFloat(AnimMoveY, FacingDirection.y);
            animator.SetFloat(AnimSpeed, move.magnitude);
            animator.SetBool(AnimIsMoving, moving);
        }
    }
}
