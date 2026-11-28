using System.Collections.Generic;
using System.Threading.Tasks;
using SWLOR.Game.Server.EngineTests.Framework;
using SWLOR.Game.Server.Entity;
using SWLOR.Game.Server.Feature.ItemDefinition;
using SWLOR.Game.Server.Service.MountService;
using SWLOR.NWN.API.NWScript.Enum;

namespace SWLOR.Game.Server.EngineTests.Definitions;

public static class MountEngineTests
{
    [EngineTest("A speeder kit upgrades its owner and is consumed", Category = "MountTravel", TimeoutSeconds = 45f)]
    public static async Task UpgradeKit(EngineTestContext context)
    {
        using var player = await PlayerAbilityFixture.CreateAsync(context);
        var rider = player.Creature;
        var record = DB.Get<Player>(player.Id);
        record.SpeederTier = 1;
        DB.Set(record);
        var kit = OBJECT_INVALID;
        try
        {
            await context.ExecuteInCreatureContextAsync(rider, () => kit = CreateItemOnObject("speeder_upg2", rider));
            context.Assert(GetIsObjectValid(kit), "kit blueprint loads");
            context.Track(kit);
            await context.ExecuteInCreatureContextAsync(rider, () =>
            {
                var detail = new SpeederUpgradeItemDefinition().BuildItems()["speeder_upg2"];
                var location = GetLocation(rider);
                context.AssertEqual(string.Empty, detail.ValidateAction(rider, kit, rider, location, 0), "valid upgrade");
                detail.ApplyAction(rider, kit, rider, location, 0);
                context.AssertEqual(2, DB.Get<Player>(player.Id).SpeederTier, "upgraded license");
                context.Assert(detail.ValidateAction(rider, kit, rider, location, 0).Length > 0, "duplicate upgrade rejected");
            });
            await context.WaitFrameAsync();
            context.Assert(!GetIsObjectValid(kit), "used kit is destroyed");
        }
        finally { if (GetIsObjectValid(kit)) DestroyObject(kit); }
    }

    [EngineTest("Speeder licenses charge once and crafted upgrades require each preceding tier", Category = "MountTravel", TimeoutSeconds = 45f)]
    public static async Task LicenseAndUpgrades(EngineTestContext context)
    {
        using var player = await PlayerAbilityFixture.CreateAsync(context);
        var enabled = Mount.Enabled;
        try
        {
            Mount.SetEnabled(true);
            await context.ExecuteInCreatureContextAsync(player.Creature, () => GiveGoldToCreature(player.Creature, MountRules.LicensePrice));
            await context.WaitFrameAsync();
            await context.ExecuteInCreatureContextAsync(player.Creature, () =>
            {
                var before = GetGold(player.Creature);
                Mount.Purchase(player.Creature);
                context.AssertEqual(1, DB.Get<Player>(player.Id).SpeederTier, "purchased tier");
                context.AssertEqual(before - MountRules.LicensePrice, GetGold(player.Creature), "license charge");
                Mount.Purchase(player.Creature);
                context.AssertEqual(before - MountRules.LicensePrice, GetGold(player.Creature), "duplicate purchase does not charge");
            });
            context.Assert(!Mount.Upgrade(player.Creature, 3), "cannot skip tier two");
            for (var tier = 2; tier <= 5; tier++)
            {
                context.Assert(Mount.Upgrade(player.Creature, tier), $"upgrade to tier {tier}");
                context.AssertEqual(tier, DB.Get<Player>(player.Id).SpeederTier, "persisted upgrade");
                context.Assert(!Mount.Upgrade(player.Creature, tier), "cannot apply a duplicate upgrade");
            }
        }
        finally { Mount.Dismount(player.Creature); Mount.SetEnabled(enabled); }
    }

    [EngineTest("Mounted movement respects local caps and hostile damage restores unmounted movement", Category = "MountTravel", TimeoutSeconds = 60f)]
    public static async Task MovementAndDamage(EngineTestContext context)
    {
        using var player = await PlayerAbilityFixture.CreateAsync(context);
        var rider = player.Creature;
        var area = GetArea(rider);
        var enabled = Mount.Enabled;
        var policy = GetLocalInt(area, MountRegions.RidingPolicyVariable);
        var cap = GetLocalFloat(area, MountRegions.SpeedCapVariable);
        var region = new MountRegion();
        try
        {
            Mount.SetEnabled(true);
            SetLocalInt(area, MountRegions.RidingPolicyVariable, 1);
            DeleteLocalFloat(area, MountRegions.SpeedCapVariable);
            var record = DB.Get<Player>(player.Id);
            record.SpeederTier = 5;
            DB.Set(record);
            var position = GetPosition(rider);
            region.AreaResref = GetResRef(area);
            region.ExpiresAt = DateTime.UtcNow.AddMinutes(1);
            region.Vertices = new List<MountPoint>
            {
                new(position.X - 5, position.Y - 5), new(position.X + 5, position.Y - 5),
                new(position.X + 5, position.Y + 5), new(position.X - 5, position.Y + 5)
            };
            Mount.Toggle(rider);
            await context.DelaySecondsAsync(3.5f);
            context.Assert(Mount.IsMounted(rider), "mount action completes");
            context.Assert(Math.Abs(Stat.GetMovementSpeedMultiplier(rider) - 1.625f) < .001f, "tier five mounted cap");
            MountRegions.Save(region);
            context.Assert(Math.Abs(Stat.GetMovementSpeedMultiplier(rider) - 1.25f) < .001f, "region cap applies");
            MountRegions.Delete(region.Id);
            context.Assert(Math.Abs(Stat.GetMovementSpeedMultiplier(rider) - 1.625f) < .001f, "leaving region restores riding speed");
            await context.ExecuteInCreatureContextAsync(rider, () =>
                ApplyEffectToObject(DurationType.Instant, EffectDamage(1), rider));
            await context.DelaySecondsAsync(.3f);
            context.Assert(!Mount.IsMounted(rider), "damage dismounts");
            context.Assert(Stat.GetMovementSpeedMultiplier(rider) <= Stat.MaximumMovementSpeedMultiplier, "on-foot cap restored");
        }
        finally
        {
            Mount.Dismount(rider);
            MountRegions.Delete(region.Id);
            SetLocalInt(area, MountRegions.RidingPolicyVariable, policy);
            SetLocalFloat(area, MountRegions.SpeedCapVariable, cap);
            Mount.SetEnabled(enabled);
        }
    }
}
