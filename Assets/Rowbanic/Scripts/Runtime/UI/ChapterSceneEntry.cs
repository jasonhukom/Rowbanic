using Rowbanic.Core;
using Rowbanic.Gameplay;
using Rowbanic.Input;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Rowbanic.UI
{
    /// <summary>
    /// Entry component for Story Mode gameplay scenes. Uses Inspector-placed world/UI if present,
    /// or constructs a complete playable 2D starter arena + responsive HUD + mobile controls.
    /// </summary>
    public sealed class ChapterSceneEntry : MonoBehaviour
    {
        [SerializeField] private string fallbackChapterId = "chapter_01_prologue";

        private void Start()
        {
            GameBootstrapper bootstrapper = GameBootstrapper.EnsureInitialized();
            if (GameServices.Story.ActiveChapter == null)
                GameServices.Story.StartChapter(fallbackChapterId);

            bootstrapper.SetState(GameState.Playing);

            TopDownPlayerController2D player = FindFirstObjectByType<TopDownPlayerController2D>();
            ChapterExitPortal portal = FindFirstObjectByType<ChapterExitPortal>();

            if (player == null)
                BuildStarterWorld(out player, out portal);

            ApplySavedPlayerPositionIfMatchingScene(player);

            InteractionDetector2D detector = player.GetComponent<InteractionDetector2D>();
            AttachCameraFollow(player.transform);

            if (FindFirstObjectByType<HudController>() == null)
                BuildStarterHud(player.transform, detector, portal);

            StoryChapterData chapter = GameServices.Story.ActiveChapter;
            if (chapter != null)
            {
                string bgmKey = !string.IsNullOrEmpty(chapter.bgmKey) ? chapter.bgmKey : AssetCatalog.Audio.BgmChapter01;
                GameServices.Audio?.PlayBgm(bgmKey);

                if (!string.IsNullOrEmpty(chapter.openingDialogueId) &&
                    !GameServices.Story.HasFlag("prologue_started"))
                {
                    GameServices.Dialogue?.StartDialogue(chapter.openingDialogueId);
                }
            }
        }

        private static void ApplySavedPlayerPositionIfMatchingScene(TopDownPlayerController2D player)
        {
            if (player == null || GameServices.SaveSystem == null)
                return;

            if (!GameServices.SaveSystem.TryLoad(0, out SaveData saveData))
                return;

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (saveData.sceneName == activeScene &&
                GameServices.Story?.ActiveChapter?.chapterId == saveData.activeChapterId)
            {
                Vector3 savedPos = new Vector3(saveData.playerPosX, saveData.playerPosY, saveData.playerPosZ);
                if (savedPos.sqrMagnitude > 0.001f)
                    player.transform.position = savedPos;
            }
        }

        private static void AttachCameraFollow(Transform target)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                camObj.AddComponent<AudioListener>();
            }

            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null)
                follow = cam.gameObject.AddComponent<CameraFollow2D>();

            follow.SetTarget(target);
            follow.SetBounds(new Vector2(-6f, -3.5f), new Vector2(6f, 3.5f));
        }

        private static void BuildStarterWorld(out TopDownPlayerController2D player, out ChapterExitPortal portal)
        {
            var worldRoot = new GameObject("World_Prologue");

            Sprite groundSprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.GroundTile);
            var groundGo = new GameObject("GroundFloor");
            groundGo.transform.SetParent(worldRoot.transform);
            SpriteRenderer groundRenderer = groundGo.AddComponent<SpriteRenderer>();
            groundRenderer.sprite = groundSprite;
            groundRenderer.drawMode = SpriteDrawMode.Tiled;
            groundRenderer.size = new Vector2(18f, 12f);
            groundRenderer.sortingOrder = -10;

            Sprite wallSprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.WallTile);
            CreateWall(worldRoot.transform, "Wall_Top", wallSprite, new Vector2(0f, 5.5f), new Vector2(18f, 1f));
            CreateWall(worldRoot.transform, "Wall_Bottom", wallSprite, new Vector2(0f, -5.5f), new Vector2(18f, 1f));
            CreateWall(worldRoot.transform, "Wall_Left", wallSprite, new Vector2(-8.5f, 0f), new Vector2(1f, 10f));
            CreateWall(worldRoot.transform, "Wall_Right", wallSprite, new Vector2(8.5f, 0f), new Vector2(1f, 10f));

            var playerGo = new GameObject("Player_Aria");
            playerGo.transform.position = new Vector3(-4f, 0f, 0f);
            SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.Protagonist);
            playerSr.sortingOrder = 5;

            BoxCollider2D playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.75f, 0.75f);

            player = playerGo.AddComponent<TopDownPlayerController2D>();
            playerGo.AddComponent<InteractionDetector2D>();

            var elderGo = new GameObject("NPC_ElderRowan");
            elderGo.transform.SetParent(worldRoot.transform);
            elderGo.transform.position = new Vector3(0.5f, 1.2f, 0f);
            SpriteRenderer elderSr = elderGo.AddComponent<SpriteRenderer>();
            elderSr.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.ElderNpc);
            elderSr.sortingOrder = 4;

            CircleCollider2D elderTrigger = elderGo.AddComponent<CircleCollider2D>();
            elderTrigger.isTrigger = true;
            elderTrigger.radius = 0.8f;

            StoryNpcInteractable elderNpc = elderGo.AddComponent<StoryNpcInteractable>();
            elderNpc.Configure("Elder Rowan", "elder_greeting", "Talk to");

            var portalGo = new GameObject("EasternWaystonePortal");
            portalGo.transform.SetParent(worldRoot.transform);
            portalGo.transform.position = new Vector3(5.5f, 0f, 0f);
            SpriteRenderer portalSr = portalGo.AddComponent<SpriteRenderer>();
            portalSr.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.ChapterPortal);
            portalSr.sortingOrder = 3;

            CircleCollider2D portalTrigger = portalGo.AddComponent<CircleCollider2D>();
            portalTrigger.isTrigger = true;
            portalTrigger.radius = 0.9f;

            portal = portalGo.AddComponent<ChapterExitPortal>();
            portal.Configure("Eastern Waystone", "met_elder_rowan", "entered_eastern_waystone");
        }

        private static void CreateWall(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var wall = new GameObject(name);
            wall.transform.SetParent(parent);
            wall.transform.position = new Vector3(pos.x, pos.y, 0f);

            SpriteRenderer sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.sortingOrder = 1;

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void BuildStarterHud(
            Transform playerTransform,
            InteractionDetector2D detector,
            ChapterExitPortal portal)
        {
            Canvas hudCanvas = UiHelpers.CreateResponsiveCanvas("StoryHudCanvas", sortingOrder: 10);
            RectTransform safeArea = UiHelpers.CreateSafeAreaRoot(hudCanvas.transform);

            HudController hud = hudCanvas.gameObject.AddComponent<HudController>();
            hud.BuildDefaultUi(safeArea);
            hud.BindWorldTargets(detector, portal);

            DialogueView dialogueView = hudCanvas.gameObject.AddComponent<DialogueView>();
            dialogueView.BuildDefaultUi(safeArea);

            PauseMenuController pauseMenu = hudCanvas.gameObject.AddComponent<PauseMenuController>();
            pauseMenu.BuildDefaultUi(safeArea, playerTransform, hud);

            BuildMobileControls(safeArea, hudCanvas.gameObject);
        }

        private static void BuildMobileControls(Transform safeAreaRoot, GameObject hostGo)
        {
            RectTransform container = UiHelpers.CreateRectTransform("MobileControlsContainer", safeAreaRoot);
            UiHelpers.StretchFull(container);

            RectTransform stickBaseRect = UiHelpers.CreateRectTransform("VirtualJoystickBase", container);
            stickBaseRect.anchorMin = new Vector2(0f, 0f);
            stickBaseRect.anchorMax = new Vector2(0f, 0f);
            stickBaseRect.pivot = new Vector2(0.5f, 0.5f);
            stickBaseRect.anchoredPosition = new Vector2(170f, 170f);
            stickBaseRect.sizeDelta = new Vector2(210f, 210f);

            Image baseImg = stickBaseRect.gameObject.AddComponent<Image>();
            baseImg.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiJoystickBase);
            baseImg.color = new Color(1f, 1f, 1f, 0.72f);

            RectTransform knobRect = UiHelpers.CreateRectTransform("VirtualJoystickKnob", stickBaseRect);
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.sizeDelta = new Vector2(96f, 96f);

            Image knobImg = knobRect.gameObject.AddComponent<Image>();
            knobImg.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiJoystickKnob);

            OnScreenStick stick = knobRect.gameObject.AddComponent<OnScreenStick>();
            stick.movementRange = 70f;
            stick.controlPath = "<Gamepad>/leftStick";

            OnScreenButton interactBtn = CreateTouchActionButton(
                container,
                "TouchInteractButton",
                "INTERACT",
                new Vector2(-130f, 150f),
                124f,
                "<Gamepad>/buttonNorth");

            OnScreenButton attackBtn = CreateTouchActionButton(
                container,
                "TouchAttackButton",
                "ACTION",
                new Vector2(-280f, 120f),
                104f,
                "<Gamepad>/buttonWest");

            OnScreenButton sprintBtn = CreateTouchActionButton(
                container,
                "TouchSprintButton",
                "SPRINT",
                new Vector2(-120f, 300f),
                96f,
                "<Gamepad>/leftStickPress");

            MobileControlsOverlay overlay = hostGo.AddComponent<MobileControlsOverlay>();
            overlay.BindRuntimeElements(container.gameObject, stick, interactBtn, attackBtn, sprintBtn, null);
        }

        private static OnScreenButton CreateTouchActionButton(
            Transform parent,
            string name,
            string label,
            Vector2 anchoredPos,
            float size,
            string controlPath)
        {
            RectTransform rect = UiHelpers.CreateRectTransform(name, parent);
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(size, size);

            Image img = rect.gameObject.AddComponent<Image>();
            img.sprite = AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiActionButton);

            Text txt = UiHelpers.CreateText("Label", rect, label, 18, TextAnchor.MiddleCenter, UiHelpers.TextPrimary, FontStyle.Bold);
            UiHelpers.StretchFull(txt.rectTransform);
            txt.raycastTarget = false;

            OnScreenButton btn = rect.gameObject.AddComponent<OnScreenButton>();
            btn.controlPath = controlPath;
            return btn;
        }
    }
}
