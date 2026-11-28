using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SWLOR.Game.Server.Core;
using SWLOR.Game.Server.Entity;
using SWLOR.Game.Server.Enumeration;
using SWLOR.Game.Server.Service;
using SWLOR.Game.Server.Service.ChatCommandService;
using SWLOR.Game.Server.Service.MountService;
using SWLOR.NWN.API.NWScript.Enum;
using SWLOR.NWN.API.NWScript.Enum.VisualEffect;

namespace SWLOR.Game.Server.Feature.ChatCommandDefinition;

public class MountRegionChatCommand : IChatCommandListDefinition
{
    private static readonly Dictionary<uint, MountRegion> Drafts = new();
    private static readonly Dictionary<uint, DateTime> LastPreview = new();

    public Dictionary<string, ChatCommandDetail> BuildChatCommands()
    {
        var builder = new ChatCommandBuilder();
        builder.Create("mountregion").Description("Draw riding regions: begin, cap, block, text, undo, preview, save, edit, list, delete, cancel.")
            .Permissions(AuthorizationLevel.DM, AuthorizationLevel.Admin)
            .Action((user, target, location, args) => Manage(user, args));
        builder.Create("mountpoint").Description("Add a ground-targeted vertex to your riding-region draft.")
            .Permissions(AuthorizationLevel.DM, AuthorizationLevel.Admin).RequiresTarget().AllowsLocationTarget()
            .Action((user, target, location, args) =>
            {
                if (!Drafts.TryGetValue(user, out var draft) || draft.AreaResref != GetResRef(GetArea(user)) ||
                    GetAreaFromLocation(location) != GetArea(user))
                { SendMessageToPC(user, "Begin a region draft in this area first."); return; }
                if (draft.Vertices.Count >= MountRegionGeometry.MaximumVertices)
                { SendMessageToPC(user, "A region supports at most 64 vertices."); return; }
                var position = GetPositionFromLocation(location);
                draft.Vertices.Add(new MountPoint(position.X, position.Y));
                SendMessageToPC(user, $"Vertex {draft.Vertices.Count} added. Use /mountregion preview to inspect the outline.");
            });
        builder.Create("mountarea").Description("Set this area's runtime riding policy: allow, deny, default, or cap <factor>.")
            .Permissions(AuthorizationLevel.DM, AuthorizationLevel.Admin).Action((user, target, location, args) =>
            {
                if (args.Length == 0) { SendMessageToPC(user, "Usage: /mountarea allow|deny|default|cap <factor>"); return; }
                var area = GetArea(user);
                if (args[0] is "allow" or "deny" or "default")
                    SetLocalInt(area, MountRegions.RidingPolicyVariable, args[0] == "allow" ? 1 : args[0] == "deny" ? -1 : 0);
                else if (args[0] == "cap" && args.Length == 2 && TryCap(args[1], out var cap))
                    SetLocalFloat(area, MountRegions.SpeedCapVariable, cap);
                else { SendMessageToPC(user, "Enter allow, deny, default, or cap followed by a factor from 0.1 to 1.625."); return; }
                Mount.RefreshRiders();
                SendMessageToPC(user, "Area riding policy updated for this runtime. Author module area locals for a permanent area policy.");
            });
        return builder.Build();
    }

    [NWNEventHandler(ScriptName.OnModuleExit)]
    public static void OnLogout() { var user = GetExitingObject(); Drafts.Remove(user); LastPreview.Remove(user); }

