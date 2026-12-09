using System.Collections.Generic;
using UnityEngine;

namespace Rowbanic.Environment
{
    public enum GroundTileType
    {
        GrassA = 0,
        GrassB = 1,
        GrassClover = 2,
        MeadowMoss = 3,
        DirtPath = 4,
        CobblePath = 5,
        GardenSoil = 6
    }

    public enum WaterCellType
    {
        None = 0,
        ShallowWater = 1,
        DeepWater = 2,
        BridgePassableWater = 3
    }

    public enum DepthPropType
    {
        TreeRound = 0,
        TreePine = 1,
        BushDense = 2,
        BushBerry = 3,
        RockLarge = 4,
        RockMossy = 5,
        FallenLog = 6,
        WoodFenceHorizontal = 7,
        WoodPost = 8,
        Campfire = 9,
        Bench = 10,
        UndergroundHatch = 11,
        LanternPost = 12
    }

    public enum DecorativeSceneryType
    {
        GrassTuftA = 0,
        GrassTuftB = 1,
        CloverPatch = 2,
        Pebbles = 3,
        WaterLilypad = 4,
        WaterReeds = 5
    }

    public enum CollectibleType
    {
        Wildflower = 0,
        Mushroom = 1,
        RiverStone = 2,
        ForestHerb = 3,
        TimberBranch = 4
    }

    public struct DepthPropPlacement
    {
        public DepthPropType Type;
        public Vector2 BasePosition;
        public bool HasCollider;

        public DepthPropPlacement(DepthPropType type, Vector2 basePosition, bool hasCollider = true)
        {
            Type = type;
            BasePosition = basePosition;
            HasCollider = hasCollider;
        }
    }

    public struct DecorativePlacement
    {
        public DecorativeSceneryType Type;
        public Vector2 Position;

        public DecorativePlacement(DecorativeSceneryType type, Vector2 position)
        {
            Type = type;
            Position = position;
        }
    }

    public struct CollectiblePlacement
    {
        public string WorldObjectId;
        public CollectibleType Type;
        public Vector2 Position;

        public CollectiblePlacement(string worldObjectId, CollectibleType type, Vector2 position)
        {
            WorldObjectId = worldObjectId;
            Type = type;
            Position = position;
        }
    }

    /// <summary>
    /// Reusable data container describing a structured 4-layer 2D adventure map:
    /// Layer 1 base ground tiles, Layer 2 unwalkable water & shorelines, Layer 3 Y-sorted depth objects,
    /// Layer 4 non-collectible details & pickable collectible materials.
    /// </summary>
    public sealed class EnvironmentMapDefinition
    {
        public string MapId { get; }
        public int Width { get; }
        public int Height { get; }
        public Vector2 Origin { get; }
        public Rect PlayableBounds { get; set; }

        public GroundTileType[,] GroundGrid { get; }
        public WaterCellType[,] WaterGrid { get; }
        public List<DepthPropPlacement> DepthProps { get; } = new List<DepthPropPlacement>();
        public List<DecorativePlacement> Decorations { get; } = new List<DecorativePlacement>();
        public List<CollectiblePlacement> Collectibles { get; } = new List<CollectiblePlacement>();

        public bool HasBridge { get; set; }
        public string BridgeRequiredFlag { get; set; } = string.Empty;
        public BoundsInt BridgeCells { get; set; }

        public EnvironmentMapDefinition(string mapId, int width, int height, Vector2 origin, Rect playableBounds)
        {
            MapId = mapId;
            Width = width;
            Height = height;
            Origin = origin;
            PlayableBounds = playableBounds;
            GroundGrid = new GroundTileType[width, height];
            WaterGrid = new WaterCellType[width, height];
        }

        public bool TryWorldToCell(Vector2 worldPos, out int cx, out int cy)
        {
            cx = Mathf.FloorToInt(worldPos.x - Origin.x);
            cy = Mathf.FloorToInt(worldPos.y - Origin.y);
            return cx >= 0 && cx < Width && cy >= 0 && cy < Height;
        }

        public Vector2 CellCenterToWorld(int cx, int cy)
        {
            return new Vector2(Origin.x + cx + 0.5f, Origin.y + cy + 0.5f);
        }

        public void SetGroundWorld(float wx, float wy, GroundTileType type)
        {
            if (TryWorldToCell(new Vector2(wx, wy), out int cx, out int cy))
                GroundGrid[cx, cy] = type;
        }

        public void FillGroundWorldRect(float minX, float minY, float maxX, float maxY, GroundTileType type)
        {
            int x0 = Mathf.Clamp(Mathf.FloorToInt(minX - Origin.x), 0, Width - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt(minY - Origin.y), 0, Height - 1);
            int x1 = Mathf.Clamp(Mathf.CeilToInt(maxX - Origin.x) - 1, 0, Width - 1);
            int y1 = Mathf.Clamp(Mathf.CeilToInt(maxY - Origin.y) - 1, 0, Height - 1);

            for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                GroundGrid[x, y] = type;
        }

        public void SetWaterWorld(float wx, float wy, WaterCellType type)
        {
            if (TryWorldToCell(new Vector2(wx, wy), out int cx, out int cy))
                WaterGrid[cx, cy] = type;
        }

        public bool IsSolidWaterCell(int cx, int cy)
        {
            if (cx < 0 || cx >= Width || cy < 0 || cy >= Height)
                return false;

            WaterCellType w = WaterGrid[cx, cy];
            return w == WaterCellType.ShallowWater || w == WaterCellType.DeepWater;
        }

        public bool IsAnyWaterCell(int cx, int cy)
        {
            if (cx < 0 || cx >= Width || cy < 0 || cy >= Height)
                return false;

            return WaterGrid[cx, cy] != WaterCellType.None;
        }
    }
}
