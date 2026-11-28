using System.Collections.Generic;
using System.Linq;
using SWLOR.Game.Server.Core;
using SWLOR.Game.Server.Entity;
using SWLOR.Game.Server.Feature;
using SWLOR.Game.Server.Native;
using SWLOR.Game.Server.Service.MountService;
using SWLOR.Game.Server.Service.AnimationService;
using SWLOR.NWN.API.NWNX;
using SWLOR.NWN.API.NWScript.Enum;
using SWLOR.NWN.API.NWScript.Enum.Associate;
using SWLOR.NWN.API.NWScript.Enum.VisualEffect;
using NWNXLib = NWN.Native.API.NWNXLib;

namespace SWLOR.Game.Server.Service;

public static class Mount
{
    private const string EffectTag = "SWLOR_MOUNT";
    private const string EnabledVariable = "MOUNTS_ENABLED";
    private static readonly Dictionary<uint, MountRiderState> Riders = new();
    private static readonly Dictionary<uint, DateTime> LastHail = new();
    private static readonly string[] Locomotion =
    {
        "pause1", "pause2", "pausebrd", "pausepsn", "pausesh", "pausetrd", "pauseturn",
        "pausewalkl", "pausewalkr", "pausewalkfl", "pausewalkfr", "walk", "run", "runfl", "runfr",
        "walkinj", "walkdead", "cwalkf", "cwalkb", "cwalkl", "cwalkr", "cturnr",
        "1hreadyl", "1hreadyr", "2hreadyl", "2hreadyr", "2wreadyl", "2wreadyr", "nwreadyl", "nwreadyr",
        "plreadyl", "plreadyr", "listen", "hturnl", "hturnr"
    };
    private static readonly string[] CarryOverlays =
    {
        "walk_swordr", "run_swordr", "walk_swordl", "run_swordl", "walk_bowl", "run_bowl",
        "walk_shieldl", "run_shieldl", "xbowr", "plpause1", "torchl"
    };

    public static bool Enabled => GetLocalBool(GetModule(), EnabledVariable);
    public static bool IsMounted(uint rider) => Riders.TryGetValue(rider, out var state) && state.Mounted;
    public static bool TryGetTier(uint rider, out int tier)
    {
        tier = 0;
        if (!Riders.TryGetValue(rider, out var state) || !state.Mounted) return false;
        tier = state.Tier;
        return true;
    }

    [NWNEventHandler(ScriptName.OnModuleLoad)]
    public static void Initialize()
    {
        SetLocalBool(GetModule(), EnabledVariable,
            string.Equals(Environment.GetEnvironmentVariable("SWLOR_MOUNTS_ENABLED"), "true", StringComparison.OrdinalIgnoreCase));
        Scheduler.ScheduleRepeating(RefreshRiders, TimeSpan.FromMilliseconds(100));
    }

    public static void SetEnabled(bool enabled)
    {
        SetLocalBool(GetModule(), EnabledVariable, enabled);
        RefreshRiders();
    }

    public static string EligibilityError(uint rider)
    {
        if (!Enabled) return "Speeder riding is currently unavailable.";
        if (!GetIsObjectValid(rider) || !GetIsPC(rider) || GetIsDM(rider) || GetIsDMPossessed(rider))
            return "Only player characters may ride speeders.";
        if (GetIsDead(rider) || GetCurrentHitPoints(rider) <= 0) return "You cannot mount while defeated.";
        if (Space.IsPlayerInSpaceMode(rider) || MountRegions.SpeedCap(rider) <= 0)
            return "You cannot ride a speeder here.";
        if (Combat.HasRecentHostileCombatActivity(rider) || CompanionHasCombatActivity(rider))
            return "You and your active companions must be out of combat for 30 seconds before mounting.";
        if (GetActionMode(rider, ActionMode.Stealth)) return "Leave stealth before mounting.";
        if (Activity.IsBusy(rider)) return "Finish your current activity before mounting.";
        var player = DB.Get<Player>(GetObjectUUID(rider));
        if (player == null || !MountRules.IsValidTier(player.SpeederTier)) return "You do not own a speeder license.";
        return string.Empty;
    }

    public static void Toggle(uint rider)
    {
        if (Riders.ContainsKey(rider)) { Dismount(rider); return; }
        var error = EligibilityError(rider);
        if (error.Length > 0) { SendMessageToPC(rider, error); return; }
        var player = DB.Get<Player>(GetObjectUUID(rider));
        Riders[rider] = new MountRiderState
        {
            Tier = player.SpeederTier, Area = GetArea(rider), Origin = GetPosition(rider),
            ReadyAt = DateTime.UtcNow.AddSeconds(MountRules.MountingSeconds)
        };
        SendMessageToPC(rider, "Mounting your speeder. Remain still for 3 seconds.");
    }

