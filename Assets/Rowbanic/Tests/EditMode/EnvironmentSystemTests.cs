using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Rowbanic.Content;
using Rowbanic.Core;
using Rowbanic.Environment;
using Rowbanic.Persistence;
using Rowbanic.Story;
using UnityEngine;

namespace Rowbanic.Tests
{
    [TestFixture]
    public sealed class EnvironmentSystemTests
    {
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "RowbanicEnvTests_" + Path.GetRandomFileName());
            Directory.CreateDirectory(_tempDir);
        }

        [TearDown]
        public void TearDown()
        {
            if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }

        [Test]
        public void YSortOrder_UpdatesDynamicallyRelativeToTreeAndPlayer()
        {
            float treeAnchorY = 2.0f;
            int trunkOrder = EnvironmentSortBands.ComputeYSortOrder(treeAnchorY, 0);
            int canopyOrder = EnvironmentSortBands.ComputeYSortOrder(treeAnchorY, +2);

            // Rowbanic walks in front (south) of the tree trunk.
            int playerFrontOrder = EnvironmentSortBands.ComputeYSortOrder(1.5f);
            Assert.Greater(playerFrontOrder, trunkOrder);
            Assert.Greater(playerFrontOrder, canopyOrder);

            // Rowbanic walks behind (north of) the tree trunk under its canopy.
            int playerBehindOrder = EnvironmentSortBands.ComputeYSortOrder(2.4f);
            Assert.Less(playerBehindOrder, trunkOrder);
            Assert.Less(playerBehindOrder, canopyOrder);

            // Ground and water bands remain strictly beneath dynamic world objects.
            Assert.Less(EnvironmentSortBands.BaseGroundOrder, EnvironmentSortBands.WaterBaseOrder);
            Assert.Less(EnvironmentSortBands.WaterBaseOrder, EnvironmentSortBands.MinDynamicOrder);
        }

        [Test]
        public void WaterContourBuilder_TracesChamferedLoopsAndSeparatesBridgeGap()
        {
            const int width = 8;
            const int height = 8;
            var mask = new bool[width, height];

            // Create two water regions: north segment y=5..6 and south segment y=1..2
            for (int x = 2; x <= 5; x++)
            {
                mask[x, 5] = true;
                mask[x, 6] = true;
                mask[x, 1] = true;
                mask[x, 2] = true;
            }

            List<Vector2[]> loops = WaterContourBuilder.BuildPolygonLoops(
                mask, width, height, Vector2.zero, cornerChamfer: 0.24f, shorelineInset: 0.06f);

            Assert.AreEqual(2, loops.Count, "Bridge gap should separate water into two distinct loops.");
            foreach (Vector2[] loop in loops)
            {
                // 4 corners each chamfered into 2 points => 8 vertices per rounded rectangle.
                Assert.GreaterOrEqual(loop.Length, 8);
            }
        }

        [Test]
        public void Chapter01MapLayout_PlacesAllLandmarksAndCollectiblesOnDryAccessibleGround()
        {
            EnvironmentMapDefinition def = Chapter01MapLayout.CreateDefinition();

            Vector2[] keyPoints =
            {
                Chapter01MapLayout.PlayerSpawnPosition,
                Chapter01MapLayout.LunaPosition,
                Chapter01MapLayout.BridgeInteractPosition,
                Chapter01MapLayout.PoppyGladePosition,
                Chapter01MapLayout.UndergroundBasePosition,
                Chapter01MapLayout.IrlRowbanicPosition,
                Chapter01MapLayout.ExitPortalPosition
            };

            foreach (Vector2 pt in keyPoints)
            {
                Assert.IsTrue(def.PlayableBounds.Contains(pt), $"Point {pt} fell outside playable bounds.");
                Assert.IsTrue(def.TryWorldToCell(pt, out int cx, out int cy));
                Assert.AreEqual(WaterCellType.None, def.WaterGrid[cx, cy], $"Landmark at {pt} sits in water.");
            }

            Assert.IsTrue(def.HasBridge);
            Assert.AreEqual("ch01_bridge_complete", def.BridgeRequiredFlag);

            // Verify bridge cells carry passable water while solid water flanks north and south.
            Assert.IsTrue(def.TryWorldToCell(new Vector2(2.5f, 0.2f), out int bx, out int by));
            Assert.AreEqual(WaterCellType.BridgePassableWater, def.WaterGrid[bx, by]);
            Assert.IsTrue(def.TryWorldToCell(new Vector2(2.5f, 2.5f), out int nx, out int ny));
            Assert.IsTrue(def.IsSolidWaterCell(nx, ny));
            Assert.IsTrue(def.TryWorldToCell(new Vector2(2.5f, -2.5f), out int sx, out int sy));
            Assert.IsTrue(def.IsSolidWaterCell(sx, sy));

            // Verify every collectible is dry, inside playable bounds, uniquely keyed, and clear of solid trees/props.
            var seenIds = new HashSet<string>();
            Assert.GreaterOrEqual(def.Collectibles.Count, 12);

            foreach (CollectiblePlacement col in def.Collectibles)
            {
                Assert.IsTrue(seenIds.Add(col.WorldObjectId), $"Duplicate collectible ID {col.WorldObjectId}");
                Assert.IsTrue(def.PlayableBounds.Contains(col.Position), $"Collectible {col.WorldObjectId} outside bounds.");
                Assert.IsTrue(def.TryWorldToCell(col.Position, out int cx, out int cy));
                Assert.AreEqual(WaterCellType.None, def.WaterGrid[cx, cy], $"Collectible {col.WorldObjectId} is in water.");

                foreach (DepthPropPlacement prop in def.DepthProps)
                {
                    if (!prop.HasCollider)
                        continue;

                    float dist = Vector2.Distance(col.Position, prop.BasePosition);
                    Assert.GreaterOrEqual(dist, 0.9f, $"Collectible {col.WorldObjectId} too close to prop at {prop.BasePosition}");
                }
            }
        }

        [Test]
        public void StoryDirector_InventoryCollectAndSaveLoad_RoundTripsCleanly()
        {
            var director = new StoryDirector();
            director.RegisterChapter(new StoryChapterData
            {
                chapterId = "ch01_girlfriend_quest",
                chapterNumber = 1,
                title = "Chapter 1"
            });
            director.StartChapter("ch01_girlfriend_quest");

            int eventCount = 0;
            director.OnInventoryChanged += (_, __) => eventCount++;

            Assert.IsTrue(director.CollectWorldItem("ch01_col_mushroom_01", "mushroom", "Forest Mushroom", 1));
            Assert.IsFalse(director.CollectWorldItem("ch01_col_mushroom_01", "mushroom", "Forest Mushroom", 1), "Same world node cannot be collected twice.");
            Assert.IsTrue(director.CollectWorldItem("ch01_col_mushroom_02", "mushroom", "Forest Mushroom", 1));
            Assert.IsTrue(director.CollectWorldItem("ch01_col_flower_01", "wildflower", "Wildflower", 1));

            Assert.AreEqual(3, eventCount);
            Assert.AreEqual(2, director.GetInventoryCount("mushroom"));
            Assert.AreEqual(1, director.GetInventoryCount("wildflower"));
            Assert.AreEqual(3, director.GetTotalInventoryCount());
            Assert.IsTrue(director.HasCollectedWorldItem("ch01_col_mushroom_01"));

            var saveSystem = new SaveSystem(_tempDir);
            SaveData snapshot = director.CreateSaveSnapshot("Chapter01_Prologue", new Vector3(-5f, 1f, 0f));
            Assert.IsTrue(saveSystem.Save(0, snapshot));

            Assert.IsTrue(saveSystem.TryLoad(0, out SaveData loaded));
            var restoredDirector = new StoryDirector();
            restoredDirector.ApplySaveSnapshot(loaded);

            Assert.AreEqual(2, restoredDirector.GetInventoryCount("mushroom"));
            Assert.AreEqual(1, restoredDirector.GetInventoryCount("wildflower"));
            Assert.AreEqual(3, restoredDirector.GetTotalInventoryCount());
            Assert.IsTrue(restoredDirector.HasCollectedWorldItem("ch01_col_mushroom_01"));
            Assert.IsTrue(restoredDirector.HasCollectedWorldItem("ch01_col_flower_01"));
        }

        [Test]
        public void EnvironmentMapBuilder_ConstructsAllFourLayersWaterPolygonsAndBridge()
        {
            EnvironmentMapDefinition def = Chapter01MapLayout.CreateDefinition();
            GameObject mapRoot = null;
            try
            {
                var bridgeOut = new RiverBridgeController[1];
                mapRoot = new EnvironmentMapBuilder().BuildMap(def, null, bridgeOut);
                Assert.IsNotNull(mapRoot);

                Transform layer1 = mapRoot.transform.Find("MapGrid/Layer1_BaseGround");
                Transform layer2Water = mapRoot.transform.Find("MapGrid/Layer2_Water");
                Transform layer2Col = mapRoot.transform.Find("Layer2_WaterCollision");
                Transform layer3Depth = mapRoot.transform.Find("Layer3_DepthObjects");
                Transform layer4Deco = mapRoot.transform.Find("Layer4_DecorativeScenery");
                Transform layer4Collect = mapRoot.transform.Find("Layer4_CollectibleMaterials");

                Assert.IsNotNull(layer1);
                Assert.IsNotNull(layer2Water);
                Assert.IsNotNull(layer2Col);
                Assert.IsNotNull(layer3Depth);
                Assert.IsNotNull(layer4Deco);
                Assert.IsNotNull(layer4Collect);

                PolygonCollider2D waterPoly = layer2Col.GetComponent<PolygonCollider2D>();
                Assert.IsNotNull(waterPoly);
                Assert.GreaterOrEqual(waterPoly.pathCount, 3, "Expected NW pond + North river + South river polygon contours.");

                // Verify split tree has separate trunk collider, trunk renderer, and canopy occlusion renderer.
                Transform tree0 = layer3Depth.Find("TreeRound_0");
                Assert.IsNotNull(tree0);
                Assert.IsNotNull(tree0.GetComponent<CapsuleCollider2D>());
                Assert.IsNotNull(tree0.Find("Trunk")?.GetComponent<YSortRenderer>());
                Assert.IsNotNull(tree0.Find("Canopy")?.GetComponent<TreeCanopyOcclusion>());

                // Verify decorative scenery has no interactable or collider, while collectibles have CollectibleMaterial + trigger.
                Assert.AreEqual(0, layer4Deco.GetComponentsInChildren<CollectibleMaterial>(true).Length);
                CollectibleMaterial[] collectibles = layer4Collect.GetComponentsInChildren<CollectibleMaterial>(true);
                Assert.AreEqual(def.Collectibles.Count, collectibles.Length);

                // Verify bridge starts unbuilt/blocked before ch01_bridge_complete flag is set.
                RiverBridgeController bridge = bridgeOut[0];
                Assert.IsNotNull(bridge);
                bridge.RefreshState();
                Assert.IsFalse(bridge.IsBuilt);
            }
            finally
            {
                if (mapRoot != null)
                    Object.DestroyImmediate(mapRoot);
            }
        }

        [Test]
        public void RuntimeComponents_SortDynamicallyToggleBridgeAndCollectMaterials()
        {
            var director = new StoryDirector();
            director.RegisterChapter(new StoryChapterData
            {
                chapterId = "ch01_girlfriend_quest",
                chapterNumber = 1,
                title = "Chapter 1"
            });
            director.StartChapter("ch01_girlfriend_quest");

            GameObject playerGo = null;
            GameObject mapRoot = null;
            try
            {
                playerGo = new GameObject("TestPlayer");
                SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
                YSortRenderer playerSort = playerGo.AddComponent<YSortRenderer>();
                playerSort.Configure(playerSr, -0.90f, 0, isStatic: false);

                var bridgeOut = new RiverBridgeController[1];
                mapRoot = new EnvironmentMapBuilder().BuildMap(Chapter01MapLayout.CreateDefinition(), null, bridgeOut);

                // Find TreeRound_0 canopy and test dynamic Y-sorting in front vs behind it.
                Transform tree0 = mapRoot.transform.Find("Layer3_DepthObjects/TreeRound_0");
                SpriteRenderer canopySr = tree0.Find("Canopy").GetComponent<SpriteRenderer>();
                YSortRenderer canopySort = tree0.Find("Canopy").GetComponent<YSortRenderer>();
                canopySort.ApplySortOrder(force: true);
                float treeY = tree0.position.y;

                // Rowbanic walks in front (south) of the tree trunk -> renders in front of canopy.
                playerGo.transform.position = new Vector3(tree0.position.x, treeY - 0.5f + 0.90f, 0f);
                playerSort.ApplySortOrder(force: true);
                Assert.Greater(playerSr.sortingOrder, canopySr.sortingOrder);

                // Rowbanic walks behind (north of) the tree trunk -> renders behind canopy.
                playerGo.transform.position = new Vector3(tree0.position.x, treeY + 0.5f + 0.90f, 0f);
                playerSort.ApplySortOrder(force: true);
                Assert.Less(playerSr.sortingOrder, canopySr.sortingOrder);

                // Verify water PolygonCollider2D covers pond interior and does NOT cover playable path.
                PolygonCollider2D waterPoly = mapRoot.transform.Find("Layer2_WaterCollision").GetComponent<PolygonCollider2D>();
                Assert.IsTrue(waterPoly.OverlapPoint(new Vector2(-11.5f, 4.0f)), "Pond center must block movement.");
                Assert.IsFalse(waterPoly.OverlapPoint(Chapter01MapLayout.PlayerSpawnPosition), "Spawn must not be in water.");
                Assert.IsTrue(waterPoly.OverlapPoint(new Vector2(2.5f, 4.0f)), "North river must block movement.");

                // Register temporary StoryDirector with GameServices to test bridge unlock and collectible pickup end-to-end.
                GameServices.RegisterCore(null, null, null, director, null, null, null, null, null);

                RiverBridgeController bridge = bridgeOut[0];
                bridge.RefreshState();
                Collider2D blocker = bridge.transform.Find("UnbuiltWaterCrossingBlocker").GetComponent<Collider2D>();
                GameObject builtDeck = bridge.transform.Find("BuiltBridgeDeck").gameObject;
                Assert.IsTrue(blocker.enabled);
                Assert.IsFalse(builtDeck.activeSelf);

                director.SetFlag("ch01_bridge_complete", true);
                bridge.RefreshState();
                Assert.IsTrue(bridge.IsBuilt);
                Assert.IsFalse(blocker.enabled, "Built bridge must open water crossing collision.");
                Assert.IsTrue(builtDeck.activeSelf, "Built bridge deck must activate.");

                // Test collecting a Layer-4 material updates StoryDirector inventory.
                CollectibleMaterial firstCollectible = mapRoot.transform
                    .Find("Layer4_CollectibleMaterials")
                    .GetComponentInChildren<CollectibleMaterial>(true);
                Assert.IsNotNull(firstCollectible);
                Assert.IsTrue(firstCollectible.CanInteract(playerGo));
                firstCollectible.Interact(playerGo);
                Assert.AreEqual(1, director.GetTotalInventoryCount());
                Assert.IsFalse(firstCollectible.CanInteract(playerGo));
            }
            finally
            {
                GameServices.ResetForTesting();
                if (playerGo != null) Object.DestroyImmediate(playerGo);
                if (mapRoot != null) Object.DestroyImmediate(mapRoot);
            }
        }
    }
}
