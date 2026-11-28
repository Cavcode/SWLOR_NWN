using FluentAssertions;
using NUnit.Framework;
using SWLOR.Game.Server.Service.MountService;

namespace SWLOR.Game.Server.Tests.Service;

public class MountRulesTests
{
    [TestCase(1, 1.375f)]
    [TestCase(2, 1.4375f)]
    [TestCase(3, 1.5f)]
    [TestCase(4, 1.5625f)]
    [TestCase(5, 1.625f)]
    public void TierSpeedsAreRelativeToCurrentRunning(int tier, float expected) =>
        MountRules.SpeedMultiplier(tier).Should().BeApproximately(expected, .00001f);

    [Test]
    public void CapsAndSlowsDoNotBecomeSpeedBonuses()
    {
        MountRules.ResolveSpeed(5, 1.25f, .5f, false, false).Should().Be(1.25f);
        MountRules.ResolveSpeed(5, 1.625f, -.25f, false, false).Should().Be(1.375f);
        MountRules.ResolveSpeed(5, 1.25f, -.25f, false, false).Should().Be(1f);
        MountRules.ResolveSpeed(5, 1.625f, -2f, false, false).Should().Be(0);
        MountRules.ResolveSpeed(5, 1.625f, 0, true, false).Should().Be(1);
        MountRules.ResolveSpeed(5, 1.625f, 0, false, true).Should().Be(0);
    }

    [Test]
    public void UpgradesRequireEachPrecedingLicensedTier()
    {
        MountRules.CanUpgrade(0, 2).Should().BeFalse();
        MountRules.CanUpgrade(1, 3).Should().BeFalse();
        MountRules.CanUpgrade(2, 2).Should().BeFalse();
        MountRules.CanUpgrade(5, 6).Should().BeFalse();
        for (var tier = 1; tier < 5; tier++) MountRules.CanUpgrade(tier, tier + 1).Should().BeTrue();
    }
}