    public static void RefreshRiders()
    {
        foreach (var (rider, state) in Riders.ToArray())
        {
            if (!GetIsObjectValid(rider)) { Riders.Remove(rider); continue; }
            if (!Enabled || GetIsDead(rider) || GetCurrentHitPoints(rider) <= 0 ||
                Space.IsPlayerInSpaceMode(rider) || MountRegions.SpeedCap(rider) <= 0 ||
                GetActionMode(rider, ActionMode.Stealth) || Activity.IsBusy(rider))
            { Dismount(rider); continue; }
            var action = GetCurrentAction(rider);
            if (action is not (ActionType.Invalid or ActionType.MoveToPoint or ActionType.Follow or ActionType.Wait))
            { Dismount(rider); continue; }
            if (!state.Mounted)
            {
                if (GetArea(rider) != state.Area || System.Numerics.Vector3.DistanceSquared(GetPosition(rider), state.Origin) > .01f ||
                    Combat.HasRecentHostileCombatActivity(rider))
                { Dismount(rider); continue; }
                if (DateTime.UtcNow < state.ReadyAt) continue;
                if (EligibilityError(rider).Length > 0) { Dismount(rider); continue; }
                try { Attach(rider, state); }
                catch { Dismount(rider); throw; }
            }
            if (Combat.HasRecentHostileCombatActivity(rider) || CompanionHasCombatActivity(rider)) { Dismount(rider); continue; }
            Stat.ApplyCreatureMovementRate(rider);
            WarnAboutEncounters(rider, state);
        }
    }

    private static void Attach(uint rider, MountRiderState state)
    {
        NamedAnimation.Stop(rider, cancelQueuedAnimation: true);
        var native = NWNXLib.g_pAppManager.m_pServerExoApp.GetGameObject(rider).AsNWSObject();
        var mappings = WeaponAttackAnimation.ReadAnimationReplacements(native);
        foreach (var source in Locomotion)
        {
            state.PriorMappings[source] = mappings.TryGetValue(source, out var prior) ? prior : string.Empty;
            state.OwnedMappings[source] = MountChassis.RiderAnimation;
            ReplaceObjectAnimation(rider, source, MountChassis.RiderAnimation);
        }
        foreach (var source in CarryOverlays)
        {
            state.PriorMappings[source] = mappings.TryGetValue(source, out var prior) ? prior : string.Empty;
            state.OwnedMappings[source] = NamedAnimationPlayback.NoHoldName;
            ReplaceObjectAnimation(rider, source, NamedAnimationPlayback.NoHoldName);
        }
        ApplyEffectToObject(DurationType.Permanent,
            SupernaturalEffect(TagEffect(EffectVisualEffect(MountChassis.ScoutVisualEffect, fScale: MountChassis.ScoutScale(rider)), EffectTag)), rider);
        state.Mounted = true;
        SendMessageToPC(rider, $"You mount your tier {state.Tier} speeder.");
        Stat.ApplyCreatureMovementRate(rider);
    }

    public static void Dismount(uint rider)
    {
        if (!Riders.Remove(rider, out var state)) return;
        if (!GetIsObjectValid(rider)) return;
        RemoveVisual(rider);
        var native = NWNXLib.g_pAppManager.m_pServerExoApp.GetGameObject(rider).AsNWSObject();
        var mappings = WeaponAttackAnimation.ReadAnimationReplacements(native);
        foreach (var (source, prior) in state.PriorMappings)
            if (mappings.TryGetValue(source, out var current) && current == state.OwnedMappings[source]) ReplaceObjectAnimation(rider, source, prior);
        Stat.ApplyCreatureMovementRate(rider);
    }

    private static void RemoveVisual(uint rider)
    {
        for (var effect = GetFirstEffect(rider); GetIsEffectValid(effect);)
        {
            var next = GetNextEffect(rider);
            if (GetEffectTag(effect) == EffectTag) RemoveEffect(rider, effect);
            effect = next;
        }
    }

