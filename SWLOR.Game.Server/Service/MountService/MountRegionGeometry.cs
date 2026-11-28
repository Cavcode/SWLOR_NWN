using System.Collections.Generic;

namespace SWLOR.Game.Server.Service.MountService;

public static class MountRegionGeometry
{
    private const double Tolerance = .0001;
    public const int MaximumVertices = 64;

    public static bool IsValid(IReadOnlyList<MountPoint> points)
    {
        if (points == null || points.Count < 3 || points.Count > MaximumVertices) return false;
        double area = 0;
        for (var i = 0; i < points.Count; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Count];
            if (!float.IsFinite(a.X) || !float.IsFinite(a.Y) || DistanceSquared(a, b) < Tolerance)
                return false;
            area += (double)a.X * b.Y - (double)b.X * a.Y;
            for (var j = i + 1; j < points.Count; j++)
            {
                if (j == i + 1 || (i == 0 && j == points.Count - 1)) continue;
                if (Intersects(a, b, points[j], points[(j + 1) % points.Count])) return false;
            }
        }
        return Math.Abs(area) > Tolerance;
    }

    public static bool Contains(IReadOnlyList<MountPoint> points, MountPoint point)
    {
        if (points == null || points.Count < 3 || !float.IsFinite(point.X) || !float.IsFinite(point.Y)) return false;
        var inside = false;
        for (var i = 0; i < points.Count; i++)
        {
            var a = points[i];
            var b = points[(i + 1) % points.Count];
            if (OnSegment(a, b, point)) return true;
            if ((a.Y > point.Y) != (b.Y > point.Y) &&
                point.X < ((double)b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }
        return inside;
    }

    public static double DistanceSquared(MountPoint a, MountPoint b) =>
        ((double)a.X - b.X) * (a.X - b.X) + ((double)a.Y - b.Y) * (a.Y - b.Y);

    public static double DistanceToBoundarySquared(IReadOnlyList<MountPoint> points, MountPoint point)
    {
        var nearest = double.PositiveInfinity;
        for (var i = 0; i < points.Count; i++)
        {
            var a = points[i]; var b = points[(i + 1) % points.Count];
            var length = DistanceSquared(a, b);
            var t = length <= Tolerance ? 0 : Math.Clamp(
                ((point.X - a.X) * ((double)b.X - a.X) + (point.Y - a.Y) * ((double)b.Y - a.Y)) / length, 0, 1);
            var x = a.X + t * (b.X - a.X); var y = a.Y + t * (b.Y - a.Y);
            nearest = Math.Min(nearest, (point.X - x) * (point.X - x) + (point.Y - y) * (point.Y - y));
        }
        return nearest;
    }

    private static double Cross(MountPoint a, MountPoint b, MountPoint c) =>
        ((double)b.X - a.X) * (c.Y - a.Y) - ((double)b.Y - a.Y) * (c.X - a.X);

    private static bool OnSegment(MountPoint a, MountPoint b, MountPoint point) =>
        Math.Abs(Cross(a, b, point)) <= Tolerance &&
        point.X >= Math.Min(a.X, b.X) - Tolerance && point.X <= Math.Max(a.X, b.X) + Tolerance &&
        point.Y >= Math.Min(a.Y, b.Y) - Tolerance && point.Y <= Math.Max(a.Y, b.Y) + Tolerance;

    private static bool Intersects(MountPoint a, MountPoint b, MountPoint c, MountPoint d)
    {
        var abC = Cross(a, b, c);
        var abD = Cross(a, b, d);
        var cdA = Cross(c, d, a);
        var cdB = Cross(c, d, b);
        return (abC * abD < 0 && cdA * cdB < 0) || OnSegment(a, b, c) ||
            OnSegment(a, b, d) || OnSegment(c, d, a) || OnSegment(c, d, b);
    }
}
