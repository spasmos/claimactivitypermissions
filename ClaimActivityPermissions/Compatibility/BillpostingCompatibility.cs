using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Common.Entities;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace ClaimActivityPermissions;

internal static class BillpostingCompatibility
{
    private const string BillpostableInteractPatchName = "billposting.BehaviorBillpostable.OnHeldInteractStart";

    public static void Register(ICoreServerAPI api, ClaimActivityPatchRegistry patchRegistry)
    {
        if (!api.ModLoader.IsModEnabled("billposting"))
        {
            patchRegistry.RecordPatchStatus(BillpostableInteractPatchName, ClaimActivityPatchState.Skipped, "billposting mod not enabled");
            return;
        }

        Type? behaviorType = AccessTools.TypeByName("billposting.BehaviorBillpostable");
        var method = behaviorType == null ? null : AccessTools.Method(behaviorType, "OnHeldInteractStart");
        if (method == null)
        {
            patchRegistry.RecordPatchStatus(BillpostableInteractPatchName, ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] Billposting is enabled, but BehaviorBillpostable.OnHeldInteractStart was not found. Billposting maintenance support was not registered.");
            return;
        }

        if (patchRegistry.TryApplyPatch(
            BillpostableInteractPatchName,
            method,
            prefix: new HarmonyMethod(typeof(BillpostingCompatibility), nameof(OnBillpostableInteractPrefix))))
        {
            api.Logger.Notification("[ClaimActivityPermissions] Registered Billposting maintenance support.");
        }
    }

    public static bool OnBillpostableInteractPrefix(
        object __instance,
        ItemSlot slot,
        EntityAgent byEntity,
        BlockSelection blockSel,
        EntitySelection entitySel,
        bool firstEvent,
        ref EnumHandHandling handHandling,
        ref EnumHandling handling)
    {
        if (byEntity.World.Side != EnumAppSide.Server || blockSel == null)
        {
            return true;
        }

        if (byEntity.Api.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        return modSystem.TryHandleBillposting(__instance, slot, byEntity, blockSel, ref handHandling, ref handling);
    }
}
