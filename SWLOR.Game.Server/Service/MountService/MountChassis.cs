using SWLOR.NWN.API.NWScript.Enum;
using SWLOR.NWN.API.NWScript.Enum.VisualEffect;

namespace SWLOR.Game.Server.Service.MountService;

public static class MountChassis
{
    public const string Scout = "scout";
    public const string RiderAnimation = "sw_speeder";
    public const VisualEffect ScoutVisualEffect = VisualEffect.DurSpeederScout;

    public static float ScoutScale(uint rider)
    {
        var family = Get2DAString("appearance", "RACE", (int)GetAppearanceType(rider))?.ToLowerInvariant();
        var female = GetGender(rider) == Gender.Female;
        var animationScale = family switch
        {
            "e" => female ? .894f : .895f,
            "d" => female ? .65f : .66f,
            _ => 1f
        };
        return .7f * animationScale;
    }
}
