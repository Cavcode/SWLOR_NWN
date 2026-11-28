namespace SWLOR.Game.Server.Service.MountService;

public static class MountRules
{
    public const int LicensePrice = 50000;
    public const int MaximumTier = 5;
    public const float MountingSeconds = 3f;
    public const float OrdinaryRunningMultiplier = 1f + Stat.DefaultPlayerMovementSpeedIncrease;
    public const float MaximumMountedMultiplier = 1.625f;

    public static bool IsValidTier(int tier) => tier >= 1 && tier <= MaximumTier;

    public static float SpeedMultiplier(int tier)
    {
        if (!IsValidTier(tier)) throw new ArgumentOutOfRangeException(nameof(tier));
        return OrdinaryRunningMultiplier * (1.05f + tier * .05f);
    }

    public static bool CanUpgrade(int currentTier, int targetTier) =>
        IsValidTier(currentTier) && IsValidTier(targetTier) && targetTier == currentTier + 1;

    public static float ResolveSpeed(int tier, float cap, float penalty, bool walking, bool immobilized)
    {
        if (immobilized) return 0f;
        if (!float.IsFinite(cap) || cap < 0 || !float.IsFinite(penalty))
            throw new ArgumentOutOfRangeException(nameof(cap));
        var baseSpeed = walking ? 1f : SpeedMultiplier(tier);
        return Math.Max(0f, Math.Min(baseSpeed, Math.Min(MaximumMountedMultiplier, cap)) + Math.Min(0, penalty));
    }
}
