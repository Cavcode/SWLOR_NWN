using System.Collections.Generic;
using System.Linq;
using SWLOR.Game.Server.Core;
using SWLOR.Game.Server.Entity;
using SWLOR.Game.Server.Service.DBService;
using SWLOR.Game.Server.Service.MountService;

namespace SWLOR.Game.Server.Service;

public static class MountRegions
{
    public const string RidingPolicyVariable = "MOUNT_ALLOWED";
    public const string SpeedCapVariable = "MOUNT_SPEED_CAP";
    private static readonly Dictionary<string, List<MountRegion>> Regions = new(StringComparer.OrdinalIgnoreCase);

    [NWNEventHandler(ScriptName.OnModuleLoad)]
    public static void Load()
    {
        Regions.Clear();
        for (var offset = 0; ; offset += 500)
        {
            var page = DB.Search(new DBQuery<MountRegion>().OrderBy(nameof(MountRegion.Id)).AddPaging(500, offset)).ToList();
            foreach (var region in page)
                if (region.ExpiresAt == null && Valid(region)) AddToCache(region);
            if (page.Count < 500) break;
        }
    }

    public static bool RidingAllowed(uint area)
    {
        if (!GetIsObjectValid(area)) return false;
        var policy = GetLocalInt(area, RidingPolicyVariable);
        if (policy < 0) return false;
        if (policy > 0) return true;
        return !GetIsAreaInterior(area) && !GetLocalBool(area, "SPACE") &&
            !GetName(area).StartsWith("Space -", StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<MountRegion> GetRegions(uint area)
    {
        if (!Regions.TryGetValue(GetResRef(area), out var regions)) return Array.Empty<MountRegion>();
        regions.RemoveAll(region => region.ExpiresAt != null && region.ExpiresAt <= DateTime.UtcNow);
        return regions;
    }

    public static float SpeedCap(uint rider)
    {
        var area = GetArea(rider);
        if (!RidingAllowed(area)) return 0;
        var cap = GetLocalFloat(area, SpeedCapVariable);
        if (!float.IsFinite(cap) || cap <= 0) cap = MountRules.MaximumMountedMultiplier;
        var position = GetPosition(rider);
        foreach (var region in GetRegions(area))
        {
            if (!Applies(region, position.X, position.Y, position.Z)) continue;
            if (region.RidingProhibited) return 0;
            cap = Math.Min(cap, region.SpeedCap);
        }
        return Math.Min(cap, MountRules.MaximumMountedMultiplier);
    }

    public static bool Applies(MountRegion region, float x, float y, float z) =>
        (region.ExpiresAt == null || region.ExpiresAt > DateTime.UtcNow) &&
        z >= region.MinimumZ && z <= region.MaximumZ &&
        MountRegionGeometry.Contains(region.Vertices, new MountPoint(x, y));

    public static bool Valid(MountRegion region) =>
        region != null && !string.IsNullOrWhiteSpace(region.AreaResref) &&
        MountRegionGeometry.IsValid(region.Vertices) && float.IsFinite(region.SpeedCap) &&
        region.SpeedCap > 0 && region.SpeedCap <= MountRules.MaximumMountedMultiplier &&
        float.IsFinite(region.MinimumZ) && float.IsFinite(region.MaximumZ) && region.MinimumZ <= region.MaximumZ;

    public static void Save(MountRegion region)
    {
        if (!Valid(region)) throw new ArgumentException("The region geometry or speed cap is invalid.", nameof(region));
        if (region.ExpiresAt == null) DB.Set(region);
        else if (DB.Exists<MountRegion>(region.Id)) DB.Delete<MountRegion>(region.Id);
        RemoveFromCache(region.Id);
        AddToCache(region);
        Mount.RefreshRiders();
    }

    public static bool Delete(string id)
    {
        var removed = RemoveFromCache(id);
        if (DB.Exists<MountRegion>(id)) DB.Delete<MountRegion>(id);
        Mount.RefreshRiders();
        return removed;
    }

    private static void AddToCache(MountRegion region)
    {
        if (!Regions.TryGetValue(region.AreaResref, out var list))
            Regions[region.AreaResref] = list = new List<MountRegion>();
        list.Add(region);
    }

    private static bool RemoveFromCache(string id)
    {
        var removed = false;
        foreach (var list in Regions.Values) removed |= list.RemoveAll(region => region.Id == id) > 0;
        return removed;
    }
}
