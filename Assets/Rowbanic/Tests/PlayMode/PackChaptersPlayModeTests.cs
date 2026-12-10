using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Rowbanic.Content;
using Rowbanic.Core;
using Rowbanic.Gameplay;
using Rowbanic.Input;
using Rowbanic.PackTools;
using Rowbanic.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Rowbanic.Tests.PlayMode
{
    [TestFixture]
    public sealed class PackChaptersPlayModeTests
    {
        private readonly List<string> _errorLogs = new List<string>();
        private Keyboard _virtualKeyboard;
        private Gamepad _virtualGamepad;

        [SetUp]
        public void SetUp()
        {
            _errorLogs.Clear();
            Application.logMessageReceived += CaptureErrorLogs;

            if (GameServices.IsInitialized && GameServices.Bootstrapper != null)
                UnityEngine.Object.DestroyImmediate(GameServices.Bootstrapper.gameObject);
            GameServices.ResetForTesting();

            _virtualKeyboard = InputSystem.AddDevice<Keyboard>();
            _virtualGamepad = InputSystem.AddDevice<Gamepad>();
        }

        [TearDown]
        public void TearDown()
        {
            Application.logMessageReceived -= CaptureErrorLogs;

            if (_virtualKeyboard != null && _virtualKeyboard.added)
                InputSystem.RemoveDevice(_virtualKeyboard);
            if (_virtualGamepad != null && _virtualGamepad.added)
                InputSystem.RemoveDevice(_virtualGamepad);

            if (GameServices.Bootstrapper != null)
                UnityEngine.Object.DestroyImmediate(GameServices.Bootstrapper.gameObject);
            GameServices.ResetForTesting();
        }

        private void CaptureErrorLogs(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                _errorLogs.Add($"[{type}] {condition}");
        }

        [UnityTest]
        public IEnumerator Boot_LeadsIntoMainMenu_AndLaunchesPackChapter()
        {
            SceneManager.LoadScene("Boot");
            yield return null;
            yield return null;
            yield return null;

            Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name);
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<MainMenuController>());
            Assert.IsTrue(GameServices.Story.TryGetChapter("ch01_girlfriend_quest", out _));
            Assert.IsTrue(GameServices.Bootstrapper.StartChapter("ch01_girlfriend_quest"));
            yield return null;
            yield return null;

            Assert.AreEqual("Ch01_GirlfriendQuest", SceneManager.GetActiveScene().name);
            Assert.IsEmpty(_errorLogs, string.Join("\n", _errorLogs));
        }

        [UnityTest]
        public IEnumerator EmptyTemplates_Ch00AndCh03_LoadCleanlyWithWalkableMap()
        {
            SceneManager.LoadScene("Ch00_Prologue");
            yield return null;
            yield return null;

            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<TopDownPlayerController2D>());
            Assert.IsNotNull(GameObject.Find("Grid/Ground")?.GetComponent<Tilemap>());
            ChapterExitPortal ch00Exit = UnityEngine.Object.FindFirstObjectByType<ChapterExitPortal>();
            Assert.IsNotNull(ch00Exit);
            Assert.IsTrue(ch00Exit.IsUnlocked(), "Ch00 template portal should be usable without flags.");

            SceneManager.LoadScene("Ch03_Confrontation");
            yield return null;
            yield return null;

            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<TopDownPlayerController2D>());
            Assert.IsNotNull(GameObject.Find("Grid/Ground")?.GetComponent<Tilemap>());
            ChapterExitPortal ch03Exit = UnityEngine.Object.FindFirstObjectByType<ChapterExitPortal>();
            Assert.IsNotNull(ch03Exit);
            Assert.IsTrue(ch03Exit.IsUnlocked(), "Ch03 template portal should be usable without flags.");
            Assert.IsEmpty(_errorLogs, string.Join("\n", _errorLogs));
        }

        [UnityTest]
        public IEnumerator Ch01_MovementBlockingDialoguePortraitsCafeGateAndExit_WorkEndToEnd()
        {
            SceneManager.LoadScene("Ch01_GirlfriendQuest");
            yield return null;
            yield return null;

            TopDownPlayerController2D player = UnityEngine.Object.FindFirstObjectByType<TopDownPlayerController2D>();
            CameraFollow2D camFollow = UnityEngine.Object.FindFirstObjectByType<CameraFollow2D>();
            Assert.IsNotNull(player);
            Assert.IsNotNull(camFollow);

            // Check UI layout constraints: CanvasScaler 1920x1080 match 0.5 + SafeAreaFitter + AlwaysShow Mobile Controls
            GameObject canvasGo = GameObject.Find("UI Canvas");
            Assert.IsNotNull(canvasGo);
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);
            Assert.AreEqual(0.5f, scaler.matchWidthOrHeight, 0.001f);
            Assert.IsNotNull(canvasGo.GetComponentInChildren<SafeAreaFitter>(true));

            GameServices.Platform.VisibilityMode = MobileControlsVisibilityMode.AlwaysShow;
            yield return null;
            Transform mc = canvasGo.transform.Find("SafeArea/MobileControls");
            Assert.IsNotNull(mc);
            Assert.IsTrue(mc.gameObject.activeSelf, "Mobile controls must be visible when AlwaysShow is enabled.");

            // Walk with Gamepad leftStick (same controlPath as OnScreenStick)
            Vector3 startPos = player.transform.position;
            InputSystem.QueueStateEvent(_virtualGamepad, new GamepadState { leftStick = new Vector2(1f, 0f) });
            yield return new WaitForSeconds(0.22f);
            InputSystem.QueueStateEvent(_virtualGamepad, new GamepadState { leftStick = Vector2.zero });
            yield return null;
            Assert.Greater(player.transform.position.x, startPos.x + 0.1f, "Player should walk right via New Input System.");

            // Check cafe door & Mina are locked/hidden before got_tie
            ChapterExitPortal exitPortal = UnityEngine.Object.FindFirstObjectByType<ChapterExitPortal>();
            Assert.IsFalse(exitPortal.IsUnlocked());

            RowbanicStoryBinding minaBinding = FindBindingById("mina");
            RowbanicStoryBinding doorOkBinding = FindBindingById("zone_cafe_door");
            RowbanicStoryBinding doorBlockedBinding = FindBindingById("zone_cafe_blocked");
            Assert.IsFalse(minaBinding.gameObject.activeSelf);
            Assert.IsFalse(doorOkBinding.gameObject.activeSelf);
            Assert.IsTrue(doorBlockedBinding.gameObject.activeSelf);

            // End any auto-started intro dialogue so we can test NPC physics + interaction cleanly
            GameServices.Dialogue.EndDialogue();
            yield return null;

            // Check solid NPC collider blocks movement
            RowbanicStoryBinding robBinding = FindBindingById("rob");
            BoxCollider2D robCol = robBinding.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(robCol);
            Assert.IsFalse(robCol.isTrigger, "Solid NPC should block player movement.");

            // Position player near Rob and press Interact via Virtual Gamepad buttonNorth
            player.transform.position = robBinding.transform.position + new Vector3(0f, -0.7f, 0f);
            yield return new WaitForFixedUpdate();
            yield return null;

            InputSystem.QueueStateEvent(_virtualGamepad, new GamepadState { buttons = 1u << (int)GamepadButton.North });
            yield return null;
            InputSystem.QueueStateEvent(_virtualGamepad, new GamepadState { buttons = 0 });
            yield return null;

            Assert.IsTrue(GameServices.Dialogue.IsRunning, "Pressing Interact near Rob should open dialogue.");
            Assert.AreEqual("n1_rob_1", GameServices.Dialogue.CurrentLine.lineId);

            // Check portrait shows on DialogueView
            Image portraitImg = GameObject.Find("PortraitImage")?.GetComponent<Image>();
            Assert.IsNotNull(portraitImg);
            Assert.IsNotNull(portraitImg.sprite, "Rob portrait should resolve from PackArtCatalog.");

            GameServices.Dialogue.EndDialogue();
            yield return null;

            // Check Barista empty portrait hides PortraitFrame cleanly
            Assert.IsTrue(GameServices.Dialogue.StartDialogue("pack_ch01_girlfriend_quest", "n1_bar_1"));
            yield return null;
            Transform pFrame = canvasGo.transform.Find("SafeArea/DialoguePanel/PortraitFrame");
            Assert.IsNotNull(pFrame);
            Assert.IsFalse(pFrame.gameObject.activeSelf, "Empty portrait should hide portrait frame.");
            GameServices.Dialogue.EndDialogue();

            // Simulate Slap Noob trade setting got_tie -> opens cafe door + activates Mina
            Assert.IsTrue(GameServices.Dialogue.StartDialogue("pack_ch01_girlfriend_quest", "n1_noob_deal3"));
            yield return null;
            GameServices.Dialogue.EndDialogue();
            yield return null;

            Assert.IsTrue(GameServices.Story.HasFlag("got_tie"));
            Assert.IsTrue(doorOkBinding.gameObject.activeSelf, "Cafe door trigger should open after got_tie.");
            Assert.IsFalse(doorBlockedBinding.gameObject.activeSelf, "Cafe blocker should disable after got_tie.");
            Assert.IsTrue(minaBinding.gameObject.activeSelf, "Mina should appear after got_tie.");
            Assert.IsFalse(exitPortal.IsUnlocked());

            // Simulate ch01_complete -> exit portal becomes usable
            GameServices.Story.SetFlag("ch01_complete", true);
            Assert.IsTrue(exitPortal.IsUnlocked(), "Exit portal should unlock after ch01_complete.");
            Assert.IsEmpty(_errorLogs, string.Join("\n", _errorLogs));
        }

        [UnityTest]
        public IEnumerator Ch02_And_Ch04_BranchesAndSaveLoadRoundTrip_WorkCleanly()
        {
            SceneManager.LoadScene("Ch02_SunHostage");
            yield return null;
            yield return null;

            // 1) Sun demands in custom order: complain -> poem ("How are you, though?" sets sun_cared) -> tax -> Ask to leave
            Assert.IsTrue(GameServices.Dialogue.StartDialogue("pack_ch02_sun_hostage", "n2_hub"));
            GameServices.Dialogue.SelectChoice(2); // "Complain about the heat."
            while (GameServices.Dialogue.IsRunning && GameServices.Dialogue.CurrentLine.lineId != "n2_hub")
                GameServices.Dialogue.Advance();
            Assert.IsTrue(GameServices.Story.HasFlag("complain_done"));

            // In n2_hub, Complain is now hidden; Poetry is index 1
            GameServices.Dialogue.SelectChoice(1); // "Listen to the poetry."
            while (GameServices.Dialogue.CurrentLine.lineId != "n2_poem_choice")
                GameServices.Dialogue.Advance();
            GameServices.Dialogue.SelectChoice(0); // "How are you, though?" -> sun_cared
            while (GameServices.Dialogue.IsRunning && GameServices.Dialogue.CurrentLine.lineId != "n2_hub")
                GameServices.Dialogue.Advance();
            Assert.IsTrue(GameServices.Story.HasFlag("sun_cared"));
            Assert.IsTrue(GameServices.Story.HasFlag("poem_done"));

            // Remaining demand in n2_hub: Tax is index 0
            GameServices.Dialogue.SelectChoice(0); // "Pay the sun tax."
            while (GameServices.Dialogue.CurrentLine.lineId != "n2_tax_choice")
                GameServices.Dialogue.Advance();
            var taxChoices = GameServices.Dialogue.GetAvailableChoices(GameServices.Dialogue.CurrentLine);
            GameServices.Dialogue.SelectChoice(taxChoices.Count - 1); // Compliment fallback
            while (GameServices.Dialogue.IsRunning && GameServices.Dialogue.CurrentLine.lineId != "n2_hub")
                GameServices.Dialogue.Advance();
            Assert.IsTrue(GameServices.Story.HasFlag("tax_done"));

            // Select "Ask to leave." -> n2_leave branches on sun_cared -> n2_leave_kind
            var hubChoices = GameServices.Dialogue.GetAvailableChoices(GameServices.Dialogue.CurrentLine);
            Assert.AreEqual(1, hubChoices.Count);
            GameServices.Dialogue.SelectChoice(0);
            Assert.AreEqual("n2_leave", GameServices.Dialogue.CurrentLine.lineId);
            GameServices.Dialogue.Advance();
            Assert.AreEqual("n2_leave_kind", GameServices.Dialogue.CurrentLine.lineId);
            while (GameServices.Dialogue.IsRunning)
                GameServices.Dialogue.Advance();

            Assert.IsTrue(GameServices.Story.HasFlag("sun_ally"));
            Assert.IsTrue(GameServices.Story.HasFlag("sun_resolved"));
            Assert.IsTrue(GameServices.Story.HasFlag("ch02_complete"));
            Assert.AreEqual(1, GameServices.Story.GetInventoryCount("item_sunglasses"));

            // Also verify sun_cared == false branches into n2_leave_cold
            GameServices.Story.SetFlag("sun_cared", false);
            Assert.IsTrue(GameServices.Dialogue.StartDialogue("pack_ch02_sun_hostage", "n2_leave"));
            GameServices.Dialogue.Advance();
            Assert.AreEqual("n2_leave_cold", GameServices.Dialogue.CurrentLine.lineId);
            GameServices.Dialogue.EndDialogue();

            // 2) Transition to Ch04 -> verify slow sunrise vs full glow-up ending branches + Save/Load persistence
            GameServices.Bootstrapper.StartChapter("ch04_depression_finale");
            yield return null;
            yield return null;

            GameServices.Story.SetStat("aura", 40);
            Assert.IsTrue(GameServices.Dialogue.StartDialogue("pack_ch04_depression_finale", "n4_ending_pick"));
            GameServices.Dialogue.Advance();
            Assert.AreEqual("n4_ending_slow", GameServices.Dialogue.CurrentLine.lineId);
            GameServices.Dialogue.EndDialogue();

            GameServices.Story.SetFlag("told_rob", true);
            GameServices.Story.SetFlag("opened_up", true);
            GameServices.Story.SetStat("aura", 80);

            Assert.IsTrue(GameServices.Dialogue.StartDialogue("pack_ch04_depression_finale", "n4_ending_pick"));
            GameServices.Dialogue.Advance();
            Assert.AreEqual("n4_ending_full", GameServices.Dialogue.CurrentLine.lineId);
            GameServices.Dialogue.EndDialogue();

            // Verify Save / Load persistence across restart
            string savePath = GameServices.SaveSystem.GetSlotPath(0);
            Assert.IsTrue(GameServices.Bootstrapper.SaveCurrentProgress(0, new Vector3(12f, 12f, 0f)));
            Assert.IsTrue(File.Exists(savePath));

            int savedAura = GameServices.Story.GetStat("aura");
            UnityEngine.Object.DestroyImmediate(GameServices.Bootstrapper.gameObject);
            GameServices.ResetForTesting();

            Assert.IsTrue(GameBootstrapper.EnsureInitialized().ContinueStory(0));
            yield return null;
            yield return null;

            Assert.AreEqual("ch04_depression_finale", GameServices.Story.ActiveChapter.chapterId);
            Assert.IsTrue(GameServices.Story.HasFlag("ending_full_glowup"));
            Assert.IsTrue(GameServices.Story.HasFlag("sun_ally"));
            Assert.AreEqual(savedAura, GameServices.Story.GetStat("aura"));
            Assert.AreEqual(1, GameServices.Story.GetInventoryCount("item_sunglasses"));
            Assert.IsEmpty(_errorLogs, string.Join("\n", _errorLogs));
        }

        [UnityTest]
        public IEnumerator AspectRatiosAndSafeArea_MaintainViewportBoundsAndMobileUi()
        {
            SceneManager.LoadScene("Ch01_GirlfriendQuest");
            yield return null;
            yield return null;

            Camera cam = Camera.main;
            CameraFollow2D camFollow = cam.GetComponent<CameraFollow2D>();
            TopDownPlayerController2D player = UnityEngine.Object.FindFirstObjectByType<TopDownPlayerController2D>();
            CanvasScaler scaler = GameObject.Find("UI Canvas")?.GetComponent<CanvasScaler>();
            Assert.IsNotNull(camFollow);
            Assert.IsNotNull(scaler);

            // Verify CanvasScaler configuration for desktop 1920x1080, QHD 2560x1440, and 20:9 phone
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1920f, 1080f), scaler.referenceResolution);
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.MatchWidthOrHeight, scaler.screenMatchMode);
            Assert.AreEqual(0.5f, scaler.matchWidthOrHeight, 0.001f);

            // Verify SafeAreaMath across 1920x1080, 2560x1440, and 1080x2400 (20:9 tall phone with notch)
            SafeAreaMath.ComputeNormalizedAnchors(new Rect(0, 0, 1920, 1080), 1920, 1080, out Vector2 minD, out Vector2 maxD);
            Assert.AreEqual(Vector2.zero, minD);
            Assert.AreEqual(Vector2.one, maxD);

            SafeAreaMath.ComputeNormalizedAnchors(new Rect(0, 0, 2560, 1440), 2560, 1440, out Vector2 minQ, out Vector2 maxQ);
            Assert.AreEqual(Vector2.zero, minQ);
            Assert.AreEqual(Vector2.one, maxQ);

            SafeAreaMath.ComputeNormalizedAnchors(new Rect(0, 80, 1080, 2240), 1080, 2400, out Vector2 minP, out Vector2 maxP);
            Assert.Greater(minP.y, 0f);
            Assert.Less(maxP.y, 1f);

            // Verify CameraFollow2D respects tall 20:9 aspect ratio at horizontal map edge without clipping out of bounds
            cam.aspect = 9f / 20f;
            player.transform.position = new Vector3(1.0f, 13.0f, 0f);
            for (int i = 0; i < 60; i++)
                yield return null;

            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            Assert.GreaterOrEqual(cam.transform.position.x, halfW - 0.1f);
            Assert.LessOrEqual(cam.transform.position.x, 48f - halfW + 0.1f);

            GameServices.Platform.VisibilityMode = MobileControlsVisibilityMode.AlwaysShow;
            yield return null;
            Transform mc = GameObject.Find("UI Canvas")?.transform.Find("SafeArea/MobileControls");
            Assert.IsNotNull(mc);
            Assert.IsTrue(mc.gameObject.activeSelf);
            Assert.IsEmpty(_errorLogs, string.Join("\n", _errorLogs));
        }

        private static RowbanicStoryBinding FindBindingById(string id)
        {
            foreach (RowbanicStoryBinding b in UnityEngine.Object.FindObjectsByType<RowbanicStoryBinding>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (b.id == id)
                    return b;
            }
            return null;
        }
    }
}
