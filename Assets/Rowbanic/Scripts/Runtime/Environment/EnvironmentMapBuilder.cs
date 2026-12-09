using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Instantiates a 4-layer structured 2D environment from an EnvironmentMapDefinition:
    /// Layer 1 base ground tilemap, Layer 2 shaped-polygon water & bridges, Layer 3 Y-sorted trees/props,
    /// Layer 4 non-collectible scenery and pickable collectible materials.
    /// </summary>
    public sealed class EnvironmentMapBuilder
    {
        private const string ArtPrefix = "Art/Environment/Adventure/";

        private readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>();
        private readonly Dictionary<GroundTileType, Tile> _groundTiles = new Dictionary<GroundTileType, Tile>();
        private Tile _shallowWaterTile;
        private Tile _deepWaterTile;

        public GameObject BuildMap(
            EnvironmentMapDefinition definition,
            Transform parent = null,
            RiverBridgeController[] bridgeOut = null)
        {
            var root = new GameObject($"EnvironmentMap_{definition.MapId}");
            if (parent != null)
                root.transform.SetParent(parent, false);

            var gridGo = new GameObject("MapGrid");
            gridGo.transform.SetParent(root.transform, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            BuildGroundLayer(definition, gridGo.transform);
            BuildWaterAndBoundaryLayer(definition, root.transform, gridGo.transform, out RiverBridgeController bridgeController);
            BuildDepthObjectLayer(definition, root.transform);
            BuildSceneryAndCollectibleLayer(definition, root.transform);

            if (bridgeOut != null && bridgeOut.Length > 0)
                bridgeOut[0] = bridgeController;

            return root;
        }

        private void BuildGroundLayer(EnvironmentMapDefinition def, Transform gridRoot)
        {
            var groundGo = new GameObject("Layer1_BaseGround");
            groundGo.transform.SetParent(gridRoot, false);
            Tilemap tilemap = groundGo.AddComponent<Tilemap>();
            TilemapRenderer renderer = groundGo.AddComponent<TilemapRenderer>();
            renderer.sortingLayerName = "Default";
            renderer.sortingOrder = EnvironmentSortBands.BaseGroundOrder;

            int ox = Mathf.RoundToInt(def.Origin.x);
            int oy = Mathf.RoundToInt(def.Origin.y);

            for (int x = 0; x < def.Width; x++)
            {
                for (int y = 0; y < def.Height; y++)
                {
                    Tile tile = GetGroundTile(def.GroundGrid[x, y]);
                    if (tile != null)
                        tilemap.SetTile(new Vector3Int(ox + x, oy + y, 0), tile);
                }
            }

            tilemap.RefreshAllTiles();
        }

        private void BuildWaterAndBoundaryLayer(
            EnvironmentMapDefinition def,
            Transform root,
            Transform gridRoot,
            out RiverBridgeController bridgeController)
        {
            bridgeController = null;

            var waterTileGo = new GameObject("Layer2_Water");
            waterTileGo.transform.SetParent(gridRoot, false);
            Tilemap waterTilemap = waterTileGo.AddComponent<Tilemap>();
            TilemapRenderer waterRenderer = waterTileGo.AddComponent<TilemapRenderer>();
            waterRenderer.sortingLayerName = "Default";
            waterRenderer.sortingOrder = EnvironmentSortBands.WaterBaseOrder;

            Tile shallowTile = GetWaterTile(isDeep: false);
            Tile deepTile = GetWaterTile(isDeep: true);

            Sprite shimmerA = LoadSprite("tile_water_shallow");
            Sprite shimmerB = LoadSprite("tile_water_ripple_b");
            WaterShimmerAnimator shimmerAnim = null;
            if (shimmerA != null && shimmerB != null)
            {
                shimmerAnim = waterTileGo.AddComponent<WaterShimmerAnimator>();
                shimmerAnim.Initialize(shimmerA, shimmerB, 0.72f);
            }

            var shoreParent = new GameObject("Layer2_Shorelines");
            shoreParent.transform.SetParent(root, false);

            Sprite edgeN = LoadSprite("shore_edge_n");
            Sprite edgeS = LoadSprite("shore_edge_s");
            Sprite edgeW = LoadSprite("shore_edge_w");
            Sprite edgeE = LoadSprite("shore_edge_e");
            Sprite cornerNw = LoadSprite("shore_corner_nw");
            Sprite cornerNe = LoadSprite("shore_corner_ne");
            Sprite cornerSw = LoadSprite("shore_corner_sw");
            Sprite cornerSe = LoadSprite("shore_corner_se");

            int ox = Mathf.RoundToInt(def.Origin.x);
            int oy = Mathf.RoundToInt(def.Origin.y);

            var solidWaterMask = new bool[def.Width, def.Height];

            for (int x = 0; x < def.Width; x++)
            {
                for (int y = 0; y < def.Height; y++)
                {
                    WaterCellType cell = def.WaterGrid[x, y];
                    if (cell == WaterCellType.None)
                        continue;

                    solidWaterMask[x, y] = def.IsSolidWaterCell(x, y);

                    Tile wt = cell == WaterCellType.DeepWater ? deepTile : shallowTile;
                    if (wt != null)
                        waterTilemap.SetTile(new Vector3Int(ox + x, oy + y, 0), wt);

                    Vector2 center = def.CellCenterToWorld(x, y);

                    // Light water shimmer on alternating shallow cells for organic visual ripple.
                    if (shimmerAnim != null && cell != WaterCellType.DeepWater && ((x + y) % 3 == 0))
                    {
                        SpriteRenderer rippleSr = CreateOverlaySprite(
                            $"WaterRipple_{x}_{y}",
                            shoreParent.transform,
                            shimmerA,
                            center,
                            EnvironmentSortBands.WaterBaseOrder + 1);
                        shimmerAnim.Register(rippleSr);
                    }

                    bool nLand = !def.IsAnyWaterCell(x, y + 1);
                    bool sLand = !def.IsAnyWaterCell(x, y - 1);
                    bool wLand = !def.IsAnyWaterCell(x - 1, y);
                    bool eLand = !def.IsAnyWaterCell(x + 1, y);

                    if (nLand && edgeN != null)
                        CreateOverlaySprite($"ShoreN_{x}_{y}", shoreParent.transform, edgeN, center, EnvironmentSortBands.WaterOverlayOrder);
                    if (sLand && edgeS != null)
                        CreateOverlaySprite($"ShoreS_{x}_{y}", shoreParent.transform, edgeS, center, EnvironmentSortBands.WaterOverlayOrder);
                    if (wLand && edgeW != null)
                        CreateOverlaySprite($"ShoreW_{x}_{y}", shoreParent.transform, edgeW, center, EnvironmentSortBands.WaterOverlayOrder);
                    if (eLand && edgeE != null)
                        CreateOverlaySprite($"ShoreE_{x}_{y}", shoreParent.transform, edgeE, center, EnvironmentSortBands.WaterOverlayOrder);

                    if (nLand && wLand && cornerNw != null)
                        CreateOverlaySprite($"CornerNW_{x}_{y}", shoreParent.transform, cornerNw, center, EnvironmentSortBands.WaterOverlayOrder + 2);
                    if (nLand && eLand && cornerNe != null)
                        CreateOverlaySprite($"CornerNE_{x}_{y}", shoreParent.transform, cornerNe, center, EnvironmentSortBands.WaterOverlayOrder + 2);
                    if (sLand && wLand && cornerSw != null)
                        CreateOverlaySprite($"CornerSW_{x}_{y}", shoreParent.transform, cornerSw, center, EnvironmentSortBands.WaterOverlayOrder + 2);
                    if (sLand && eLand && cornerSe != null)
                        CreateOverlaySprite($"CornerSE_{x}_{y}", shoreParent.transform, cornerSe, center, EnvironmentSortBands.WaterOverlayOrder + 2);
                }
            }

            waterTilemap.RefreshAllTiles();

            // Build exact curved/chamfered shoreline collision polygons around all solid water cells.
            List<Vector2[]> loops = WaterContourBuilder.BuildPolygonLoops(
                solidWaterMask,
                def.Width,
                def.Height,
                def.Origin,
                cornerChamfer: 0.24f,
                shorelineInset: 0.06f);

            var waterColGo = new GameObject("Layer2_WaterCollision");
            waterColGo.transform.SetParent(root, false);
            PolygonCollider2D polyCol = waterColGo.AddComponent<PolygonCollider2D>();
            polyCol.pathCount = loops.Count;
            for (int i = 0; i < loops.Count; i++)
                polyCol.SetPath(i, loops[i]);

            BuildWorldBoundaryColliders(def, root);

            if (def.HasBridge)
                bridgeController = BuildRiverBridge(def, root);
        }

        private static void BuildWorldBoundaryColliders(EnvironmentMapDefinition def, Transform root)
        {
            var boundsGo = new GameObject("Layer2_PlayableBounds");
            boundsGo.transform.SetParent(root, false);

            Rect r = def.PlayableBounds;
            const float thickness = 2.0f;

            CreateBoundaryBox(boundsGo.transform, "Bound_Top",
                new Vector2(r.center.x, r.yMax + thickness * 0.5f), new Vector2(r.width + thickness * 2f, thickness));
            CreateBoundaryBox(boundsGo.transform, "Bound_Bottom",
                new Vector2(r.center.x, r.yMin - thickness * 0.5f), new Vector2(r.width + thickness * 2f, thickness));
            CreateBoundaryBox(boundsGo.transform, "Bound_Left",
                new Vector2(r.xMin - thickness * 0.5f, r.center.y), new Vector2(thickness, r.height + thickness * 2f));
            CreateBoundaryBox(boundsGo.transform, "Bound_Right",
                new Vector2(r.xMax + thickness * 0.5f, r.center.y), new Vector2(thickness, r.height + thickness * 2f));
        }

        private static void CreateBoundaryBox(Transform parent, string name, Vector2 center, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private RiverBridgeController BuildRiverBridge(EnvironmentMapDefinition def, Transform root)
        {
            BoundsInt bc = def.BridgeCells;
            float minX = bc.xMin;
            float maxX = bc.xMax;
            float minY = bc.yMin;
            float maxY = bc.yMax;
            Vector2 center = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

            var bridgeGo = new GameObject("RiverBridge");
            bridgeGo.transform.SetParent(root, false);
            bridgeGo.transform.position = new Vector3(center.x, center.y, 0f);

            // Unbuilt open water barrier across the crossing cells.
            var blockerGo = new GameObject("UnbuiltWaterCrossingBlocker");
            blockerGo.transform.SetParent(bridgeGo.transform, false);
            blockerGo.transform.position = new Vector3(center.x, center.y, 0f);
            BoxCollider2D waterBlocker = blockerGo.AddComponent<BoxCollider2D>();
            waterBlocker.size = new Vector2(Mathf.Max(0.5f, maxX - minX - 0.12f), Mathf.Max(0.5f, maxY - minY - 0.08f));

            // Unbuilt bridge posts at western and eastern banks.
            var postsRoot = new GameObject("UnbuiltBridgePosts");
            postsRoot.transform.SetParent(bridgeGo.transform, false);
            Sprite postSprite = LoadSprite("prop_wood_post");
            if (postSprite != null)
            {
                SpawnAnchoredProp("Post_WL", postsRoot.transform, postSprite, new Vector2(minX - 0.2f, maxY - 0.15f), 0.625f, false);
                SpawnAnchoredProp("Post_WB", postsRoot.transform, postSprite, new Vector2(minX - 0.2f, minY + 0.15f), 0.625f, false);
                SpawnAnchoredProp("Post_EL", postsRoot.transform, postSprite, new Vector2(maxX + 0.2f, maxY - 0.15f), 0.625f, false);
                SpawnAnchoredProp("Post_EB", postsRoot.transform, postSprite, new Vector2(maxX + 0.2f, minY + 0.15f), 0.625f, false);
            }

            // Built bridge deck + Y-sorted side guardrails.
            var deckRoot = new GameObject("BuiltBridgeDeck");
            deckRoot.transform.SetParent(bridgeGo.transform, false);
            Sprite deckSprite = LoadSprite("bridge_deck_tile");
            Sprite railSprite = LoadSprite("bridge_rail");
            Sprite shadowSprite = LoadSprite("prop_small_shadow");

            for (int cx = bc.xMin; cx < bc.xMax; cx++)
            {
                for (int cy = bc.yMin; cy < bc.yMax; cy++)
                {
                    if (deckSprite != null)
                    {
                        CreateOverlaySprite(
                            $"Deck_{cx}_{cy}",
                            deckRoot.transform,
                            deckSprite,
                            new Vector2(cx + 0.5f, cy + 0.5f),
                            EnvironmentSortBands.BridgeDeckOrder);
                    }
                }

                if (shadowSprite != null)
                {
                    CreateOverlaySprite(
                        $"BridgeShadow_{cx}",
                        deckRoot.transform,
                        shadowSprite,
                        new Vector2(cx + 0.5f, minY - 0.1f),
                        EnvironmentSortBands.WaterDecalOrder);
                }

                if (railSprite != null)
                {
                    // Top handrail (behind player when crossing deck, in front of player north of bridge).
                    SpawnAnchoredProp(
                        $"RailTop_{cx}",
                        deckRoot.transform,
                        railSprite,
                        new Vector2(cx + 0.5f, maxY - 0.12f),
                        0.15f,
                        false);

                    // Bottom handrail (in front of player when crossing deck!).
                    SpawnAnchoredProp(
                        $"RailBot_{cx}",
                        deckRoot.transform,
                        railSprite,
                        new Vector2(cx + 0.5f, minY + 0.08f),
                        0.15f,
                        false);
                }
            }

            // Slim top/bottom guardrails keep player safely on the deck over the river.
            CreateBoundaryBox(deckRoot.transform, "BridgeRailCol_Top",
                new Vector2(center.x, maxY + 0.02f), new Vector2(maxX - minX + 0.4f, 0.24f));
            CreateBoundaryBox(deckRoot.transform, "BridgeRailCol_Bottom",
                new Vector2(center.x, minY - 0.02f), new Vector2(maxX - minX + 0.4f, 0.24f));

            RiverBridgeController controller = bridgeGo.AddComponent<RiverBridgeController>();
            controller.Configure(def.BridgeRequiredFlag, deckRoot, postsRoot, waterBlocker);
            return controller;
        }

        private void BuildDepthObjectLayer(EnvironmentMapDefinition def, Transform root)
        {
            var depthParent = new GameObject("Layer3_DepthObjects");
            depthParent.transform.SetParent(root, false);

            for (int i = 0; i < def.DepthProps.Count; i++)
            {
                DepthPropPlacement prop = def.DepthProps[i];
                switch (prop.Type)
                {
                    case DepthPropType.TreeRound:
                        SpawnSplitTree(depthParent.transform, $"TreeRound_{i}", prop.BasePosition, isPine: false, prop.HasCollider);
                        break;
                    case DepthPropType.TreePine:
                        SpawnSplitTree(depthParent.transform, $"TreePine_{i}", prop.BasePosition, isPine: true, prop.HasCollider);
                        break;
                    case DepthPropType.BushDense:
                        SpawnSolidProp(depthParent.transform, $"Bush_{i}", "prop_bush_dense", prop.BasePosition, 0.56f,
                            new Vector2(1.15f, 0.46f), new Vector2(0f, 0.24f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.BushBerry:
                        SpawnSolidProp(depthParent.transform, $"BerryBush_{i}", "prop_bush_berry", prop.BasePosition, 0.56f,
                            new Vector2(1.15f, 0.46f), new Vector2(0f, 0.24f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.RockLarge:
                        SpawnSolidProp(depthParent.transform, $"RockLarge_{i}", "prop_rock_large", prop.BasePosition, 0.72f,
                            new Vector2(1.42f, 0.62f), new Vector2(0f, 0.30f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.RockMossy:
                        SpawnSolidProp(depthParent.transform, $"RockMossy_{i}", "prop_rock_mossy", prop.BasePosition, 0.62f,
                            new Vector2(1.22f, 0.54f), new Vector2(0f, 0.26f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.FallenLog:
                        SpawnSolidProp(depthParent.transform, $"FallenLog_{i}", "prop_fallen_log", prop.BasePosition, 0.44f,
                            new Vector2(1.95f, 0.44f), new Vector2(0f, 0.22f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.WoodFenceHorizontal:
                        SpawnSolidProp(depthParent.transform, $"FenceH_{i}", "prop_wood_fence_h", prop.BasePosition, 0.62f,
                            new Vector2(1.70f, 0.34f), new Vector2(0f, 0.18f), prop.HasCollider, useShadow: false);
                        break;
                    case DepthPropType.WoodPost:
                        SpawnSolidProp(depthParent.transform, $"Post_{i}", "prop_wood_post", prop.BasePosition, 0.62f,
                            new Vector2(0.42f, 0.34f), new Vector2(0f, 0.17f), prop.HasCollider, useShadow: false);
                        break;
                    case DepthPropType.Campfire:
                        SpawnSolidProp(depthParent.transform, $"Campfire_{i}", "../Props/env_campfire_day", prop.BasePosition, 0.90f,
                            new Vector2(0.90f, 0.48f), new Vector2(0f, 0.22f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.Bench:
                        SpawnSolidProp(depthParent.transform, $"Bench_{i}", "../Props/env_bench_day", prop.BasePosition, 0.90f,
                            new Vector2(1.50f, 0.50f), new Vector2(0f, 0.22f), prop.HasCollider, useShadow: true);
                        break;
                    case DepthPropType.UndergroundHatch:
                        SpawnSolidProp(depthParent.transform, $"Hatch_{i}", "prop_underground_hatch", prop.BasePosition, 0.72f,
                            new Vector2(1.20f, 0.55f), new Vector2(0f, 0.28f), prop.HasCollider, useShadow: false);
                        break;
                    case DepthPropType.LanternPost:
                        SpawnSolidProp(depthParent.transform, $"Lantern_{i}", "../Props/env_lamp_day", prop.BasePosition, 1.0f,
                            new Vector2(0.45f, 0.35f), new Vector2(0f, 0.17f), prop.HasCollider, useShadow: true);
                        break;
                }
            }
        }

        private void SpawnSplitTree(Transform parent, string name, Vector2 basePos, bool isPine, bool hasCollider)
        {
            var treeRoot = new GameObject(name);
            treeRoot.transform.SetParent(parent, false);
            treeRoot.transform.position = new Vector3(basePos.x, basePos.y, 0f);

            float visualLift = isPine ? 1.75f : 1.625f;
            Sprite shadowSprite = LoadSprite("prop_tree_shadow");
            Sprite trunkSprite = LoadSprite(isPine ? "prop_tree_pine_trunk" : "prop_tree_round_trunk");
            Sprite canopySprite = LoadSprite(isPine ? "prop_tree_pine_canopy" : "prop_tree_round_canopy");

            if (shadowSprite != null)
            {
                CreateOverlaySprite("Shadow", treeRoot.transform, shadowSprite,
                    basePos + new Vector2(0f, 0.06f), EnvironmentSortBands.GroundShadowOrder);
            }

            if (trunkSprite != null)
            {
                var trunkGo = new GameObject("Trunk");
                trunkGo.transform.SetParent(treeRoot.transform, false);
                trunkGo.transform.localPosition = new Vector3(0f, visualLift, 0f);
                SpriteRenderer trunkSr = trunkGo.AddComponent<SpriteRenderer>();
                trunkSr.sprite = trunkSprite;
                YSortRenderer trunkSort = trunkGo.AddComponent<YSortRenderer>();
                trunkSort.Configure(trunkSr, 0f, 0, isStatic: true, customAnchor: treeRoot.transform);
            }

            if (canopySprite != null)
            {
                var canopyGo = new GameObject("Canopy");
                canopyGo.transform.SetParent(treeRoot.transform, false);
                canopyGo.transform.localPosition = new Vector3(0f, visualLift, 0f);
                SpriteRenderer canopySr = canopyGo.AddComponent<SpriteRenderer>();
                canopySr.sprite = canopySprite;

                YSortRenderer canopySort = canopyGo.AddComponent<YSortRenderer>();
                canopySort.Configure(canopySr, 0f, +2, isStatic: true, customAnchor: treeRoot.transform);

                TreeCanopyOcclusion occlusion = canopyGo.AddComponent<TreeCanopyOcclusion>();
                occlusion.Configure(canopySr, treeRoot.transform, halfWidth: 1.15f, height: 2.75f);
            }

            if (hasCollider)
            {
                // Tight collider only around the trunk roots so Rowbanic walks behind the upper canopy.
                CapsuleCollider2D trunkCol = treeRoot.AddComponent<CapsuleCollider2D>();
                trunkCol.direction = CapsuleDirection2D.Horizontal;
                trunkCol.offset = new Vector2(0f, 0.16f);
                trunkCol.size = new Vector2(0.64f, 0.34f);
            }
        }

        private void SpawnSolidProp(
            Transform parent,
            string name,
            string spriteName,
            Vector2 basePos,
            float footLiftY,
            Vector2 colSize,
            Vector2 colOffset,
            bool hasCollider,
            bool useShadow)
        {
            Sprite sprite = LoadSprite(spriteName);
            if (sprite == null)
                return;

            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            rootGo.transform.position = new Vector3(basePos.x, basePos.y, 0f);

            if (useShadow)
            {
                Sprite sh = LoadSprite("prop_small_shadow");
                if (sh != null)
                {
                    CreateOverlaySprite("Shadow", rootGo.transform, sh,
                        basePos + new Vector2(0f, 0.04f), EnvironmentSortBands.GroundShadowOrder);
                }
            }

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(rootGo.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, footLiftY, 0f);
            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            YSortRenderer sort = visualGo.AddComponent<YSortRenderer>();
            sort.Configure(sr, 0f, 0, isStatic: true, customAnchor: rootGo.transform);

            if (hasCollider)
            {
                CapsuleCollider2D col = rootGo.AddComponent<CapsuleCollider2D>();
                col.direction = colSize.x >= colSize.y ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
                col.offset = colOffset;
                col.size = colSize;
            }
        }

        private void SpawnAnchoredProp(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 basePos,
            float visualLiftY,
            bool addBoxCollider)
        {
            var rootGo = new GameObject(name);
            rootGo.transform.SetParent(parent, false);
            rootGo.transform.position = new Vector3(basePos.x, basePos.y, 0f);

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(rootGo.transform, false);
            visualGo.transform.localPosition = new Vector3(0f, visualLiftY, 0f);
            SpriteRenderer sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;

            YSortRenderer sort = visualGo.AddComponent<YSortRenderer>();
            sort.Configure(sr, 0f, 0, isStatic: true, customAnchor: rootGo.transform);

            if (addBoxCollider)
                rootGo.AddComponent<BoxCollider2D>();
        }

        private void BuildSceneryAndCollectibleLayer(EnvironmentMapDefinition def, Transform root)
        {
            var decoParent = new GameObject("Layer4_DecorativeScenery");
            decoParent.transform.SetParent(root, false);

            for (int i = 0; i < def.Decorations.Count; i++)
            {
                DecorativePlacement d = def.Decorations[i];
                switch (d.Type)
                {
                    case DecorativeSceneryType.GrassTuftA:
                        SpawnDecorativeYSorted($"GrassTuftA_{i}", decoParent.transform, "deco_grass_tuft_a", d.Position, 0.25f);
                        break;
                    case DecorativeSceneryType.GrassTuftB:
                        SpawnDecorativeYSorted($"GrassTuftB_{i}", decoParent.transform, "deco_grass_tuft_b", d.Position, 0.25f);
                        break;
                    case DecorativeSceneryType.CloverPatch:
                        CreateOverlaySprite($"Clover_{i}", decoParent.transform, LoadSprite("deco_clover_patch"), d.Position, EnvironmentSortBands.GroundDecalOrder);
                        break;
                    case DecorativeSceneryType.Pebbles:
                        CreateOverlaySprite($"Pebbles_{i}", decoParent.transform, LoadSprite("deco_pebbles"), d.Position, EnvironmentSortBands.GroundDecalOrder);
                        break;
                    case DecorativeSceneryType.WaterLilypad:
                        CreateOverlaySprite($"Lilypad_{i}", decoParent.transform, LoadSprite("deco_water_lilypad"), d.Position, EnvironmentSortBands.WaterDecalOrder);
                        break;
                    case DecorativeSceneryType.WaterReeds:
                        SpawnDecorativeYSorted($"Reeds_{i}", decoParent.transform, "deco_water_reeds", d.Position, 0.56f);
                        break;
                }
            }

            var collectParent = new GameObject("Layer4_CollectibleMaterials");
            collectParent.transform.SetParent(root, false);
            Sprite glintSprite = LoadSprite("collect_glint");
            Sprite shadowSprite = LoadSprite("prop_small_shadow");

            for (int i = 0; i < def.Collectibles.Count; i++)
            {
                CollectiblePlacement c = def.Collectibles[i];
                GetCollectibleInfo(c.Type, out string itemId, out string label, out string spriteName, out float liftY);
                Sprite itemSprite = LoadSprite(spriteName);
                if (itemSprite == null)
                    continue;

                var itemGo = new GameObject($"Collectible_{label.Replace(" ", string.Empty)}_{i}");
                itemGo.transform.SetParent(collectParent.transform, false);
                itemGo.transform.position = new Vector3(c.Position.x, c.Position.y, 0f);

                if (shadowSprite != null)
                {
                    SpriteRenderer shSr = CreateOverlaySprite("Shadow", itemGo.transform, shadowSprite, c.Position, EnvironmentSortBands.GroundShadowOrder);
                    shSr.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
                }

                var visualGo = new GameObject("ItemSprite");
                visualGo.transform.SetParent(itemGo.transform, false);
                visualGo.transform.localPosition = new Vector3(0f, liftY, 0f);
                SpriteRenderer itemSr = visualGo.AddComponent<SpriteRenderer>();
                itemSr.sprite = itemSprite;
                YSortRenderer itemSort = visualGo.AddComponent<YSortRenderer>();
                itemSort.Configure(itemSr, 0f, 0, isStatic: true, customAnchor: itemGo.transform);

                SpriteRenderer glintSr = null;
                if (glintSprite != null)
                {
                    var glintGo = new GameObject("SparkleGlint");
                    glintGo.transform.SetParent(itemGo.transform, false);
                    glintGo.transform.localPosition = new Vector3(0.24f, liftY + 0.38f, 0f);
                    glintSr = glintGo.AddComponent<SpriteRenderer>();
                    glintSr.sprite = glintSprite;
                    YSortRenderer glintSort = glintGo.AddComponent<YSortRenderer>();
                    glintSort.Configure(glintSr, 0f, +2, isStatic: true, customAnchor: itemGo.transform);
                }

                CircleCollider2D trigger = itemGo.AddComponent<CircleCollider2D>();
                trigger.isTrigger = true;
                trigger.radius = 1.05f;

                CollectibleMaterial mat = itemGo.AddComponent<CollectibleMaterial>();
                mat.Configure(c.WorldObjectId, itemId, label, itemSr, glintSr, 1, true);
            }
        }

        private void SpawnDecorativeYSorted(string name, Transform parent, string spriteName, Vector2 basePos, float liftY)
        {
            Sprite sp = LoadSprite(spriteName);
            if (sp == null)
                return;

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(basePos.x, basePos.y, 0f);

            var vis = new GameObject("Visual");
            vis.transform.SetParent(go.transform, false);
            vis.transform.localPosition = new Vector3(0f, liftY, 0f);
            SpriteRenderer sr = vis.AddComponent<SpriteRenderer>();
            sr.sprite = sp;

            YSortRenderer sort = vis.AddComponent<YSortRenderer>();
            sort.Configure(sr, 0f, 0, isStatic: true, customAnchor: go.transform);
        }

        private static void GetCollectibleInfo(
            CollectibleType type,
            out string itemId,
            out string displayName,
            out string spriteName,
            out float liftY)
        {
            switch (type)
            {
                case CollectibleType.Mushroom:
                    itemId = "mushroom";
                    displayName = "Forest Mushroom";
                    spriteName = "collect_mushroom";
                    liftY = 0.44f;
                    break;
                case CollectibleType.RiverStone:
                    itemId = "river_stone";
                    displayName = "River Stone";
                    spriteName = "collect_river_stone";
                    liftY = 0.38f;
                    break;
                case CollectibleType.ForestHerb:
                    itemId = "forest_herb";
                    displayName = "Emerald Herb";
                    spriteName = "collect_herb_clover";
                    liftY = 0.44f;
                    break;
                case CollectibleType.TimberBranch:
                    itemId = "timber";
                    displayName = "Timber Branch";
                    spriteName = "collect_timber_branch";
                    liftY = 0.32f;
                    break;
                default:
                    itemId = "wildflower";
                    displayName = "Wildflower";
                    spriteName = "collect_wildflower";
                    liftY = 0.44f;
                    break;
            }
        }

        private static SpriteRenderer CreateOverlaySprite(
            string name,
            Transform parent,
            Sprite sprite,
            Vector2 worldPos,
            int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(worldPos.x, worldPos.y, 0f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingLayerName = "Default";
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private Tile GetGroundTile(GroundTileType type)
        {
            if (_groundTiles.TryGetValue(type, out Tile cached) && cached != null)
                return cached;

            string spriteName;
            switch (type)
            {
                case GroundTileType.GrassB: spriteName = "tile_grass_b"; break;
                case GroundTileType.GrassClover: spriteName = "tile_grass_clover"; break;
                case GroundTileType.MeadowMoss: spriteName = "tile_meadow_moss"; break;
                case GroundTileType.DirtPath: spriteName = "tile_path_dirt"; break;
                case GroundTileType.CobblePath: spriteName = "tile_path_cobble"; break;
                case GroundTileType.GardenSoil: spriteName = "tile_soil_garden"; break;
                default: spriteName = "tile_grass_a"; break;
            }

            Sprite sprite = LoadSprite(spriteName);
            if (sprite == null)
                return null;

            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            _groundTiles[type] = tile;
            return tile;
        }

        private Tile GetWaterTile(bool isDeep)
        {
            Tile existing = isDeep ? _deepWaterTile : _shallowWaterTile;
            if (existing != null)
                return existing;

            Sprite sp = LoadSprite(isDeep ? "tile_water_deep" : "tile_water_shallow");
            if (sp == null)
                return null;

            Tile t = ScriptableObject.CreateInstance<Tile>();
            t.sprite = sp;
            if (isDeep) _deepWaterTile = t;
            else _shallowWaterTile = t;
            return t;
        }

        private Sprite LoadSprite(string nameOrRelPath)
        {
            string key = nameOrRelPath.StartsWith("..")
                ? "Art/Environment/" + nameOrRelPath.Substring(3)
                : ArtPrefix + nameOrRelPath;

            if (_spriteCache.TryGetValue(key, out Sprite cached) && cached != null)
                return cached;

            Sprite loaded = Resources.Load<Sprite>(key);
            if (loaded != null)
                _spriteCache[key] = loaded;
            return loaded;
        }
    }
}
