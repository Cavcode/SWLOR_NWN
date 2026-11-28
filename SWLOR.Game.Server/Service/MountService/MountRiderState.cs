using System.Collections.Generic;
using System.Numerics;

namespace SWLOR.Game.Server.Service.MountService;

public sealed class MountRiderState
{
    public int Tier { get; init; }
    public bool Mounted { get; set; }
    public uint Area { get; init; }
    public Vector3 Origin { get; init; }
    public DateTime ReadyAt { get; init; }
    public Dictionary<string, string> PriorMappings { get; } = new();
    public Dictionary<string, string> OwnedMappings { get; } = new();
    public Dictionary<string, DateTime> Warnings { get; } = new();
}
