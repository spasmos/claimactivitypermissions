using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace ClaimActivityPermissions;

internal static class MaintenancePlacementCompatibility
{
    public static void OnHorizontalAttachableTryPlaceBlockPrefix(
        IWorldAccessor world,
        IPlayer byPlayer,
        ItemStack itemstack,
        BlockSelection blockSel,
        out string __state)
    {
        __state = string.Empty;
        if (byPlayer?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return;
        }

        __state = modSystem.BeginTemporaryMaintenancePlacementAccess(world, byPlayer, itemstack, blockSel);
    }

    public static void OnHorizontalAttachableTryPlaceBlockPostfix(
        IPlayer byPlayer,
        string __state)
    {
        if (string.IsNullOrWhiteSpace(__state))
        {
            return;
        }

        if (byPlayer?.Entity?.Api?.ModLoader.GetModSystem<ClaimActivityPermissionsModSystem>() is not { } modSystem)
        {
            return;
        }

        modSystem.EndTemporaryMaintenancePlacementAccess(__state);
    }
}
