using Rowbanic.Environment;
using UnityEngine;

namespace Rowbanic.Content
{
    /// <summary>
    /// Builds the structured 4-layer adventure environment definition for Chapter 1 (Rowbanic Valley):
    /// grass/path/soil ground, organic NW pond & winding river with shaped shoreline collision,
    /// buildable bridge crossing, Y-sorted split trees/rocks/logs, and collectible materials.
    /// </summary>
    public static class Chapter01MapLayout
    {
        public static readonly Vector3 PlayerSpawnPosition = new Vector3(-9.0f, 0.0f, 0f);
        public static readonly Vector3 LunaPosition = new Vector3(-2.2f, 1.35f, 0f);
        public static readonly Vector3 BridgeInteractPosition = new Vector3(0.25f, 0.0f, 0f);
        public static readonly Vector3 PoppyGladePosition = new Vector3(8.8f, -1.6f, 0f);
        public static readonly Vector3 UndergroundBasePosition = new Vector3(13.0f, 3.2f, 0f);
        public static readonly Vector3 IrlRowbanicPosition = new Vector3(14.5f, -1.2f, 0f);
        public static readonly Vector3 ExitPortalPosition = new Vector3(18.5f, 0.0f, 0f);

        public static EnvironmentMapDefinition CreateDefinition()
        {
            const int width = 62;
            const int height = 38;
            Vector2 origin = new Vector2(-30f, -19f);
            Rect playableBounds = Rect.MinMaxRect(-17.5f, -9.5f, 21.5f, 9.5f);

            var def = new EnvironmentMapDefinition("ch01_girlfriend_quest", width, height, origin, playableBounds)
            {
                HasBridge = true,
                BridgeRequiredFlag = "ch01_bridge_complete",
                BridgeCells = new BoundsInt(1, -1, 0, 4, 2, 1) // x in [1..5), y in [-1..1)
            };

            PopulateBaseGround(def);
            PopulateWaterAndRiver(def);
            PopulateDepthObjects(def);
            PopulateDecorationsAndCollectibles(def);

            return def;
        }

