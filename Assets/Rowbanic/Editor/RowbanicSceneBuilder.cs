#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Rowbanic.PackTools.Editor
{
    /// <summary>
    /// Builds one playable scene per chapter JSON in Assets/Rowbanic/GameAssets/Resources/Data/Chapters/.
    /// Menu: Rowbanic > Build All Chapter Scenes | Build Scene From Selected Chapter JSON.
    ///
    /// Your project types (TopDownPlayerController2D, InteractionDetector2D, StoryNpcInteractable, StoryTriggerZone2D,
    /// ChapterExitPortal, CameraFollow2D, StoryDirector, DialogueRunner, SafeAreaFitter, MobileControlsOverlay,
    /// IGameInputSource) are located BY NAME at runtime-of-the-editor (reflection), so this script compiles no matter which
    /// assembly or namespace they live in. Serialized fields are matched by tolerant name (ignores case, '_' and 'm_').
    /// Anything that cannot be found is listed in the Console report; the scene is still built, and every placement is also
    /// stored on a RowbanicStoryBinding component so nothing is lost.
    /// </summary>
    public static class RowbanicSceneBuilder
    {
        // ---- paths (edit if your folders differ) ----
        const string GameAssets = "Assets/Rowbanic/GameAssets";
        const string ChaptersDir = GameAssets + "/Resources/Data/Chapters";
        const string ResourcesDir = GameAssets + "/Resources/";
        const string ArtDir = GameAssets + "/Art";
        const string SceneOutDir = GameAssets + "/Scenes/Chapters";
        const string GeneratedDir = GameAssets + "/Generated";

        // ---- on-screen control bindings: keep in sync with InputSystem_Actions.inputactions ----
        const string StickPath = "<Gamepad>/leftStick";
        const string InteractPath = "<Gamepad>/buttonNorth";
        const string SkipPath = "<Gamepad>/buttonWest";
        const string PausePath = "<Gamepad>/start";

        const float CameraOrthoSize = 8.4375f;   // 1080 / (2 * 32 PPU) * 2x zoom
        const float PlayerSpeed = 4.5f;

        // ---------- JSON models (JsonUtility; unknown fields are ignored) ----------
        [Serializable] class V2 { public float x, y; }
        [Serializable] class AltDef { public string[] requireFlags; public string startNode; }
        [Serializable] class NpcDef { public string id, characterId, startNode, facing; public float x, y; public bool solid; public string[] requireFlags, hideIfFlags; public AltDef[] altStarts; }
        [Serializable] class ZoneDef { public string id, startNode; public float x, y, w, h; public bool once, autoStart; public string[] requireFlags, hideIfFlags, onEnterSetFlags; }
        [Serializable] class ExitDef { public string id; public float x, y; public string[] requireFlags; public string nextChapterId; }
        [Serializable] class SceneDef { public V2 playerSpawn; public NpcDef[] npcs; public ZoneDef[] triggerZones; public ExitDef exit; }
        [Serializable] class CharDef { public string id, displayName, portraitPrefix, spriteSheet; }
        [Serializable] class ChapterDef { public string chapterId, title, sceneName, map, background, startNode, nextChapterId; public CharDef[] characters; public SceneDef scene; }
        [Serializable] class LegendDef { public string c, tile; }
        [Serializable] class DecorDef { public string sprite; public float x, y; public bool solid; }
        [Serializable] class MapDef { public string id; public int width, height; public LegendDef[] legend; public string[] solidChars; public string[] rowsTopToBottom; public DecorDef[] decor; public V2 playerSpawn; }
        [Serializable] class TileItem { public string name; public int index; }
        [Serializable] class TilesetDef { public int columns; public TileItem[] tileList; }

        static readonly List<string> report = new List<string>();
        static readonly Dictionary<string, Sprite[]> spriteCache = new Dictionary<string, Sprite[]>();

        // ======================================================= menu entry points
        [MenuItem("Rowbanic/Build All Chapter Scenes")]
        public static void BuildAll()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var files = Directory.GetFiles(ChaptersDir, "*.json").OrderBy(f => f).ToArray();
            if (files.Length == 0) { Debug.LogError("[Rowbanic] No chapter JSON found in " + ChaptersDir); return; }
            report.Clear(); spriteCache.Clear();
            var built = new List<string>();
            try
            {
                for (int i = 0; i < files.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Rowbanic", Path.GetFileName(files[i]), i / (float)files.Length);
                    var p = BuildFromFile(files[i]); if (p != null) built.Add(p);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            ConfigureTransparencySort();
            AddToBuildSettings(built);
            AssetDatabase.SaveAssets();
            PrintReport(built.Count);
        }

        [MenuItem("Rowbanic/Build Scene From Selected Chapter JSON")]
        public static void BuildSelected()
        {
            var sel = Selection.activeObject as TextAsset;
            string path = sel != null ? AssetDatabase.GetAssetPath(sel) : null;
            if (string.IsNullOrEmpty(path) || !path.EndsWith(".json")) { EditorUtility.DisplayDialog("Rowbanic", "Select a chapter .json in the Project window first.", "OK"); return; }
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            report.Clear(); spriteCache.Clear();
            var p = BuildFromFile(path);
            if (p != null) { AddToBuildSettings(new List<string> { p }); AssetDatabase.SaveAssets(); }
            PrintReport(p != null ? 1 : 0);
        }

        [MenuItem("Rowbanic/Build Scene From Selected Chapter JSON", true)]
        static bool BuildSelectedValidate() => Selection.activeObject is TextAsset;

        static void PrintReport(int count)
        {
            Debug.Log("[Rowbanic] Built " + count + " scene(s) into " + SceneOutDir + (report.Count == 0 ? "\nNo warnings." : "\nWarnings:\n - " + string.Join("\n - ", report.Distinct())));
        }

        // ======================================================= per chapter
        static string BuildFromFile(string jsonPath)
        {
            ChapterDef def;
            try { def = JsonUtility.FromJson<ChapterDef>(File.ReadAllText(jsonPath)); }
            catch (Exception e) { report.Add("Bad JSON " + jsonPath + ": " + e.Message); return null; }
            if (def == null || string.IsNullOrEmpty(def.chapterId) || def.scene == null) { report.Add("Missing chapterId/scene in " + jsonPath); return null; }

            MapDef map = null;
            string mapPath = ResourcesDir + def.map + ".json";
            if (File.Exists(mapPath)) map = JsonUtility.FromJson<MapDef>(File.ReadAllText(mapPath));
            else report.Add(def.chapterId + ": map file not found: " + mapPath);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("--- " + def.chapterId + " ---");

            float mapW = map != null ? map.width : 48, mapH = map != null ? map.height : 28;
            if (map != null) BuildTilemaps(map, root.transform);
            BuildBackground(def.background, mapW, mapH, root.transform);
            if (map != null) BuildDecor(map, root.transform);

            var player = BuildPlayer(def, root.transform);
            var cam = BuildCamera(player.transform, mapW, mapH);
            foreach (var n in def.scene.npcs ?? new NpcDef[0]) BuildNpc(def, n, root.transform);
            foreach (var z in def.scene.triggerZones ?? new ZoneDef[0]) BuildZone(z, root.transform);
            if (def.scene.exit != null && def.scene.exit.id != null) BuildExit(def.scene.exit, root.transform);
            BuildSystems(def, player);
            BuildUi();

            Directory.CreateDirectory(SceneOutDir);
            string sceneName = string.IsNullOrEmpty(def.sceneName) ? def.chapterId : def.sceneName;
            string scenePath = SceneOutDir + "/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            return scenePath;
        }

        // ------------------------------------------------------- tilemaps
        static void BuildTilemaps(MapDef map, Transform parent)
        {
            var gridGo = new GameObject("Grid", typeof(Grid)); gridGo.transform.SetParent(parent);
            var ground = MakeTilemap(gridGo.transform, "Ground", -50, false);
            var solid = MakeTilemap(gridGo.transform, "Solid", -49, true);
            var legend = map.legend.ToDictionary(l => l.c[0], l => l.tile);
            var solidSet = new HashSet<char>((map.solidChars ?? new string[0]).Where(s => s.Length > 0).Select(s => s[0]));
            var tileIndex = LoadTileIndex();
            for (int r = 0; r < map.rowsTopToBottom.Length; r++)
            {
                string row = map.rowsTopToBottom[r]; int y = map.height - 1 - r;
                for (int x = 0; x < row.Length; x++)
                {
                    char c = row[x]; if (!legend.TryGetValue(c, out var tileName)) continue;
                    if (!tileIndex.TryGetValue(tileName, out int idx)) continue;
                    var pos = new Vector3Int(x, y, 0);
                    ground.SetTile(pos, GetTile(idx, false));
                    if (solidSet.Contains(c)) solid.SetTile(pos, GetTile(idx, true));
                }
            }
            solid.CompressBounds(); ground.CompressBounds();
        }

        static Tilemap MakeTilemap(Transform grid, string name, int order, bool collider)
        {
            var go = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)); go.transform.SetParent(grid, false);
            go.GetComponent<TilemapRenderer>().sortingOrder = order;
            if (collider)
            {
                var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Static;
                var tc = go.AddComponent<TilemapCollider2D>(); tc.compositeOperation = Collider2D.CompositeOperation.Merge;
                go.AddComponent<CompositeCollider2D>();
            }
            return go.GetComponent<Tilemap>();
        }

        static Dictionary<string, int> LoadTileIndex()
        {
            string p = ResourcesDir + "Data/Maps/tileset_index.json";
            var d = new Dictionary<string, int>();
            if (!File.Exists(p)) { report.Add("tileset_index.json missing"); return d; }
            var t = JsonUtility.FromJson<TilesetDef>(File.ReadAllText(p));
            foreach (var i in t.tileList) d[i.name] = i.index;
            return d;
        }

        static Tile GetTile(int index, bool solid)
        {
            string dir = GeneratedDir + "/Tiles"; Directory.CreateDirectory(dir);
            string path = dir + "/tile_" + index.ToString("00") + (solid ? "_solid" : "") + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile != null) return tile;
            var sprite = FindSprite(ArtDir + "/Tilemaps/rowbanic_tileset_s32x32.png", "rowbanic_tileset_" + index);
            if (sprite == null) { report.Add("Tileset sprite missing: rowbanic_tileset_" + index + " (is the texture imported/sliced? run Rowbanic > Reimport Art)"); return null; }
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite; tile.colliderType = solid ? Tile.ColliderType.Grid : Tile.ColliderType.None;
            AssetDatabase.CreateAsset(tile, path);
            return tile;
        }

        // ------------------------------------------------------- background + decor
        static void BuildBackground(string bgPath, float mapW, float mapH, Transform parent)
        {
            if (string.IsNullOrEmpty(bgPath)) return;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GameAssets + "/" + bgPath + ".jpg");
            if (sprite == null) { report.Add("Background not found: " + bgPath); return; }
            var go = new GameObject("Background"); go.transform.SetParent(parent);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sprite; sr.sortingOrder = -100;
            Vector2 size = sprite.bounds.size;
            float s = Mathf.Max(mapW / size.x, mapH / size.y);
            go.transform.localScale = new Vector3(s, s, 1);
            go.transform.position = new Vector3(mapW / 2f, mapH / 2f, 10);
        }

        static void BuildDecor(MapDef map, Transform parent)
        {
            var holder = new GameObject("Decor"); holder.transform.SetParent(parent);
            foreach (var d in map.decor ?? new DecorDef[0])
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/Sprites/Props/" + d.sprite + ".png");
                if (sprite == null) { report.Add("Prop sprite missing: " + d.sprite); continue; }
                var go = new GameObject(d.sprite); go.transform.SetParent(holder.transform);
                go.transform.position = new Vector3(d.x, d.y, 0);
                go.AddComponent<SpriteRenderer>().sprite = sprite;
                go.AddComponent<YSortSprite>().isStatic = true;
                if (d.solid)
                {
                    var box = go.AddComponent<BoxCollider2D>(); var b = sprite.bounds.size;
                    box.size = new Vector2(b.x * 0.6f, Mathf.Min(b.y * 0.35f, 0.9f)); box.offset = new Vector2(0, box.size.y / 2f);
                }
            }
        }

        // ------------------------------------------------------- player + camera
        static GameObject BuildPlayer(ChapterDef def, Transform parent)
        {
            var go = new GameObject("Player"); go.tag = "Player"; go.transform.SetParent(parent);
            var spawn = def.scene.playerSpawn ?? new V2 { x = 2, y = 2 };
            go.transform.position = new Vector3(spawn.x, spawn.y, 0);
            var sheet = FindCharacterSprites("rowbanic_walk");
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = sheet.Length > 0 ? sheet[0] : null; if (sheet.Length == 0) report.Add("rowbanic_walk sprites missing");
            go.AddComponent<YSortSprite>();
            var rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = 0; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var col = go.AddComponent<CapsuleCollider2D>(); col.size = new Vector2(0.5f, 0.35f); col.offset = new Vector2(0, 0.2f);
            var anim = go.AddComponent<SimpleDirectionalSpriteAnimator>(); anim.sheet = sheet; anim.body = rb;

            var ctl = Reflect.AddByName(go, "TopDownPlayerController2D", report);
            if (!Reflect.Set(ctl, PlayerSpeed, "moveSpeed", "speed", "walkSpeed", "maxSpeed"))
                report.Add("Player: could not assign moveSpeed on TopDownPlayerController2D");
            var det = Reflect.AddByName(go, "InteractionDetector2D", report);
            if (!Reflect.Set(det, 1.6f, "detectionRadius", "radius", "interactRadius", "range", "interactionRadius"))
                report.Add("Player: could not assign detectionRadius on InteractionDetector2D");

            // IGameInputSource is provided via GameServices.Input by GameBootstrapper in this project;
            // only warn if neither a MonoBehaviour input source nor any IGameInputSource implementation exists.
            var inputComp = Reflect.FindInputSource();
            if (inputComp != null)
            {
                var comp = go.GetComponent(inputComp) ?? go.AddComponent(inputComp);
                Reflect.SetObject(ctl, new UnityEngine.Object[] { comp, comp.gameObject }, "inputSource", "input", "gameInput", "inputProvider");
            }
            else if (!Reflect.HasAnyInputSourceImplementation())
            {
                report.Add("No IGameInputSource implementation found; TopDownPlayerController2D input not wired");
            }
            return go;
        }

        static Camera BuildCamera(Transform target, float mapW, float mapH)
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)); go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = CameraOrthoSize; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            go.transform.position = new Vector3(target.position.x, target.position.y, -10);
            var follow = Reflect.AddByName(go, "CameraFollow2D", report);
            if (!Reflect.SetObject(follow, new UnityEngine.Object[] { target, target.gameObject }, "target", "followTarget", "player"))
                report.Add("Camera: could not set target on CameraFollow2D");
            Reflect.Set(follow, true, "clampToBounds", "useBounds", "clamp", "limitToBounds");
            Reflect.Set(follow, true, "clampViewportExtents");
            Reflect.Set(follow, new Vector2(0, 0), "minBounds", "boundsMin", "worldMin", "min");
            Reflect.Set(follow, new Vector2(mapW, mapH), "maxBounds", "boundsMax", "worldMax", "max");
            return cam;
        }

        // ------------------------------------------------------- npcs / zones / exit
        static void BuildNpc(ChapterDef def, NpcDef n, Transform parent)
        {
            var ch = (def.characters ?? new CharDef[0]).FirstOrDefault(c => c.id == n.characterId);
            var go = new GameObject("NPC_" + n.id); go.transform.SetParent(parent); go.transform.position = new Vector3(n.x, n.y, 0);
            Sprite[] frames = ch != null ? FindCharacterSprites(ch.spriteSheet) : new Sprite[0];
            var sr = go.AddComponent<SpriteRenderer>();
            if (frames.Length >= 16) { int row = n.facing == "left" ? 1 : n.facing == "right" ? 2 : n.facing == "up" ? 3 : 0; sr.sprite = frames[row * 4]; }
            else if (frames.Length > 0)
            {
                sr.sprite = frames[0]; var loop = go.AddComponent<SpriteLoopAnimator>(); loop.frames = frames; loop.framesPerSecond = 3f;
                go.transform.localScale = Vector3.one;
            }
            else report.Add("NPC sprite sheet missing: " + (ch != null ? ch.spriteSheet : n.characterId));
            go.AddComponent<YSortSprite>().isStatic = true;
            var box = go.AddComponent<BoxCollider2D>();
            if (n.solid) { box.size = new Vector2(0.7f, 0.4f); box.offset = new Vector2(0, 0.2f); }
            else { box.isTrigger = true; box.size = new Vector2(0.9f, 0.9f); box.offset = new Vector2(0, 0.45f); }

            var npc = Reflect.AddByName(go, "StoryNpcInteractable", report);
            Reflect.Set(npc, ch != null ? ch.displayName : n.id, "npcDisplayName", "displayName", "npcName", "speakerName");
            Reflect.Set(npc, "pack_" + def.chapterId, "dialogueSequenceId", "sequenceId");
            Reflect.Set(npc, n.startNode ?? "", "entryLineId", "startNodeId", "dialogueNodeId", "startNode", "nodeId", "dialogueId");
            Reflect.Set(npc, "Talk to", "interactVerb");

            var b = go.AddComponent<RowbanicStoryBinding>();
            b.kind = BindingKind.Npc; b.id = n.id; b.characterId = n.characterId; b.startNode = n.startNode;
            b.requireFlags = n.requireFlags ?? new string[0]; b.hideIfFlags = n.hideIfFlags ?? new string[0];
            b.altStarts = (n.altStarts ?? new AltDef[0]).Select(a => new AltStart { requireFlags = a.requireFlags, startNode = a.startNode }).ToArray();
        }

        static void BuildZone(ZoneDef z, Transform parent)
        {
            var go = new GameObject("Zone_" + z.id); go.transform.SetParent(parent); go.transform.position = new Vector3(z.x, z.y, 0);
            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(z.w, z.h);
            var zone = Reflect.AddByName(go, "StoryTriggerZone2D", report);
            Reflect.Set(zone, z.startNode ?? "", "dialogueSequenceId", "startNodeId", "dialogueNodeId", "startNode", "nodeId");
            Reflect.Set(zone, z.once, "triggerOnlyOnce", "once", "triggerOnce", "oneShot", "fireOnce");
            Reflect.Set(zone, z.once ? ("zone_fired_" + z.id) : "", "triggerOnceFlag");
            Reflect.Set(zone, (z.onEnterSetFlags != null && z.onEnterSetFlags.Length > 0) ? z.onEnterSetFlags[0] : "", "setFlagOnEnter");
            Reflect.Set(zone, (z.requireFlags != null && z.requireFlags.Length > 0) ? z.requireFlags[0] : "", "requiredStoryFlag");
            var b = go.AddComponent<RowbanicStoryBinding>();
            b.kind = BindingKind.TriggerZone; b.id = z.id; b.startNode = z.startNode; b.once = z.once; b.autoStart = z.autoStart;
            b.requireFlags = z.requireFlags ?? new string[0]; b.hideIfFlags = z.hideIfFlags ?? new string[0]; b.onEnterSetFlags = z.onEnterSetFlags ?? new string[0];
        }

        static void BuildExit(ExitDef e, Transform parent)
        {
            var go = new GameObject("Exit_" + e.id); go.transform.SetParent(parent); go.transform.position = new Vector3(e.x, e.y, 0);
            var frames = LoadSprites(ArtDir + "/Sprites/Effects/fx_portal_s64x64.png");
            var sr = go.AddComponent<SpriteRenderer>(); if (frames.Length > 0) sr.sprite = frames[0];
            var loop = go.AddComponent<SpriteLoopAnimator>(); loop.frames = frames; loop.framesPerSecond = 6;
            go.AddComponent<YSortSprite>().isStatic = true;
            var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = new Vector2(1.6f, 1.6f);
            var portal = Reflect.AddByName(go, "ChapterExitPortal", report);
            Reflect.Set(portal, string.IsNullOrEmpty(e.nextChapterId) ? "Finish Chapter" : "Continue", "portalName");
            Reflect.Set(portal, (e.requireFlags != null && e.requireFlags.Length > 0) ? e.requireFlags[0] : "", "requiredStoryFlag");
            var b = go.AddComponent<RowbanicStoryBinding>();
            b.kind = BindingKind.ChapterExit; b.id = e.id; b.nextChapterId = e.nextChapterId; b.requireFlags = e.requireFlags ?? new string[0];
        }

        // ------------------------------------------------------- systems (GameBootstrapper + PackChapterSceneController)
        static void BuildSystems(ChapterDef def, GameObject player)
        {
            var go = new GameObject("Systems");
            var boot = Reflect.AddByName(go, "GameBootstrapper", report);
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
            if (boot != null && inputAsset != null)
                Reflect.SetObject(boot, new UnityEngine.Object[] { inputAsset }, "inputActionsOverride");

            var controller = Reflect.AddByName(go, "PackChapterSceneController", report);
            if (controller != null)
            {
                Reflect.Set(controller, def.chapterId ?? "", "chapterId");
                Reflect.Set(controller, def.background ?? "", "fallbackBackgroundKey");
            }
        }

        static GameObject FindPrefab(string name)
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
            }
            return null;
        }

        // ------------------------------------------------------- UI: Canvas 1920x1080 @ match 0.5, SafeArea, mobile controls
        static void BuildUi()
        {
            var cgo = new GameObject("UI Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = cgo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = cgo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight; scaler.matchWidthOrHeight = 0.5f;

            var safe = new GameObject("SafeArea", typeof(RectTransform)); safe.transform.SetParent(cgo.transform, false);
            Stretch((RectTransform)safe.transform);
            if (Reflect.AddByName(safe, "SafeAreaFitter", null) == null) safe.AddComponent<RowbanicSafeAreaFallback>();

            var dlgPrefab = FindPrefab("DialogueUI");
            if (dlgPrefab != null) ((GameObject)PrefabUtility.InstantiatePrefab(dlgPrefab, safe.transform)).name = "DialogueUI";

            BuildMobileControls(safe.transform, cgo);

            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }

        static void BuildMobileControls(Transform parent, GameObject canvasGo)
        {
            var root = new GameObject("MobileControls", typeof(RectTransform)); root.transform.SetParent(parent, false); Stretch((RectTransform)root.transform);
            // Host MobileControlsOverlay on the always-active UI Canvas so toggling AlwaysShow re-activates MobileControls.
            var overlay = Reflect.AddByName(canvasGo, "MobileControlsOverlay", report);

            string mc = ArtDir + "/Sprites/MobileControls/";
            var baseImg = MakeImage("StickBase", root.transform, mc + "mc_stick_base.png", new Vector2(0, 0), new Vector2(260, 260), new Vector2(256, 256));
            var knob = MakeImage("StickKnob", baseImg.transform, mc + "mc_stick_knob.png", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(112, 112), true);
            var stick = knob.gameObject.AddComponent<OnScreenStick>(); stick.controlPath = StickPath; stick.movementRange = 80f;

            var interactBtn = MakeButton("InteractButton", root.transform, mc + "mc_btn_interact.png", new Vector2(1, 0), new Vector2(-220, 240), InteractPath);
            var skipBtn = MakeButton("SkipButton", root.transform, mc + "mc_btn_skip.png", new Vector2(1, 0), new Vector2(-420, 150), SkipPath);
            MakeButton("PauseButton", root.transform, mc + "mc_btn_menu.png", new Vector2(1, 1), new Vector2(-110, -110), PausePath, 120);

            if (overlay != null)
            {
                Reflect.SetObject(overlay, new UnityEngine.Object[] { root }, "controlsContainer");
                Reflect.SetObject(overlay, new UnityEngine.Object[] { stick }, "virtualStick");
                Reflect.SetObject(overlay, new UnityEngine.Object[] { interactBtn }, "interactButton");
                Reflect.SetObject(overlay, new UnityEngine.Object[] { skipBtn }, "attackButton");
            }
        }

        static OnScreenButton MakeButton(string name, Transform parent, string sprite, Vector2 anchor, Vector2 pos, string controlPath, float size = 160)
        {
            var img = MakeImage(name, parent, sprite, anchor, pos, new Vector2(size, size));
            var b = img.gameObject.AddComponent<OnScreenButton>(); b.controlPath = controlPath;
            return b;
        }

        static Image MakeImage(string name, Transform parent, string spritePath, Vector2 anchor, Vector2 pos, Vector2 size, bool centerPivot = true)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>(); img.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath); img.raycastTarget = true;
            if (img.sprite == null) report.Add("UI sprite missing: " + spritePath);
            return img;
        }

        static void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        // ------------------------------------------------------- sprites + build settings
        static Sprite[] LoadSprites(string assetPath)
        {
            if (spriteCache.TryGetValue(assetPath, out var cached)) return cached;
            var arr = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>()
                .OrderBy(s => { var i = s.name.LastIndexOf('_'); return i >= 0 && int.TryParse(s.name.Substring(i + 1), out int n) ? n : 0; }).ToArray();
            spriteCache[assetPath] = arr; return arr;
        }

        static Sprite FindSprite(string assetPath, string name) => LoadSprites(assetPath).FirstOrDefault(s => s.name == name);

        static Sprite[] FindCharacterSprites(string sheet)
        {
            if (string.IsNullOrEmpty(sheet)) return new Sprite[0];
            var guids = AssetDatabase.FindAssets(sheet + "_s t:Texture2D", new[] { ArtDir + "/Sprites/Characters" });
            foreach (var g in guids)
            {
                var p = AssetDatabase.GUIDToAssetPath(g);
                if (Path.GetFileName(p).StartsWith(sheet + "_s")) return LoadSprites(p);
            }
            var single = AssetDatabase.LoadAssetAtPath<Sprite>(ArtDir + "/Sprites/Characters/" + sheet + ".png");
            return single != null ? new[] { single } : new Sprite[0];
        }

        static void AddToBuildSettings(List<string> scenePaths)
        {
            var pathSet = new HashSet<string>(scenePaths, StringComparer.OrdinalIgnoreCase);
            var preserved = EditorBuildSettings.scenes
                .Where(s => !pathSet.Contains(s.path))
                .ToList();

            foreach (var p in scenePaths)
                preserved.Add(new EditorBuildSettingsScene(p, true));

            EditorBuildSettings.scenes = preserved.ToArray();
        }

        public static void ConfigureTransparencySort()
        {
            GraphicsSettings.transparencySortMode = TransparencySortMode.CustomAxis;
            GraphicsSettings.transparencySortAxis = new Vector3(0f, 1f, 0f);

            var r2d = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Settings/Renderer2D.asset");
            if (r2d != null)
            {
                var so = new SerializedObject(r2d);
                var modeProp = so.FindProperty("m_TransparencySortMode");
                var axisProp = so.FindProperty("m_TransparencySortAxis");
                if (modeProp != null) modeProp.intValue = (int)TransparencySortMode.CustomAxis;
                if (axisProp != null) axisProp.vector3Value = new Vector3(0f, 1f, 0f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(r2d);
            }
        }
    }

    /// <summary>Reflection helpers that find project types by name and set serialized fields by tolerant name.</summary>
    internal static class Reflect
    {
        static Type[] allTypes;

        static IEnumerable<Type> Types()
        {
            if (allTypes != null) return allTypes;
            var list = new List<Type>();
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { list.AddRange(a.GetTypes()); } catch (System.Reflection.ReflectionTypeLoadException e) { list.AddRange(e.Types.Where(t => t != null)); } catch { }
            }
            return allTypes = list.ToArray();
        }

        public static Type FindType(string name) => Types().FirstOrDefault(t => t.Name == name && typeof(Component).IsAssignableFrom(t) && !t.IsAbstract);

        public static bool HasAnyInputSourceImplementation()
        {
            var iface = Types().FirstOrDefault(t => t.IsInterface && t.Name == "IGameInputSource");
            if (iface == null) return false;
            return Types().Any(t => !t.IsAbstract && !t.IsInterface && iface.IsAssignableFrom(t));
        }

        public static Type FindInputSource()
        {
            var iface = Types().FirstOrDefault(t => t.IsInterface && t.Name == "IGameInputSource");
            if (iface == null) return null;
            var impls = Types().Where(t => !t.IsAbstract && !t.IsInterface && iface.IsAssignableFrom(t) && typeof(MonoBehaviour).IsAssignableFrom(t)).ToList();
            return impls.FirstOrDefault(t => t.Name.IndexOf("InputSystem", StringComparison.OrdinalIgnoreCase) >= 0 || t.Name.IndexOf("Unity", StringComparison.OrdinalIgnoreCase) >= 0) ?? impls.FirstOrDefault();
        }

        public static Component AddByName(GameObject go, string typeName, List<string> report)
        {
            var t = FindType(typeName);
            if (t == null) { report?.Add("Type not found in project: " + typeName + " (added nothing; place it manually)"); return null; }
            return go.GetComponent(t) ?? go.AddComponent(t);
        }

        static string Norm(string n) { n = n.TrimStart('_'); if (n.StartsWith("m_")) n = n.Substring(2); return n.ToLowerInvariant(); }

        public static bool Set(UnityEngine.Object target, object value, params string[] names)
        {
            if (target == null || value == null) return false;
            var so = new SerializedObject(target); var want = names.Select(Norm).ToList();
            var it = so.GetIterator(); bool enter = true;
            while (it.NextVisible(enter))
            {
                enter = false;
                if (!want.Contains(Norm(it.name))) continue;
                if (Assign(it, value)) { so.ApplyModifiedPropertiesWithoutUndo(); return true; }
            }
            return false;
        }

        public static bool SetObject(UnityEngine.Object target, UnityEngine.Object[] options, params string[] names)
        {
            foreach (var o in options) if (Set(target, o, names)) return true;
            return false;
        }

        static bool Assign(SerializedProperty p, object v)
        {
            switch (p.propertyType)
            {
                case SerializedPropertyType.String: if (v is string s) { p.stringValue = s; return true; } break;
                case SerializedPropertyType.Boolean: if (v is bool b) { p.boolValue = b; return true; } break;
                case SerializedPropertyType.Float: if (v is float f) { p.floatValue = f; return true; } if (v is int fi) { p.floatValue = fi; return true; } break;
                case SerializedPropertyType.Integer: if (v is int i) { p.intValue = i; return true; } break;
                case SerializedPropertyType.Vector2: if (v is Vector2 v2) { p.vector2Value = v2; return true; } break;
                case SerializedPropertyType.ObjectReference:
                    if (v is UnityEngine.Object o) { p.objectReferenceValue = o; return p.objectReferenceValue == o; }
                    break;
                case SerializedPropertyType.Generic:
                    if (p.isArray && v is string[] arr)
                    {
                        p.arraySize = arr.Length;
                        for (int k = 0; k < arr.Length; k++) p.GetArrayElementAtIndex(k).stringValue = arr[k];
                        return true;
                    }
                    break;
            }
            return false;
        }
    }
}
#endif
