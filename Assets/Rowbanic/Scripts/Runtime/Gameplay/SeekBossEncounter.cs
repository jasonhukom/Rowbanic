using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>Small, non-lethal action-button boss encounter for the Chapter 4 finale.</summary>
    public sealed class SeekBossEncounter : MonoBehaviour, IInteractable
    {
        [SerializeField] private string requiredStoryFlag = "ch04_energy_cube_absorbed";
        [SerializeField] private string introDialogueId = "dlg_ch04_seek_intro";
        [SerializeField] private string defeatedDialogueId = "dlg_ch04_seek_defeated";
        [SerializeField] private int hitsRequired = 3;

        private TopDownPlayerController2D _player;
        private SpriteRenderer _visual;
        private int _hitsRemaining;
        private bool _waitingForIntro;
        private bool _encounterActive;

        public string DisplayPrompt => "Confront Seek";
        public Transform InteractionTransform => transform;

        private void Awake()
        {
            _visual = GetComponent<SpriteRenderer>();
            if (GetComponent<Collider2D>() == null)
            {
                CircleCollider2D trigger = gameObject.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 1.2f;
            }
        }

        private void OnDisable()
        {
            StopListening();
            if (_waitingForIntro && GameServices.Dialogue != null)
                GameServices.Dialogue.OnDialogueEnded -= HandleIntroEnded;
        }

        public bool CanInteract(GameObject interactor)
        {
            return (GameServices.Story == null || !GameServices.Story.HasFlag("ch04_seek_defeated")) &&
                   GameServices.Dialogue != null && !GameServices.Dialogue.IsRunning &&
                   (GameServices.Bootstrapper == null ||
                    GameServices.Bootstrapper.CurrentState == GameState.Playing);
        }

        public void Interact(GameObject interactor)
        {
            if (GameServices.Story == null || !GameServices.Story.HasFlag(requiredStoryFlag))
            {
                ShowToast("The Energy Cube can protect you. Find it before confronting Seek.");
                return;
            }

            _player = interactor != null ? interactor.GetComponent<TopDownPlayerController2D>() : null;
            if (_player == null)
                return;

            if (!string.IsNullOrWhiteSpace(introDialogueId) && GameServices.Dialogue != null)
            {
                _waitingForIntro = true;
                GameServices.Dialogue.OnDialogueEnded += HandleIntroEnded;
                if (GameServices.Dialogue.StartDialogue(introDialogueId))
                    return;

                GameServices.Dialogue.OnDialogueEnded -= HandleIntroEnded;
                _waitingForIntro = false;
            }

            BeginEncounter();
        }

        private void HandleIntroEnded()
        {
            if (!_waitingForIntro)
                return;

            _waitingForIntro = false;
            if (GameServices.Dialogue != null)
                GameServices.Dialogue.OnDialogueEnded -= HandleIntroEnded;
            BeginEncounter();
        }

        private void BeginEncounter()
        {
            if (_player == null || _encounterActive)
                return;

            _hitsRemaining = Mathf.Max(1, hitsRequired);
            _encounterActive = true;
            _player.OnActionExecuted += HandleAction;
            ShowToast($"Seek is pulling you in. Press Action to break free! ({_hitsRemaining} hits)", 5f);
        }

        private void HandleAction()
        {
            if (!_encounterActive)
                return;

            _hitsRemaining--;
            if (_visual != null)
                _visual.color = _hitsRemaining % 2 == 0 ? new Color(0.2f, 0.85f, 1f) : Color.white;

            if (_hitsRemaining > 0)
            {
                ShowToast($"Energy pulse! { _hitsRemaining } more hit(s) to escape the vortex.", 1.8f);
                return;
            }

            _encounterActive = false;
            StopListening();
            if (_visual != null)
                _visual.color = new Color(0.2f, 0.85f, 1f);

            GameServices.Story?.SetFlag("ch04_seek_defeated", true);
            GameServices.Story?.CompleteObjective("ch04_defeat_seek");
            SpawnRobloxHero();
            if (GameServices.Dialogue == null || !GameServices.Dialogue.StartDialogue(defeatedDialogueId))
                ShowToast("Seek is defeated. The village is safe!");
        }

        private void SpawnRobloxHero()
        {
            if (GameObject.Find("RobloxRowbanicHero") != null)
                return;

            GameObject hero = new GameObject("RobloxRowbanicHero");
            hero.transform.position = transform.position + new Vector3(-2f, 0.4f, 0f);
            SpriteRenderer visual = hero.AddComponent<SpriteRenderer>();
            visual.sprite = Resources.Load<Sprite>("Art/Characters/char_rowbanic_roblox");
            visual.sortingOrder = 6;
        }

        private void StopListening()
        {
            if (_player != null)
                _player.OnActionExecuted -= HandleAction;
        }

        private static void ShowToast(string message, float duration = 2.6f)
        {
            FindFirstObjectByType<Rowbanic.UI.HudController>()?.ShowToast(message, duration);
        }
    }
}