    [NWNEventHandler(ScriptName.OnModuleEnter)]
    public static void OnLogin()
    {
        var rider = GetEnteringObject();
        Riders.Remove(rider);
        if (GetIsObjectValid(rider)) RemoveVisual(rider);
    }
    [NWNEventHandler(ScriptName.OnModuleExit)]
    public static void OnLogout() { var rider = GetExitingObject(); Dismount(rider); LastHail.Remove(rider); }
    [NWNEventHandler(ScriptName.OnModuleDeath)]
    public static void OnDeath() => Dismount(GetLastPlayerDied());
    [NWNEventHandler(ScriptName.OnCreatureDamagedBefore)]
    [NWNEventHandler(ScriptName.OnCreatureAttackBefore)]
    [NWNEventHandler(ScriptName.OnItemUseBefore)]
    [NWNEventHandler(ScriptName.OnUseSkillBefore)]
    [NWNEventHandler(ScriptName.OnFeatUseBefore)]
    [NWNEventHandler(ScriptName.OnSWLORItemEquipValidBefore)]
    [NWNEventHandler(ScriptName.OnItemUnequipBefore)]
    public static void OnAction() => InterruptForAction(OBJECT_SELF);

    public static void InterruptForAction(uint actor)
    {
        Dismount(actor);
        if (!GetIsObjectValid(actor) || GetObjectType(actor) != ObjectType.Creature) return;
        var master = GetMaster(actor);
        if (GetIsObjectValid(master)) Dismount(master);
    }

    private static bool CompanionHasCombatActivity(uint rider) =>
        Combat.HasRecentHostileCombatActivity(Droid.GetDroid(rider)) ||
        Combat.HasRecentHostileCombatActivity(GetAssociate(AssociateType.Henchman, rider));
    [NWNEventHandler(ScriptName.OnAreaEnter)]
    public static void OnAreaEnter() { var rider = GetEnteringObject(); if (IsMounted(rider)) RefreshRiders(); }

    private static void WarnAboutEncounters(uint rider, MountRiderState state)
    {
        var position = GetPosition(rider);
        var now = DateTime.UtcNow;
        foreach (var region in MountRegions.GetRegions(GetArea(rider)))
        {
            if (string.IsNullOrWhiteSpace(region.EncounterText) ||
                (region.ExpiresAt != null && region.ExpiresAt <= now) ||
                (state.Warnings.TryGetValue(region.Id, out var warned) && (now - warned).TotalSeconds < 60)) continue;
            if (position.Z < region.MinimumZ || position.Z > region.MaximumZ) continue;
            var nearby = MountRegions.Applies(region, position.X, position.Y, position.Z) ||
                MountRegionGeometry.DistanceToBoundarySquared(region.Vertices, new(position.X, position.Y)) <= 900;
            if (!nearby) continue;
            state.Warnings[region.Id] = now;
            SendMessageToPC(rider, region.EncounterText);
        }
    }

    public static void Hail(uint caller, uint rider)
    {
        if (caller == rider || !IsMounted(rider) || GetArea(caller) != GetArea(rider) || GetDistanceBetween(caller, rider) > 20f)
        { SendMessageToPC(caller, "Select a mounted rider within 20 meters."); return; }
        if (LastHail.TryGetValue(rider, out var time) && (DateTime.UtcNow - time).TotalSeconds < 15)
        { SendMessageToPC(caller, "That rider was hailed recently."); return; }
        LastHail[rider] = DateTime.UtcNow;
        SendMessageToPC(rider, "Someone nearby hails you. Use /mountstop if you wish to stop and respond.");
        SendMessageToPC(caller, "You hail the rider.");
    }

    public static string Purchase(uint rider)
    {
        if (!Enabled) return "Speeder registration is currently unavailable.";
        if (!GetIsPC(rider) || GetIsDM(rider) || GetIsDMPossessed(rider)) return "Only player characters may register speeders.";
        var player = DB.Get<Player>(GetObjectUUID(rider));
        if (player == null) return "Your character record is unavailable.";
        if (player.SpeederTier > 0) return "You already own a speeder license.";
        if (GetGold(rider) < MountRules.LicensePrice) return "You need 50,000 credits to register a speeder.";
        TakeGoldFromCreature(MountRules.LicensePrice, rider, true);
        player.SpeederTier = 1;
        player.SpeederChassis = "scout";
        DB.Set(player);
        return "Your tier 1 scout speeder is registered. Use /mount to ride it.";
    }

    public static string UpgradeError(uint rider, int targetTier)
    {
        var player = DB.Get<Player>(GetObjectUUID(rider));
        if (player == null || !MountRules.CanUpgrade(player.SpeederTier, targetTier))
            return $"This kit requires a tier {targetTier - 1} speeder license.";
        if (Riders.ContainsKey(rider)) return "Dismount before upgrading your speeder.";
        return string.Empty;
    }

    public static bool Upgrade(uint rider, int targetTier)
    {
        if (UpgradeError(rider, targetTier).Length > 0) return false;
        var player = DB.Get<Player>(GetObjectUUID(rider));
        player.SpeederTier = targetTier;
        DB.Set(player);
        return true;
    }
}
