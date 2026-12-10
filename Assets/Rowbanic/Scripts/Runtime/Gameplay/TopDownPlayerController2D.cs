using System;
using Rowbanic.Core;
using Rowbanic.Environment;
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
        [SerializeField] private RowbanicSpriteAnimator spriteAnimator;

        private static readonly int AnimMoveX = Animator.StringToHash("MoveX");
        private static readonly int AnimMoveY = Animator.StringToHash("MoveY");
        private static readonly int AnimSpeed = Animator.StringToHash("Speed");
        private static readonly int AnimIsMoving = Animator.StringToHash("IsMoving");

        private Rigidbody2D _body;
        private Vector2 _moveInput;
        private bool _isSprinting;
        private bool _hasAnimatorController;
        private bool _usesPackDirectionalAnimator;

        public Vector2 FacingDirection { get; private set; } = Vector2.down;

        public event Action OnActionExecuted;

        private void Awake()
        {
            _body = GetComponent<Rigidbody2D>();
            _body.gravityScale = 0f;
            _body.freezeRotation = true;

            if (spriteRenderer == null)
                spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            _hasAnimatorController = animator != null && animator.runtimeAnimatorController != null;

            if (spriteRenderer != null && GetComponent<YSortRenderer>() == null && GetComponent("YSortSprite") == null)
            {
                YSortRenderer ySort = gameObject.AddComponent<YSortRenderer>();
                float footOffset = RowbanicCharacterSelection.UsesAnimatedSheet ? -0.90f : -0.85f;
                ySort.Configure(spriteRenderer, footOffset, 0, isStatic: false);
            }

            MonoBehaviour packAnim = GetComponent("SimpleDirectionalSpriteAnimator") as MonoBehaviour;
            _usesPackDirectionalAnimator = packAnim != null && RowbanicCharacterSelection.Current == RowbanicCharacterVariant.Default;
            if (packAnim != null && !_usesPackDirectionalAnimator)
                packAnim.enabled = false;

            if (spriteAnimator == null)
                spriteAnimator = GetComponentInChildren<RowbanicSpriteAnimator>();

            if (!_usesPackDirectionalAnimator && RowbanicCharacterSelection.UsesAnimatedSheet)
            {
                if (spriteAnimator == null && spriteRenderer != null && !_hasAnimatorController)
                    spriteAnimator = gameObject.AddComponent<RowbanicSpriteAnimator>();

                if (spriteAnimator != null)
                {
                    spriteAnimator.enabled = true;
                    spriteAnimator.Configure(spriteRenderer, null, 32f, enableAutoBlink: true, unscaledTime: false);
                    spriteAnimator.Play("idle", 6f, loop: true);
                }
            }
            else if (!_usesPackDirectionalAnimator)
            {
                if (spriteAnimator != null)
                    spriteAnimator.enabled = false;

                Sprite selectedCharacter = RowbanicCharacterSelection.LoadCurrentSprite();
                if (spriteRenderer != null && selectedCharacter != null)
                    spriteRenderer.sprite = selectedCharacter;
            }
        }

        private void OnEnable()
        {
            EnsureInputSubscribed();
        }

        private void Start()
        {
            EnsureInputSubscribed();
        }

        private void OnDisable()
        {
            if (GameServices.Input != null)
                GameServices.Input.OnAttackPressed -= HandleActionPressed;
        }

        private void EnsureInputSubscribed()
        {
            if (GameServices.Input != null)
            {
                GameServices.Input.OnAttackPressed -= HandleActionPressed;
                GameServices.Input.OnAttackPressed += HandleActionPressed;
            }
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
            if (!_usesPackDirectionalAnimator && spriteRenderer != null && Mathf.Abs(move.x) > 0.05f)
                spriteRenderer.flipX = move.x < 0f;

            if (!_usesPackDirectionalAnimator && spriteAnimator != null && spriteAnimator.enabled && RowbanicCharacterSelection.UsesAnimatedSheet)
            {
                GameState state = GameServices.Bootstrapper != null
                    ? GameServices.Bootstrapper.CurrentState
                    : GameState.Playing;

                if (state == GameState.Dialogue)
                {
                    spriteAnimator.Play("talk", 8f, loop: true);
                }
                else if (state == GameState.ChapterComplete)
                {
                    spriteAnimator.Play("celebrating", 8f, loop: true);
                }
                else if (move.sqrMagnitude > 0.01f)
                {
                    if (_isSprinting)
                        spriteAnimator.Play("run", 12f, loop: true);
                    else
                        spriteAnimator.Play("walk", 9f, loop: true);
                }
                else
                {
                    spriteAnimator.Play("idle", 6f, loop: true);
                }
            }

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