    private static bool TryCap(string value, out float cap) =>
        float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out cap) &&
        float.IsFinite(cap) && cap >= .1f && cap <= MountRules.MaximumMountedMultiplier;

    private static void Manage(uint user, string[] args)
    {
        if (args.Length == 0) { SendMessageToPC(user, "Use /mountregion begin <name>, then /mountpoint. Other actions: cap, block, text, undo, preview, save [minutes], edit <id>, list, delete <id>, cancel."); return; }
        var area = GetArea(user);
        var areaResref = GetResRef(area);
        switch (args[0])
        {
            case "list":
                foreach (var region in MountRegions.GetRegions(area))
                    SendMessageToPC(user, $"{region.Id}: {region.Name}; cap {region.SpeedCap.ToString(CultureInfo.InvariantCulture)}; {(region.RidingProhibited ? "no riding" : "riding allowed")}; {(region.ExpiresAt == null ? "permanent" : "temporary")}");
                return;
            case "begin":
                if (args.Length < 2) { SendMessageToPC(user, "Usage: /mountregion begin <name>"); return; }
                Drafts[user] = new MountRegion { Name = string.Join(" ", args.Skip(1)), AreaResref = areaResref };
                SendMessageToPC(user, "Region draft started. Use /mountpoint to select each polygon vertex.");
                return;
            case "cancel": Drafts.Remove(user); SendMessageToPC(user, "Region draft discarded."); return;
            case "edit":
                var existing = args.Length == 2 ? MountRegions.GetRegions(area).FirstOrDefault(region => region.Id == args[1]) : null;
                if (existing == null) { SendMessageToPC(user, "Specify a region ID from /mountregion list in this area."); return; }
                Drafts[user] = new MountRegion { Id = existing.Id, Name = existing.Name, AreaResref = existing.AreaResref,
                    Vertices = existing.Vertices.ToList(), MinimumZ = existing.MinimumZ, MaximumZ = existing.MaximumZ,
                    SpeedCap = existing.SpeedCap, RidingProhibited = existing.RidingProhibited,
                    EncounterText = existing.EncounterText, ExpiresAt = existing.ExpiresAt };
                SendMessageToPC(user, "Region copied to a draft. Changes apply only when saved."); return;
            case "delete":
                if (args.Length != 2 || !MountRegions.GetRegions(area).Any(region => region.Id == args[1]))
                { SendMessageToPC(user, "Specify a region ID from /mountregion list in this area."); return; }
                MountRegions.Delete(args[1]); SendMessageToPC(user, "Region deleted."); return;
        }
        if (!Drafts.TryGetValue(user, out var draft) || draft.AreaResref != areaResref)
        { SendMessageToPC(user, "Begin or edit a region in this area first."); return; }
        switch (args[0])
        {
            case "cap":
                if (args.Length != 2 || !TryCap(args[1], out var cap))
                { SendMessageToPC(user, "Specify a mounted speed factor from 0.1 to 1.625; 1.25 is ordinary running."); return; }
                draft.SpeedCap = cap; break;
            case "block":
                if (args.Length != 2 || args[1] is not ("on" or "off"))
                { SendMessageToPC(user, "Usage: /mountregion block on|off"); return; }
                draft.RidingProhibited = args[1] == "on"; break;
            case "text": draft.EncounterText = string.Join(" ", args.Skip(1)); break;
            case "undo": if (draft.Vertices.Count > 0) draft.Vertices.RemoveAt(draft.Vertices.Count - 1); break;
            case "preview": Preview(user, draft); return;
            case "save":
                if (args.Length > 2 || (args.Length == 2 && (!int.TryParse(args[1], out var minutes) || minutes < 0 || minutes > 10080)))
                { SendMessageToPC(user, "Use /mountregion save for permanent storage, or save <minutes> for an expiring DM region (up to 10080 minutes)."); return; }
                draft.ExpiresAt = args.Length == 2 && int.Parse(args[1]) > 0 ? DateTime.UtcNow.AddMinutes(int.Parse(args[1])) : null;
                if (!MountRegions.Valid(draft)) { SendMessageToPC(user, "Use at least three distinct vertices without self-intersections, and a valid speed cap."); return; }
                MountRegions.Save(draft); Drafts.Remove(user);
                SendMessageToPC(user, $"Saved riding region {draft.Name}: {draft.Id}."); return;
            default: SendMessageToPC(user, "Unknown region action."); return;
        }
        SendMessageToPC(user, "Region draft updated. Preview and save when ready.");
    }

    private static void Preview(uint user, MountRegion draft)
    {
        if (LastPreview.TryGetValue(user, out var time) && (DateTime.UtcNow - time).TotalSeconds < 5) return;
        LastPreview[user] = DateTime.UtcNow;
        var count = draft.Vertices.Count;
        if (count == 0) { SendMessageToPC(user, "Add vertices with /mountpoint first."); return; }
        var spacing = Math.Max(.5, Enumerable.Range(0, count).Sum(index =>
            Math.Sqrt(MountRegionGeometry.DistanceSquared(draft.Vertices[index], draft.Vertices[(index + 1) % count]))) / 128);
        var remaining = 192;
        for (var index = 0; index < count && remaining > 0; index++)
        {
            var a = draft.Vertices[index]; var b = draft.Vertices[(index + 1) % count];
            var length = Math.Sqrt(MountRegionGeometry.DistanceSquared(a, b));
            var steps = Math.Max(1, Math.Min(192, (int)Math.Ceiling(length / spacing)));
            for (var step = 0; step < steps && remaining-- > 0; step++)
            {
                var t = (float)step / steps;
                var location = Location(GetArea(user), Vector3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, GetPosition(user).Z), 0f);
                ApplyEffectAtLocation(DurationType.Temporary,
                    EffectVisualEffect(VisualEffect.Vfx_Dur_Flag_Red, fScale: .15f), location, 10f);
            }
        }
        SendMessageToPC(user, MountRegionGeometry.IsValid(draft.Vertices)
            ? "Region outline displayed for 10 seconds. Save to apply it."
            : "Draft outline displayed. The polygon is not yet valid for saving.");
    }
}
