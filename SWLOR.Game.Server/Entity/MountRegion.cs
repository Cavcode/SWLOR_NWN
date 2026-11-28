using System.Collections.Generic;
using SWLOR.Game.Server.Service.MountService;

namespace SWLOR.Game.Server.Entity;

public class MountRegion : EntityBase
{
    [Indexed]
    public string AreaResref { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<MountPoint> Vertices { get; set; } = new();
    public float SpeedCap { get; set; } = MountRules.OrdinaryRunningMultiplier;
    public float MinimumZ { get; set; } = -10000f;
    public float MaximumZ { get; set; } = 10000f;
    public bool RidingProhibited { get; set; }
    public string EncounterText { get; set; } = string.Empty;
    public DateTime? ExpiresAt { get; set; }
}
