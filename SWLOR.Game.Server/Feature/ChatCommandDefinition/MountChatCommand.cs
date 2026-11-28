using System.Collections.Generic;
using SWLOR.Game.Server.Enumeration;
using SWLOR.Game.Server.Service;
using SWLOR.Game.Server.Service.ChatCommandService;
using SWLOR.Game.Server.Service.MountService;
using SWLOR.NWN.API.NWScript.Enum;

namespace SWLOR.Game.Server.Feature.ChatCommandDefinition;

public class MountChatCommand : IChatCommandListDefinition
{
    public Dictionary<string, ChatCommandDetail> BuildChatCommands()
    {
        var builder = new ChatCommandBuilder();
        builder.Create("mount", "speeder").Description("Mount or dismount your licensed speeder.")
            .Permissions(AuthorizationLevel.All).Action((user, target, location, args) => Mount.Toggle(user));
        builder.Create("dismount").Description("Dismount or cancel mounting.")
            .Permissions(AuthorizationLevel.All).Action((user, target, location, args) => Mount.Dismount(user));
        builder.Create("mountstop").Description("Stop your speeder to respond to a hail.")
            .Permissions(AuthorizationLevel.All).Action((user, target, location, args) =>
                { if (Mount.IsMounted(user)) ClearAllActions(oObject: user); });
        builder.Create("hail").Description("Hail a nearby mounted rider without forcing a stop.")
            .Permissions(AuthorizationLevel.All).RequiresTarget(ObjectType.Creature)
            .Action((user, target, location, args) => Mount.Hail(user, target));
        builder.Create("mountstatus").Description("Show your licensed speeder tier and speed.")
            .Permissions(AuthorizationLevel.All).Action((user, target, location, args) =>
            {
                var player = DB.Get<Entity.Player>(GetObjectUUID(user));
                SendMessageToPC(user, player == null || !MountRules.IsValidTier(player.SpeederTier)
                    ? "You do not own a speeder license. Visit the Veles starport to register."
                    : $"Speeder tier {player.SpeederTier}: {(5 + player.SpeederTier * 5)}% faster than ordinary running, subject to local caps.");
            });
        builder.Create("mountenable").Description("Enable or disable speeder riding: /mountenable on|off.")
            .Permissions(AuthorizationLevel.Admin).Action((user, target, location, args) =>
            {
                if (args.Length != 1 || args[0] is not ("on" or "off"))
                { SendMessageToPC(user, "Usage: /mountenable on|off"); return; }
                Mount.SetEnabled(args[0] == "on");
                SendMessageToPC(user, Mount.Enabled ? "Speeder riding enabled." : "Speeder riding disabled; licenses are preserved.");
            });
        return builder.Build();
    }
}
