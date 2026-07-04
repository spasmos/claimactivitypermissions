using HarmonyLib;
using Vintagestory.API.Common;

namespace ClaimActivityPermissions;

internal static class FromGoldenCombsCompatibility
{
    private const string CeramicBroodPotTryTakePatchName = "FromGoldenCombs.BECeramicBroodPot.TryTake";

    public static void Register(ICoreAPI api, ClaimActivityPatchRegistry patchRegistry)
    {
        Type? ceramicBroodPotEntityType = AccessTools.TypeByName("FromGoldenCombs.BlockEntities.BECeramicBroodPot");
        var ceramicBroodPotTryTake = ceramicBroodPotEntityType == null
            ? null
            : AccessTools.Method(ceramicBroodPotEntityType, "TryTake", new[] { typeof(IPlayer) });

        if (ceramicBroodPotTryTake == null)
        {
            patchRegistry.RecordPatchStatus(CeramicBroodPotTryTakePatchName, ClaimActivityPatchState.Skipped, "method not found");
            api.Logger.Warning("[ClaimActivityPermissions] From Golden Combs BECeramicBroodPot.TryTake was not found. Ceramic brood pot pickup restrictions will not be registered.");
            return;
        }

        patchRegistry.TryApplyPatch(
            CeramicBroodPotTryTakePatchName,
            ceramicBroodPotTryTake,
            prefix: new HarmonyMethod(typeof(FromGoldenCombsCompatibility), nameof(OnCeramicBroodPotTryTakePrefix)));
    }

    public static bool OnCeramicBroodPotTryTakePrefix(
        object __instance,
        IPlayer player,
        ref bool __result)
    {
        if (__instance is not BlockEntity blockEntity
            || player?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return true;
        }

        if (!modSystem.IsWholeCeramicBroodPotPickupAttempt(__instance, player))
        {
            return true;
        }

        Block block = blockEntity.Api.World.BlockAccessor.GetBlock(blockEntity.Pos);
        if (blockEntity.Api.Side == EnumAppSide.Client)
        {
            if (!modSystem.ShouldBlockClientPickupPrediction(player, blockEntity.Pos, block))
            {
                return true;
            }

            __result = false;
            return false;
        }

        if (blockEntity.Api.Side != EnumAppSide.Server)
        {
            return true;
        }

        if (!modSystem.TryDenyConfiguredBlockPickup(player, blockEntity.Pos, block))
        {
            return true;
        }

        __result = false;
        return false;
    }
}
