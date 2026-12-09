using Rowbanic.Core;
using Rowbanic.Content;
using Rowbanic.Environment;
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
    /// or constructs a complete playable 2D chapter arena + responsive HUD + mobile controls.
    /// </summary>
    public sealed class ChapterSceneEntry : MonoBehaviour
    {
        [SerializeField] private string fallbackChapterId = "ch01_girlfriend_quest";

        private void Start()
        {
            GameBootstrapper bootstrapper = GameBootstrapper.EnsureInitialized();
            if (GameServices.Story.ActiveChapter == null)
            {
                if (!GameServices.Story.StartChapter(fallbackChapterId))
                {
                    StoryChapterData first = GameServices.Story.GetFirstChapter();
                    if (first != null)
                        GameServices.Story.StartChapter(first.chapterId);
                }
            }

            bootstrapper.SetState(GameState.Playing);

            TopDownPlayerController2D player = FindFirstObjectByType<TopDownPlayerController2D>();
            ChapterExitPortal portal = FindFirstObjectByType<ChapterExitPortal>();

            string chapterId = GameServices.Story.ActiveChapter != null
                ? GameServices.Story.ActiveChapter.chapterId
                : fallbackChapterId;

            string npcName;
            if (player == null)
                BuildStarterWorld(chapterId, out player, out portal, out npcName);
            else
                npcName = FindFirstObjectByType<StoryNpcInteractable>()?.DisplayPrompt ?? "your companion";

            portal = CampaignSceneSetup.Configure(chapterId, player.transform, out npcName);
            ApplySavedPlayerPositionIfMatchingScene(player);

            InteractionDetector2D detector = player.GetComponent<InteractionDetector2D>();
            AttachCameraFollow(player.transform, chapterId);

            HudController hud = FindFirstObjectByType<HudController>();
            if (hud == null)
                hud = BuildStarterHud(player.transform, detector, portal);

            StoryChapterData chapter = GameServices.Story.ActiveChapter;
            if (chapter != null)
            {
                string bgmKey = !string.IsNullOrEmpty(chapter.bgmKey) ? chapter.bgmKey : AssetCatalog.Audio.BgmChapter01;
                GameServices.Audio?.PlayBgm(bgmKey);

                if (!string.IsNullOrEmpty(chapter.openingDialogueId) &&
                    !GameServices.Story.HasFlag("opening_played_" + chapter.chapterId))
                {
                    GameServices.Story.SetFlag("opening_played_" + chapter.chapterId, true);
                    GameServices.Dialogue?.StartDialogue(chapter.openingDialogueId);
                }
                else if (hud != null)
                {
                    string moveHint = GameServices.Platform != null && GameServices.Platform.ShouldShowTouchControls
                        ? $"Use stick to move — Tap Interact near {npcName}"
                        : $"Move with WASD/Arrows — Press [E] near {npcName}";
                    hud.ShowToast(moveHint, 4f);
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

        private static void AttachCameraFollow(Transform target, string chapterId)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 5.5f;
                cam.transform.position = new Vector3(0f, 0f, -10f);
                camObj.AddComponent<AudioListener>();
            }

            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            if (follow == null)
                follow = cam.gameObject.AddComponent<CameraFollow2D>();

            follow.SetTarget(target);
            if (chapterId == "ch01_girlfriend_quest")
            {
                follow.SetBounds(new Vector2(-8.2f, -4.4f), new Vector2(12.2f, 4.4f));
                return;
            }

            float maxX = chapterId == "ch02_sun_hostage" ? 25f :
                         chapterId == "ch04_depression_finale" ? 21f :
                         chapterId == "ch03_confrontation" ? 15f : 14f;
            follow.SetBounds(new Vector2(-9f, -3f), new Vector2(maxX, 3f));
        }

        private static void BuildStarterWorld(
            string chapterId,
            out TopDownPlayerController2D player,
            out ChapterExitPortal portal,
            out string partnerName)
        {
            GetChapterTheme(
                chapterId,
                out string groundKey,
                out string wallKey,
                out string partnerSpriteKey,
                out partnerName,
                out string dialogueId,
                out string portalSpriteKey,
                out string portalName,
                out string requiredFlag,
                out string lockedHint,
                out string[] propKeys);

            var worldRoot = new GameObject("World_" + chapterId);
            bool isChapterOne = chapterId == "ch01_girlfriend_quest";

            if (isChapterOne)
            {
                new EnvironmentMapBuilder().BuildMap(Chapter01MapLayout.CreateDefinition(), worldRoot.transform);
            }
            else
            {
                Sprite groundSprite = AssetCatalog.LoadOptionalSprite(groundKey) ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.GroundTile);
                var groundGo = new GameObject("GroundFloor");
                groundGo.transform.SetParent(worldRoot.transform);
                SpriteRenderer groundRenderer = groundGo.AddComponent<SpriteRenderer>();
                groundRenderer.sprite = groundSprite;
                groundRenderer.drawMode = SpriteDrawMode.Tiled;
                groundRenderer.size = new Vector2(54f, 20f);
                groundRenderer.sortingOrder = EnvironmentSortBands.BaseGroundOrder;

                Sprite wallSprite = AssetCatalog.LoadOptionalSprite(wallKey) ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.WallTile);
                CreateWall(worldRoot.transform, "Wall_Top", wallSprite, new Vector2(0f, 10.5f), new Vector2(54f, 1f));
                CreateWall(worldRoot.transform, "Wall_Bottom", wallSprite, new Vector2(0f, -10.5f), new Vector2(54f, 1f));
                CreateWall(worldRoot.transform, "Wall_Left", wallSprite, new Vector2(-26.5f, 0f), new Vector2(1f, 20f));
                CreateWall(worldRoot.transform, "Wall_Right", wallSprite, new Vector2(26.5f, 0f), new Vector2(1f, 20f));

                PlaceDecorativeProps(worldRoot.transform, propKeys);
            }

            var playerGo = new GameObject("Player_Rowbanic");
            playerGo.transform.position = isChapterOne ? Chapter01MapLayout.PlayerSpawnPosition : new Vector3(-3f, 0f, 0f);
            SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.sprite = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.PlayerMenu)
                ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.Protagonist);
            playerSr.sortingLayerName = "Default";
            playerSr.sortingOrder = 5;

            CapsuleCollider2D playerCol = playerGo.AddComponent<CapsuleCollider2D>();
            playerCol.direction = CapsuleDirection2D.Horizontal;
            playerCol.offset = new Vector2(0f, -0.58f);
            playerCol.size = new Vector2(0.64f, 0.42f);

            RowbanicSpriteAnimator playerAnimator = playerGo.AddComponent<RowbanicSpriteAnimator>();
            playerAnimator.Configure(playerSr, null, 32f, enableAutoBlink: true, unscaledTime: false);

            player = playerGo.AddComponent<TopDownPlayerController2D>();
            playerGo.AddComponent<InteractionDetector2D>();

            var npcGo = new GameObject("NPC_" + partnerName.Replace(" ", string.Empty));
            npcGo.transform.SetParent(worldRoot.transform);
            npcGo.transform.position = isChapterOne ? Chapter01MapLayout.LunaPosition : new Vector3(0.5f, 0.8f, 0f);
            SpriteRenderer npcSr = npcGo.AddComponent<SpriteRenderer>();
            npcSr.sprite = AssetCatalog.LoadOptionalSprite(partnerSpriteKey)
                ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.ElderNpc);
            YSortRenderer npcSort = npcGo.AddComponent<YSortRenderer>();
            npcSort.Configure(npcSr, -1.0f, 0, isStatic: true);

            CircleCollider2D npcTrigger = npcGo.AddComponent<CircleCollider2D>();
            npcTrigger.isTrigger = true;
            npcTrigger.radius = 1.15f;

            StoryNpcInteractable npc = npcGo.AddComponent<StoryNpcInteractable>();
            npc.Configure(partnerName, dialogueId, "Talk to");

            var portalGo = new GameObject("ChapterExitPortal");
            portalGo.transform.SetParent(worldRoot.transform);
            portalGo.transform.position = isChapterOne ? Chapter01MapLayout.ExitPortalPosition : new Vector3(5.5f, 0f, 0f);
            SpriteRenderer portalSr = portalGo.AddComponent<SpriteRenderer>();
            portalSr.sprite = AssetCatalog.LoadOptionalSprite(portalSpriteKey)
                ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.ChapterPortal);
            YSortRenderer portalSort = portalGo.AddComponent<YSortRenderer>();
            portalSort.Configure(portalSr, -1.35f, 0, isStatic: true);

            CircleCollider2D portalTrigger = portalGo.AddComponent<CircleCollider2D>();
            portalTrigger.isTrigger = true;
            portalTrigger.radius = 1.25f;

            portal = portalGo.AddComponent<ChapterExitPortal>();
            portal.Configure(portalName, requiredFlag, string.Empty, lockedHint);
        }

        private static void GetChapterTheme(
            string chapterId,
            out string groundKey,
            out string wallKey,
            out string partnerSpriteKey,
            out string partnerName,
            out string dialogueId,
            out string portalSpriteKey,
            out string portalName,
            out string requiredFlag,
            out string lockedHint,
            out string[] propKeys)
        {
            switch (chapterId)
            {
                case "ch02_sun_hostage":
                    groundKey = "Art/Environment/Tiles/env_tile_sand_day";
                    wallKey = "Art/Environment/Tiles/env_tile_stone_day";
                    partnerSpriteKey = AssetCatalog.PixelArt.SunMenu;
                    partnerName = "The Sun & Crew";
                    dialogueId = "dlg_ch02_intro";
                    portalSpriteKey = "Art/Environment/Props/env_signpost_day";
                    portalName = "Canyon Gate";
                    requiredFlag = "ch02_mirrors_aligned";
                    lockedHint = "Talk to the crew and align the reflectors first.";
                    propKeys = new[]
                    {
                        "Art/Environment/Props/env_sun_cage_day",
                        "Art/Environment/Props/env_rock_day",
                        "Art/Environment/Props/env_bush_day",
                        "Art/Environment/Props/env_rock_day"
                    };
                    break;

                case "ch04_depression_finale":
                    groundKey = "Art/Environment/Tiles/env_tile_grass_top_night";
                    wallKey = "Art/Environment/Tiles/env_tile_dirt_dark_night";
                    partnerSpriteKey = AssetCatalog.PixelArt.FriendMenu;
                    partnerName = "Friend & Luna";
                    dialogueId = "dlg_ch04_intro";
                    portalSpriteKey = "Art/Environment/Props/env_bench_night";
                    portalName = "Lakeside Bench";
                    requiredFlag = "ch04_next_step_chosen";
                    lockedHint = "Talk with your friends by the lakeside first.";
                    propKeys = new[]
                    {
                        "Art/Environment/Props/env_campfire_night",
                        "Art/Environment/Props/env_lamp_night",
                        "Art/Environment/Props/env_tree_pine_night",
                        "Art/Environment/Props/env_flower_white_night"
                    };
                    break;

                case "ch03_confrontation":
                    groundKey = "Art/Environment/Tiles/env_tile_stone_night";
                    wallKey = "Art/Environment/Tiles/env_tile_dirt_dark_night";
                    partnerSpriteKey = "Art/Characters/char_friend_menu";
                    partnerName = "IRL Rowbanic";
                    dialogueId = "dlg_ch03_roommate";
                    portalSpriteKey = "Art/Environment/Props/env_signpost_night";
                    portalName = "Leave the Hallway";
                    requiredFlag = "ch03_clue_found";
                    lockedHint = "Check the open room and find the blue hand clue.";
                    propKeys = new[]
                    {
                        "Art/Environment/Props/env_lamp_night",
                        "Art/Environment/Props/env_phone_night",
                        "Art/Environment/Props/env_journal_night",
                        "Art/Environment/Props/env_bench_night"
                    };
                    break;

                case "ch01_girlfriend_quest":
                default:
                    groundKey = "Art/Environment/Tiles/env_tile_grass_top_day";
                    wallKey = "Art/Environment/Tiles/env_tile_dirt_dark_day";
                    partnerSpriteKey = AssetCatalog.PixelArt.LunaMenu;
                    partnerName = "Luna";
                    dialogueId = "dlg_ch01_intro";
                    portalSpriteKey = "Art/Environment/Props/env_bridge_piece_day";
                    portalName = "River Bridge";
                    requiredFlag = chapterId == "ch03_confrontation" ? string.Empty : "ch01_bridge_complete";
                    lockedHint = "Talk to Luna and finish building the bridge first.";
                    propKeys = new[]
                    {
                        "Art/Environment/Props/env_tree_pine_day",
                        "Art/Environment/Props/env_tree_round_day",
                        "Art/Environment/Props/env_flower_red_day",
                        "Art/Environment/Props/env_rock_day"
                    };
                    break;
            }
        }

        private static void PlaceDecorativeProps(Transform parent, string[] propKeys)
        {
            if (propKeys == null || propKeys.Length == 0)
                return;

            Vector2[] spots =
            {
                new Vector2(-6.2f, 3.2f),
                new Vector2(2.8f, 3.3f),
                new Vector2(-2.2f, -3.1f),
                new Vector2(6.0f, -3.0f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                Sprite propSprite = AssetCatalog.LoadOptionalSprite(propKeys[i % propKeys.Length]);
                if (propSprite == null)
                    continue;

                var propGo = new GameObject($"Prop_{i}");
                propGo.transform.SetParent(parent);
                propGo.transform.position = new Vector3(spots[i].x, spots[i].y, 0f);
                SpriteRenderer sr = propGo.AddComponent<SpriteRenderer>();
                sr.sprite = propSprite;
                sr.sortingOrder = 1;
            }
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

        private static HudController BuildStarterHud(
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
            return hud;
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
            baseImg.sprite = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.JoystickBase)
                ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiJoystickBase);
            baseImg.color = new Color(1f, 1f, 1f, 0.78f);

            RectTransform knobRect = UiHelpers.CreateRectTransform("VirtualJoystickKnob", stickBaseRect);
            knobRect.anchorMin = new Vector2(0.5f, 0.5f);
            knobRect.anchorMax = new Vector2(0.5f, 0.5f);
            knobRect.sizeDelta = new Vector2(96f, 96f);

            Image knobImg = knobRect.gameObject.AddComponent<Image>();
            knobImg.sprite = AssetCatalog.LoadOptionalSprite(AssetCatalog.PixelArt.JoystickKnob)
                ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiJoystickKnob);

            OnScreenStick stick = knobRect.gameObject.AddComponent<OnScreenStick>();
            stick.movementRange = 70f;
            stick.controlPath = "<Gamepad>/leftStick";

            OnScreenButton interactBtn = CreateTouchActionButton(
                container,
                "TouchInteractButton",
                "INTERACT",
                AssetCatalog.PixelArt.InteractButton,
                new Vector2(-130f, 150f),
                124f,
                "<Gamepad>/buttonNorth");

            OnScreenButton attackBtn = CreateTouchActionButton(
                container,
                "TouchAttackButton",
                "ACTION",
                AssetCatalog.PixelArt.ActionButton,
                new Vector2(-280f, 120f),
                104f,
                "<Gamepad>/buttonWest");

            OnScreenButton sprintBtn = CreateTouchActionButton(
                container,
                "TouchSprintButton",
                "SPRINT",
                AssetCatalog.PixelArt.SprintButton,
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
            string pixelArtKey,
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
            Sprite pixelSprite = AssetCatalog.LoadOptionalSprite(pixelArtKey);
            img.sprite = pixelSprite ?? AssetCatalog.LoadSprite(AssetCatalog.Sprites.UiActionButton);

            if (pixelSprite == null)
            {
                Text txt = UiHelpers.CreateText("Label", rect, label, 18, TextAnchor.MiddleCenter, UiHelpers.TextPrimary, FontStyle.Bold);
                UiHelpers.StretchFull(txt.rectTransform);
                txt.raycastTarget = false;
            }

            OnScreenButton btn = rect.gameObject.AddComponent<OnScreenButton>();
            btn.controlPath = controlPath;
            return btn;
        }
    }
}
