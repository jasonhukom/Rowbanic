using Rowbanic.Core;
using Rowbanic.Environment;
using Rowbanic.Gameplay;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Rowbanic.Content
{
    /// <summary>Turns the reusable chapter scenes into the locations and story beats of the campaign.</summary>
    public static class CampaignSceneSetup
    {
        private const string ContentRootName = "ChapterStoryContent";

        public static ChapterExitPortal Configure(string chapterId, Transform player, out string mainNpcName)
        {
            string npcSprite;
            string npcDialogue;
            string npcName;
            string portalName;
            string portalFlag;
            string portalHint;
            float portalX;
            GetChapterActors(chapterId, out npcName, out npcSprite, out npcDialogue,
                out portalName, out portalFlag, out portalHint, out portalX);
            mainNpcName = npcName;

            foreach (StoryTriggerZone2D oldTrigger in Object.FindObjectsByType<StoryTriggerZone2D>(FindObjectsSortMode.None))
            {
                if (oldTrigger.gameObject.name.StartsWith("StoryTrigger_"))
                    oldTrigger.enabled = false;
            }

            bool isChapterOne = chapterId == "ch01_girlfriend_quest";

            StoryNpcInteractable mainNpc = Object.FindFirstObjectByType<StoryNpcInteractable>();
            Vector3 mainNpcPos = isChapterOne ? Chapter01MapLayout.LunaPosition : new Vector3(2f, 1f, 0f);
            if (mainNpc == null)
                mainNpc = CreateNpc("NPC_" + npcName.Replace(" ", string.Empty), mainNpcPos, npcName, npcDialogue, npcSprite);
            else
            {
                mainNpc.Configure(npcName, npcDialogue);
                mainNpc.gameObject.name = "NPC_" + npcName.Replace(" ", string.Empty);
                mainNpc.transform.position = mainNpcPos;
                SetSprite(mainNpc.gameObject, npcSprite);
            }

            if (isChapterOne)
                CreateNpc("NPC_IRLRowbanic", Chapter01MapLayout.IrlRowbanicPosition, "IRL Rowbanic", "dlg_ch01_roommate", "Art/Characters/char_friend_menu");
            else if (chapterId == "ch04_depression_finale")
                mainNpc.transform.position = new Vector3(0.5f, 1f, 0f);

            ChapterExitPortal portal = Object.FindFirstObjectByType<ChapterExitPortal>();
            if (portal == null)
            {
                GameObject portalObject = new GameObject("ChapterExitPortal");
                CircleCollider2D trigger = portalObject.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 1.25f;
                portal = portalObject.AddComponent<ChapterExitPortal>();
            }

            portal.gameObject.name = portalName.Replace(" ", string.Empty);
            portal.transform.position = isChapterOne
                ? Chapter01MapLayout.ExitPortalPosition
                : new Vector3(portalX, 0f, 0f);
            portal.Configure(portalName, portalFlag, string.Empty, portalHint);
            SetSprite(portal.gameObject, isChapterOne ? "Art/Environment/Props/env_signpost_day" : null);

            ConfigureTheme(chapterId);
            if (player != null)
                player.position = isChapterOne ? Chapter01MapLayout.PlayerSpawnPosition : new Vector3(-3f, 0f, 0f);

            if (GameObject.Find(ContentRootName) == null)
                BuildStoryProps(chapterId);

            return portal;
        }

        private static void GetChapterActors(
            string chapterId,
            out string npcName,
            out string npcSprite,
            out string npcDialogue,
            out string portalName,
            out string portalFlag,
            out string portalHint,
            out float portalX)
        {
            switch (chapterId)
            {
                case "ch02_sun_hostage":
                    npcName = "Mr. Sun";
                    npcSprite = "Art/Characters/char_sun_menu";
                    npcDialogue = "dlg_ch02_sun";
                    portalName = "Sunshine Auto Finish";
                    portalFlag = "ch02_level_complete";
                    portalHint = "Finish the Sunshine run before leaving the level.";
                    portalX = 23f;
                    return;

                case "ch03_confrontation":
                    npcName = "IRL Rowbanic";
                    npcSprite = "Art/Characters/char_friend_menu";
                    npcDialogue = "dlg_ch03_roommate";
                    portalName = "Leave the Hallway";
                    portalFlag = "ch03_clue_found";
                    portalHint = "Check the open room and find out what the blue hand left behind.";
                    portalX = 15f;
                    return;

                case "ch04_depression_finale":
                    npcName = "IRL Rowbanic";
                    npcSprite = "Art/Characters/char_friend_menu";
                    npcDialogue = "dlg_ch04_friend";
                    portalName = "Living Room";
                    portalFlag = "ch04_reunion_complete";
                    portalHint = "Stay together and finish the reunion at home.";
                    portalX = 21f;
                    return;

                default:
                    npcName = "Luna";
                    npcSprite = "Art/Characters/char_luna_menu";
                    npcDialogue = "dlg_ch01_luna_meet";
                    portalName = "Chapter Exit";
                    portalFlag = "ch01_roommate_talked";
                    portalHint = "Talk with IRL Rowbanic before you leave.";
                    portalX = 14f;
                    return;
            }
        }

        private static void ConfigureTheme(string chapterId)
        {
            Color cameraColor = new Color(0.49f, 0.72f, 0.94f);
            string groundPath = "Art/Environment/Tiles/env_tile_grass_top_day";

            switch (chapterId)
            {
                case "ch02_sun_hostage":
                    groundPath = "Art/Environment/Tiles/env_tile_sand_day";
                    cameraColor = new Color(1f, 0.67f, 0.46f);
                    break;
                case "ch03_confrontation":
                    groundPath = "Art/Environment/Tiles/env_tile_dirt_dark_night";
                    cameraColor = new Color(0.035f, 0.055f, 0.12f);
                    break;
                case "ch04_depression_finale":
                    groundPath = "Art/Environment/Tiles/env_tile_grass_top_night";
                    cameraColor = new Color(0.18f, 0.26f, 0.48f);
                    break;
            }

            Sprite ground = Resources.Load<Sprite>(groundPath);
            SpriteRenderer floor = GameObject.Find("GroundFloor")?.GetComponent<SpriteRenderer>();
            if (floor != null && ground != null)
                floor.sprite = ground;

            foreach (Tilemap map in Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None))
            {
                if (ground == null ||
                    map.gameObject.name.StartsWith("Layer1_") ||
                    map.gameObject.name.StartsWith("Layer2_"))
                    continue;

                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = ground;
                BoundsInt bounds = map.cellBounds;
                for (int x = bounds.xMin; x < bounds.xMax; x++)
                for (int y = bounds.yMin; y < bounds.yMax; y++)
                for (int z = bounds.zMin; z < bounds.zMax; z++)
                {
                    Vector3Int cell = new Vector3Int(x, y, z);
                    if (map.HasTile(cell))
                        map.SetTile(cell, tile);
                }
                map.RefreshAllTiles();
            }

            Camera camera = Camera.main;
            if (camera != null)
                camera.backgroundColor = cameraColor;
        }

        private static void BuildStoryProps(string chapterId)
        {
            Transform root = new GameObject(ContentRootName).transform;

            switch (chapterId)
            {
                case "ch02_sun_hostage":
                    BuildSunshineRun(root);
                    break;
                case "ch03_confrontation":
                    CreateProp(root, "RowbanicsRoomDoor", new Vector3(6f, 0f, 0f), "Art/Environment/Props/env_door_room_night",
                        "Roblox Rowbanic's Door", "dlg_ch03_room", "ch03_blue_hand_seen", "ch03_room_checked", "Check", "Find the blue hand clue first.");
                    CreateProp(root, "BlueHandClue", new Vector3(10f, 0f, 0f), "Art/Environment/Props/env_blue_handprint",
                        "Blue Hand Clue", "dlg_ch03_clue", "ch03_room_checked", "ch03_clue_found", "Inspect", "Look in the open room first.");
                    break;
                case "ch04_depression_finale":
                    BuildFinale(root);
                    break;
                default:
                    CreateProp(root, "BridgeAssembly", Chapter01MapLayout.BridgeInteractPosition, "Art/Environment/Props/env_bridge_piece_day",
                        "River Bridge", "dlg_ch01_bridge", "ch01_luna_met", "ch01_bridge_complete", "Build", "Meet Luna at the plaza before building the bridge.");
                    CreateProp(root, "PoppyFlower", Chapter01MapLayout.PoppyGladePosition, "Art/Environment/Props/env_flower_red_day",
                        "Poppy for Luna", "dlg_ch01_flower", "ch01_bridge_complete", "ch01_flower_found", "Pick", "Build the river bridge with Luna first.",
                        scale: 0.58f, footYOffset: -0.76f);
                    CreateProp(root, "UndergroundBaseEntrance", Chapter01MapLayout.UndergroundBasePosition, "Art/Environment/Adventure/prop_underground_hatch",
                        "Underground Base", "dlg_ch01_proposal", "ch01_flower_found", "ch01_base_entered", "Enter", "Bring the poppy from the east glade to Luna first.",
                        scale: 1f, footYOffset: -0.72f);
                    break;
            }
        }

        private static void BuildSunshineRun(Transform root)
        {
            int[] percentages = { 6, 10, 14, 19, 31, 62, 64 };
            string previousFlag = "ch02_run_started";
            for (int i = 0; i < percentages.Length; i++)
            {
                int percent = percentages[i];
                string flag = "ch02_checkpoint_" + percent;
                Vector3 position = new Vector3(4f + i * 1.8f, 0f, 0f);
                GameObject marker = new GameObject("SunshineCheckpoint_" + percent + "Percent");
                marker.transform.SetParent(root, false);
                marker.transform.position = position;
                SpriteRenderer visual = marker.AddComponent<SpriteRenderer>();
                visual.sprite = Resources.Load<Sprite>("Art/Environment/Props/env_rock_day");
                visual.color = new Color(1f, 0.55f + i * 0.04f, 0.2f);
                visual.sortingOrder = 3;
                BoxCollider2D trigger = marker.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(0.65f, 2.6f);
                StoryTriggerZone2D checkpoint = marker.AddComponent<StoryTriggerZone2D>();
                checkpoint.Configure(flag, flag, string.Empty, previousFlag,
                    $"Sunshine run: {percent}%. Keep going!", true);
                previousFlag = flag;
            }

            CreateProp(root, "PuppyDistraction", new Vector3(17.5f, 0f, 0f), "Art/Environment/Props/env_puppy_day",
                "Puppy Distraction", "dlg_ch02_puppy", "ch02_checkpoint_64", "ch02_puppy_found", "Use", "Reach 64% before finding the distraction.");

            GameObject finish = new GameObject("Sunshine100Percent");
            finish.transform.SetParent(root, false);
            finish.transform.position = new Vector3(20.5f, 0f, 0f);
            BoxCollider2D finishTrigger = finish.AddComponent<BoxCollider2D>();
            finishTrigger.isTrigger = true;
            finishTrigger.size = new Vector2(1.1f, 3f);
            StoryTriggerZone2D finishZone = finish.AddComponent<StoryTriggerZone2D>();
            finishZone.Configure("ch02_level_complete", "ch02_level_complete", "ch02_finish_sunshine",
                "ch02_run_complete", "100%! Sunshine Auto cleared the level.", true);
        }

        private static void BuildFinale(Transform root)
        {
            CreateProp(root, "RedVillainUfo", new Vector3(6f, 0f, 0f), "Art/Characters/char_red_villain",
                "Red Villain", "dlg_ch04_villain", "ch04_support_accepted", "ch04_seek_revived", "Confront", "You need support before heading into the fight.");
            CreateProp(root, "EnergyCube", new Vector3(9f, 0f, 0f), "Art/Environment/Props/env_energy_cube",
                "Energy Cube", "dlg_ch04_cube", "ch04_seek_revived", "ch04_energy_cube_absorbed", "Take", "The villain must reveal the cube first.");

            GameObject seek = new GameObject("SeekBoss");
            seek.transform.SetParent(root, false);
            seek.transform.position = new Vector3(13f, 0f, 0f);
            SpriteRenderer seekVisual = seek.AddComponent<SpriteRenderer>();
            seekVisual.sprite = Resources.Load<Sprite>("Art/Characters/char_seek_boss");
            seekVisual.sortingOrder = 5;
            CircleCollider2D seekTrigger = seek.AddComponent<CircleCollider2D>();
            seekTrigger.isTrigger = true;
            seekTrigger.radius = 1.45f;
            seek.AddComponent<SeekBossEncounter>();

            CreateProp(root, "VillainUfoEscape", new Vector3(16f, 0f, 0f), "Art/Environment/Props/env_ufo",
                "UFO", "dlg_ch04_ufo", "ch04_seek_defeated", "ch04_villain_defeated", "Stop", "The UFO is already moving away.");
            CreateProp(root, "LivingRoomReunion", new Vector3(19f, 0f, 0f), "Art/Environment/Props/env_lamp_night",
                "Living Room Reunion", "dlg_ch04_reunion", "ch04_villain_defeated", "ch04_reunion_complete", "Go to", "First make sure everyone is safe.");
        }

        private static void CreateProp(
            Transform root,
            string objectName,
            Vector3 position,
            string spritePath,
            string displayName,
            string dialogueId,
            string requiredFlag,
            string setFlag,
            string verb,
            string lockedHint,
            float scale = 1f,
            float footYOffset = -0.9f)
        {
            GameObject prop = new GameObject(objectName);
            prop.transform.SetParent(root, false);
            prop.transform.position = position;
            prop.transform.localScale = new Vector3(scale, scale, 1f);
            SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>(spritePath);
            YSortRenderer sort = prop.AddComponent<YSortRenderer>();
            sort.Configure(renderer, footYOffset, 0, isStatic: true);

            BoxCollider2D trigger = prop.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(1.35f / Mathf.Max(0.25f, scale), 1.55f / Mathf.Max(0.25f, scale));

            StoryPropInteractable interaction = prop.AddComponent<StoryPropInteractable>();
            interaction.Configure(displayName, dialogueId, requiredFlag, setFlag, string.Empty, verb, lockedHint);
        }

        private static StoryNpcInteractable CreateNpc(
            string objectName,
            Vector3 position,
            string displayName,
            string dialogueId,
            string spritePath)
        {
            GameObject npc = new GameObject(objectName);
            npc.transform.position = position;
            SpriteRenderer renderer = npc.AddComponent<SpriteRenderer>();
            renderer.sprite = Resources.Load<Sprite>(spritePath);
            YSortRenderer sort = npc.AddComponent<YSortRenderer>();
            sort.Configure(renderer, -1.0f, 0, isStatic: true);
            CircleCollider2D trigger = npc.AddComponent<CircleCollider2D>();
            trigger.isTrigger = true;
            trigger.radius = 1.15f;
            StoryNpcInteractable interaction = npc.AddComponent<StoryNpcInteractable>();
            interaction.Configure(displayName, dialogueId);
            return interaction;
        }

        private static void SetSprite(GameObject target, string resourcePath)
        {
            SpriteRenderer renderer = target.GetComponent<SpriteRenderer>();
            if (renderer == null)
                renderer = target.AddComponent<SpriteRenderer>();
            if (!string.IsNullOrEmpty(resourcePath))
            {
                Sprite loaded = Resources.Load<Sprite>(resourcePath);
                if (loaded != null)
                    renderer.sprite = loaded;
            }
            if (target.GetComponent<YSortRenderer>() == null)
            {
                YSortRenderer sort = target.AddComponent<YSortRenderer>();
                sort.Configure(renderer, -1.0f, 0, isStatic: true);
            }
        }
    }
}
