using System;
using System.Collections.Generic;
using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Detects nearby IInteractable targets around the player and triggers interaction on PC/Mobile input.
    /// </summary>
    public sealed class InteractionDetector2D : MonoBehaviour
    {
        [SerializeField] private float detectionRadius = 1.6f;

        private readonly List<IInteractable> _nearby = new List<IInteractable>();
        private IInteractable _currentTarget;

        public IInteractable CurrentTarget => _currentTarget;

        public event Action<IInteractable> OnTargetChanged;

        private void Awake()
        {
            CircleCollider2D trigger = GetComponent<CircleCollider2D>();
            if (trigger == null)
                trigger = gameObject.AddComponent<CircleCollider2D>();

            trigger.isTrigger = true;
            trigger.radius = detectionRadius;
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
                GameServices.Input.OnInteractPressed -= TriggerCurrentInteraction;
        }

        private void EnsureInputSubscribed()
        {
            if (GameServices.Input != null)
            {
                GameServices.Input.OnInteractPressed -= TriggerCurrentInteraction;
                GameServices.Input.OnInteractPressed += TriggerCurrentInteraction;
            }
        }

        private void Update()
        {
            RefreshNearestTarget();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            IInteractable interactable = other.GetComponent<IInteractable>();
            if (interactable != null && !_nearby.Contains(interactable))
                _nearby.Add(interactable);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            IInteractable interactable = other.GetComponent<IInteractable>();
            if (interactable != null)
                _nearby.Remove(interactable);
        }

        public void TriggerCurrentInteraction()
        {
            if (this == null || !isActiveAndEnabled)
                return;

            if (GameServices.Bootstrapper != null &&
                GameServices.Bootstrapper.CurrentState != GameState.Playing)
            {
                return;
            }

            RefreshNearestTarget();
            if (_currentTarget != null && _currentTarget.CanInteract(gameObject))
                _currentTarget.Interact(gameObject);
        }

        private void RefreshNearestTarget()
        {
            IInteractable best = null;
            float bestDistSq = float.MaxValue;
            Vector3 origin = transform.position;

            for (int i = _nearby.Count - 1; i >= 0; i--)
            {
                IInteractable candidate = _nearby[i];
                if (candidate == null || candidate.InteractionTransform == null)
                {
                    _nearby.RemoveAt(i);
                    continue;
                }

                if (!candidate.CanInteract(gameObject))
                    continue;

                float distSq = (candidate.InteractionTransform.position - origin).sqrMagnitude;
                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = candidate;
                }
            }

            if (!ReferenceEquals(_currentTarget, best))
            {
                _currentTarget = best;
                OnTargetChanged?.Invoke(_currentTarget);
            }
        }
    }
}
