using System.Collections.Generic;
using SWLOR.Game.Server.Service;
using SWLOR.Game.Server.Service.ItemService;

namespace SWLOR.Game.Server.Feature.ItemDefinition;

public class SpeederUpgradeItemDefinition : IItemListDefinition
{
    public Dictionary<string, ItemDetail> BuildItems()
    {
        var builder = new ItemBuilder();
        for (var tier = 2; tier <= 5; tier++)
        {
            var targetTier = tier;
            builder.Create($"speeder_upg{tier}").Delay(3f).MaxDistance(0f)
                .ValidationAction((user, item, target, location, index) =>
                {
                    if (!GetIsObjectValid(item) || GetItemPossessor(item) != user)
                        return "The upgrade kit must be in your inventory.";
                    if (target != user) return "Use this kit on yourself to upgrade your registered speeder.";
                    return Mount.UpgradeError(user, targetTier);
                })
                .ApplyAction((user, item, target, location, index) =>
                {
                    if (!GetIsObjectValid(item) || GetItemPossessor(item) != user || !Mount.Upgrade(user, targetTier)) return;
                    var count = GetItemStackSize(item);
                    if (count > 1) SetItemStackSize(item, count - 1);
                    else DestroyObject(item);
                    SendMessageToPC(user, $"Your speeder license is now tier {targetTier}.");
                });
        }
        return builder.Build();
    }
}
