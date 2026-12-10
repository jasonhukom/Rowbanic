#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

/// <summary>
/// Builds/repairs the four Rowbanic story scenes without taking a hard dependency on private
/// serialized field names in the gameplay components. Component types are discovered by full name.
/// Run via Tools > Rowbanic > Build Depression Arc Scenes.
/// </summary>
public static class LegacyRowbanicSceneBuilder
{
    private const string SceneFolder = "Assets/Rowbanic/Scenes";
    private static readonly (string id, string title, string scene, string dialogueId, string requiredFlag)[] Chapters = {
        ("ch01_girlfriend_quest", "The Girlfriend Quest", "Chapter01_Prologue", "dlg_ch01_intro", "ch01_bridge_complete"),
        ("ch02_sun_hostage", "Held Hostage by the Sun", "Chapter02_SunHostage", "dlg_ch02_intro", "ch02_mirrors_aligned"),
        ("ch03_confrontation", "The Confrontation", "Chapter03_Confrontation", "", ""),
        ("ch04_depression_finale", "The Depression Finale", "Chapter04_DepressionFinale", "dlg_ch04_intro", "ch04_next_step_chosen")
    };

    [MenuItem("Tools/Rowbanic/Build Depression Arc Scenes")]
    public static void BuildAll()
    {
        if (!EditorUtility.DisplayDialog("Build Rowbanic scenes",
            "This creates or updates the four story scenes and adds them to Build Settings. Existing scenes with the same names will be replaced. Continue?",
            "Build scenes", "Cancel")) return;

        if (!AssetDatabase.IsValidFolder(SceneFolder))
            AssetDatabase.CreateFolder("Assets/Rowbanic", "Scenes");

        AddBuildScene($"{SceneFolder}/Boot.unity");
        AddBuildScene($"{SceneFolder}/MainMenu.unity");

        foreach (var chapter in Chapters)
            BuildScene(chapter.id, chapter.title, chapter.scene, chapter.dialogueId, chapter.requiredFlag);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Rowbanic] Scene builder finished. Check the Console for any component-field warnings.");
    }

    private static void BuildScene(string chapterId, string title, string sceneName, string dialogueId, string requiredPortalFlag)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var markerType = FindType("Rowbanic.Content.RowbanicChapterSceneMarker");
        var root = new GameObject("RowbanicChapterRoot");
        var sceneEntry = AddIfFound(root, "Rowbanic.UI.ChapterSceneEntry", "ChapterSceneEntry");
        if (sceneEntry != null)
            TryAssign(sceneEntry, new[] { "fallbackChapterId", "chapterId", "chapterID", "activeChapterId" }, chapterId);
        if (markerType != null)
        {
            var marker = root.AddComponent(markerType);
            InvokeConfigure(marker, chapterId, title);
        }

        var cameraGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(0, 0, -10);
        var camera = cameraGo.GetComponent<Camera>();
        camera.orthographic = true;
        camera.orthographicSize = 6.5f;
        camera.backgroundColor = new Color(0.12f, 0.16f, 0.25f);
        var cameraFollow = AddIfFound(cameraGo, "Rowbanic.Gameplay.CameraFollow2D", "CameraFollow2D");

        var gridGo = new GameObject("WorldGrid", typeof(Grid));
        var mapGo = new GameObject("Ground", typeof(Tilemap), typeof(TilemapRenderer));
        mapGo.transform.SetParent(gridGo.transform, false);
        mapGo.AddComponent<TilemapCollider2D>();
        var groundBody = mapGo.AddComponent<Rigidbody2D>();
        groundBody.bodyType = RigidbodyType2D.Static;
        BuildGround(mapGo.GetComponent<Tilemap>());

        var player = new GameObject("Player");
        player.transform.position = new Vector3(-3, 0, 0);
        var playerVisual = player.AddComponent<SpriteRenderer>();
        playerVisual.sprite = Resources.Load<Sprite>("Art/Characters/char_rowbanic_menu");
        playerVisual.sortingOrder = 5;
        var body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 0;
        body.freezeRotation = true;
        player.AddComponent<CapsuleCollider2D>();
        AddIfFound(player, "Rowbanic.Gameplay.TopDownPlayerController2D", "TopDownPlayerController2D");
        AddIfFound(player, "Rowbanic.Gameplay.InteractionDetector2D", "InteractionDetector2D");
        TryAssign(cameraFollow, new[] { "target", "followTarget", "targetTransform", "m_Target" }, player.transform);

        string partnerSprite = sceneName == "Chapter01_Prologue" ? "Art/Characters/char_luna_menu" :
            sceneName == "Chapter02_SunHostage" ? "Art/Characters/char_sun_menu" :
            "Art/Characters/char_friend_menu";
        CreateNpc("NPC_StoryPartner", new Vector3(2, 1, 0), dialogueId, partnerSprite,
            "Rowbanic.Gameplay.StoryNpcInteractable", "StoryNpcInteractable");
        CreateTrigger("StoryTrigger_Start", new Vector3(0, -1, 0), new Vector2(4, 1.2f), dialogueId);
        CreatePortal("ChapterExitPortal", new Vector3(11, 0, 0), requiredPortalFlag);

        var light = new GameObject("Ambient Light");
        var light2dType = FindType("UnityEngine.Rendering.Universal.Light2D");
        if (light2dType != null) light.AddComponent(light2dType);

        var path = $"{SceneFolder}/{sceneName}.unity";
        EditorSceneManager.SaveScene(scene, path);
        AddBuildScene(path);
    }

    private static void BuildGround(Tilemap map)
    {
        var sprite = Resources.Load<Sprite>("Art/Environment/Tiles/env_tile_grass_top_day");
        if (sprite == null) sprite = Resources.Load<Sprite>("Art/Environment/Tiles/env_tile_dirt_day");
        if (sprite == null) { Debug.LogWarning("[Rowbanic] Ground sprite missing; generated scene has an empty Grid."); return; }
        const string generatedFolder = "Assets/Rowbanic/GameAssets/Generated";
        if (!AssetDatabase.IsValidFolder(generatedFolder))
            AssetDatabase.CreateFolder("Assets/Rowbanic/GameAssets", "Generated");
        const string tilePath = generatedFolder + "/GeneratedGroundTile.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "GeneratedGroundTile";
            AssetDatabase.CreateAsset(tile, tilePath);
        }
        tile.sprite = sprite;
        EditorUtility.SetDirty(tile);
        for (int x = -18; x < 24; x++)
            for (int y = -10; y < 11; y++) map.SetTile(new Vector3Int(x, y, 0), tile);
    }

    private static void CreateNpc(string name, Vector3 pos, string dialogueId, string spritePath, params string[] candidates)
    {
        var go = new GameObject(name);
        go.transform.position = pos;
        var visual = go.AddComponent<SpriteRenderer>();
        visual.sprite = Resources.Load<Sprite>(spritePath);
        visual.sortingOrder = 4;
        var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(1.2f, 1.4f);
        var npc = AddIfFound(go, candidates);
        if (npc != null && !string.IsNullOrEmpty(dialogueId))
            TryAssign(npc, new[] { "dialogueSequenceId", "sequenceId", "dialogueId", "m_DialogueId" }, dialogueId);
    }

    private static void CreateTrigger(string name, Vector3 pos, Vector2 size, string dialogueId)
    {
        var go = new GameObject(name); go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = size;
        var trigger = AddIfFound(go, "Rowbanic.Gameplay.StoryTriggerZone2D", "StoryTriggerZone2D");
        if (trigger != null && !string.IsNullOrEmpty(dialogueId))
            TryAssign(trigger, new[] { "dialogueSequenceId", "sequenceId", "dialogueId", "m_DialogueId" }, dialogueId);
    }

    private static void CreatePortal(string name, Vector3 pos, string requiredStoryFlag)
    {
        var go = new GameObject(name); go.transform.position = pos;
        var col = go.AddComponent<BoxCollider2D>(); col.isTrigger = true; col.size = new Vector2(1.4f, 2.4f);
        var portal = AddIfFound(go, "Rowbanic.Gameplay.ChapterExitPortal", "ChapterExitPortal");
        if (portal != null)
            TryAssign(portal, new[] { "requiredStoryFlag", "targetSceneName", "sceneName", "nextSceneName", "m_SceneName" }, requiredStoryFlag ?? string.Empty);
    }

    private static MonoBehaviour AddIfFound(GameObject go, params string[] names)
    {
        var type = names.Select(FindType).FirstOrDefault(t => t != null);
        if (type == null) { Debug.LogWarning("[Rowbanic] Gameplay component not found: " + string.Join(" / ", names)); return null; }
        return go.GetComponent(type) as MonoBehaviour ?? go.AddComponent(type) as MonoBehaviour;
    }

    private static Type FindType(string fullName)
    {
        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var type = assembly.GetType(fullName);
            if (type != null) return type;
            try
            {
                type = assembly.GetTypes().FirstOrDefault(t => t.Name == fullName);
                if (type != null) return type;
            }
            catch (ReflectionTypeLoadException ex)
            {
                type = ex.Types.FirstOrDefault(t => t != null && t.Name == fullName);
                if (type != null) return type;
            }
        }
        return null;
    }

    private static void TryAssign(MonoBehaviour component, string[] propertyNames, object value)
    {
        if (component == null) return;
        var so = new SerializedObject(component);
        foreach (var key in propertyNames)
        {
            var prop = so.FindProperty(key);
            if (prop == null) continue;
            if (value is Transform tr && prop.propertyType == SerializedPropertyType.ObjectReference) prop.objectReferenceValue = tr;
            else if (value is string s && prop.propertyType == SerializedPropertyType.String) prop.stringValue = s;
            else continue;
            so.ApplyModifiedPropertiesWithoutUndo();
            return;
        }
        Debug.LogWarning($"[Rowbanic] Could not auto-assign any known field on {component.GetType().Name}: {string.Join(", ", propertyNames)}. Assign it in the Inspector if needed.");
    }

    private static void InvokeConfigure(Component marker, string id, string title)
    {
        var method = marker.GetType().GetMethod("Configure", BindingFlags.Public | BindingFlags.Instance);
        method?.Invoke(marker, new object[] { id, title });
    }

    private static void AddBuildScene(string path)
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (!list.Any(s => s.path == path)) list.Add(new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
}
#endif
