using System;
using System.Collections.Generic;
using UnityEngine;

namespace Rowbanic.Environment
{
    /// <summary>
    /// Traces watertight, corner-chamfered 2D polygon collision boundaries around grid water regions
    /// so colliders hug the curved shoreline without giant rectangular hitboxes.
    /// </summary>
    public static class WaterContourBuilder
    {
        private readonly struct GridPoint : IEquatable<GridPoint>
        {
            public readonly int X;
            public readonly int Y;

            public GridPoint(int x, int y)
            {
                X = x;
                Y = y;
            }

            public bool Equals(GridPoint other) => X == other.X && Y == other.Y;
            public override bool Equals(object obj) => obj is GridPoint other && Equals(other);
            public override int GetHashCode() => (X * 73856093) ^ Y;
        }

        private sealed class DirectedEdge
        {
            public GridPoint Start;
            public GridPoint End;
            public bool Used;
        }

        public static List<Vector2[]> BuildPolygonLoops(
            bool[,] solidMask,
            int width,
            int height,
            Vector2 origin,
            float cornerChamfer = 0.24f,
            float shorelineInset = 0.06f)
        {
            var loops = new List<Vector2[]>();
            if (solidMask == null || width <= 0 || height <= 0)
                return loops;

            var outgoing = new Dictionary<GridPoint, List<DirectedEdge>>();

            void AddEdge(int sx, int sy, int ex, int ey)
            {
                var start = new GridPoint(sx, sy);
                var edge = new DirectedEdge { Start = start, End = new GridPoint(ex, ey) };
                if (!outgoing.TryGetValue(start, out List<DirectedEdge> list))
                {
                    list = new List<DirectedEdge>(2);
                    outgoing[start] = list;
                }
                list.Add(edge);
            }

            bool IsSolid(int x, int y) =>
                x >= 0 && x < width && y >= 0 && y < height && solidMask[x, y];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (!solidMask[x, y])
                        continue;

                    // Emit clockwise edges bordering non-solid cells.
                    if (!IsSolid(x, y + 1)) AddEdge(x, y + 1, x + 1, y + 1); // Top edge -> East
                    if (!IsSolid(x + 1, y)) AddEdge(x + 1, y + 1, x + 1, y); // Right edge -> South
                    if (!IsSolid(x, y - 1)) AddEdge(x + 1, y, x, y);         // Bottom edge -> West
                    if (!IsSolid(x - 1, y)) AddEdge(x, y, x, y + 1);         // Left edge -> North
                }
            }

            foreach (KeyValuePair<GridPoint, List<DirectedEdge>> kv in outgoing)
            {
                for (int eIdx = 0; eIdx < kv.Value.Count; eIdx++)
                {
                    DirectedEdge first = kv.Value[eIdx];
                    if (first.Used)
                        continue;

                    var rawPoints = new List<GridPoint>();
                    DirectedEdge current = first;
                    int safety = (width + 2) * (height + 2) * 4;

                    while (current != null && !current.Used && safety-- > 0)
                    {
                        current.Used = true;
                        rawPoints.Add(current.Start);

                        if (current.End.Equals(first.Start))
                            break;

                        if (!outgoing.TryGetValue(current.End, out List<DirectedEdge> candidates))
                        {
                            current = null;
                            break;
                        }

                        DirectedEdge next = ChooseBestNextEdge(current, candidates);
                        current = next;
                    }

                    if (rawPoints.Count < 4)
                        continue;

                    List<Vector2> simplified = SimplifyCollinear(rawPoints, origin);
                    if (simplified.Count < 3)
                        continue;

                    Vector2[] contoured = ApplyInsetAndChamfer(simplified, cornerChamfer, shorelineInset);
                    if (contoured.Length >= 3)
                        loops.Add(contoured);
                }
            }

            return loops;
        }

        private static DirectedEdge ChooseBestNextEdge(DirectedEdge current, List<DirectedEdge> candidates)
        {
            int dx = current.End.X - current.Start.X;
            int dy = current.End.Y - current.Start.Y;

            // Clockwise outer loop prefers rightmost turn first when two water corners touch diagonally.
            int rightDx = dy;
            int rightDy = -dx;
            int straightDx = dx;
            int straightDy = dy;

            DirectedEdge fallback = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                DirectedEdge c = candidates[i];
                if (c.Used)
                    continue;

                if (fallback == null)
                    fallback = c;

                int cdx = c.End.X - c.Start.X;
                int cdy = c.End.Y - c.Start.Y;
                if (cdx == rightDx && cdy == rightDy)
                    return c;
            }

            for (int i = 0; i < candidates.Count; i++)
            {
                DirectedEdge c = candidates[i];
                if (c.Used)
                    continue;

                int cdx = c.End.X - c.Start.X;
                int cdy = c.End.Y - c.Start.Y;
                if (cdx == straightDx && cdy == straightDy)
                    return c;
            }

            return fallback;
        }

        private static List<Vector2> SimplifyCollinear(List<GridPoint> pts, Vector2 origin)
        {
            var result = new List<Vector2>(pts.Count);
            int count = pts.Count;
            for (int i = 0; i < count; i++)
            {
                GridPoint prev = pts[(i - 1 + count) % count];
                GridPoint curr = pts[i];
                GridPoint next = pts[(i + 1) % count];

                int dx1 = curr.X - prev.X;
                int dy1 = curr.Y - prev.Y;
                int dx2 = next.X - curr.X;
                int dy2 = next.Y - curr.Y;

                // Keep only vertices where edge direction turns.
                if (dx1 * dy2 - dy1 * dx2 != 0)
                    result.Add(new Vector2(origin.x + curr.X, origin.y + curr.Y));
            }

            return result;
        }

        private static Vector2[] ApplyInsetAndChamfer(List<Vector2> corners, float chamfer, float inset)
        {
            int count = corners.Count;
            var insetVerts = new List<Vector2>(count);

            for (int i = 0; i < count; i++)
            {
                Vector2 prev = corners[(i - 1 + count) % count];
                Vector2 curr = corners[i];
                Vector2 next = corners[(i + 1) % count];

                Vector2 e1 = (curr - prev).normalized;
                Vector2 e2 = (next - curr).normalized;

                // Clockwise outer loop: interior lies to the right of directed edge (e.y, -e.x).
                Vector2 n1 = new Vector2(e1.y, -e1.x);
                Vector2 n2 = new Vector2(e2.y, -e2.x);
                Vector2 avgNormal = n1 + n2;
                float cross = e1.x * e2.y - e1.y * e2.x;
                bool isConvexCorner = cross < -0.5f;

                if (inset > 0f && avgNormal.sqrMagnitude > 0.001f)
                    curr += avgNormal * inset;

                if (isConvexCorner && chamfer > 0.01f)
                {
                    float lenPrev = (corners[i] - prev).magnitude;
                    float lenNext = (next - corners[i]).magnitude;
                    float maxCut = Mathf.Min(chamfer, Mathf.Min(lenPrev, lenNext) * 0.35f);
                    if (maxCut > 0.05f)
                    {
                        insetVerts.Add(curr - e1 * maxCut);
                        insetVerts.Add(curr + e2 * maxCut);
                        continue;
                    }
                }

                insetVerts.Add(curr);
            }

            return insetVerts.ToArray();
        }
    }
}