        private static void PopulateBaseGround(EnvironmentMapDefinition def)
        {
            for (int cx = 0; cx < def.Width; cx++)
            {
                for (int cy = 0; cy < def.Height; cy++)
                {
                    Vector2 wc = def.CellCenterToWorld(cx, cy);
                    int hash = DeterministicHash(cx, cy);

                    bool inWoodsZone =
                        wc.x < (-15.2f + ((hash % 7) - 3) * 0.45f) ||
                        wc.x > (19.3f + ((hash % 7) - 3) * 0.45f) ||
                        wc.y > (7.4f + ((hash % 5) - 2) * 0.45f) ||
                        wc.y < (-7.4f + ((hash % 5) - 2) * 0.45f) ||
                        (wc.x > 10.8f && wc.y > 4.8f && ((hash % 3) != 0)) ||
                        (wc.x > 15.2f && wc.y < -4.2f && ((hash % 3) != 0));

                    if (inWoodsZone)
                    {
                        def.GroundGrid[cx, cy] = (hash % 4 == 0) ? GroundTileType.GrassB : GroundTileType.MeadowMoss;
                        continue;
                    }

                    int roll = hash % 100;
                    if (roll < 56)
                        def.GroundGrid[cx, cy] = GroundTileType.GrassA;
                    else if (roll < 86)
                        def.GroundGrid[cx, cy] = GroundTileType.GrassB;
                    else
                        def.GroundGrid[cx, cy] = GroundTileType.GrassClover;
                }
            }

            // Spawn & main western village dirt trail heading east
            def.FillGroundWorldRect(-15f, -1f, -3.5f, 1f, GroundTileType.DirtPath);

            // Western Cobble Plaza around Luna and village meeting hub
            def.FillGroundWorldRect(-4f, -1f, 0f, 2f, GroundTileType.CobblePath);
            def.SetGroundWorld(-4.5f, -0.5f, GroundTileType.DirtPath);
            def.SetGroundWorld(-4.5f, 0.5f, GroundTileType.DirtPath);

            // Bridgehead dirt approach up to river west bank (x = 0..1)
            def.FillGroundWorldRect(0f, -1f, 1f, 1f, GroundTileType.DirtPath);

            // Southern Campfire clearing & loop path
            def.FillGroundWorldRect(-12f, -5f, -10f, -1f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(-13f, -6f, -9f, -4f, GroundTileType.GardenSoil);
            def.FillGroundWorldRect(-12.5f, -5.5f, -9.5f, -4.5f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(-9f, -6f, -3f, -5f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(-3f, -5f, -2f, -1f, GroundTileType.DirtPath);

            // Northern Pond scenic walking loop around NW Pond
            def.FillGroundWorldRect(-7f, 1f, -6f, 8f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(-16f, 7f, -6f, 8f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(-16f, 1f, -15f, 7f, GroundTileType.DirtPath);

            // East Bank trail emerging from bridge (x = 5)
            def.FillGroundWorldRect(5f, -1f, 10f, 1f, GroundTileType.DirtPath);

            // Poppy Glade soil bed around eastern wildflower meadow (around x=8.8, y=-1.6)
            def.FillGroundWorldRect(7f, -3f, 11f, -1f, GroundTileType.GardenSoil);
            def.FillGroundWorldRect(7.5f, -2.5f, 10.5f, -1.5f, GroundTileType.DirtPath);

            // Branch Northeast up to Underground Base Courtyard (x=13.0, y=3.2)
            def.FillGroundWorldRect(10f, 0f, 11f, 3f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(11f, 2f, 15f, 4f, GroundTileType.CobblePath);
            def.FillGroundWorldRect(12f, 2.5f, 14f, 3.8f, GroundTileType.GardenSoil);

            // Continue Southeast past IRL Rowbanic (14.5, -1.2) to Chapter Exit Gate (18.5, 0)
            def.FillGroundWorldRect(10f, -2f, 16f, 0f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(16f, -1f, 20f, 1f, GroundTileType.DirtPath);
            def.FillGroundWorldRect(17.5f, -1f, 19.5f, 1f, GroundTileType.CobblePath);
        }

        private static void PopulateWaterAndRiver(EnvironmentMapDefinition def)
        {
            // 1. Sculpted Organic NW Village Pond (roughly x in [-14..-8), y in [2..6), corners rounded)
            for (int x = -14; x < -8; x++)
            {
                for (int y = 2; y < 6; y++)
                {
                    // Trim outer 4 corner tiles for rounded organic lake silhouette
                    bool isCorner = (x == -14 || x == -9) && (y == 2 || y == 5);
                    if (isCorner)
                        continue;

                    bool isDeep = (x == -12 || x == -11) && (y == 3 || y == 4);
                    def.SetWaterWorld(x + 0.5f, y + 0.5f, isDeep ? WaterCellType.DeepWater : WaterCellType.ShallowWater);
                }
            }

            // 2. Winding North-South River spanning full map height (-19..+18)
            for (int cy = 0; cy < def.Height; cy++)
            {
                float wy = def.Origin.y + cy + 0.5f;
                int minRiverX;
                if (wy >= 8.0f)
                    minRiverX = 3;
                else if (wy >= 2.0f)
                    minRiverX = 2;
                else if (wy >= -2.0f)
                    minRiverX = 1; // straight crossing band x = [1..5)
                else if (wy >= -7.0f)
                    minRiverX = 0;
                else
                    minRiverX = 1;

                for (int offset = 0; offset < 4; offset++)
                {
                    int rx = minRiverX + offset;
                    bool isBridgeCell = rx >= def.BridgeCells.xMin && rx < def.BridgeCells.xMax &&
                                        Mathf.FloorToInt(wy) >= def.BridgeCells.yMin &&
                                        Mathf.FloorToInt(wy) < def.BridgeCells.yMax;

                    WaterCellType wtype;
                    if (isBridgeCell)
                        wtype = WaterCellType.BridgePassableWater;
                    else if (offset == 1 || offset == 2)
                        wtype = WaterCellType.DeepWater;
                    else
                        wtype = WaterCellType.ShallowWater;

                    def.SetWaterWorld(rx + 0.5f, wy, wtype);
                }
            }
        }

        private static void PopulateDepthObjects(EnvironmentMapDefinition def)
        {
            // Featured Explorable Woodland Trees (wide open walkways both south AND north behind canopies!)
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreeRound, new Vector2(-13.2f, -2.2f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreePine, new Vector2(-6.5f, -2.5f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreeRound, new Vector2(-4.4f, 4.3f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreePine, new Vector2(-12.8f, -7.2f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreeRound, new Vector2(-2.2f, -7.3f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreePine, new Vector2(6.9f, 2.9f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreeRound, new Vector2(8.0f, 6.4f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreeRound, new Vector2(11.4f, -4.1f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreePine, new Vector2(16.6f, 3.8f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreeRound, new Vector2(17.5f, -4.6f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.TreePine, new Vector2(-10.5f, 8.2f)));

            // Scenic Dense Woods Border (frames playable bounds organically)
            Vector2[] borderTrees =
            {
                new Vector2(-18.6f, 8.8f), new Vector2(-18.8f, 4.5f), new Vector2(-18.4f, 0.2f), new Vector2(-18.7f, -4.8f), new Vector2(-18.5f, -8.8f),
                new Vector2(-15.5f, 10.6f), new Vector2(-11.2f, 10.8f), new Vector2(-6.8f, 10.4f), new Vector2(-2.5f, 10.7f),
                new Vector2(8.4f, 10.5f), new Vector2(12.8f, 10.7f), new Vector2(17.2f, 10.4f), new Vector2(21.4f, 10.2f),
                new Vector2(22.6f, 6.2f), new Vector2(22.8f, 2.2f), new Vector2(22.5f, -3.2f), new Vector2(22.7f, -7.8f),
                new Vector2(-16.0f, -10.8f), new Vector2(-10.8f, -10.6f), new Vector2(-5.4f, -10.9f),
                new Vector2(7.6f, -10.4f), new Vector2(13.2f, -10.7f), new Vector2(18.8f, -10.5f)
            };
            for (int i = 0; i < borderTrees.Length; i++)
            {
                DepthPropType treeType = (i % 2 == 0) ? DepthPropType.TreeRound : DepthPropType.TreePine;
                def.DepthProps.Add(new DepthPropPlacement(treeType, borderTrees[i], hasCollider: false));
            }

            // Village Cozy Props (Campfire Nook, Bench, Lanterns, Fences)
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.Campfire, new Vector2(-11.3f, -4.9f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.Bench, new Vector2(-11.3f, -3.4f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.LanternPost, new Vector2(-3.8f, 2.1f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.LanternPost, new Vector2(0.2f, 1.5f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.LanternPost, new Vector2(5.4f, 1.4f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.LanternPost, new Vector2(14.8f, 0.2f)));

            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.WoodFenceHorizontal, new Vector2(-5.2f, 1.5f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.WoodFenceHorizontal, new Vector2(16.0f, 1.6f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.WoodFenceHorizontal, new Vector2(16.0f, -2.5f)));

            // Rocks, Mossy Boulders, Fallen Logs & Bushes for rich mid-layer depth
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.RockLarge, new Vector2(-16.1f, -3.5f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.RockMossy, new Vector2(-5.2f, -7.2f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.RockLarge, new Vector2(7.0f, -6.5f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.RockMossy, new Vector2(15.2f, 5.8f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.FallenLog, new Vector2(-6.2f, -5.8f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.FallenLog, new Vector2(11.6f, 6.8f)));

            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushBerry, new Vector2(-15.5f, 3.0f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushDense, new Vector2(-7.8f, 1.8f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushBerry, new Vector2(-1.4f, -3.5f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushDense, new Vector2(6.5f, -4.2f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushBerry, new Vector2(10.6f, 1.8f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushDense, new Vector2(19.6f, 2.2f)));
            def.DepthProps.Add(new DepthPropPlacement(DepthPropType.BushBerry, new Vector2(19.6f, -2.6f)));
        }

        private static void PopulateDecorationsAndCollectibles(EnvironmentMapDefinition def)
        {
            // Pond Lilypads & Reeds
            Vector2[] lilypads =
            {
                new Vector2(-12.5f, 3.6f), new Vector2(-10.4f, 4.7f), new Vector2(-11.7f, 2.9f),
                new Vector2(-9.6f, 3.4f), new Vector2(2.4f, 6.2f), new Vector2(2.2f, -5.8f)
            };
            foreach (Vector2 lp in lilypads)
                def.Decorations.Add(new DecorativePlacement(DecorativeSceneryType.WaterLilypad, lp));

            Vector2[] reeds =
            {
                new Vector2(-13.8f, 3.4f), new Vector2(-8.6f, 4.9f), new Vector2(-9.2f, 2.1f),
                new Vector2(1.4f, 3.1f), new Vector2(4.6f, 4.6f), new Vector2(0.8f, -3.5f),
                new Vector2(3.6f, -6.4f), new Vector2(4.7f, -2.2f)
            };
            foreach (Vector2 rd in reeds)
                def.Decorations.Add(new DecorativePlacement(DecorativeSceneryType.WaterReeds, rd));

            // Non-collectible natural tufts, clovers, and pebbles (organic scatter, no grid repetition)
            Vector2[] tufts =
            {
                new Vector2(-13.2f, -1.6f), new Vector2(-11.8f, 1.2f), new Vector2(-7.8f, -1.3f),
                new Vector2(-5.4f, 2.6f), new Vector2(-3.2f, -1.9f), new Vector2(-0.8f, -2.4f),
                new Vector2(-13.6f, -6.2f), new Vector2(-8.4f, -7.8f), new Vector2(-1.6f, 6.8f),
                new Vector2(-13.4f, 8.2f), new Vector2(6.4f, 1.2f), new Vector2(7.6f, -3.2f),
                new Vector2(10.8f, -1.4f), new Vector2(12.2f, 1.1f), new Vector2(15.6f, 1.8f),
                new Vector2(16.8f, -2.8f), new Vector2(13.8f, -6.2f), new Vector2(9.2f, -7.4f),
                new Vector2(14.5f, 4.8f), new Vector2(7.2f, 4.8f)
            };
            for (int i = 0; i < tufts.Length; i++)
            {
                DecorativeSceneryType tt = (i % 2 == 0) ? DecorativeSceneryType.GrassTuftA : DecorativeSceneryType.GrassTuftB;
                def.Decorations.Add(new DecorativePlacement(tt, tufts[i]));
            }

            Vector2[] clovers =
            {
                new Vector2(-10.2f, 1.3f), new Vector2(-6.1f, -0.9f), new Vector2(-3.5f, -4.2f),
                new Vector2(-9.5f, -2.4f), new Vector2(-14.6f, 6.4f), new Vector2(6.8f, -2.1f),
                new Vector2(10.1f, -4.8f), new Vector2(12.4f, -3.4f), new Vector2(17.1f, 1.6f),
                new Vector2(9.6f, 4.2f)
            };
            foreach (Vector2 cl in clovers)
                def.Decorations.Add(new DecorativePlacement(DecorativeSceneryType.CloverPatch, cl));

            Vector2[] pebbles =
            {
                new Vector2(-7.6f, 0.2f), new Vector2(-1.4f, 0.3f), new Vector2(-0.4f, -0.7f),
                new Vector2(5.6f, -0.4f), new Vector2(11.8f, -0.8f), new Vector2(16.2f, 0.4f),
                new Vector2(-12.2f, -4.6f), new Vector2(-7.9f, -5.3f), new Vector2(-8.2f, 7.4f)
            };
            foreach (Vector2 pb in pebbles)
                def.Decorations.Add(new DecorativePlacement(DecorativeSceneryType.Pebbles, pb));

            // Layer 4: Pickable Collectible Materials (distinct bright items with golden sparkle glint)
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_flower_01", CollectibleType.Wildflower, new Vector2(-12.2f, 1.3f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_flower_02", CollectibleType.Wildflower, new Vector2(-4.4f, -6.2f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_flower_03", CollectibleType.Wildflower, new Vector2(9.9f, -2.9f)));

            def.Collectibles.Add(new CollectiblePlacement("ch01_col_mushroom_01", CollectibleType.Mushroom, new Vector2(-14.2f, -4.4f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_mushroom_02", CollectibleType.Mushroom, new Vector2(6.6f, 6.2f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_mushroom_03", CollectibleType.Mushroom, new Vector2(16.2f, -5.8f)));

            def.Collectibles.Add(new CollectiblePlacement("ch01_col_stone_01", CollectibleType.RiverStone, new Vector2(-8.0f, 3.6f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_stone_02", CollectibleType.RiverStone, new Vector2(-0.35f, -1.6f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_stone_03", CollectibleType.RiverStone, new Vector2(5.3f, -2.2f)));

            def.Collectibles.Add(new CollectiblePlacement("ch01_col_herb_01", CollectibleType.ForestHerb, new Vector2(-7.8f, 7.6f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_herb_02", CollectibleType.ForestHerb, new Vector2(-4.5f, -3.2f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_herb_03", CollectibleType.ForestHerb, new Vector2(13.6f, 6.0f)));

            def.Collectibles.Add(new CollectiblePlacement("ch01_col_timber_01", CollectibleType.TimberBranch, new Vector2(-5.6f, 3.0f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_timber_02", CollectibleType.TimberBranch, new Vector2(8.0f, -5.4f)));
            def.Collectibles.Add(new CollectiblePlacement("ch01_col_timber_03", CollectibleType.TimberBranch, new Vector2(15.2f, 2.2f)));
        }

        private static int DeterministicHash(int x, int y)
        {
            unchecked
            {
                int h = (x * 73856093) ^ (y * 19349663) ^ 486187739;
                h = ((h >> 16) ^ h) * 0x45d9f3b;
                h = ((h >> 16) ^ h) * 0x45d9f3b;
                h = (h >> 16) ^ h;
                return h & int.MaxValue;
            }
        }
    }
}
