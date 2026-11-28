using FluentAssertions;
using NUnit.Framework;
using SWLOR.Game.Server.Service.MountService;

namespace SWLOR.Game.Server.Tests.Service;

public class MountRegionGeometryTests
{
    private static readonly MountPoint[] Square = [new(0, 0), new(10, 0), new(10, 10), new(0, 10)];

    [Test]
    public void PolygonIncludesEdgesAndWorksInEitherWinding()
    {
        MountRegionGeometry.IsValid(Square).Should().BeTrue();
        MountRegionGeometry.Contains(Square, new(5, 5)).Should().BeTrue();
        MountRegionGeometry.Contains(Square, new(0, 5)).Should().BeTrue();
        MountRegionGeometry.Contains(Square.Reverse().ToArray(), new(5, 5)).Should().BeTrue();
        MountRegionGeometry.Contains(Square, new(11, 5)).Should().BeFalse();
    }

    [Test]
    public void InvalidStaffPolygonsAreRejected()
    {
        MountRegionGeometry.IsValid([new(0, 0), new(10, 10), new(0, 10), new(10, 0)]).Should().BeFalse();
        MountRegionGeometry.IsValid([new(0, 0), new(5, 0), new(10, 0)]).Should().BeFalse();
        MountRegionGeometry.IsValid([new(0, 0), new(0, 0), new(0, 10)]).Should().BeFalse();
        MountRegionGeometry.IsValid([new(0, 0), new(float.NaN, 5), new(0, 10)]).Should().BeFalse();
    }

    [Test]
    public void ConcavePolygonDoesNotSlowRidersInItsCutout()
    {
        MountPoint[] points = [new(0, 0), new(10, 0), new(10, 10), new(5, 5), new(0, 10)];
        MountRegionGeometry.IsValid(points).Should().BeTrue();
        MountRegionGeometry.Contains(points, new(5, 8)).Should().BeFalse();
        MountRegionGeometry.Contains(points, new(5, 2)).Should().BeTrue();
    }

    [Test]
    public void EncounterWarningsMeasureDistanceToAnEdgeRatherThanJustVertices()
    {
        MountPoint[] points = [new(0, 0), new(100, 0), new(100, 100), new(0, 100)];
        MountRegionGeometry.DistanceToBoundarySquared(points, new(50, -10)).Should().BeApproximately(100, .001);
        MountRegionGeometry.DistanceToBoundarySquared(points, new(-3, -4)).Should().BeApproximately(25, .001);
    }
}
